using System.Text.Json;
using MadnessKitchen.Core;
using MadnessKitchen.Web.Recipes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MadnessKitchen.Web.Tests;

public sealed partial class WorkflowTests
{
    private async Task<DraftView> SavedOptions()
    {
        var draft = await Saved();
        var c = RecipeSnapshot.ReadCookingOptions(draft.Content.ToJson(), draft.RecipeId);
        c.InternalNotes = "INTERNAL_EDITORIAL_ONLY";
        c.Source = "INTERNAL_SOURCE_ONLY";
        var second = new CookingOption
        {
            IncludeInPublication = true,
            Method = "skillet",
            PreparationMinutes = 7,
            CookingMinutes = 12,
            TotalMinutes = 19,
            Source = "Illustrative second method; not cooking-tested.",
            Steps = [Guid.NewGuid()]
        };
        var excluded = new CookingOption { Source = "EXCLUDED_SOURCE_ONLY", Steps = [Guid.NewGuid()] };
        c.CookingOptions.AddRange([second, excluded]);
        var firstOil = new Ingredient { CookingOptionId = c.CookingOptions[0].Id, Lower = 1.25m, Kind = QuantityKind.Range, Upper = 2.5m, Unit = "tbsp" };
        var secondOil = new Ingredient { CookingOptionId = second.Id, Lower = 2.5m, Kind = QuantityKind.Range, Upper = 5m, Unit = "tbsp" };
        var hidden = new Ingredient { CookingOptionId = excluded.Id, Lower = 99 };
        c.Groups[0].Lines.AddRange([firstOil, secondOil, hidden]);
        foreach (var (locale, text) in c.Translations)
        {
            text.EnsureStructure(c);
            text.CookingOptions[second.Id].Name = locale == "en" ? "Skillet test" : "Poêle test";
            text.CookingOptions[second.Id].Equipment = "TEST_SKILLET_EQUIPMENT";
            text.CookingOptions[second.Id].Notes = "TEST_SKILLET_NOTE";
            text.CookingOptions[second.Id].Instructions[second.Steps[0]] = "TEST_SKILLET_INSTRUCTIONS";
            text.CookingOptions[excluded.Id].Name = "EXCLUDED_METHOD_ONLY";
            text.CookingOptions[excluded.Id].Notes = "EXCLUDED_NOTE_ONLY";
            text.CookingOptions[excluded.Id].Instructions[excluded.Steps[0]] = "EXCLUDED_STEPS_ONLY";
            text.Ingredients[firstOil.Id].Name = "ONLY_ORIGINAL_OIL";
            text.Ingredients[secondOil.Id].Name = "ONLY_SKILLET_OIL";
            text.Ingredients[hidden.Id].Name = "EXCLUDED_INGREDIENT_ONLY";
            text.Ingredients[Guid.NewGuid()] = new() { Name = "ORPHAN_INGREDIENT_ONLY" };
        }
        await operations.SaveDraft(admin, draft.RecipeId, draft.Version, c);
        return await operations.Edit(admin, draft.RecipeId);
    }

