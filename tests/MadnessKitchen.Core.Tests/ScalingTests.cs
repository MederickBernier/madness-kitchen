using MadnessKitchen.Core;
using Xunit;

namespace MadnessKitchen.Core.Tests;

public sealed class ScalingTests
{
    [Theory]
    [InlineData("en", "4.004")]
    [InlineData("fr-CA", "4,004")]
    [InlineData("en", "0.000001")]
    [InlineData("fr-CA", "0,000001")]
    [InlineData("en", "10000")]
    [InlineData("fr-CA", "10000")]
    public void LocalizedYieldRoundTripsWithoutAmbientCulture(string locale, string input)
    {
        Assert.True(QuantityScaling.TryReadYield(input, locale, out var value));
        Assert.True(QuantityScaling.ValidYield(value));
        Assert.Equal(input, QuantityScaling.YieldNumber(value, locale));
    }

    [Theory]
    [InlineData("en", "4,004")]
    [InlineData("fr-CA", "4.004")]
    [InlineData("en", "1,000")]
    [InlineData("fr-CA", "1\u00a0000")]
    [InlineData("en", "NaN")]
    [InlineData("fr-CA", "")]
    public void YieldInputRejectsOtherDecimalFormatsAndGrouping(string locale, string input) =>
        Assert.False(QuantityScaling.TryReadYield(input, locale, out _));

    [Fact]
    public void SelectedYieldDisplayPreservesTheValueUsedForCalculationsAndPrint()
    {
        Assert.Equal("4.004", QuantityScaling.YieldNumber(4.004m, "en"));
        Assert.Equal("4,004", QuantityScaling.YieldNumber(4.004m, "fr-CA"));
        Assert.Equal("0.000001", QuantityScaling.YieldNumber(0.000001m, "en"));
    }
    private static PublicIngredient Line(decimal value, decimal? upper = null, ScalingRule rule = ScalingRule.Proportional) =>
        new(Guid.NewGuid(), upper == null ? QuantityKind.Exact : QuantityKind.Range, value, upper, "g", rule, false, "test", "", "");
    private static IngredientPanel Panel(string locale = "en", string unit = "servings", bool enabled = true) => new(3, unit, enabled, null, null, locale, "", []);

    [Fact]
    public void UsesOriginalDecimalsAndScalesBothRangeEndpoints()
    {
        var line = Line(0.1m, 0.333333m);
        Assert.Equal((0.1m * 7m / 3m, 0.333333m * 7m / 3m), QuantityScaling.Scale(line, Panel(), 7));
        _ = QuantityScaling.Display(line, Panel(), 7);
        Assert.Equal((0.1m, 0.333333m), QuantityScaling.Scale(line, Panel(), 3));
        Assert.Equal("0.23–0.78 g", QuantityScaling.Display(line, Panel(), 7));
    }
    [Fact]
    public void FixedDisabledAndNonServingQuantitiesStayFixed()
    {
        Assert.Equal(2m, QuantityScaling.Scale(Line(2, rule: ScalingRule.Fixed), Panel(), 12).Lower);
        Assert.Equal(2m, QuantityScaling.Scale(Line(2), Panel(enabled: false), 12).Lower);
        Assert.Equal(2m, QuantityScaling.Scale(Line(2), Panel(unit: "ml"), 12).Lower);
    }
    [Fact]
    public void TextQuantitiesArePreserved()
    {
        var text = new PublicIngredient(Guid.NewGuid(), QuantityKind.Text, null, null, "item", ScalingRule.TextOnly, false, "salt", "", "au goût");
        Assert.Equal("au goût", QuantityScaling.Display(text, Panel("fr-CA"), 9));
    }
    [Theory]
    [InlineData("0.005", "0.01", "0,01")]
    [InlineData("0.0049", "< 0.01", "< 0,01")]
    [InlineData("1.235", "1.24", "1,24")]
    public void RoundingDoesNotHideSmallPositiveAmounts(string input, string en, string fr)
    {
        var value = decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(en, QuantityScaling.Number(value, "en"));
        Assert.Equal(fr, QuantityScaling.Number(value, "fr-CA"));
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10001)]
    public void RejectsInvalidServings(int yield)
    {
        Assert.False(QuantityScaling.ValidYield(yield));
        Assert.Throws<ArgumentOutOfRangeException>(() => QuantityScaling.Scale(Line(1), Panel(), yield));
    }
    [Fact]
    public void EnforcesExplicitRecipeLimits()
    {
        Assert.True(QuantityScaling.ValidYield(2, 2, 8));
        Assert.False(QuantityScaling.ValidYield(1, 2, 8));
        Assert.False(QuantityScaling.ValidYield(9, 2, 8));
    }
    [Fact]
    public void SupportedNumericBoundariesAvoidDecimalOverflowAndUnderflow()
    {
        var tinyBase = Panel() with { BaseYield = 0.000001m };
        Assert.Equal(10000000000000000m, QuantityScaling.Scale(Line(1000000m), tinyBase, 10000m).Lower);
        var largeBase = Panel() with { BaseYield = 10000m };
        var tiny = QuantityScaling.Scale(Line(0.000001m), largeBase, 0.000001m).Lower;
        Assert.Equal(0.0000000000000001m, tiny);
        Assert.Equal("< 0.01", QuantityScaling.Number(tiny!.Value, "en"));
        Assert.False(QuantityScaling.ValidYield(0.0000001m));
    }
    [Fact]
    public void DraftCanBeIncompleteButNotStructurallyInvalid()
    {
        var c = new RecipeContent();
        Assert.Empty(RecipeRules.StructureErrors(c));
        Assert.NotEmpty(RecipeRules.PublicationErrors(c));
        c.Groups.Add(new() { Lines = [new() { Kind = QuantityKind.Range, Lower = 3, Upper = 2 }] });
        Assert.NotEmpty(RecipeRules.StructureErrors(c));
        c.Groups[0].Lines[0] = new() { Kind = QuantityKind.Text, Rule = ScalingRule.Proportional };
        Assert.NotEmpty(RecipeRules.StructureErrors(c));
    }
}
