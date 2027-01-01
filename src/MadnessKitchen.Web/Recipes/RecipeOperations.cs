using System.Security.Claims;
using System.Text.Json;
using MadnessKitchen.Core;
using MadnessKitchen.Web.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MadnessKitchen.Web.Recipes;

public sealed class RecipeProblem(params string[] errors) : Exception(string.Join(" ", errors))
{
    public string[] Errors { get; } = errors;
}
public sealed class RecipeConflict() : Exception("This recipe changed in another session. Your input is preserved. Reload the saved version before reviewing or retrying.");
public sealed record DraftView(Guid RecipeId, Guid RevisionId, Guid Version, int Number,
    RecipeContent Content, string[] ReviewedLocales, string[] PreviousLocales, Guid? PublishedRevisionId);
public sealed record AdminRecipe(Guid Id, Guid Version, string Title, bool HasDraft, bool Published);
public sealed record RecipeCard(Guid Id, string Slug, string Title, string Description, string Cuisine, string Method, int? TotalMinutes);
public sealed record PublicationOption(Guid Id, Dictionary<string, string> Names, bool Included, bool IsDefault);
public sealed record PublicationPlan(Guid RevisionId, Guid Version, int Number, List<PublicationOption> Options,
    string[] Locales, string[] RemovedLocales, List<PublicationOption> RemovedOptions, string[] Errors);

public sealed class RecipeOperations(IDbContextFactory<KitchenDb> factory)
{
    // Every management operation checks current server-side membership and stamp, including interactive sessions.
    private static async Task DemandAdmin(KitchenDb db, ClaimsPrincipal actor)
    {
        var id = actor.FindFirstValue(ClaimTypes.NameIdentifier);
        var stamp = actor.FindFirstValue("AspNet.Identity.SecurityStamp");
        if (actor.Identity?.IsAuthenticated != true || id == null || stamp == null ||
            !await (from u in db.Users
                    join ur in db.UserRoles on u.Id equals ur.UserId
                    join r in db.Roles on ur.RoleId equals r.Id
                    where u.Id == id && u.SecurityStamp == stamp && r.NormalizedName == "ADMINISTRATOR" &&
                        (u.LockoutEnd == null || u.LockoutEnd <= DateTimeOffset.UtcNow)
                    select u.Id).AnyAsync()) throw new UnauthorizedAccessException("Administrator access is required. Sign in again if your session expired.");
    }

    public async Task<List<AdminRecipe>> ListAdmin(ClaimsPrincipal actor)
    {
        await using var db = await factory.CreateDbContextAsync();
        await DemandAdmin(db, actor);
        var rows = await db.Recipes.AsNoTracking().OrderByDescending(r => r.CreatedAt).Take(100).ToListAsync();
        var ids = rows.Select(r => r.Id).ToArray();
        var publishedIds = rows.Where(r => r.PublishedRevisionId != null).Select(r => r.PublishedRevisionId!.Value).ToArray();
        var revisions = await db.Revisions.AsNoTracking().Where(r => ids.Contains(r.RecipeId) && (!r.Frozen || publishedIds.Contains(r.Id))).ToListAsync();
        return rows.Select(r => new AdminRecipe(r.Id, r.Version,
            revisions.Where(v => v.RecipeId == r.Id).OrderBy(v => v.Frozen).FirstOrDefault() is { } draft ?
                RecipeSnapshot.Read(draft.ContentJson).Translations.Values.FirstOrDefault(t => t.Title.Length > 0)?.Title ?? "Untitled draft" :
                "Untitled recipe", revisions.Any(d => d.RecipeId == r.Id && !d.Frozen), r.PublishedRevisionId != null)).ToList();
    }

    public async Task<Guid> Create(ClaimsPrincipal actor, bool cookingOptions = false)
    {
        await using var db = await factory.CreateDbContextAsync();
        await DemandAdmin(db, actor);
        var recipe = new RecipeRecord { Id = Guid.NewGuid() };
        db.Recipes.Add(recipe);
        db.Revisions.Add(new() { RecipeId = recipe.Id, Number = 1, ContentJson = new RecipeContent { ContentFormatVersion = cookingOptions ? 2 : 1 }.ToJson() });
        await db.SaveChangesAsync();
        return recipe.Id;
    }