    [PostgresFact]
    public async Task OptionWorkflowPublishesSafeProjectionsAndKeepsLaterDraftChangesIsolated()
    {
        var draft = await SavedOptions();
        var second = draft.Content.CookingOptions[1];
        var excluded = draft.Content.CookingOptions[2];
        var slug = draft.Content.Translations["en"].Slug;
        Assert.Null(await operations.GetPublic("en", slug));
        var preview = await operations.Preview(admin, draft.RecipeId, "en", excluded.Id.ToString());
        Assert.True(preview.SelectedOptionExcluded);
        Assert.True(preview.SelectedOptionIncomplete);
        Assert.Equal("", preview.Equipment);
        draft = await Reviewed(draft, "en", "fr-CA");
        var plan = await operations.GetPublicationPlan(admin, draft.RecipeId, draft.Version);
        Assert.Empty(plan.Errors);
        Assert.Equal(draft.RevisionId, plan.RevisionId);
        Assert.Equal(draft.Version, plan.Version);
        Assert.Equal(2, plan.Options.Count(o => o.Included));
        Assert.Single(plan.Options, o => o.IsDefault);
        Assert.Empty(plan.RemovedOptions);
        Assert.Equal(new[] { "en", "fr-CA" }, plan.Locales);
        await operations.Publish(admin, draft.RecipeId, draft.Version, false);
        var p = (await operations.GetPublic("en", slug, second.Id.ToString()))!;
        Assert.Equal(second.Id, p.SelectedCookingOptionId);
        Assert.Equal(19, p.TotalMinutes);
        Assert.Equal("TEST_SKILLET_EQUIPMENT", p.Equipment);
        Assert.Equal(["TEST_SKILLET_INSTRUCTIONS"], p.Instructions);
        Assert.Equal(2.5m, p.Ingredients.Groups[0].Lines[^1].Lower);
        var json = JsonSerializer.Serialize(p);
        Assert.DoesNotContain("EXCLUDED_", json);
        Assert.DoesNotContain("INTERNAL_", json);
        Assert.DoesNotContain(excluded.Id.ToString(), json);
        Assert.Equal(2, p.CookingOptions.Count);
        var hidden = await operations.GetPublic("en", slug, excluded.Id.ToString());
        var unknown = await operations.GetPublic("en", slug, Guid.NewGuid().ToString());
        Assert.Equal(JsonSerializer.Serialize(hidden), JsonSerializer.Serialize(unknown));
        Assert.Equal(draft.Content.DefaultCookingOptionId, hidden!.SelectedCookingOptionId);
        Assert.True(hidden.RequestedOptionUnavailable);
        Assert.Empty(await operations.Index("en", "EXCLUDED_INGREDIENT_ONLY"));
        Assert.Empty(await operations.Index("en", "ORPHAN_INGREDIENT_ONLY"));
        var card = Assert.Single(await operations.Index("en", "ONLY_SKILLET_OIL"));
        Assert.Equal(25, card.TotalMinutes);
        Assert.Equal("Original method", card.Method);
        Assert.Contains(await operations.ListAdmin(admin), r => r.Id == draft.RecipeId);
        await using var db = await factory.CreateDbContextAsync();
        var frozen = (await db.Revisions.AsNoTracking().SingleAsync(r => r.Id == draft.RevisionId)).ContentJson;
        var next = await operations.Edit(admin, draft.RecipeId);
        Assert.Equal(2, next.Content.ContentFormatVersion);
        Assert.Equal(second.Id, next.Content.CookingOptions[1].Id);
        next.Content.Groups[0].Lines[0].Lower = 999;
        await operations.SaveDraft(admin, next.RecipeId, next.Version, next.Content);
        Assert.Equal(400, (await operations.GetPublic("en", slug))!.Ingredients.Groups[0].Lines[0].Lower);
        Assert.Equal(999, (await operations.Preview(admin, next.RecipeId, "en")).Ingredients.Groups[0].Lines[0].Lower);
        Assert.Equal(frozen, (await db.Revisions.AsNoTracking().SingleAsync(r => r.Id == draft.RevisionId)).ContentJson);
        next = await operations.Edit(admin, next.RecipeId);
        await operations.Unpublish(admin, next.RecipeId, next.Version);
        Assert.Null(await operations.GetPublic("en", slug));
        Assert.Empty(await operations.Index("en"));
        Assert.Equal(2, await db.Revisions.CountAsync(r => r.RecipeId == draft.RecipeId));
    }

    [PostgresFact]
    public async Task NewOptionDraftCanBeIncompleteAndPreviewHasAnExplicitEmptyState()
    {
        var id = await operations.Create(admin, cookingOptions: true);
        var draft = await operations.Edit(admin, id);
        Assert.Equal(2, draft.Content.ContentFormatVersion);
        await operations.SaveDraft(admin, id, draft.Version, draft.Content);
        draft = await operations.Edit(admin, id);
        var preview = await operations.Preview(admin, id, "en");
        Assert.Empty(preview.CookingOptions);
        Assert.Null(preview.SelectedCookingOptionId);
        Assert.True(preview.SelectedOptionIncomplete);
        var plan = await operations.GetPublicationPlan(admin, id, draft.Version);
        Assert.NotEmpty(plan.Errors);
        await Assert.ThrowsAsync<RecipeProblem>(() => operations.Review(admin, id, draft.Version, "en"));
        await Assert.ThrowsAsync<RecipeProblem>(() => operations.Publish(admin, id, draft.Version, false));
    }

