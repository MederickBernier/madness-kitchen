using System.Text.Json;
using MadnessKitchen.Core;
using Xunit;

namespace MadnessKitchen.Core.Tests;

public sealed class CookingOptionTests
{
    private static readonly Guid RecipeId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static string LegacyJson => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "legacy-recipe.json"));

    internal static RecipeContent TwoOptions()
    {
        var c = RecipeSnapshot.ReadCookingOptions(LegacyJson, RecipeId);
        var second = new CookingOption
        {
            Id = Guid.Parse("50000000-0000-0000-0000-000000000002"),
            IncludeInPublication = true,
            Method = "skillet",
            PreparationMinutes = 3,
            CookingMinutes = 12,
            TotalMinutes = 15,
            Source = "Illustrative second method; not cooking-tested.",
            Steps = [Guid.Parse("40000000-0000-0000-0000-000000000003")]
        };
        c.CookingOptions.Add(second);
        c.Groups[0].Lines.Add(new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000005"), CookingOptionId = c.CookingOptions[0].Id, Lower = 1.25m, Kind = QuantityKind.Range, Upper = 2.5m, Unit = "tbsp" });
        c.Groups[0].Lines.Add(new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000006"), CookingOptionId = second.Id, Lower = 2.5m, Kind = QuantityKind.Range, Upper = 5m, Unit = "tbsp" });
        foreach (var (locale, text) in c.Translations)
        {
            text.EnsureStructure(c);
            text.CookingOptions[second.Id].Name = locale == "en" ? "Skillet" : "Poêle";
            text.CookingOptions[second.Id].Equipment = locale == "en" ? "Skillet" : "Poêle";
            text.CookingOptions[second.Id].Instructions[second.Steps[0]] = locale == "en" ? "Illustrative skillet instruction." : "Instruction illustrative à la poêle.";
            foreach (var line in c.Groups[0].Lines.Skip(4)) text.Ingredients[line.Id].Name = locale == "en" ? "oil" : "huile";
        }
        return c;
    }

    [Fact]
    public void LegacyReadPreservesAllContentAndUsesStableRecipeScopedOptionIdentity()
    {
        var legacy = RecipeContent.FromJson(LegacyJson);
        var fingerprint = legacy.SharedFingerprint();
        var upgraded = RecipeSnapshot.ReadCookingOptions(LegacyJson, RecipeId);
        var option = Assert.Single(upgraded.CookingOptions);
        Assert.Equal(Guid.Parse("6f1788ce-f450-845c-9231-437b46e286ab"), option.Id);
        Assert.True(option.IncludeInPublication);
        Assert.Equal(option.Id, upgraded.DefaultCookingOptionId);
        Assert.Equal(option.Id, RecipeSnapshot.ReadCookingOptions(legacy.ToJson(), RecipeId).CookingOptions[0].Id);
        Assert.NotEqual(option.Id, RecipeSnapshot.ReadCookingOptions(LegacyJson, Guid.Parse("10000000-0000-0000-0000-000000000002")).CookingOptions[0].Id);
        Assert.Throws<ArgumentException>(() => RecipeSnapshot.ReadCookingOptions(LegacyJson, Guid.Empty));
        Assert.Equal(legacy.Method, option.Method);
        Assert.Equal(legacy.Source, option.Source);
        Assert.Equal(legacy.Source, upgraded.Source);
        Assert.Equal(legacy.InternalNotes, upgraded.InternalNotes);
        Assert.Equal(new[] { legacy.PreparationMinutes, legacy.CookingMinutes, legacy.WaitingMinutes, legacy.TotalMinutes },
            new[] { option.PreparationMinutes, option.CookingMinutes, option.WaitingMinutes, option.TotalMinutes });
        Assert.Equal(legacy.Steps, option.Steps);
        Assert.Equal(legacy.Groups.SelectMany(g => g.Lines).Select(i => i.Id), upgraded.Groups.SelectMany(g => g.Lines).Select(i => i.Id));
        Assert.Equal(400.004m, upgraded.Groups[0].Lines[0].Lower);
        foreach (var locale in RecipeRules.Locales)
        {
            Assert.Equal(legacy.Translations[locale].Equipment, upgraded.Translations[locale].CookingOptions[option.Id].Equipment);
            Assert.Equal(legacy.Steps.Select(s => legacy.Translations[locale].Instructions[s]), option.Steps.Select(s => upgraded.Translations[locale].CookingOptions[option.Id].Instructions[s]));
            Assert.Equal(legacy.Translations[locale].Ingredients.Keys, upgraded.Translations[locale].Ingredients.Keys);
            Assert.Empty(RecipeRules.TranslationErrors(upgraded, locale));
        }
        Assert.Empty(RecipeRules.PublicationErrors(upgraded));
        Assert.Empty(RecipeRules.PublicationErrors(legacy));
        Assert.Equal(fingerprint, legacy.SharedFingerprint());
        Assert.Equal(fingerprint, RecipeContent.FromJson(legacy.ToJson()).SharedFingerprint());
        Assert.DoesNotContain("ContentFormatVersion", legacy.ToJson());
        Assert.DoesNotContain("CookingOptions", legacy.ToJson());
    }

    [Fact]
    public void VersionTwoRoundTripAndCopyPreserveOptionDataWithoutLegacyAuthorities()
    {
        var c = TwoOptions();
        var copy = c.Copy();
        using var json = JsonDocument.Parse(copy.ToJson());
        Assert.Equal(2, json.RootElement.GetProperty("ContentFormatVersion").GetInt32());
        Assert.False(json.RootElement.TryGetProperty("Steps", out _));
        Assert.False(json.RootElement.TryGetProperty("TotalMinutes", out _));
        Assert.False(json.RootElement.GetProperty("Translations").GetProperty("en").TryGetProperty("Equipment", out _));
        Assert.Equal(c.ToJson(), RecipeSnapshot.ReadCookingOptions(copy.ToJson(), RecipeId).ToJson());
        Assert.Throws<NotSupportedException>(() => RecipeContent.FromJson(copy.ToJson()));
        Assert.Equal(copy.DefaultCookingOptionId, RecipeProjection.Create(RecipeId, 1, copy, "en", ["en"]).SelectedCookingOptionId);
        Assert.Equal(c.SharedFingerprint(), copy.SharedFingerprint());
        copy.CookingOptions[1].Steps.Add(Guid.NewGuid());
        copy.CookingOptions[1].CookingMinutes = 9;
        copy.Groups[0].Lines[0].Lower = 9;
        copy.Translations["en"].CookingOptions[c.CookingOptions[1].Id].Name = "Changed";
        Assert.Equal(12, c.CookingOptions[1].CookingMinutes);
        Assert.Single(c.CookingOptions[1].Steps);
        Assert.Equal(400.004m, c.Groups[0].Lines[0].Lower);
        Assert.Equal("Skillet", c.Translations["en"].CookingOptions[c.CookingOptions[1].Id].Name);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{\"ContentFormatVersion\":\"2\"}")]
    [InlineData("{\"ContentFormatVersion\":null}")]
    [InlineData("{\"ContentFormatVersion\":2}")]
    [InlineData("{\"ContentFormatVersion\":2,\"CookingOptions\":null,\"Groups\":[],\"Translations\":{}}")]
    [InlineData("{\"ContentFormatVersion\":2,\"CookingOptions\":[{}],\"Groups\":[],\"Translations\":{}}")]
    [InlineData("{\"Groups\":[{\"Lines\":[]}]}")]
    [InlineData("{\"Groups\":[{\"Id\":\"20000000-0000-0000-0000-000000000001\",\"Lines\":[{}]}]}")]
    [InlineData("{\"Groups\":[null]}")]
    public void InvalidOrIncompleteSnapshotEnvelopesFailExplicitly(string json) =>
        Assert.Throws<JsonException>(() => RecipeSnapshot.Read(json));

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(999)]
    public void UnknownVersionsCannotBeSilentlyReadOrWritten(int version)
    {
        Assert.Throws<NotSupportedException>(() => RecipeSnapshot.Read($"{{\"ContentFormatVersion\":{version}}}"));
        Assert.Throws<NotSupportedException>(() => new RecipeContent { ContentFormatVersion = version }.ToJson());
    }

    [Fact]
    public void EmptyOptionDraftCanBeSavedButCannotPublishAndMixedFormatsCannotLoseData()
    {
        var draft = new RecipeContent { ContentFormatVersion = 2 };
        Assert.Empty(RecipeRules.StructureErrors(draft));
        Assert.Contains(RecipeRules.PublicationErrors(draft), e => e.Contains("at least one cooking option"));
        Assert.Contains(RecipeRules.PublicationErrors(draft), e => e.Contains("default cooking option"));
        draft.Steps.Add(Guid.NewGuid());
        Assert.Throws<JsonException>(() => draft.ToJson());
        Assert.NotEmpty(RecipeRules.StructureErrors(draft));
        var legacy = RecipeContent.FromJson(LegacyJson);
        legacy.CookingOptions.Add(new());
        Assert.Throws<JsonException>(() => legacy.ToJson());
        Assert.NotEmpty(RecipeRules.StructureErrors(legacy));
    }

    [Fact]
    public void InvalidEnvelopeProducesValidationErrorsWithoutDereferencingNullCollections()
    {
        var c = new RecipeContent { ContentFormatVersion = 2, Groups = null! };
        Assert.NotEmpty(RecipeRules.StructureErrors(c));
        Assert.NotEmpty(RecipeRules.PublicationErrors(c));
        c = TwoOptions();
        c.Translations["en"].Slug = null!;
        Assert.Contains(RecipeRules.TranslationErrors(c, "en"), e => e.Contains("slug"));
    }

    [Theory]
    [InlineData("duplicate-option")]
    [InlineData("empty-option-id")]
    [InlineData("shared-step-id")]
    [InlineData("step-ingredient-collision")]
    [InlineData("foreign-default")]
    [InlineData("foreign-ingredient-owner")]
    [InlineData("foreign-option-translation")]
    [InlineData("foreign-step-translation")]
    [InlineData("negative-time")]
    [InlineData("invalid-range")]
    [InlineData("invalid-unit")]
    public void StructuralIntegrityAppliesAcrossMethodsAndTranslations(string fault)
    {
        var c = TwoOptions();
        Assert.Empty(RecipeRules.StructureErrors(c));
        var second = c.CookingOptions[1];
        switch (fault)
        {
            case "duplicate-option": second.Id = c.CookingOptions[0].Id; break;
            case "empty-option-id": second.Id = Guid.Empty; break;
            case "shared-step-id": second.Steps.Add(c.CookingOptions[0].Steps[0]); break;
            case "step-ingredient-collision": second.Steps.Add(c.Groups[0].Lines[0].Id); break;
            case "foreign-default": c.DefaultCookingOptionId = Guid.NewGuid(); break;
            case "foreign-ingredient-owner": c.Groups[0].Lines[0].CookingOptionId = Guid.NewGuid(); break;
            case "foreign-option-translation": c.Translations["en"].CookingOptions[Guid.NewGuid()] = new(); break;
            case "foreign-step-translation": c.Translations["en"].CookingOptions[second.Id].Instructions[c.CookingOptions[0].Steps[0]] = "Wrong method"; break;
            case "negative-time": second.IncludeInPublication = false; second.WaitingMinutes = -1; break;
            case "invalid-range": c.Groups[0].Lines[1].Upper = 0.01m; break;
            case "invalid-unit": c.Groups[0].Lines[0].Unit = "unknown"; break;
        }
        Assert.NotEmpty(RecipeRules.StructureErrors(c));
    }

    [Fact]
    public void LimitsApplyToTheWholeSnapshotIncludingExcludedWork()
    {
        var c = TwoOptions();
        for (var i = 0; i < 6; i++) c.CookingOptions.Add(new());
        Assert.Empty(RecipeRules.StructureErrors(c));
        c.CookingOptions.Add(new());
        Assert.Contains(RecipeRules.StructureErrors(c), e => e.Contains("eight cooking options"));
        c = TwoOptions();
        c.CookingOptions.Add(new() { Steps = Enumerable.Range(0, 98).Select(_ => Guid.NewGuid()).ToList() });
        Assert.Contains(RecipeRules.StructureErrors(c), e => e.Contains("100 steps"));
        c = TwoOptions();
        c.Groups[0].Lines.AddRange(Enumerable.Range(0, 195).Select(_ => new Ingredient()));
        Assert.Contains(RecipeRules.StructureErrors(c), e => e.Contains("200 ingredients"));
        c = TwoOptions();
        c.CookingOptions.Add(new() { Source = new string('x', 200_001) });
        Assert.Contains(RecipeRules.StructureErrors(c), e => e.Contains("200,000 character"));
    }

    [Fact]
    public void CommonAndMethodQuantitiesRemainOrderedAndScaleFromTheirOwnOriginals()
    {
        var c = TwoOptions();
        var first = c.CookingOptions[0].Id;
        var second = c.CookingOptions[1].Id;
        var firstLines = c.IngredientGroupsFor(first).SelectMany(g => g.Lines).ToList();
        var secondLines = c.IngredientGroupsFor(second).SelectMany(g => g.Lines).ToList();
        Assert.Equal(c.Groups[0].Lines.Take(4).Select(i => i.Id), firstLines.Take(4).Select(i => i.Id));
        Assert.Equal(firstLines.Take(4).Select(i => i.Id), secondLines.Take(4).Select(i => i.Id));
        Assert.Equal(1.25m, firstLines[4].Lower);
        Assert.Equal(2.5m, secondLines[4].Lower);
        var line = firstLines[4];
        var panel = new IngredientPanel(4, "servings", true, null, null, "en", "", []);
        var projected = new PublicIngredient(line.Id, line.Kind, line.Lower, line.Upper, line.Unit, line.Rule, false, "oil", "", "");
        Assert.Equal((2.5m, 5m), QuantityScaling.Scale(projected, panel, 8));
        Assert.Equal(1.25m, line.Lower);
        Assert.Throws<ArgumentOutOfRangeException>(() => c.IngredientGroupsFor(Guid.NewGuid()));
    }

    [Fact]
    public void ExcludedIncompleteOptionDoesNotBlockIncludedMethodsButCannotHaveBrokenStructure()
    {
        var c = TwoOptions();
        var extra = new CookingOption();
        c.CookingOptions.Add(extra);
        c.Groups.Add(new() { Lines = [new() { CookingOptionId = extra.Id }] });
        foreach (var text in c.Translations.Values) text.EnsureStructure(c);
        Assert.Empty(RecipeRules.StructureErrors(c));
        Assert.Empty(RecipeRules.PublicationErrors(c));
        Assert.Empty(RecipeRules.TranslationErrors(c, "en"));
        Assert.Single(c.IngredientGroupsFor(c.DefaultCookingOptionId!.Value));
        extra.IncludeInPublication = true;
        Assert.NotEmpty(RecipeRules.PublicationErrors(c));
        Assert.NotEmpty(RecipeRules.TranslationErrors(c, "en"));
        extra.IncludeInPublication = false;
        c.DefaultCookingOptionId = extra.Id;
        Assert.Empty(RecipeRules.StructureErrors(c));
        Assert.Contains(RecipeRules.PublicationErrors(c), e => e.Contains("included default"));
    }

    [Fact]
    public void ALocaleNeedsEveryIncludedOptionWithoutBorrowingEquipmentOrSteps()
    {
        var c = TwoOptions();
        Assert.Empty(RecipeRules.PublicationErrors(c));
        Assert.Empty(RecipeRules.TranslationErrors(c, "en"));
        Assert.Empty(RecipeRules.TranslationErrors(c, "fr-CA"));
        var option = c.CookingOptions[1];
        c.Translations["fr-CA"].CookingOptions[option.Id].Equipment = "";
        c.Translations["fr-CA"].CookingOptions[option.Id].Instructions[option.Steps[0]] = "";
        Assert.Empty(RecipeRules.TranslationErrors(c, "en"));
        Assert.Contains(RecipeRules.TranslationErrors(c, "fr-CA"), e => e.Contains("equipment"));
        Assert.Contains(RecipeRules.TranslationErrors(c, "fr-CA"), e => e.Contains("instruction"));
        option.IncludeInPublication = false;
        Assert.Empty(RecipeRules.TranslationErrors(c, "fr-CA"));
    }

    [Theory]
    [InlineData("timing")]
    [InlineData("method")]
    [InlineData("source")]
    [InlineData("steps")]
    [InlineData("ingredients")]
    public void EveryIncludedMethodNeedsCompleteApplicableContent(string missing)
    {
        var c = TwoOptions();
        var option = c.CookingOptions[1];
        switch (missing)
        {
            case "timing": option.TotalMinutes = 1; break;
            case "method": option.Method = ""; break;
            case "source": option.Source = ""; break;
            case "steps": option.Steps.Clear(); c.Translations.Values.ToList().ForEach(t => t.CookingOptions[option.Id].Instructions.Clear()); break;
            case "ingredients": c.Groups.ForEach(g => g.Lines.RemoveAll(i => i.CookingOptionId == null || i.CookingOptionId == option.Id)); break;
        }
        Assert.Empty(RecipeRules.StructureErrors(c));
        Assert.NotEmpty(RecipeRules.PublicationErrors(c));
    }

    [Fact]
    public void ReviewFingerprintTracksSharedOptionChangesButNotLocalizedWordingOrInternalNotes()
    {
        var c = TwoOptions();
        var fingerprint = c.SharedFingerprint();
        c.InternalNotes += " editorial note";
        c.Translations["en"].CookingOptions[c.CookingOptions[0].Id].Notes = "Localized method note";
        Assert.Equal(fingerprint, c.SharedFingerprint());
        foreach (var mutate in new Action<RecipeContent>[]
        {
            x => x.DefaultCookingOptionId = x.CookingOptions[1].Id,
            x => x.CookingOptions[1].IncludeInPublication = false,
            x => x.CookingOptions[0].Steps.Reverse(),
            x => x.CookingOptions[1].CookingMinutes = 11,
            x => x.Groups[0].Lines[0].CookingOptionId = x.CookingOptions[0].Id,
            x => x.Groups[0].Lines[0].Lower = 800
        })
        {
            var copy = c.Copy();
            mutate(copy);
            Assert.NotEqual(fingerprint, copy.SharedFingerprint());
        }
    }
}
