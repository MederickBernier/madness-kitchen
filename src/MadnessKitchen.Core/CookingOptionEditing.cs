namespace MadnessKitchen.Core;

// Commands for mutable drafts only. Saving/publication still validate on the server.
public static class CookingOptionEditing
{
    public static CookingOption Copy(RecipeContent content, Guid id)
    {
        var source = content.CookingOptions.Single(o => o.Id == id);
        var steps = source.Steps.ToDictionary(s => s, _ => Guid.NewGuid());
        var copy = new CookingOption
        {
            Method = source.Method,
            PreparationMinutes = source.PreparationMinutes,
            CookingMinutes = source.CookingMinutes,
            WaitingMinutes = source.WaitingMinutes,
            TotalMinutes = source.TotalMinutes,
            Source = source.Source,
            Steps = steps.Values.ToList()
        };
        content.CookingOptions.Insert(content.CookingOptions.IndexOf(source) + 1, copy);
        foreach (var text in content.Translations.Values)
        {
            var original = text.CookingOptions[id];
            text.CookingOptions[copy.Id] = new()
            {
                Name = original.Name,
                Equipment = original.Equipment,
                Notes = original.Notes,
                Instructions = steps.ToDictionary(pair => pair.Value, pair => original.Instructions.GetValueOrDefault(pair.Key, ""))
            };
        }
        foreach (var group in content.Groups)
        {
            foreach (var line in group.Lines.Where(l => l.CookingOptionId == id).ToArray())
            {
                var duplicate = new Ingredient
                {
                    CookingOptionId = copy.Id,
                    Kind = line.Kind,
                    Lower = line.Lower,
                    Upper = line.Upper,
                    Unit = line.Unit,
                    Rule = line.Rule,
                    Optional = line.Optional
                };
                group.Lines.Insert(group.Lines.IndexOf(line) + 1, duplicate);
                foreach (var text in content.Translations.Values)
                {
                    var original = text.Ingredients[line.Id];
                    text.Ingredients[duplicate.Id] = new() { Name = original.Name, Preparation = original.Preparation, QuantityText = original.QuantityText };
                }
            }
        }
        return copy;
    }

    // Reassignment is explicit: null means all methods; deleteIngredients removes owned lines.
    public static void Remove(RecipeContent content, Guid id, bool deleteIngredients, Guid? reassignTo = null)
    {
        var option = content.CookingOptions.Single(o => o.Id == id);
        if (reassignTo == id || (reassignTo is { } target && !content.CookingOptions.Any(o => o.Id == target)))
            throw new ArgumentException("Select a remaining cooking option.", nameof(reassignTo));
        foreach (var group in content.Groups)
            foreach (var line in group.Lines.Where(l => l.CookingOptionId == id).ToArray())
                if (deleteIngredients)
                {
                    group.Lines.Remove(line);
                    foreach (var text in content.Translations.Values) text.Ingredients.Remove(line.Id);
                }
                else line.CookingOptionId = reassignTo;
        content.CookingOptions.Remove(option);
        foreach (var text in content.Translations.Values) text.CookingOptions.Remove(id);
        if (content.DefaultCookingOptionId == id) content.DefaultCookingOptionId = null;
    }
}
