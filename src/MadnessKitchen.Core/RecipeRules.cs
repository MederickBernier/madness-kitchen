using System.Globalization;
using System.Text.RegularExpressions;

namespace MadnessKitchen.Core;

public static partial class RecipeRules
{
    public static readonly string[] Locales = ["en", "fr-CA"];
    public static readonly string[] Units = ["g", "kg", "ml", "l", "tsp", "tbsp", "cup", "item"];
    public static readonly string[] YieldUnits = ["servings", "pieces", "g", "ml"];

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();

    public static List<string> StructureErrors(RecipeContent c)
    {
        List<string> errors = [];
        try
        {
            if (c.ToJson().Length > 200_000) errors.Add("Draft exceeds the 200,000 character limit.");
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or NotSupportedException)
        {
            return [e.Message];
        }
        if (c.Translations.Keys.Any(k => !Locales.Contains(k))) errors.Add("Unsupported translation locale.");
        if (!YieldUnits.Contains(c.YieldUnit)) errors.Add("Select a supported yield unit.");
        if (c.BaseYield is < 0.000001m or > 10000) errors.Add("Base yield must be between 0.000001 and 10,000.");
        if (c.MinimumYield is <= 0 or > 10000 || c.MaximumYield is <= 0 or > 10000 ||
            c.MinimumYield > c.MaximumYield || c.BaseYield < c.MinimumYield || c.BaseYield > c.MaximumYield)
            errors.Add("Yield limits must be positive, ordered, and include the base yield (maximum 10,000).");
        var steps = c.ContentFormatVersion == 2 ? c.CookingOptions.SelectMany(o => o.Steps).ToList() : c.Steps;
        if (new[] { c.PreparationMinutes, c.CookingMinutes, c.WaitingMinutes, c.TotalMinutes }.Any(t => t < 0) ||
            c.CookingOptions.Any(o => new[] { o.PreparationMinutes, o.CookingMinutes, o.WaitingMinutes, o.TotalMinutes }.Any(t => t < 0)))
            errors.Add("Times cannot be negative.");
        var ids = c.Groups.Select(g => g.Id).Concat(c.Groups.SelectMany(g => g.Lines).Select(i => i.Id)).Concat(steps).Concat(c.CookingOptions.Select(o => o.Id)).ToList();
        if (ids.Any(id => id == Guid.Empty) || ids.Distinct().Count() != ids.Count) errors.Add("Ingredient, group, option, and step identifiers must be unique and nonempty.");
        if (c.Groups.Count > 30 || c.Groups.Sum(g => g.Lines.Count) > 200 || steps.Count > 100)
            errors.Add("Use at most 30 groups, 200 ingredients, and 100 steps.");
        if (c.ContentFormatVersion == 2) errors.AddRange(CookingOptionStructureErrors(c));
        foreach (var (i, index) in c.Groups.SelectMany(g => g.Lines).Select((line, index) => (line, index)))
        {
            if (!Enum.IsDefined(i.Kind) || !Enum.IsDefined(i.Rule) || !Units.Contains(i.Unit))
                errors.Add($"Ingredient {index + 1}: select a supported quantity kind, unit, and scaling rule.");
            if (i.Kind == QuantityKind.Text)
            {
                if (i.Rule != ScalingRule.TextOnly || i.Lower != null || i.Upper != null)
                    errors.Add($"Ingredient {index + 1}: text quantities require TextOnly and empty numeric quantities.");
            }
            else
            {
                if (i.Rule == ScalingRule.TextOnly || i.Lower is < 0.000001m or > 1000000 || i.Upper is < 0.000001m or > 1000000)
                    errors.Add($"Ingredient {index + 1}: numeric quantities must be between 0.000001 and 1,000,000 and use Proportional or Fixed.");
                if (i.Kind == QuantityKind.Range && i.Upper != null && i.Lower != null && i.Upper < i.Lower)
                    errors.Add($"Ingredient {index + 1}: upper quantity cannot be below lower quantity.");
                if (i.Kind == QuantityKind.Exact && i.Upper != null)
                    errors.Add($"Ingredient {index + 1}: an exact quantity cannot have an upper value.");
            }
        }
        return errors;
    }

