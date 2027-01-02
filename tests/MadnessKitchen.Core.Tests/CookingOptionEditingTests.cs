using MadnessKitchen.Core;
using Xunit;

namespace MadnessKitchen.Core.Tests;

public sealed class CookingOptionEditingTests
{
    [Fact]
    public void CopyRemapsOwnedIngredientsAndStepsWithoutDuplicatingCommonLines()
    {
        var content = CookingOptionTests.TwoOptions();
        var original = content.CookingOptions[0];
        var common = content.Groups.SelectMany(g => g.Lines).Where(l => l.CookingOptionId == null).Select(l => l.Id).ToArray();
        var copy = CookingOptionEditing.Copy(content, original.Id);
        Assert.False(copy.IncludeInPublication);
        Assert.NotEqual(original.Id, copy.Id);
        Assert.Equal(original.Steps.Count, copy.Steps.Count);
        Assert.Empty(original.Steps.Intersect(copy.Steps));
        Assert.Equal(common, content.Groups.SelectMany(g => g.Lines).Where(l => l.CookingOptionId == null).Select(l => l.Id));
        var owned = Assert.Single(content.Groups.SelectMany(g => g.Lines), l => l.CookingOptionId == copy.Id);
        Assert.Equal(1.25m, owned.Lower);
        foreach (var text in content.Translations.Values)
        {
            Assert.Equal(text.CookingOptions[original.Id].Instructions.Values, text.CookingOptions[copy.Id].Instructions.Values);
            text.CookingOptions[copy.Id].Instructions[copy.Steps[0]] = "Changed copy";
            Assert.DoesNotContain("Changed copy", text.CookingOptions[original.Id].Instructions.Values);
            Assert.Equal("oil", content.Translations["en"].Ingredients[owned.Id].Name);
        }
        Assert.Empty(RecipeRules.StructureErrors(content));
    }

    [Theory]
    [InlineData("delete")]
    [InlineData("common")]
    [InlineData("other")]
    public void RemovalResolvesAllReferencesAndClearsRemovedDefault(string action)
    {
        var content = CookingOptionTests.TwoOptions();
        var removed = content.CookingOptions[0].Id;
        var other = content.CookingOptions[1].Id;
        var lineId = content.Groups.SelectMany(g => g.Lines).Single(l => l.CookingOptionId == removed).Id;
        CookingOptionEditing.Remove(content, removed, action == "delete", action == "other" ? other : null);
        Assert.Null(content.DefaultCookingOptionId);
        Assert.DoesNotContain(content.Groups.SelectMany(g => g.Lines), l => l.CookingOptionId == removed);
        foreach (var text in content.Translations.Values)
        {
            Assert.False(text.CookingOptions.ContainsKey(removed));
            Assert.Equal(action != "delete", text.Ingredients.ContainsKey(lineId));
        }
        if (action != "delete") Assert.Equal(action == "other" ? other : (Guid?)null, content.Groups.SelectMany(g => g.Lines).Single(l => l.Id == lineId).CookingOptionId);
        Assert.Empty(RecipeRules.StructureErrors(content));
    }

    [Fact]
    public void InvalidReassignmentLeavesDraftUnchanged()
    {
        var content = CookingOptionTests.TwoOptions();
        var before = content.ToJson();
        Assert.Throws<ArgumentException>(() => CookingOptionEditing.Remove(content, content.CookingOptions[0].Id, false, Guid.NewGuid()));
        Assert.Equal(before, content.ToJson());
    }
}
