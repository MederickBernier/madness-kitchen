using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace MadnessKitchen.Core;

public sealed class CookingOption
{
    [JsonRequired] public Guid Id { get; set; } = Guid.NewGuid();
    public bool IncludeInPublication { get; set; }
    public string Method { get; set; } = "other";
    public int? PreparationMinutes { get; set; }
    public int? CookingMinutes { get; set; }
    public int? WaitingMinutes { get; set; }
    public int? TotalMinutes { get; set; }
    public string Source { get; set; } = "";
    public List<Guid> Steps { get; set; } = [];
}

public sealed class CookingOptionTranslation
{
    public string Name { get; set; } = "";
    public string Equipment { get; set; } = "";
    public string Notes { get; set; } = "";
    public Dictionary<Guid, string> Instructions { get; set; } = [];
}

public static class RecipeSnapshot
{
    public const int CurrentVersion = 2;
    private static readonly string[] OptionFields = [nameof(RecipeContent.ContentFormatVersion), nameof(RecipeContent.DefaultCookingOptionId), nameof(RecipeContent.CookingOptions)];
    private static readonly string[] LegacyFields = [nameof(RecipeContent.PreparationMinutes), nameof(RecipeContent.CookingMinutes), nameof(RecipeContent.WaitingMinutes), nameof(RecipeContent.TotalMinutes), nameof(RecipeContent.Method), nameof(RecipeContent.Steps)];
    private static readonly JsonSerializerOptions LegacyJson = Options(1);
    private static readonly JsonSerializerOptions OptionJson = Options(2);

    private static JsonSerializerOptions Options(int version)
    {
        var resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(info =>
        {
            string[] omitted = info.Type == typeof(RecipeContent) ? (version == 1 ? OptionFields : LegacyFields) :
                info.Type == typeof(RecipeTranslation) ? (version == 1 ? [nameof(RecipeTranslation.CookingOptions)] : [nameof(RecipeTranslation.Equipment), nameof(RecipeTranslation.Instructions)]) : [];
            foreach (var property in info.Properties.Where(p => omitted.Contains(p.Name)).ToArray()) info.Properties.Remove(property);
        });
        return new() { TypeInfoResolver = resolver };
    }

    public static RecipeContent Read(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object) throw new JsonException("A recipe snapshot must be an object.");
        var version = 1;
        if (root.TryGetProperty(nameof(RecipeContent.ContentFormatVersion), out var field))
        {
            if (field.ValueKind != JsonValueKind.Number || !field.TryGetInt32(out version))
                throw new JsonException("Content format version must be an integer.");
        }
        DemandVersion(version);
        if (version == 2 && new[] { nameof(RecipeContent.CookingOptions), nameof(RecipeContent.Groups), nameof(RecipeContent.Translations) }.Any(name => !root.TryGetProperty(name, out _)))
            throw new JsonException("Cooking-option snapshots require options, groups, and translations.");
        var content = JsonSerializer.Deserialize<RecipeContent>(json) ?? throw new JsonException("Recipe content is missing.");
        DemandCollections(content);
        DemandShape(content);
        return content;
    }

    public static RecipeContent ReadCookingOptions(string json, Guid recipeId)
    {
        var content = Read(json);
        if (content.ContentFormatVersion == 2) return content;
        var id = LegacyOptionId(recipeId);
        content.ContentFormatVersion = 2;
        content.DefaultCookingOptionId = id;
        content.CookingOptions = [new()
        {
            Id = id, IncludeInPublication = true, Method = content.Method, Source = content.Source,
            PreparationMinutes = content.PreparationMinutes, CookingMinutes = content.CookingMinutes,
            WaitingMinutes = content.WaitingMinutes, TotalMinutes = content.TotalMinutes, Steps = content.Steps
        }];
        foreach (var (locale, text) in content.Translations)
        {
            text.CookingOptions[id] = new()
            {
                Name = locale == "fr-CA" ? "Méthode d’origine" : "Original method",
                Equipment = text.Equipment,
                Instructions = content.Steps.ToDictionary(step => step, step => text.Instructions.GetValueOrDefault(step, ""))
            };
            text.Equipment = "";
            text.Instructions = [];
        }
        content.Method = "other";
        content.PreparationMinutes = content.CookingMinutes = content.WaitingMinutes = content.TotalMinutes = null;
        content.Steps = [];
        return content;
    }

    // A namespaced UUIDv8 mapping, stable per recipe across revisions and processes.
    public static Guid LegacyOptionId(Guid recipeId)
    {
        if (recipeId == Guid.Empty) throw new ArgumentException("A stable recipe ID is required for legacy conversion.", nameof(recipeId));
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes("MadnessKitchen/cooking-option/legacy/v1:" + recipeId.ToString("D")));
        bytes[6] = (byte)((bytes[6] & 15) | 128);
        bytes[8] = (byte)((bytes[8] & 63) | 128);
        return new(bytes.AsSpan(0, 16), bigEndian: true);
    }

    public static string Write(RecipeContent content)
    {
        DemandVersion(content.ContentFormatVersion);
        DemandCollections(content);
        DemandShape(content);
        return JsonSerializer.Serialize(content, content.ContentFormatVersion == 1 ? LegacyJson : OptionJson);
    }

    private static void DemandVersion(int version)
    {
        if (version is not (1 or 2)) throw new NotSupportedException($"Recipe content format {version} is not supported.");
    }

    private static void DemandCollections(RecipeContent c)
    {
        if (c.Groups == null || c.Translations == null || c.Steps == null || c.CookingOptions == null ||
            c.Groups.Any(g => g == null || g.Lines == null || g.Lines.Any(i => i == null)) ||
            c.CookingOptions.Any(o => o == null || o.Steps == null) ||
            c.Translations.Values.Any(t => t == null || t.Ingredients == null || t.GroupNames == null || t.Instructions == null || t.CookingOptions == null ||
                t.CookingOptions.Values.Any(o => o == null || o.Instructions == null)))
            throw new JsonException("Recipe collections and their entries cannot be null.");
    }

    private static void DemandShape(RecipeContent c)
    {
        if (c.ContentFormatVersion == 1 && (c.DefaultCookingOptionId != null || c.CookingOptions.Count != 0 ||
            c.Groups.SelectMany(g => g.Lines).Any(i => i.CookingOptionId != null) || c.Translations.Values.Any(t => t.CookingOptions.Count != 0)))
            throw new JsonException("Legacy content cannot contain cooking-option fields.");
        if (c.ContentFormatVersion == 2 && (c.PreparationMinutes != null || c.CookingMinutes != null || c.WaitingMinutes != null || c.TotalMinutes != null ||
            c.Method != "other" || c.Steps.Count != 0 || c.Translations.Values.Any(t => t.Equipment != "" || t.Instructions.Count != 0)))
            throw new JsonException("Cooking-option content cannot contain legacy timing, method, equipment, or instruction values.");
    }
}
