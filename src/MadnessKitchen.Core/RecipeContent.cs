using System.Text.Json;

namespace MadnessKitchen.Core;

public enum QuantityKind { Exact, Range, Text }
public enum ScalingRule { Proportional, Fixed, TextOnly }

public sealed class RecipeContent
{
    public decimal? BaseYield { get; set; }
    public string YieldUnit { get; set; } = "servings";
    public bool ScalingEnabled { get; set; } = true;
    public decimal? MinimumYield { get; set; }
    public decimal? MaximumYield { get; set; }
    public int? PreparationMinutes { get; set; }
    public int? CookingMinutes { get; set; }
    public int? WaitingMinutes { get; set; }
    public int? TotalMinutes { get; set; }
    public string Cuisine { get; set; } = "unspecified";
    public string DishType { get; set; } = "other";
    public string Method { get; set; } = "other";
    public string Source { get; set; } = "";
    public string InternalNotes { get; set; } = "";
    public string Blockers { get; set; } = "";
    public bool Illustrative { get; set; }
    public List<IngredientGroup> Groups { get; set; } = [];
    public List<Guid> Steps { get; set; } = [];
    public Dictionary<string, RecipeTranslation> Translations { get; set; } = new()
    {
        ["en"] = new(),
        ["fr-CA"] = new()
    };
    public RecipeContent Copy() => FromJson(ToJson());
    public string ToJson() => JsonSerializer.Serialize(this);
    public static RecipeContent FromJson(string json) => JsonSerializer.Deserialize<RecipeContent>(json)!;
    public string SharedFingerprint() => JsonSerializer.Serialize(new
    {
        BaseYield,
        YieldUnit,
        ScalingEnabled,
        MinimumYield,
        MaximumYield,
        PreparationMinutes,
        CookingMinutes,
        WaitingMinutes,
        TotalMinutes,
        Cuisine,
        DishType,
        Method,
        Source,
        Blockers,
        Illustrative,
        Groups,
        Steps
    });
}

public sealed class IngredientGroup
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public List<Ingredient> Lines { get; set; } = [];
}

public sealed class Ingredient
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public QuantityKind Kind { get; set; }
    public decimal? Lower { get; set; }
    public decimal? Upper { get; set; }
    public string Unit { get; set; } = "g";
    public ScalingRule Rule { get; set; }
    public bool Optional { get; set; }
}

public sealed class IngredientText
{
    public string Name { get; set; } = "";
    public string Preparation { get; set; } = "";
    public string QuantityText { get; set; } = "";
}

public sealed class RecipeTranslation
{
    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Description { get; set; } = "";
    public string Adaptation { get; set; } = "";
    public string Equipment { get; set; } = "";
    public string AllergenChecks { get; set; } = "";
    public string Storage { get; set; } = "";
    public string Notes { get; set; } = "";
    public string BatchGuidance { get; set; } = "";
    public Dictionary<Guid, string> GroupNames { get; set; } = [];
    public Dictionary<Guid, IngredientText> Ingredients { get; set; } = [];
    public Dictionary<Guid, string> Instructions { get; set; } = [];
    public void EnsureStructure(RecipeContent content)
    {
        foreach (var group in content.Groups)
        {
            GroupNames.TryAdd(group.Id, "");
            foreach (var line in group.Lines) Ingredients.TryAdd(line.Id, new());
        }
        foreach (var step in content.Steps) Instructions.TryAdd(step, "");
    }
}

// These projections are deliberately the only recipe data crossing the browser boundary.
public sealed record PublicIngredient(Guid Id, QuantityKind Kind, decimal? Lower, decimal? Upper,
    string Unit, ScalingRule Rule, bool Optional, string Name, string Preparation, string QuantityText);
public sealed record PublicGroup(string Name, List<PublicIngredient> Lines);
public sealed record IngredientPanel(decimal BaseYield, string YieldUnit, bool ScalingEnabled,
    decimal? MinimumYield, decimal? MaximumYield, string Locale, string BatchGuidance, List<PublicGroup> Groups);
public sealed record PublicRecipe(Guid Id, int Revision, string Locale, string Title, string Description,
    string Adaptation, string Cuisine, string DishType, string Method, int? PreparationMinutes,
    int? CookingMinutes, int? WaitingMinutes, int? TotalMinutes, string Equipment,
    string AllergenChecks, string Storage, string Notes, bool Illustrative,
    IngredientPanel Ingredients, List<string> Instructions, Dictionary<string, string> Languages);

public static class RecipeProjection
{
    public static PublicRecipe Create(Guid id, int number, RecipeContent content, string locale, IEnumerable<string> locales)
    {
        var text = content.Translations[locale];
        return new(id, number, locale, text.Title, text.Description, text.Adaptation,
            content.Cuisine, content.DishType, content.Method, content.PreparationMinutes,
            content.CookingMinutes, content.WaitingMinutes, content.TotalMinutes, text.Equipment,
            text.AllergenChecks, text.Storage, text.Notes, content.Illustrative,
            new(content.BaseYield ?? 0, content.YieldUnit, content.ScalingEnabled && content.BaseYield > 0, content.MinimumYield,
                content.MaximumYield, locale, text.BatchGuidance,
                content.Groups.Select(g => new PublicGroup(text.GroupNames.GetValueOrDefault(g.Id, ""),
                    g.Lines.Select(i =>
                    {
                        var name = text.Ingredients.GetValueOrDefault(i.Id) ?? new();
                        return new PublicIngredient(i.Id, i.Kind, i.Lower, i.Upper, i.Unit, i.Rule,
                            i.Optional, name.Name, name.Preparation, name.QuantityText);
                    }).ToList())).ToList()),
            content.Steps.Select(s => text.Instructions.GetValueOrDefault(s, "")).ToList(),
            locales.ToDictionary(l => l, l => content.Translations[l].Slug));
    }
}
