namespace MadnessKitchen.Core;

public static partial class RecipeRules
{
    private static IEnumerable<Ingredient> ApplicableIngredients(RecipeContent c)
    {
        var included = c.CookingOptions.Where(o => o.IncludeInPublication).Select(o => o.Id).ToHashSet();
        return c.Groups.SelectMany(g => g.Lines).Where(i => c.ContentFormatVersion == 1 || i.CookingOptionId == null || included.Contains(i.CookingOptionId.Value));
    }

    private static IEnumerable<string> CookingOptionStructureErrors(RecipeContent c)
    {
        if (c.CookingOptions.Count > 8) yield return "Use at most eight cooking options per revision.";
        var ids = c.CookingOptions.Select(o => o.Id).ToHashSet();
        if (c.DefaultCookingOptionId is { } selected && !ids.Contains(selected)) yield return "Default cooking option must belong to this revision.";
        foreach (var (line, n) in c.Groups.SelectMany(g => g.Lines).Select((line, n) => (line, n)))
            if (line.CookingOptionId is { } owner && !ids.Contains(owner)) yield return $"Ingredient {n + 1}: cooking option must belong to this revision.";
        foreach (var (locale, text) in c.Translations)
            foreach (var (id, translation) in text.CookingOptions)
            {
                var option = c.CookingOptions.FirstOrDefault(o => o.Id == id);
                if (option == null) yield return $"{locale}: translated cooking option must belong to this revision.";
                else if (translation.Instructions.Keys.Any(step => !option.Steps.Contains(step)))
                    yield return $"{locale}: translated steps must belong to their cooking option.";
            }
    }

    private static IEnumerable<string> CookingOptionPublicationErrors(RecipeContent c)
    {
        var included = c.CookingOptions.Where(o => o.IncludeInPublication).ToList();
        if (included.Count == 0) yield return "Include at least one cooking option before publication.";
        if (c.DefaultCookingOptionId == null || !included.Any(o => o.Id == c.DefaultCookingOptionId))
            yield return "Choose an included default cooking option before publication.";
        foreach (var (option, index) in c.CookingOptions.Select((o, i) => (o, i)).Where(x => x.o.IncludeInPublication))
        {
            var label = $"Cooking option {index + 1}";
            if (option.PreparationMinutes == null || option.CookingMinutes == null || option.TotalMinutes == null)
                yield return $"{label}: preparation, cooking, and total elapsed minutes are required.";
            if (option.TotalMinutes < new[] { option.PreparationMinutes ?? 0, option.CookingMinutes ?? 0, option.WaitingMinutes ?? 0 }.Max())
                yield return $"{label}: total elapsed time cannot be shorter than any individual phase.";
            if (string.IsNullOrWhiteSpace(option.Method)) yield return $"{label}: cooking method is required (other is allowed).";
            if (string.IsNullOrWhiteSpace(option.Source)) yield return $"{label}: source reference is required.";
            if (option.Steps.Count == 0) yield return $"{label}: at least one instruction is required.";
            if (!c.Groups.SelectMany(g => g.Lines).Any(i => i.CookingOptionId == null || i.CookingOptionId == option.Id))
                yield return $"{label}: at least one applicable ingredient is required.";
        }
    }

    private static IEnumerable<string> CookingOptionTranslationErrors(RecipeContent c, RecipeTranslation text, string locale)
    {
        foreach (var (option, index) in c.CookingOptions.Select((o, i) => (o, i)).Where(x => x.o.IncludeInPublication))
        {
            var label = $"{locale}: cooking option {index + 1}";
            if (!text.CookingOptions.TryGetValue(option.Id, out var translated))
            {
                yield return $"{label}: translation is required.";
                continue;
            }
            if (string.IsNullOrWhiteSpace(translated.Name)) yield return $"{label}: name is required.";
            if (string.IsNullOrWhiteSpace(translated.Equipment)) yield return $"{label}: equipment is required (state none if appropriate).";
            foreach (var (id, n) in option.Steps.Select((id, n) => (id, n)))
                if (string.IsNullOrWhiteSpace(translated.Instructions.GetValueOrDefault(id)))
                    yield return $"{label}: instruction {n + 1} is required.";
        }
    }
}
