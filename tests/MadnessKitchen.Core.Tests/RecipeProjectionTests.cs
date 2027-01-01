using System.Text.Json;
using MadnessKitchen.Core;
using Xunit;

namespace MadnessKitchen.Core.Tests;

public sealed class RecipeProjectionTests
{
    private static readonly Guid RecipeId = Guid.Parse("10000000-0000-0000-0000-000000000001");

    private static (RecipeContent Content, Guid Excluded) Fixture()
    {
        var c = CookingOptionTests.TwoOptions();
        c.InternalNotes = "INTERNAL_EDITORIAL_ONLY";
        c.Source = "INTERNAL_SOURCE_ONLY";
        var excluded = new CookingOption { Source = "EXCLUDED_SOURCE_ONLY", Steps = [Guid.NewGuid()] };
        c.CookingOptions.Add(excluded);
        var ingredient = new Ingredient { CookingOptionId = excluded.Id, Kind = QuantityKind.Exact, Lower = 99 };
        c.Groups.Add(new() { Lines = [ingredient] });
        foreach (var text in c.Translations.Values)
        {
            text.EnsureStructure(c);
            text.CookingOptions[excluded.Id].Name = "EXCLUDED_NAME_ONLY";
            text.CookingOptions[excluded.Id].Notes = "EXCLUDED_NOTES_ONLY";
            text.CookingOptions[excluded.Id].Instructions[excluded.Steps[0]] = "EXCLUDED_STEPS_ONLY";
            text.Ingredients[ingredient.Id].Name = "EXCLUDED_INGREDIENT_ONLY";
        }
        return (c, excluded.Id);
    }

    [Fact]
    public void PublicProjectionContainsOnlyIncludedMethodDataAndCoherentSelection()
    {
        var (c, excluded) = Fixture();
        var method = c.CookingOptions[1];
        var p = RecipeProjection.Create(RecipeId, 2, c, "en", ["en", "fr-CA"], method.Id.ToString());
        Assert.Equal(method.Id, p.SelectedCookingOptionId);
        Assert.Equal("Skillet", p.SelectedCookingOptionName);
        Assert.Equal(method.TotalMinutes, p.TotalMinutes);
        Assert.Equal("Skillet", p.Equipment);
        Assert.Equal(["Illustrative skillet instruction."], p.Instructions);
        Assert.Equal(2.5m, p.Ingredients.Groups[0].Lines[^1].Lower);
        Assert.Equal(2, p.CookingOptions.Count);
        Assert.DoesNotContain(p.CookingOptions, o => o.Id == excluded);
        var json = JsonSerializer.Serialize(p);
        foreach (var marker in new[] { "INTERNAL_", "EXCLUDED_", excluded.ToString() }) Assert.DoesNotContain(marker, json);
        Assert.False(p.SelectedOptionExcluded);
        Assert.False(p.SelectedOptionIncomplete);
        p.Ingredients.Groups[0].Lines.Clear();
        Assert.Equal(6, c.Groups[0].Lines.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid-method")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void InvalidPublicSelectionFallsBackWithoutEchoingTheRequest(string method)
    {
        var (c, _) = Fixture();
        var p = RecipeProjection.Create(RecipeId, 2, c, "en", ["en"], method);
        Assert.True(p.RequestedOptionUnavailable);
        Assert.Equal(c.DefaultCookingOptionId, p.SelectedCookingOptionId);
        Assert.Equal(c.CookingOptions[0].TotalMinutes, p.TotalMinutes);
    }

    [Fact]
    public void ExcludedAndUnknownPublicIdsHaveTheSameFallbackWhilePreviewCanSelectExcludedWork()
    {
        var (c, excluded) = Fixture();
        var hidden = RecipeProjection.Create(RecipeId, 2, c, "en", ["en"], excluded.ToString());
        var unknown = RecipeProjection.Create(RecipeId, 2, c, "en", ["en"], Guid.NewGuid().ToString());
        Assert.Equal(JsonSerializer.Serialize(hidden), JsonSerializer.Serialize(unknown));
        var preview = RecipeProjection.CreatePreview(RecipeId, 2, c, "en", excluded.ToString());
        Assert.Equal(excluded, preview.SelectedCookingOptionId);
        Assert.True(preview.SelectedOptionExcluded);
        Assert.True(preview.SelectedOptionIncomplete);
        Assert.Equal("", preview.Equipment);
        Assert.Null(preview.CookingMinutes);
        Assert.Equal(["EXCLUDED_STEPS_ONLY"], preview.Instructions);
        Assert.Contains(preview.Ingredients.Groups.SelectMany(g => g.Lines), i => i.Name == "EXCLUDED_INGREDIENT_ONLY");
        Assert.Contains(preview.CookingOptions, o => o.Id == excluded);
        Assert.DoesNotContain("INTERNAL_EDITORIAL_ONLY", JsonSerializer.Serialize(preview));
    }

    [Fact]
    public void PreviewHasAnExplicitEmptyStateAndRequiresTheRequestedLocale()
    {
        var c = new RecipeContent { ContentFormatVersion = 2 };
        c.Translations.Remove("fr-CA");
        var p = RecipeProjection.CreatePreview(RecipeId, 1, c, "en");
        Assert.Null(p.SelectedCookingOptionId);
        Assert.Empty(p.CookingOptions);
        Assert.True(p.SelectedOptionIncomplete);
        Assert.Empty(p.Instructions);
        Assert.Empty(p.Ingredients.Groups);
        Assert.Throws<ArgumentException>(() => RecipeProjection.CreatePreview(RecipeId, 1, c, "fr-CA"));
        Assert.Throws<ArgumentException>(() => RecipeProjection.Create(RecipeId, 1, c, "en", ["en"]));
    }

    [Fact]
    public void PublicLocaleRequiresEveryIncludedMethodAndNeverFallsBackToAnotherLocale()
    {
        var (c, _) = Fixture();
        var method = c.CookingOptions[1];
        c.Translations["fr-CA"].CookingOptions[method.Id].Instructions.Clear();
        var en = RecipeProjection.Create(RecipeId, 2, c, "en", ["en", "fr-CA"]);
        Assert.Equal(["en"], en.Languages.Keys);
        Assert.Throws<ArgumentException>(() => RecipeProjection.Create(RecipeId, 2, c, "fr-CA", ["en", "fr-CA"]));
        var frPreview = RecipeProjection.CreatePreview(RecipeId, 2, c, "fr-CA", method.Id.ToString());
        Assert.True(frPreview.SelectedOptionIncomplete);
        Assert.Equal([""], frPreview.Instructions);
    }

    [Fact]
    public void LegacyProjectionPreservesTheExistingPresentationWithoutRewritingItsFormat()
    {
        var legacy = RecipeContent.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "legacy-recipe.json")));
        var json = legacy.ToJson();
        var p = RecipeProjection.Create(RecipeId, 1, legacy, "en", ["en"]);
        Assert.False(p.UsesCookingOptions);
        Assert.Equal(legacy.Method, p.Method);
        Assert.Equal(legacy.TotalMinutes, p.TotalMinutes);
        Assert.Equal(legacy.Translations["en"].Equipment, p.Equipment);
        Assert.Equal(400.004m, p.Ingredients.Groups[0].Lines[0].Lower);
        Assert.Equal(RecipeSnapshot.LegacyOptionId(RecipeId), p.SelectedCookingOptionId);
        Assert.Equal(json, legacy.ToJson());
    }
}