    public async Task<DraftView> Edit(ClaimsPrincipal actor, Guid id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await DemandAdmin(db, actor);
        await using var tx = await db.Database.BeginTransactionAsync();
        var recipe = await db.Recipes.FromSqlInterpolated($"SELECT * FROM \"Recipes\" WHERE \"Id\" = {id} FOR UPDATE").SingleOrDefaultAsync() ?? throw new RecipeProblem("Recipe not found.");
        var draft = await db.Revisions.SingleOrDefaultAsync(r => r.RecipeId == id && !r.Frozen);
        if (draft == null)
        {
            // The most recently retained revision is also usable after unpublishing.
            var previous = await db.Revisions.Where(r => r.RecipeId == id).OrderByDescending(r => r.Number).FirstAsync();
            draft = new() { RecipeId = id, Number = previous.Number + 1, ContentJson = previous.ContentJson };
            db.Revisions.Add(draft);
            recipe.Version = Guid.NewGuid();
            await Save(db);
        }
        var old = recipe.PublishedRevisionId is { } published ? await db.Revisions.AsNoTracking().SingleAsync(r => r.Id == published) : null;
        await tx.CommitAsync();
        return new(id, draft.Id, recipe.Version, draft.Number, RecipeSnapshot.Read(draft.ContentJson),
            draft.ReviewedLocales, old?.PublishedLocales ?? [], recipe.PublishedRevisionId);
    }

    private static async Task<(RecipeRecord Recipe, RevisionRecord Draft)> Load(KitchenDb db, Guid id, Guid version)
    {
        var recipe = await db.Recipes.FromSqlInterpolated($"SELECT * FROM \"Recipes\" WHERE \"Id\" = {id} FOR UPDATE").SingleOrDefaultAsync() ?? throw new RecipeProblem("Recipe not found.");
        if (recipe.Version != version) throw new RecipeConflict();
        var draft = await db.Revisions.SingleOrDefaultAsync(r => r.RecipeId == id && !r.Frozen) ?? throw new RecipeConflict();
        return (recipe, draft);
    }

    public async Task SaveDraft(ClaimsPrincipal actor, Guid id, Guid version, RecipeContent content)
    {
        await using var db = await factory.CreateDbContextAsync();
        await DemandAdmin(db, actor);
        var errors = RecipeRules.StructureErrors(content);
        if (errors.Count > 0) throw new RecipeProblem(errors.ToArray());
        await using var tx = await db.Database.BeginTransactionAsync();
        var (recipe, draft) = await Load(db, id, version);
        var old = RecipeSnapshot.Read(draft.ContentJson);
        if (old.ContentFormatVersion == 2 && content.ContentFormatVersion == 1)
            throw new RecipeProblem("Cooking-option content cannot be replaced with the single-method format. Reload the saved draft.");
        draft.ReviewedLocales = old.SharedFingerprint() != content.SharedFingerprint() ? [] :
            draft.ReviewedLocales.Where(l => content.Translations.ContainsKey(l) &&
                JsonSerializer.Serialize(old.Translations[l]) == JsonSerializer.Serialize(content.Translations[l])).ToArray();
        draft.ContentJson = content.ToJson();
        draft.ModifiedAt = DateTimeOffset.UtcNow;
        recipe.Version = Guid.NewGuid();
        await Save(db);
        await tx.CommitAsync();
    }

    public async Task Review(ClaimsPrincipal actor, Guid id, Guid version, string locale)
    {
        await using var db = await factory.CreateDbContextAsync();
        await DemandAdmin(db, actor);
        await using var tx = await db.Database.BeginTransactionAsync();
        var (recipe, draft) = await Load(db, id, version);
        var c = RecipeSnapshot.Read(draft.ContentJson);
        var errors = RecipeRules.PublicationErrors(c).Concat(RecipeRules.TranslationErrors(c, locale)).ToArray();
        if (errors.Length > 0) throw new RecipeProblem(errors);
        draft.ReviewedLocales = draft.ReviewedLocales.Append(locale).Distinct().Order().ToArray();
        recipe.Version = Guid.NewGuid();
        await Save(db);
        await tx.CommitAsync();
    }