    public static List<string> PublicationErrors(RecipeContent c)
    {
        var errors = StructureErrors(c);
        if (errors.Count > 0) return errors;
        if (c.BaseYield == null) errors.Add("Base yield is required.");
        if (c.ContentFormatVersion == 1 && (c.PreparationMinutes == null || c.CookingMinutes == null || c.TotalMinutes == null))
            errors.Add("Preparation, cooking, and total elapsed minutes are required.");
        if (c.ContentFormatVersion == 1 && c.TotalMinutes < new[] { c.PreparationMinutes ?? 0, c.CookingMinutes ?? 0, c.WaitingMinutes ?? 0 }.Max())
            errors.Add("Total elapsed time cannot be shorter than any individual phase.");
        if (string.IsNullOrWhiteSpace(c.Cuisine) || string.IsNullOrWhiteSpace(c.DishType) || (c.ContentFormatVersion == 1 && string.IsNullOrWhiteSpace(c.Method)))
            errors.Add("Cuisine, dish type, and cooking method are required (unspecified/other are allowed).");
        if (string.IsNullOrWhiteSpace(c.Source)) errors.Add("Source reference is required.");
        if (!string.IsNullOrWhiteSpace(c.Blockers)) errors.Add("Resolve publication blockers before publishing.");
        if (c.ContentFormatVersion == 1 && !c.Groups.Any(g => g.Lines.Count > 0)) errors.Add("At least one ingredient is required.");
        if (c.ContentFormatVersion == 1 && c.Groups.Any(g => g.Lines.Count == 0)) errors.Add("Remove empty ingredient groups.");
        if (c.ContentFormatVersion == 1 && c.Steps.Count == 0) errors.Add("At least one instruction is required.");
        if (c.ContentFormatVersion == 2) errors.AddRange(CookingOptionPublicationErrors(c));
        foreach (var (i, n) in ApplicableIngredients(c).Select((i, n) => (i, n)))
            if (i.Kind != QuantityKind.Text && (i.Lower == null || (i.Kind == QuantityKind.Range && i.Upper == null)))
                errors.Add($"Ingredient {n + 1}: numeric quantity is required.");
        return errors;
    }

    public static List<string> TranslationErrors(RecipeContent c, string locale)
    {
        if (!Locales.Contains(locale) || !c.Translations.TryGetValue(locale, out var t)) return ["Translation is unavailable."];
        List<string> errors = [];
        if (string.IsNullOrWhiteSpace(t.Title)) errors.Add($"{locale}: title is required.");
        if (string.IsNullOrWhiteSpace(t.Description)) errors.Add($"{locale}: description is required.");
        if (string.IsNullOrWhiteSpace(t.Slug) || t.Slug.Length > 100 || !SlugPattern().IsMatch(t.Slug)) errors.Add($"{locale}: slug must contain lowercase ASCII letters, numbers, and single hyphens (maximum 100 characters).");
        if (c.ContentFormatVersion == 1 && string.IsNullOrWhiteSpace(t.Equipment)) errors.Add($"{locale}: equipment is required (state none if appropriate).");
        if (string.IsNullOrWhiteSpace(t.AllergenChecks)) errors.Add($"{locale}: ingredient and allergen checks are required.");
        var applicable = ApplicableIngredients(c).Select(i => i.Id).ToHashSet();
        var headingGroups = c.ContentFormatVersion == 1 ? c.Groups.Count > 1 ? c.Groups.Select(g => g.Id).ToHashSet() : [] :
            c.CookingOptions.Where(o => o.IncludeInPublication).SelectMany(o =>
            {
                var groups = c.Groups.Where(g => g.Lines.Any(i => i.CookingOptionId == null || i.CookingOptionId == o.Id)).ToList();
                return groups.Count > 1 ? groups.Select(g => g.Id) : [];
            }).ToHashSet();
        foreach (var (g, index) in c.Groups.Select((g, i) => (g, i)))
        {
            if (headingGroups.Contains(g.Id) && string.IsNullOrWhiteSpace(t.GroupNames.GetValueOrDefault(g.Id))) errors.Add($"{locale}: group {index + 1} needs a heading.");
            foreach (var (i, n) in g.Lines.Where(i => applicable.Contains(i.Id)).Select((i, n) => (i, n)))
            {
                var name = t.Ingredients.GetValueOrDefault(i.Id);
                if (string.IsNullOrWhiteSpace(name?.Name)) errors.Add($"{locale}: group {index + 1}, ingredient {n + 1} needs a name.");
                if (i.Kind == QuantityKind.Text && string.IsNullOrWhiteSpace(name?.QuantityText)) errors.Add($"{locale}: ingredient {n + 1} needs quantity text.");
            }
        }
        foreach (var (id, index) in c.Steps.Select((id, i) => (id, i)))
            if (string.IsNullOrWhiteSpace(t.Instructions.GetValueOrDefault(id))) errors.Add($"{locale}: instruction {index + 1} is required.");
        if (c.ContentFormatVersion == 2) errors.AddRange(CookingOptionTranslationErrors(c, t, locale));
        return errors;
    }
}

