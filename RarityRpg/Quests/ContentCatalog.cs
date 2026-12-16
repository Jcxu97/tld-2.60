using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RarityRpg.Quests;

public sealed class M5CatalogData
{
    public int Version { get; set; } = 1;
    public List<MainQuestDef> MainQuests { get; set; } = new();
    public List<DlcQuestDef> DlcQuests { get; set; } = new();
    public List<SideQuestDef> SideQuests { get; set; } = new();
    public List<EasterEggDef> EasterEggs { get; set; } = new();
    public List<WorldBossDef> WorldBosses { get; set; } = new();
}

public abstract class QuestDef
{
    public string Id { get; set; } = "";
    public string TitleZh { get; set; } = "";
    public string TitleEn { get; set; } = "";
    public string NoteId { get; set; } = "";
    public string NoteTitleZh { get; set; } = "";
    public string NoteTitleEn { get; set; } = "";
    public string NoteBodyZh { get; set; } = "";
    public string NoteBodyEn { get; set; } = "";
    public string ObjectiveZh { get; set; } = "";
    public string ObjectiveEn { get; set; } = "";
    public List<string> Scenes { get; set; } = new();
    public List<string> FallbackScenes { get; set; } = new();
    public float[] Anchor { get; set; } = Array.Empty<float>();
    public float[] FallbackAnchor { get; set; } = Array.Empty<float>();
    public bool IndoorFallback { get; set; }
    public string RequireAction { get; set; } = "";
    public string RewardZh { get; set; } = "";
    public string RewardEn { get; set; } = "";
}

public sealed class MainQuestDef : QuestDef { public int Chapter { get; set; } }
public sealed class DlcQuestDef : QuestDef { public int Act { get; set; } }
public sealed class SideQuestDef : QuestDef { public string Category { get; set; } = ""; }
public sealed class EasterEggDef : QuestDef { }

public sealed class WorldBossDef
{
    public string Id { get; set; } = "";
    public bool Twin { get; set; }
    public bool Dlc { get; set; }
    public string TitleZh { get; set; } = "";
    public string TitleEn { get; set; } = "";
    public string Scene { get; set; } = "";
    public string FallbackScene { get; set; } = "";
    public float[] Anchor { get; set; } = Array.Empty<float>();
    public float[] FallbackAnchor { get; set; } = Array.Empty<float>();
    public List<string> Species { get; set; } = new();
    public List<string> FallbackSpecies { get; set; } = new();
    public float Scale { get; set; } = 1.2f;
    public float HpMultiplier { get; set; } = 3.5f;
    public float DamageMultiplier { get; set; } = 1.8f;
    public int DefaultRespawnDays { get; set; } = 10;
    public List<string> Affixes { get; set; } = new();
    public float LeashRadius { get; set; }
    public bool ImmuneStonePickup { get; set; }
    public string MinDropTier { get; set; } = "Epic";
    public string MaxDropTier { get; set; } = "Legendary";
    public int GearCount { get; set; } = 1;
    public double UnknownUpgradeChanceHigh { get; set; }
    public Dictionary<string, int> Materials { get; set; } = new();
}

public static class ContentCatalog
{
    private const string ResourceName = "RarityRpg.Resources.M5Content.json";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static M5CatalogData cached;

    public static M5CatalogData Load(Assembly assembly = null)
    {
        if (cached != null && assembly == null) return cached;
        var asm = assembly ?? typeof(ContentCatalog).Assembly;
        using var stream = asm.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Missing embedded resource: {ResourceName}");
        using var reader = new StreamReader(stream);
        var data = Parse(reader.ReadToEnd());
        if (assembly == null) cached = data;
        return data;
    }

    public static M5CatalogData Parse(string json) =>
        JsonSerializer.Deserialize<M5CatalogData>(json, JsonOptions) ?? new M5CatalogData();
}