    [PostgresFact]
    public async Task OptionReviewNoOpLocalizationAndStaleVersionsFollowTheSavedSnapshot()
    {
        var draft = await Reviewed(await SavedOptions(), "en", "fr-CA");
        await operations.SaveDraft(admin, draft.RecipeId, draft.Version, draft.Content);
        draft = await operations.Edit(admin, draft.RecipeId);
        Assert.Equal(new[] { "en", "fr-CA" }, draft.ReviewedLocales.Order());
        var stale = draft;
        draft.Content.Translations["en"].CookingOptions[draft.Content.CookingOptions[1].Id].Notes += " localized";
        await operations.SaveDraft(admin, draft.RecipeId, draft.Version, draft.Content);
        draft = await operations.Edit(admin, draft.RecipeId);
        Assert.Equal(["fr-CA"], draft.ReviewedLocales);
        await Assert.ThrowsAsync<RecipeConflict>(() => operations.GetPublicationPlan(admin, stale.RecipeId, stale.Version));
        await Assert.ThrowsAsync<RecipeConflict>(() => operations.Review(admin, stale.RecipeId, stale.Version, "en"));
        await Assert.ThrowsAsync<RecipeConflict>(() => operations.Publish(admin, stale.RecipeId, stale.Version, true, true));
        await Assert.ThrowsAsync<RecipeConflict>(() => operations.SaveDraft(admin, stale.RecipeId, stale.Version, stale.Content));
        draft = await Reviewed(draft, "en");
        draft.Content.CookingOptions[1].TotalMinutes = 20;
        await operations.SaveDraft(admin, draft.RecipeId, draft.Version, draft.Content);
        Assert.Empty((await operations.Edit(admin, draft.RecipeId)).ReviewedLocales);
    }

    [PostgresFact]
    public async Task MissingMethodTranslationCannotPublishADifferentOptionSetInFrench()
    {
        var draft = await SavedOptions();
        var second = draft.Content.CookingOptions[1];
        draft.Content.Translations["fr-CA"].CookingOptions[second.Id].Instructions.Clear();
        await operations.SaveDraft(admin, draft.RecipeId, draft.Version, draft.Content);
        draft = await operations.Edit(admin, draft.RecipeId);
        await Assert.ThrowsAsync<RecipeProblem>(() => operations.Review(admin, draft.RecipeId, draft.Version, "fr-CA"));
        draft = await Reviewed(draft, "en");
        var plan = await operations.GetPublicationPlan(admin, draft.RecipeId, draft.Version);
        Assert.Equal(["en"], plan.Locales);
        await operations.Publish(admin, draft.RecipeId, draft.Version, false);
        Assert.Null(await operations.GetPublic("fr-CA", draft.Content.Translations["fr-CA"].Slug));
        Assert.Equal(2, (await operations.GetPublic("en", draft.Content.Translations["en"].Slug))!.CookingOptions.Count);
    }

    [PostgresFact]
    public async Task OptionAndLanguageRemovalRequireExplicitConfirmationAndRetainFrozenHistory()
    {
        var draft = await Reviewed(await SavedOptions(), "en", "fr-CA");
        await operations.Publish(admin, draft.RecipeId, draft.Version, false);
        await using var db = await factory.CreateDbContextAsync();
        var frozen = (await db.Revisions.AsNoTracking().SingleAsync(r => r.Id == draft.RevisionId)).ContentJson;
        var next = await operations.Edit(admin, draft.RecipeId);
        var second = next.Content.CookingOptions[1];
        second.IncludeInPublication = false;
        await operations.SaveDraft(admin, next.RecipeId, next.Version, next.Content);
        next = await Reviewed(await operations.Edit(admin, next.RecipeId), "en", "fr-CA");
        var plan = await operations.GetPublicationPlan(admin, next.RecipeId, next.Version);
        Assert.Equal(second.Id, Assert.Single(plan.RemovedOptions).Id);
        Assert.Equal("Skillet test", plan.RemovedOptions[0].Names["en"]);
        var error = await Assert.ThrowsAsync<RecipeProblem>(() => operations.Publish(admin, next.RecipeId, next.Version, false));
        Assert.Contains("cooking options", error.Message);
        Assert.Equal(2, (await operations.GetPublic("en", next.Content.Translations["en"].Slug))!.CookingOptions.Count);
        Assert.False((await db.Revisions.AsNoTracking().SingleAsync(r => r.Id == next.RevisionId)).Frozen);
        await operations.Publish(admin, next.RecipeId, next.Version, false, confirmOptionRemoval: true);
        Assert.Single((await operations.GetPublic("en", next.Content.Translations["en"].Slug))!.CookingOptions);
        Assert.Equal(frozen, (await db.Revisions.AsNoTracking().SingleAsync(r => r.Id == draft.RevisionId)).ContentJson);
        next = await Reviewed(await operations.Edit(admin, next.RecipeId), "en");
        plan = await operations.GetPublicationPlan(admin, next.RecipeId, next.Version);
        Assert.Equal(["fr-CA"], plan.RemovedLocales);
        await Assert.ThrowsAsync<RecipeProblem>(() => operations.Publish(admin, next.RecipeId, next.Version, false, true));
        await operations.Publish(admin, next.RecipeId, next.Version, true, true);
        Assert.Null(await operations.GetPublic("fr-CA", next.Content.Translations["fr-CA"].Slug));
    }