    public async Task<PublicationPlan> GetPublicationPlan(ClaimsPrincipal actor, Guid id, Guid version)
    {
        await using var db = await factory.CreateDbContextAsync();
        await DemandAdmin(db, actor);
        await using var tx = await db.Database.BeginTransactionAsync();
        var (recipe, draft) = await Load(db, id, version);
        var previous = recipe.PublishedRevisionId is { } old ? await db.Revisions.AsNoTracking().SingleAsync(r => r.Id == old) : null;
        var plan = BuildPublicationPlan(recipe, draft, RecipeSnapshot.Read(draft.ContentJson), previous);
        await tx.CommitAsync();
        return plan;
    }

    private static PublicationPlan BuildPublicationPlan(RecipeRecord recipe, RevisionRecord draft, RecipeContent content, RevisionRecord? previous)
    {
        var errors = RecipeRules.PublicationErrors(content);
        var locales = draft.ReviewedLocales.Where(l => RecipeRules.TranslationErrors(content, l).Count == 0).Order().ToArray();
        if (locales.Length == 0) errors.Add("Review at least one complete translation of the saved draft.");
        var current = RecipeSnapshot.ReadCookingOptions(content.ToJson(), recipe.Id);
        static List<PublicationOption> Options(RecipeContent c) => c.CookingOptions.Select(o => new PublicationOption(o.Id,
            c.Translations.Where(t => RecipeRules.Locales.Contains(t.Key)).ToDictionary(t => t.Key, t => t.Value.CookingOptions.GetValueOrDefault(o.Id)?.Name ?? ""),
            o.IncludeInPublication, c.DefaultCookingOptionId == o.Id)).ToList();
        var options = Options(current);
        var previousOptions = previous == null ? [] : Options(RecipeSnapshot.ReadCookingOptions(previous.ContentJson, recipe.Id));
        var includedIds = options.Where(o => o.Included).Select(o => o.Id).ToHashSet();
        return new(draft.Id, recipe.Version, draft.Number, options, locales, previous?.PublishedLocales.Except(locales).ToArray() ?? [],
            previousOptions.Where(o => o.Included && !includedIds.Contains(o.Id)).ToList(), errors.ToArray());
    }

    public async Task Publish(ClaimsPrincipal actor, Guid id, Guid version, bool confirmLanguageRemoval, bool confirmOptionRemoval = false)
    {
        await using var db = await factory.CreateDbContextAsync();
        await DemandAdmin(db, actor);
        await using var tx = await db.Database.BeginTransactionAsync();
        var (recipe, draft) = await Load(db, id, version);
        var c = RecipeSnapshot.Read(draft.ContentJson);
        var previous = recipe.PublishedRevisionId is { } old ? await db.Revisions.SingleAsync(r => r.Id == old) : null;
        var plan = BuildPublicationPlan(recipe, draft, c, previous);
        var errors = plan.Errors.ToList();
        var locales = plan.Locales;
        if (plan.RemovedLocales.Length > 0 && !confirmLanguageRemoval) errors.Add("Confirm removal of these public languages: " + string.Join(", ", plan.RemovedLocales));
        if (plan.RemovedOptions.Count > 0 && !confirmOptionRemoval) errors.Add("Confirm removal of these public cooking options: " + string.Join(", ", plan.RemovedOptions.Select(o => o.Id)));
        foreach (var locale in locales)
        {
            var slug = c.Translations[locale].Slug;
            var existing = await db.Slugs.SingleOrDefaultAsync(s => s.Locale == locale && s.Slug == slug);
            if (existing != null && existing.RecipeId != id) errors.Add($"{locale}: slug is reserved by another recipe, including its history.");
            else if (existing == null) db.Slugs.Add(new() { RecipeId = id, Locale = locale, Slug = slug });
        }
        if (errors.Count > 0) throw new RecipeProblem(errors.ToArray());
        draft.Frozen = true;
        draft.PublishedLocales = locales;
        // Freeze first, then move the pointer. Both writes are within this transaction.
        await Save(db);
        recipe.PublishedRevisionId = draft.Id;
        recipe.Version = Guid.NewGuid();
        foreach (var action in new[] { "Approved", "Published" }) db.Publications.Add(new()
        {
            RecipeId = id,
            RevisionId = draft.Id,
            AdministratorId = actor.FindFirstValue(ClaimTypes.NameIdentifier)!,
            ReviewedVersion = version,
            Locales = locales,
            Action = action
        });
        await Save(db);
        await tx.CommitAsync();
    }

