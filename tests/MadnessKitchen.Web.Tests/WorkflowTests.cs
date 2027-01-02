using System.Security.Claims;
using MadnessKitchen.Core;
using MadnessKitchen.Web.Data;
using MadnessKitchen.Web.Recipes;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace MadnessKitchen.Web.Tests;

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("KITCHEN_TEST_CONNECTION")))
            Skip = "Set KITCHEN_TEST_CONNECTION to a loopback PostgreSQL database ending in _test.";
    }
}

public sealed partial class WorkflowTests : IAsyncLifetime
{
    private readonly string schema = "kitchen_test_" + Guid.NewGuid().ToString("N");
    private ServiceProvider services = default!;
    private IDbContextFactory<KitchenDb> factory = default!;
    private RecipeOperations operations = default!;
    private ClaimsPrincipal admin = default!;
    private string connection = "";
    private string schemaConnection = "";
    private readonly string password = Guid.NewGuid().ToString("N") + "!aA9";
    public async Task InitializeAsync()
    {
        var value = Environment.GetEnvironmentVariable("KITCHEN_TEST_CONNECTION");
        if (value == null) return;
        var cs = new NpgsqlConnectionStringBuilder(value);
        if (!(cs.Database?.EndsWith("_test", StringComparison.Ordinal) ?? false) || cs.Host is not ("localhost" or "127.0.0.1"))
            throw new InvalidOperationException("Integration tests require a loopback database ending in _test.");
        connection = cs.ConnectionString;
        await using (var conn = new NpgsqlConnection(connection))
        {
            await conn.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE SCHEMA {schema}", conn);
            await command.ExecuteNonQueryAsync();
        }
        cs.SearchPath = schema;
        schemaConnection = cs.ConnectionString;
        var collection = new ServiceCollection();
        collection.AddLogging();
        collection.AddDbContextFactory<KitchenDb>(o => o.UseNpgsql(cs.ConnectionString));
        collection.AddIdentityCore<IdentityUser>().AddRoles<IdentityRole>().AddEntityFrameworkStores<KitchenDb>();
        collection.AddScoped<RecipeOperations>();
        services = collection.BuildServiceProvider();
        factory = services.GetRequiredService<IDbContextFactory<KitchenDb>>();
        operations = services.GetRequiredService<RecipeOperations>();
        await using var db = await factory.CreateDbContextAsync();
        await db.Database.MigrateAsync();
        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        Assert.True((await roles.CreateAsync(new("Administrator"))).Succeeded);
        var user = new IdentityUser { UserName = "workflow@example.invalid", Email = "workflow@example.invalid" };
        Assert.True((await users.CreateAsync(user, password)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, "Administrator")).Succeeded);
        admin = new(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, user.Id), new("AspNet.Identity.SecurityStamp", user.SecurityStamp!), new(ClaimTypes.Role, "Administrator")], "Test"));
    }
    public async Task DisposeAsync()
    {
        if (services == null) return;
        await services.DisposeAsync();
        // Only this generated schema in the explicitly opted-in test database is removed.
        await using var conn = new NpgsqlConnection(connection);
        await conn.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP SCHEMA {schema} CASCADE", conn);
        await command.ExecuteNonQueryAsync();
    }
    private async Task<DraftView> Saved(int example = 0)
    {
        var id = await operations.Create(admin);
        var draft = await operations.Edit(admin, id);
        var content = DevelopmentContent.Example(example);
        // Slugs are unique across independently created fixtures.
        foreach (var t in content.Translations.Values.Where(t => t.Slug.Length > 0)) t.Slug += "-" + id.ToString("N")[..8];
        await operations.SaveDraft(admin, id, draft.Version, content);
        return await operations.Edit(admin, id);
    }
    private async Task<DraftView> Reviewed(DraftView draft, params string[] locales)
    {
        foreach (var locale in locales)
        {
            await operations.Review(admin, draft.RecipeId, draft.Version, locale);
            draft = await operations.Edit(admin, draft.RecipeId);
        }
        return draft;
    }

    [PostgresFact]
    public async Task CookingOptionLegacyReaderPreservesFrozenHistoryAndNoOpReviewState()
    {
        var draft = await Reviewed(await Saved(), "en", "fr-CA");
        await operations.SaveDraft(admin, draft.RecipeId, draft.Version, draft.Content);
        draft = await operations.Edit(admin, draft.RecipeId);
        Assert.Equal(new[] { "en", "fr-CA" }, draft.ReviewedLocales.Order());
        await operations.Publish(admin, draft.RecipeId, draft.Version, false);
        await using var db = await factory.CreateDbContextAsync();
        var originalJson = (await db.Revisions.AsNoTracking().SingleAsync(r => r.Id == draft.RevisionId)).ContentJson;
        var upgraded = RecipeSnapshot.ReadCookingOptions(originalJson, draft.RecipeId);
        var option = Assert.Single(upgraded.CookingOptions);
        Assert.Equal(RecipeSnapshot.LegacyOptionId(draft.RecipeId), option.Id);
        Assert.Empty(RecipeRules.PublicationErrors(upgraded));
        Assert.Empty(RecipeRules.TranslationErrors(upgraded, "en"));
        Assert.Empty(RecipeRules.TranslationErrors(upgraded, "fr-CA"));
        Assert.Equal(400, (await operations.GetPublic("en", draft.Content.Translations["en"].Slug))!.Ingredients.Groups[0].Lines[0].Lower);
        Assert.Single(await operations.Index("en"));
        var next = await operations.Edit(admin, draft.RecipeId);
        Assert.Empty(next.ReviewedLocales);
        Assert.Equal(option.Id, RecipeSnapshot.ReadCookingOptions(next.Content.ToJson(), next.RecipeId).CookingOptions[0].Id);
        next = await Reviewed(next, "en", "fr-CA");
        await operations.SaveDraft(admin, next.RecipeId, next.Version, next.Content);
        var saved = await operations.Edit(admin, next.RecipeId);
        Assert.Equal(new[] { "en", "fr-CA" }, saved.ReviewedLocales.Order());
        Assert.Equal(originalJson, (await db.Revisions.AsNoTracking().SingleAsync(r => r.Id == draft.RevisionId)).ContentJson);
        Assert.DoesNotContain("ContentFormatVersion", originalJson);
        Assert.DoesNotContain("CookingOptions", originalJson);
    }

    [PostgresFact]
    public async Task UpgradeClearsReviewsAndCannotBeDowngradedByTheOldWorkflow()
    {
        var draft = await Reviewed(await Saved(), "en");
        var upgraded = RecipeSnapshot.ReadCookingOptions(draft.Content.ToJson(), draft.RecipeId);
        await operations.SaveDraft(admin, draft.RecipeId, draft.Version, upgraded);
        var unchanged = await operations.Edit(admin, draft.RecipeId);
        Assert.Equal(2, unchanged.Content.ContentFormatVersion);
        Assert.Empty(unchanged.ReviewedLocales);
        var error = await Assert.ThrowsAsync<RecipeProblem>(() => operations.SaveDraft(admin, draft.RecipeId, unchanged.Version, draft.Content));
        Assert.Contains("single-method", error.Message);
        var after = await operations.Edit(admin, draft.RecipeId);
        Assert.Equal(unchanged.Version, after.Version);
        Assert.Equal(upgraded.ToJson(), after.Content.ToJson());
    }

    [PostgresFact]
    public async Task CompleteWorkflowPreservesPublishedSnapshotAndUnpublishesWithoutDeletingHistory()
    {
        var draft = await Saved();
        var slug = draft.Content.Translations["en"].Slug;
        Assert.Null(await operations.GetPublic("en", slug));
        Assert.Equal(400, (await operations.Preview(admin, draft.RecipeId, "en")).Ingredients.Groups[0].Lines[0].Lower);
        draft = await Reviewed(draft, "en");
        await operations.Publish(admin, draft.RecipeId, draft.Version, false);
        var published = await operations.GetPublic("en", slug);
        Assert.NotNull(published);
        Assert.False(published.Languages.ContainsKey("fr-CA"));
        var next = await operations.Edit(admin, draft.RecipeId);
        Assert.Equal(2, next.Number);
        next.Content.Groups[0].Lines[0].Lower = 999;
        next.Content.InternalNotes = "SECRET EDITORIAL NOTE";
        await operations.SaveDraft(admin, next.RecipeId, next.Version, next.Content);
        Assert.Equal(400, (await operations.GetPublic("en", slug))!.Ingredients.Groups[0].Lines[0].Lower);
        Assert.Equal(999, (await operations.Preview(admin, next.RecipeId, "en")).Ingredients.Groups[0].Lines[0].Lower);
        Assert.DoesNotContain("SECRET EDITORIAL NOTE", System.Text.Json.JsonSerializer.Serialize(await operations.GetPublic("en", slug)));
        next = await operations.Edit(admin, next.RecipeId);
        await operations.Unpublish(admin, next.RecipeId, next.Version);
        Assert.Null(await operations.GetPublic("en", slug));
        Assert.DoesNotContain(await operations.Index("en"), c => c.Id == next.RecipeId);
        await using var db = await factory.CreateDbContextAsync();
        Assert.Equal(2, await db.Revisions.CountAsync(r => r.RecipeId == draft.RecipeId));
        Assert.Equal(3, await db.Publications.CountAsync(r => r.RecipeId == draft.RecipeId));
    }

    [PostgresFact]
    public async Task PublicationRequiresCurrentReviewAndExplicitLanguageRemoval()
    {
        var draft = await Saved();
        await Assert.ThrowsAsync<RecipeProblem>(() => operations.Publish(admin, draft.RecipeId, draft.Version, false));
        draft = await Reviewed(draft, "en", "fr-CA");
        await operations.Publish(admin, draft.RecipeId, draft.Version, false);
        var next = await operations.Edit(admin, draft.RecipeId);
        next = await Reviewed(next, "fr-CA");
        await Assert.ThrowsAsync<RecipeProblem>(() => operations.Publish(admin, next.RecipeId, next.Version, false));
        await operations.Publish(admin, next.RecipeId, next.Version, true);
        Assert.Null(await operations.GetPublic("en", next.Content.Translations["en"].Slug));
        Assert.NotNull(await operations.GetPublic("fr-CA", next.Content.Translations["fr-CA"].Slug));
    }

    [PostgresFact]
    public async Task SharedChangesInvalidateAllReviewsWhileLocalizedChangesInvalidateOnlyTheirLocale()
    {
        var draft = await Reviewed(await Saved(), "en", "fr-CA");
        draft.Content.Translations["en"].Description += " updated";
        await operations.SaveDraft(admin, draft.RecipeId, draft.Version, draft.Content);
        draft = await operations.Edit(admin, draft.RecipeId);
        Assert.Equal(["fr-CA"], draft.ReviewedLocales);
        draft.Content.BaseYield = 6;
        await operations.SaveDraft(admin, draft.RecipeId, draft.Version, draft.Content);
        Assert.Empty((await operations.Edit(admin, draft.RecipeId)).ReviewedLocales);
    }

    [PostgresFact]
    public async Task RejectsIncompleteTranslationAndInvalidPublicationButAllowsIncompleteDraft()
    {
        var id = await operations.Create(admin);
        var incomplete = await operations.Edit(admin, id);
        await operations.SaveDraft(admin, id, incomplete.Version, incomplete.Content);
        incomplete = await operations.Edit(admin, id);
        await Assert.ThrowsAsync<RecipeProblem>(() => operations.Review(admin, id, incomplete.Version, "en"));
        var draft = await Saved(1);
        await Assert.ThrowsAsync<RecipeProblem>(() => operations.Review(admin, draft.RecipeId, draft.Version, "fr-CA"));
        Assert.Empty((await operations.Edit(admin, draft.RecipeId)).ReviewedLocales);
    }

    [PostgresFact]
    public async Task RejectsStaleSaveReviewAndPublication()
    {
        var stale = await Reviewed(await Saved(), "en");
        var updated = stale.Content.Copy(); updated.Translations["en"].Title += " changed";
        await operations.SaveDraft(admin, stale.RecipeId, stale.Version, updated);
        await Assert.ThrowsAsync<RecipeConflict>(() => operations.SaveDraft(admin, stale.RecipeId, stale.Version, stale.Content));
        await Assert.ThrowsAsync<RecipeConflict>(() => operations.Publish(admin, stale.RecipeId, stale.Version, false));
        await Assert.ThrowsAsync<RecipeConflict>(() => operations.Review(admin, stale.RecipeId, stale.Version, "en"));
    }

    [PostgresFact]
    public async Task ConcurrentSavesPermitExactlyOneWriter()
    {
        var draft = await Saved();
        async Task<bool> TrySave(string title)
        {
            var c = draft.Content.Copy(); c.Translations["en"].Title = title;
            try { await operations.SaveDraft(admin, draft.RecipeId, draft.Version, c); return true; }
            catch (RecipeConflict) { return false; }
        }
        Assert.Single(await Task.WhenAll(TrySave("First writer"), TrySave("Second writer")), ok => ok);
    }

    [PostgresFact]
    public async Task AuthorizesAllManagementOperationsAndRejectsFabricatedMembership()
    {
        var draft = await Saved();
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        var forged = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "unprovisioned"), new(ClaimTypes.Role, "Administrator"), new("AspNet.Identity.SecurityStamp", "fake")], "Test"));
        foreach (var actor in new[] { anonymous, forged })
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => operations.ListAdmin(actor));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => operations.Create(actor));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => operations.Edit(actor, draft.RecipeId));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => operations.GetPublicationPlan(actor, draft.RecipeId, draft.Version));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => operations.SaveDraft(actor, draft.RecipeId, draft.Version, draft.Content));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => operations.Preview(actor, draft.RecipeId, "en"));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => operations.Review(actor, draft.RecipeId, draft.Version, "en"));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => operations.Publish(actor, draft.RecipeId, draft.Version, false));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => operations.Unpublish(actor, draft.RecipeId, draft.Version));
        }
    }

    [PostgresFact]
    public async Task SlugsRetainHistoryAndCollisionDoesNotPartiallyPublish()
    {
        var first = await Reviewed(await Saved(), "en");
        await operations.Publish(admin, first.RecipeId, first.Version, false);
        var second = await Saved();
        second.Content.Translations["en"].Slug = first.Content.Translations["en"].Slug;
        await operations.SaveDraft(admin, second.RecipeId, second.Version, second.Content);
        second = await Reviewed(await operations.Edit(admin, second.RecipeId), "en");
        await Assert.ThrowsAsync<RecipeProblem>(() => operations.Publish(admin, second.RecipeId, second.Version, false));
        await using var db = await factory.CreateDbContextAsync();
        Assert.Null((await db.Recipes.SingleAsync(r => r.Id == second.RecipeId)).PublishedRevisionId);
        Assert.False((await db.Revisions.SingleAsync(r => r.Id == second.RevisionId)).Frozen);
        Assert.Empty(await db.Publications.Where(p => p.RecipeId == second.RecipeId).ToListAsync());
        var next = await operations.Edit(admin, first.RecipeId);
        next.Content.Translations["en"].Slug += "-new";
        await operations.SaveDraft(admin, next.RecipeId, next.Version, next.Content);
        next = await Reviewed(await operations.Edit(admin, next.RecipeId), "en");
        await operations.Publish(admin, next.RecipeId, next.Version, false);
        Assert.Equal(next.Content.Translations["en"].Slug, (await operations.GetPublic("en", first.Content.Translations["en"].Slug))!.Languages["en"]);
    }

    [PostgresFact]
    public async Task DatabaseRejectsMultipleDraftsAndMutationOfFrozenContent()
    {
        var draft = await Reviewed(await Saved(), "en");
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Revisions.Add(new() { RecipeId = draft.RecipeId, Number = 2 });
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
        await operations.Publish(admin, draft.RecipeId, draft.Version, false);
        await using (var db = await factory.CreateDbContextAsync())
        {
            var revision = await db.Revisions.SingleAsync(r => r.Id == draft.RevisionId);
            revision.ContentJson = "{}";
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }

    [PostgresFact]
    public async Task HttpLoginEditorPreviewAndAnonymousPublicationRenderCorrectly()
    {
        var draft = await Reviewed(await Saved(), "en");
        await operations.Publish(admin, draft.RecipeId, draft.Version, false);
        var next = await operations.Edit(admin, draft.RecipeId);
        await using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseEnvironment("Development").UseSetting("ConnectionStrings:Kitchen", schemaConnection));
        using var client = app.CreateClient(new() { AllowAutoRedirect = false });
        var loginHtml = await client.GetStringAsync("/Account/Login");
        var hidden = System.Text.RegularExpressions.Regex.Matches(loginHtml, "<input[^>]*type=\"hidden\"[^>]*>")
            .Select(m => m.Value).Select(html => new
            {
                Name = System.Text.RegularExpressions.Regex.Match(html, "name=\"([^\"]+)\"").Groups[1].Value,
                Value = System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Match(html, "value=\"([^\"]*)\"").Groups[1].Value)
            }).Where(x => x.Name.Length > 0).ToDictionary(x => x.Name, x => x.Value);
        hidden["Input.Email"] = "workflow@example.invalid";
        hidden["Input.Password"] = password;
        var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(hidden));
        Assert.Equal(System.Net.HttpStatusCode.Redirect, response.StatusCode);
        Assert.EndsWith("/admin", response.Headers.Location!.ToString());
        var editor = await client.GetAsync($"/admin/recipes/{draft.RecipeId}");
        Assert.Equal(System.Net.HttpStatusCode.OK, editor.StatusCode);
        var editorHtml = await editor.Content.ReadAsStringAsync();
        Assert.Contains("Structured ingredients", editorHtml);
        Assert.Contains("Enable cooking options for this draft", editorHtml);
        Assert.Contains("no-store", editor.Headers.CacheControl!.ToString());
        var preview = await client.GetAsync($"/admin/recipes/{draft.RecipeId}/preview/en");
        Assert.Equal(System.Net.HttpStatusCode.OK, preview.StatusCode);
        Assert.Contains("Saved draft preview", await preview.Content.ReadAsStringAsync());
        Assert.Contains("no-store", preview.Headers.CacheControl!.ToString());
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, (await client.PostAsync("/Account/Logout", new StringContent(""))).StatusCode);
        using var anonymous = app.CreateClient(new() { AllowAutoRedirect = false });
        Assert.Equal(System.Net.HttpStatusCode.Redirect, (await anonymous.GetAsync($"/admin/recipes/{draft.RecipeId}/preview/en")).StatusCode);
        var publicHtml = await anonymous.GetStringAsync($"/en/recipes/{draft.Content.Translations["en"].Slug}");
        Assert.Contains("400 g", publicHtml);
        Assert.Contains("Warm the beans", publicHtml);
        Assert.DoesNotContain("data-method-link", publicHtml);
        Assert.Contains("disabled", publicHtml); // SSR controls wait for the small enhancement module.
        Assert.Contains("data-portion-widget", publicHtml);
        Assert.Contains("portions", publicHtml);
        Assert.Contains("data-lower=\"400\"", publicHtml);
        Assert.DoesNotContain("webassembly", publicHtml, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SECRET EDITORIAL", publicHtml);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, (await anonymous.GetAsync("/fr-CA/recipes/translation-unavailable")).StatusCode);
    }
}