    [PostgresFact]
    public async Task PublishedLegacyUpgradeKeepsItsOriginalMethodIdentity()
    {
        var draft = await Reviewed(await Saved(), "en", "fr-CA");
        await operations.Publish(admin, draft.RecipeId, draft.Version, false);
        var next = await operations.Edit(admin, draft.RecipeId);
        var upgraded = RecipeSnapshot.ReadCookingOptions(next.Content.ToJson(), next.RecipeId);
        await operations.SaveDraft(admin, next.RecipeId, next.Version, upgraded);
        next = await Reviewed(await operations.Edit(admin, next.RecipeId), "en", "fr-CA");
        var plan = await operations.GetPublicationPlan(admin, next.RecipeId, next.Version);
        Assert.Empty(plan.RemovedOptions);
        Assert.Equal(RecipeSnapshot.LegacyOptionId(next.RecipeId), Assert.Single(plan.Options).Id);
        await operations.Publish(admin, next.RecipeId, next.Version, false);
        Assert.Equal(400, (await operations.GetPublic("en", next.Content.Translations["en"].Slug))!.Ingredients.Groups[0].Lines[0].Lower);
    }

    [PostgresFact]
    public async Task ConcurrentOptionDraftSavesPermitExactlyOneWriter()
    {
        var draft = await SavedOptions();
        async Task<bool> Save(string note)
        {
            var copy = draft.Content.Copy();
            copy.Translations["en"].CookingOptions[copy.CookingOptions[0].Id].Notes = note;
            try { await operations.SaveDraft(admin, draft.RecipeId, draft.Version, copy); return true; }
            catch (RecipeConflict) { return false; }
        }
        Assert.Single(await Task.WhenAll(Save("First"), Save("Second")), result => result);
    }