    public async Task Unpublish(ClaimsPrincipal actor, Guid id, Guid version)
    {
        await using var db = await factory.CreateDbContextAsync();
        await DemandAdmin(db, actor);
        await using var tx = await db.Database.BeginTransactionAsync();
        var r = await db.Recipes.FromSqlInterpolated($"SELECT * FROM \"Recipes\" WHERE \"Id\" = {id} FOR UPDATE").SingleAsync();
        if (r.Version != version) throw new RecipeConflict();
        if (r.PublishedRevisionId == null) return;
        db.Publications.Add(new()
        {
            RecipeId = id,
            RevisionId = r.PublishedRevisionId,
            AdministratorId = actor.FindFirstValue(ClaimTypes.NameIdentifier)!,
            ReviewedVersion = version,
            Action = "Unpublished"
        });
        r.PublishedRevisionId = null;
        r.Version = Guid.NewGuid();
        await Save(db);
        await tx.CommitAsync();
    }

    public async Task<PublicRecipe> Preview(ClaimsPrincipal actor, Guid id, string locale, string? method = null)
    {
        await using var db = await factory.CreateDbContextAsync();
        await DemandAdmin(db, actor);
        var draft = await db.Revisions.AsNoTracking().SingleOrDefaultAsync(r => r.RecipeId == id && !r.Frozen) ?? throw new RecipeProblem("Saved draft not found.");
        var c = RecipeSnapshot.Read(draft.ContentJson);
        if (!RecipeRules.Locales.Contains(locale) || !c.Translations.ContainsKey(locale)) throw new RecipeProblem("Translation unavailable.");
        return RecipeProjection.CreatePreview(id, draft.Number, c, locale, method);
    }

    public async Task<PublicRecipe?> GetPublic(string locale, string slug, string? method = null)
    {
        if (!RecipeRules.Locales.Contains(locale)) return null;
        await using var db = await factory.CreateDbContextAsync();
        var revision = await (from s in db.Slugs.AsNoTracking()
                              join r in db.Recipes on s.RecipeId equals r.Id
                              join v in db.Revisions on r.PublishedRevisionId equals v.Id
                              where s.Locale == locale && s.Slug == slug && v.Frozen && v.PublishedLocales.Contains(locale)
                              select v).SingleOrDefaultAsync();
        if (revision == null) return null;
        return RecipeProjection.Create(revision.RecipeId, revision.Number, RecipeSnapshot.Read(revision.ContentJson), locale, revision.PublishedLocales, method);
    }

    public async Task<List<RecipeCard>> Index(string locale, string? search = null)
    {
        if (!RecipeRules.Locales.Contains(locale)) return [];
        await using var db = await factory.CreateDbContextAsync();
        // A deliberately bounded first collection; richer database discovery is a later milestone.
        var revisions = await (from r in db.Recipes.AsNoTracking()
                               join v in db.Revisions on r.PublishedRevisionId equals v.Id
                               where v.Frozen && v.PublishedLocales.Contains(locale)
                               orderby v.ModifiedAt descending, r.Id
                               select v).Take(100).ToListAsync();
        return revisions.Select(v => RecipeProjection.Create(v.RecipeId, v.Number, RecipeSnapshot.Read(v.ContentJson), locale, v.PublishedLocales))
            .Where(p => string.IsNullOrWhiteSpace(search) || p.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                p.CookingOptions.Any(o => o.Ingredients.Groups.Any(g => g.Lines.Any(i => i.Name.Contains(search, StringComparison.OrdinalIgnoreCase)))))
            .Select(p => new RecipeCard(p.Id, p.Languages[locale], p.Title, p.Description, p.Cuisine,
                p.UsesCookingOptions ? p.SelectedCookingOptionName : p.Method, p.TotalMinutes)).ToList();
    }

    private static async Task Save(KitchenDb db)
    {
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { throw new RecipeConflict(); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { throw new RecipeProblem("A draft or slug was created concurrently. Reload and review the current saved recipe."); }
    }
}