public static class QuantityScaling
{
    private static readonly NumberFormatInfo FrenchNumbers = NumberFormatInfo.ReadOnly(new NumberFormatInfo
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = "\u00a0"
    });

    // The explicit decimal format contract is shared by SSR and the browser widget.
    public static NumberFormatInfo NumberFormat(string locale) => locale switch
    {
        "en" => NumberFormatInfo.InvariantInfo,
        "fr-CA" => FrenchNumbers,
        _ => throw new ArgumentOutOfRangeException(nameof(locale))
    };

    public static bool TryReadYield(string text, string locale, out decimal value) =>
        decimal.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, NumberFormat(locale), out value);

    // Product input limit, not a claim about supported cooking batch sizes.
    public static bool ValidYield(decimal value, decimal? min = null, decimal? max = null) =>
        value >= 0.000001m && value <= 10000 && (min == null || value >= min) && (max == null || value <= max);

    public static (decimal? Lower, decimal? Upper) Scale(PublicIngredient i, IngredientPanel p, decimal selected)
    {
        if (p.BaseYield <= 0 || !ValidYield(selected, p.MinimumYield, p.MaximumYield))
            throw new ArgumentOutOfRangeException(nameof(selected));
        if (i.Kind == QuantityKind.Text) return (null, null);
        if (!p.ScalingEnabled || p.YieldUnit != "servings" || i.Rule != ScalingRule.Proportional) return (i.Lower, i.Upper);
        return (i.Lower * selected / p.BaseYield, i.Upper * selected / p.BaseYield);
    }

    public static string Number(decimal value, string locale)
    {
        var culture = NumberFormat(locale);
        var rounded = decimal.Round(value, 2, MidpointRounding.AwayFromZero);
        return value > 0 && rounded == 0 ? "< " + 0.01m.ToString("0.00", culture) : rounded.ToString("0.##", culture);
    }

    public static string YieldNumber(decimal value, string locale) =>
        value.ToString("0.############################", NumberFormat(locale));

    public static string Display(PublicIngredient i, IngredientPanel p, decimal selected)
    {
        if (i.Kind == QuantityKind.Text) return i.QuantityText;
        var (lower, upper) = p.BaseYield > 0 ? Scale(i, p, selected) : (i.Lower, i.Upper);
        return lower == null ? "—" : Number(lower.Value, p.Locale) +
            (i.Kind == QuantityKind.Range && upper != null ? "–" + Number(upper.Value, p.Locale) : "") +
            (i.Unit == "item" ? "" : " " + Unit(i.Unit, p.Locale));
    }

    public static string Unit(string unit, string locale) => locale == "fr-CA" ? unit switch
    {
        "tsp" => "c. à thé",
        "tbsp" => "c. à soupe",
        "cup" => "tasse",
        "servings" => "portions",
        "pieces" => "pièces",
        _ => unit
    } : unit;
}