    private async Task<HttpClient> SignIn(WebApplicationFactory<Program> app)
    {
        var client = app.CreateClient(new() { AllowAutoRedirect = false });
        var html = await client.GetStringAsync("/Account/Login");
        var fields = System.Text.RegularExpressions.Regex.Matches(html, "<input[^>]*type=\"hidden\"[^>]*>")
            .Select(m => m.Value).Select(input => new
            {
                Name = System.Text.RegularExpressions.Regex.Match(input, "name=\"([^\"]+)\"").Groups[1].Value,
                Value = System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Match(input, "value=\"([^\"]*)\"").Groups[1].Value)
            }).Where(x => x.Name.Length > 0).ToDictionary(x => x.Name, x => x.Value);
        fields["Input.Email"] = "workflow@example.invalid";
        fields["Input.Password"] = password;
        Assert.Equal(System.Net.HttpStatusCode.Redirect, (await client.PostAsync("/Account/Login", new FormUrlEncodedContent(fields))).StatusCode);
        return client;
    }

    [PostgresFact]
    public async Task HttpOptionSelectionAndAuthorizedPreviewNeverExposeExcludedContentPublicly()
    {
        var draft = await Reviewed(await SavedOptions(), "en", "fr-CA");
        await operations.Publish(admin, draft.RecipeId, draft.Version, false);
        var next = await operations.Edit(admin, draft.RecipeId);
        var second = next.Content.CookingOptions[1];
        var excluded = next.Content.CookingOptions[2];
        var slug = next.Content.Translations["en"].Slug;
        await using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseEnvironment("Development").UseSetting("ConnectionStrings:Kitchen", schemaConnection));
        using var anonymous = app.CreateClient(new() { AllowAutoRedirect = false });
        var publicResponse = await anonymous.GetAsync($"/en/recipes/{slug}?method={second.Id}");
        Assert.Equal(System.Net.HttpStatusCode.OK, publicResponse.StatusCode);
        var html = await publicResponse.Content.ReadAsStringAsync();
        Assert.Contains("Skillet test", html);
        Assert.Contains("TEST_SKILLET_EQUIPMENT", html);
        Assert.Contains("TEST_SKILLET_INSTRUCTIONS", html);
        Assert.Contains("19 min", html);
        Assert.Contains("2.5–5 tbsp", System.Net.WebUtility.HtmlDecode(html));
        Assert.Contains($"/fr-CA/recipes/{next.Content.Translations["fr-CA"].Slug}?method={second.Id}", html);
        Assert.Contains("Warm the beans", html); // Included alternatives are rendered for local switching.
        Assert.Contains($"data-method-panel=\"{second.Id}\"", html);
        Assert.Contains($"data-method-link=\"{second.Id}\"", html);
        Assert.Contains("aria-current=\"true\"", html);
        var ids = System.Text.RegularExpressions.Regex.Matches(html, " id=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToArray();
        Assert.Equal(ids.Length, ids.Distinct().Count());
        Assert.DoesNotContain("EXCLUDED_", html);
        Assert.DoesNotContain("INTERNAL_", html);
        var fallback = await anonymous.GetStringAsync($"/en/recipes/{slug}?method={excluded.Id}");
        Assert.Contains("requested cooking method is unavailable", fallback);
        Assert.DoesNotContain("EXCLUDED_", fallback);
        Assert.Contains("400 g", fallback);
        var previewUrl = $"/admin/recipes/{draft.RecipeId}/preview/en?method={excluded.Id}";
        Assert.Equal(System.Net.HttpStatusCode.Redirect, (await anonymous.GetAsync(previewUrl)).StatusCode);
        using var signedIn = await SignIn(app);
        var preview = await signedIn.GetAsync(previewUrl);
        Assert.Equal(System.Net.HttpStatusCode.OK, preview.StatusCode);
        Assert.Contains("no-store", preview.Headers.CacheControl!.ToString());
        html = await preview.Content.ReadAsStringAsync();
        Assert.Contains("excluded from publication", html);
        Assert.Contains("incomplete", html);
        Assert.Contains("EXCLUDED_STEPS_ONLY", html);
        Assert.Contains("EXCLUDED_INGREDIENT_ONLY", html);
        Assert.DoesNotContain("INTERNAL_EDITORIAL_ONLY", html);
        var editor = await signedIn.GetStringAsync($"/admin/recipes/{draft.RecipeId}");
        Assert.Contains("Cooking options", editor);
        Assert.Contains("Structured ingredients", editor);
        Assert.Contains("Saved publication plan", editor);
        Assert.Contains("All methods", editor);
        Assert.DoesNotContain("Enable cooking options for this draft", editor);
        next.Content.Translations["en"].Slug += "-new";
        await operations.SaveDraft(admin, next.RecipeId, next.Version, next.Content);
        next = await Reviewed(await operations.Edit(admin, next.RecipeId), "en", "fr-CA");
        await operations.Publish(admin, next.RecipeId, next.Version, false);
        var redirected = await anonymous.GetAsync($"/en/recipes/{slug}?method={second.Id}");
        Assert.Equal(System.Net.HttpStatusCode.MovedPermanently, redirected.StatusCode);
        Assert.EndsWith($"{next.Content.Translations["en"].Slug}?method={second.Id}", redirected.Headers.Location!.ToString());
        var emptyId = await operations.Create(admin, cookingOptions: true);
        var empty = await signedIn.GetStringAsync($"/admin/recipes/{emptyId}/preview/en?method=missing");
        Assert.Contains("No cooking method has been saved yet", empty);
        Assert.DoesNotContain("Adjust servings", empty);
        Assert.DoesNotContain("default available method is shown", empty);
    }
}
