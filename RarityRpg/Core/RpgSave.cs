using System.Text.Json;
using System.Text.Json.Serialization;
using RarityRework.Enums;
using RarityRpg.Difficulty;
using RarityRpg.Wildlife;
using RarityRpg.Quests;

namespace RarityRpg.Core;

public enum Infection { Healthy, Primary, Resistant, Secondary }
public enum Element { None, Ember, Verdant, Frost, Mithril }
public enum MaterialId
{
    Ember, Verdant, Frost, Mithril, SpiritFur, LuminousAntler, VitalGland, PrismFang,
    FuryTendon, AuroraPelt, MoltenHeart, FrostBone, HeavyHide, UnformedCore, EncryptedPage, RecipePage
}

public sealed record ItemExtension(Rarities Tier, Element Element, int Purity, bool Unidentified, string[] Affixes)
{
    public Product Product { get; init; }
    public bool Reward { get; init; }
    public bool Mithril { get; init; }
    public bool MithrilCollected { get; init; }
    public Element Secondary { get; init; }
    [JsonIgnore] public bool Artifact => Tier == Rarities.Unknown && Product is > Product.None and < Product.Meal;
    [JsonIgnore] public bool Active => !Unidentified && Product != Product.None;
}

public enum Product
{
    None, Boots, Charm, Cloak, CompositeBow, Gauntlets, ResonanceBow, WinterCoat, Compass, Kettle,
    Meal, Elixir, Hatchet, Knife, Firestriker
}

public sealed class RpgSave
{
    [JsonInclude] public DifficultyId? DifficultyId { get; internal set; }
    public double ToxinLevel { get; set; }
    public double ToxinPausedUntilHours { get; set; }
    public Infection ToxinStage { get; set; }
    public double NextRelapseHours { get; set; }
    public double LastHours { get; set; }
    public double NextCoughHours { get; set; }
    public HashSet<string> SearchedCaches { get; set; } = new();
    public HashSet<string> UnlockedBlueprints { get; set; } = new();
    public Dictionary<string, ItemExtension> ItemExtensions { get; set; } = new();
    public Dictionary<string, double> ArtifactCooldowns { get; set; } = new();
    // Native stacks are serialized by the game, including those left in a container or on the ground.
    // Only units that have not entered the native inventory belong in ModData.
    [JsonPropertyName("MaterialInventory")] public Dictionary<MaterialId, int> Undelivered { get; set; } = new();
    [JsonPropertyName("MaterialGrades")] public Dictionary<MaterialId, Dictionary<Rarities, int>> UndeliveredGrades { get; set; } = new();
    [JsonIgnore] internal IMaterialBag Bag { get; set; }
    [JsonIgnore] public Dictionary<MaterialId, int> MaterialInventory => Bag?.Counts ?? Undelivered;
    [JsonIgnore] public Dictionary<MaterialId, Dictionary<Rarities, int>> MaterialGrades => Bag?.Grades ?? UndeliveredGrades;
    public Dictionary<string, CarcassMaterials> CarcassLoot { get; set; } = new();
    [JsonIgnore] public bool WearingCharm { get; set; }
    public Dictionary<string, Mutation> Wildlife { get; set; } = new();
    public QuestProgress QuestProgress { get; set; } = new();
    public HashSet<string> CollectedNotes { get; set; } = new();
    public string TrackedQuestId { get; set; } = "";
    public Dictionary<string, WorldBossTimer> WorldBossTimers { get; set; } = new();
    public HashSet<string> CompletedEggs { get; set; } = new();
    public List<ItemExtension> PendingGear { get; set; } = new();
    public int ForgingBlessings { get; set; }
    public float PermanentColdBonus { get; set; }
    public double PermanentDropBonus { get; set; }
    public double PermanentPromotionBonus { get; set; }

    [JsonIgnore] public DifficultyRules Rules => DifficultyCatalog.Get(DifficultyId!.Value);

    public bool Choose(DifficultyId id, double hours)
    {
        if (DifficultyId.HasValue || !Enum.IsDefined(id)) return false;
        DifficultyId = id;
        LastHours = hours;
        ToxinStage = Rules.StartsInfected ? Infection.Primary : Infection.Healthy;
        return true;
    }

    public string ToJson() => JsonSerializer.Serialize(this);

    public static RpgSave FromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return new();
        var save = JsonSerializer.Deserialize<RpgSave>(json);
        if (save?.DifficultyId is not { } id || !Enum.IsDefined(id) || !Enum.IsDefined(save.ToxinStage)
            || save.ToxinLevel is < 0 or > 100 || save.UnlockedBlueprints == null || save.ArtifactCooldowns == null
            || save.ItemExtensions == null || save.MaterialInventory == null || save.Wildlife == null
            || save.SearchedCaches == null || save.MaterialGrades == null)
            throw new JsonException("Invalid RarityRpg save");
        save.QuestProgress ??= new();
        save.CollectedNotes ??= new();
        save.TrackedQuestId ??= "";
        save.WorldBossTimers ??= new();
        save.CompletedEggs ??= new();
        save.PendingGear ??= new();
        Blueprints.BlueprintBook.Restore(save);
        return save;
    }
}
