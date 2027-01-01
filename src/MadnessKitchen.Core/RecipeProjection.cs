namespace MadnessKitchen.Core;

public static class RecipeProjection
{
    public static PublicRecipe Create(Guid id, int number, RecipeContent content, string locale, IEnumerable<string> locales, string? method = null)
    {
        var available = locales.Where(RecipeRules.Locales.Contains).Distinct().ToArray();
        if (!available.Contains(locale) || RecipeRules.PublicationErrors(content).Count != 0 || RecipeRules.TranslationErrors(content, locale).Count != 0)
            throw new ArgumentException("Public projection requires a complete published locale and included option set.");
        return Build(id, number, content, locale, available, method, preview: false);
    }

    // Authorization belongs to the server operation calling this separate preview boundary.
    public static PublicRecipe CreatePreview(Guid id, int number, RecipeContent content, string locale, string? method = null)
    {
        if (!RecipeRules.Locales.Contains(locale) || !content.Translations.ContainsKey(locale))
            throw new ArgumentException("Preview translation is unavailable.");
        if (RecipeRules.StructureErrors(content).Count > 0)
            throw new ArgumentException("Preview requires a structurally valid saved snapshot.");
        return Build(id, number, content, locale, content.Translations.Keys.Where(RecipeRules.Locales.Contains), method, preview: true);
    }

    private static PublicRecipe Build(Guid id, int number, RecipeContent original, string locale, IEnumerable<string> locales, string? method, bool preview)
    {
        var content = original.ContentFormatVersion == 1 ? RecipeSnapshot.ReadCookingOptions(original.ToJson(), id) : original;
        var text = content.Translations[locale];
        var allowed = content.CookingOptions.Where(o => preview || o.IncludeInPublication).ToList();
        var selected = Guid.TryParse(method, out var requested) ? allowed.FirstOrDefault(o => o.Id == requested) : null;
        var unavailable = method != null && selected == null;
        selected ??= allowed.FirstOrDefault(o => o.Id == content.DefaultCookingOptionId) ?? allowed.FirstOrDefault();
        var options = allowed.Select(option =>
        {
            var translated = text.CookingOptions.GetValueOrDefault(option.Id) ?? new();
            return new PublicCookingOption(option.Id, translated.Name ?? "", option.Method ?? "other", option.PreparationMinutes,
                option.CookingMinutes, option.WaitingMinutes, option.TotalMinutes, translated.Equipment ?? "", translated.Notes ?? "",
                Panel(content, text, locale, option.Id), option.Steps.Select(step => translated.Instructions.GetValueOrDefault(step, "") ?? "").ToList(),
                option.IncludeInPublication, preview && Incomplete(content, option.Id, locale));
        }).ToList();
        var active = options.FirstOrDefault(o => o.Id == selected?.Id);
        var languages = locales.Where(l => content.Translations.ContainsKey(l) && (preview || RecipeRules.TranslationErrors(content, l).Count == 0))
            .Distinct().ToDictionary(l => l, l => content.Translations[l].Slug ?? "");
        return new(id, number, locale, text.Title ?? "", text.Description ?? "", text.Adaptation ?? "",
            content.Cuisine, content.DishType, active?.Method ?? "other", active?.PreparationMinutes,
            active?.CookingMinutes, active?.WaitingMinutes, active?.TotalMinutes, active?.Equipment ?? "",
            text.AllergenChecks ?? "", text.Storage ?? "", text.Notes ?? "", content.Illustrative,
            active?.Ingredients ?? Panel(content, text, locale, null), active?.Instructions ?? [], languages)
        {
            UsesCookingOptions = original.ContentFormatVersion == 2,
            SelectedCookingOptionId = active?.Id,
            SelectedCookingOptionName = active?.Name ?? "",
            CookingOptionNotes = active?.Notes ?? "",
            RequestedOptionUnavailable = unavailable,
            SelectedOptionExcluded = active != null && !active.IncludeInPublication,
            SelectedOptionIncomplete = preview && (active?.Incomplete ?? true),
            CookingOptions = options
        };
    }

    private static IngredientPanel Panel(RecipeContent content, RecipeTranslation text, string locale, Guid? optionId)
    {
        var groups = optionId is { } selected ? content.IngredientGroupsFor(selected) :
            content.Groups.Select(g => new IngredientGroup { Id = g.Id, Lines = g.Lines.Where(i => i.CookingOptionId == null).ToList() }).Where(g => g.Lines.Count > 0).ToList();
        return new(content.BaseYield ?? 0, content.YieldUnit, content.ScalingEnabled && content.BaseYield > 0,
            content.MinimumYield, content.MaximumYield, locale, text.BatchGuidance ?? "",
            groups.Select(g => new PublicGroup(text.GroupNames.GetValueOrDefault(g.Id, "") ?? "", g.Lines.Select(line =>
            {
                var translated = text.Ingredients.GetValueOrDefault(line.Id) ?? new();
                return new PublicIngredient(line.Id, line.Kind, line.Lower, line.Upper, line.Unit, line.Rule,
                    line.Optional, translated.Name ?? "", translated.Preparation ?? "", translated.QuantityText ?? "");
            }).ToList())).ToList());
    }

    private static bool Incomplete(RecipeContent content, Guid optionId, string locale)
    {
        // Preview an excluded method using the same domain rules as publication, without changing saved content.
        var candidate = content.Copy();
        candidate.DefaultCookingOptionId = optionId;
        foreach (var option in candidate.CookingOptions) option.IncludeInPublication = option.Id == optionId;
        return RecipeRules.PublicationErrors(candidate).Count > 0 || RecipeRules.TranslationErrors(candidate, locale).Count > 0;
    }
}
