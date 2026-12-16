using RarityRework.Enums;
using RarityRpg.Core;
using RarityRpg.Difficulty;
using static RarityRpg.Core.MaterialId;
using static RarityRework.Enums.Rarities;

namespace RarityRpg.Blueprints;

public readonly record struct Station(bool Nearby, bool AuroraNight, bool Powered, bool Hangar = false)
{
    public bool Live => Nearby && AuroraNight && Powered;
}
public enum CraftIssue { None, Locked, Station, Aurora, Power, Materials, Inventory }

public sealed record Blueprint(Product Product, Rarities Tier, MaterialId? Discovery, string Native,
    params (MaterialId Id, int Count)[] Parts)
{
    public string Id => $"{Product}.{Tier}";
    public bool Hidden => Tier == Unknown;
    public int NativeCount(DifficultyRules rules) => Native == null ? 0 : rules.Ingredients(1);
    public Dictionary<MaterialId, int> Cost(DifficultyRules rules) =>
        Parts.ToDictionary(p => p.Id, p => rules.Ingredients(p.Count));
}

public static class BlueprintBook
{
    public const string Cipher = "Encrypted.Clues";
    public static readonly Blueprint[] All =
    {
        new(Product.Boots, Uncommon, SpiritFur, "GEAR_LeatherHideDried", (LuminousAntler, 1), (SpiritFur, 2)),
        new(Product.Boots, Rare, LuminousAntler, "GEAR_LeatherHideDried", (LuminousAntler, 2), (SpiritFur, 3)),
        new(Product.Charm, Rare, VitalGland, "GEAR_ScrapMetal", (VitalGland, 1), (Verdant, 2)),
        new(Product.Charm, Epic, VitalGland, "GEAR_ScrapMetal", (VitalGland, 2), (Verdant, 3)),
        new(Product.Cloak, Epic, AuroraPelt, null, (AuroraPelt, 1), (PrismFang, 2), (Frost, 1)),
        new(Product.CompositeBow, Epic, FuryTendon, "GEAR_MapleSaplingDried", (FuryTendon, 2), (MoltenHeart, 1)),
        new(Product.Cloak, Legendary, null, null, (AuroraPelt, 2), (PrismFang, 3), (Frost, 3)),
        new(Product.CompositeBow, Legendary, null, "GEAR_MapleSaplingDried", (FuryTendon, 3), (MoltenHeart, 2)),
        new(Product.Gauntlets, Legendary, null, null, (FrostBone, 2), (HeavyHide, 2), (Frost, 3)),
        new(Product.ResonanceBow, Unknown, null, null, (UnformedCore, 1), (MoltenHeart, 2), (PrismFang, 3), (Mithril, 1)),
        new(Product.WinterCoat, Unknown, null, null, (UnformedCore, 1), (HeavyHide, 2), (AuroraPelt, 2), (Mithril, 1)),
        new(Product.Compass, Unknown, null, null, (UnformedCore, 1), (LuminousAntler, 2), (Frost, 3), (Mithril, 1)),
        new(Product.Kettle, Unknown, null, null, (UnformedCore, 1), (VitalGland, 2), (Ember, 3), (Mithril, 1))
    };

    internal static void Unlock(RpgSave s, string id)
    {
        if (s.UnlockedBlueprints.Add(id)) RpgEvents.Unlocked(s, id);
    }

    public static void Discover(RpgSave s, MaterialId material)
    {
        foreach (var b in All)
            if (b.Discovery == material) Unlock(s, b.Id);
    }

    internal static void Restore(RpgSave s)
    {
        foreach (var b in All)
            if (b.Discovery is { } id && s.MaterialInventory.GetValueOrDefault(id) > 0)
                s.UnlockedBlueprints.Add(b.Id);
        Reveal(s, default);
    }

    public static bool Study(RpgSave s, Blueprint b)
    {
        if (b.Tier != Legendary || s.UnlockedBlueprints.Contains(b.Id)) return false;
        var bank = new MaterialBank(s);
        var page = bank.Count(RecipePage) > 0 ? RecipePage : EncryptedPage;
        if (!bank.TrySpend(new Dictionary<MaterialId, int> { [page] = 1 })) return false;
        Unlock(s, b.Id);
        if (page == EncryptedPage) Unlock(s, Cipher);
        return true;
    }

    public static bool Decipher(RpgSave s)
    {
        if (s.UnlockedBlueprints.Contains(Cipher) ||
            !new MaterialBank(s).TrySpend(new Dictionary<MaterialId, int> { [EncryptedPage] = 1 })) return false;
        Unlock(s, Cipher);
        return true;
    }

    public static void Reveal(RpgSave s, Station station)
    {
        var bank = new MaterialBank(s);
        foreach (var b in All)
            if (b.Hidden && !s.UnlockedBlueprints.Contains(b.Id) && (station.Live || bank.CanSpend(b.Cost(s.Rules))))
                Unlock(s, b.Id);
    }

    public static CraftIssue Check(RpgSave s, Blueprint b, Station station, int native)
    {
        if (!s.UnlockedBlueprints.Contains(b.Id)) return CraftIssue.Locked;
        if (!station.Nearby) return CraftIssue.Station;
        if (b.Hidden && !s.Rules.CanForgeArtifact(station.AuroraNight, station.Powered))
            return station.AuroraNight ? CraftIssue.Power : CraftIssue.Aurora;
        return native >= b.NativeCount(s.Rules) && new MaterialBank(s).CanSpend(b.Cost(s.Rules))
            ? CraftIssue.None : CraftIssue.Materials;
    }

    public static ItemExtension Result(Blueprint b, DifficultyRules rules, double roll, int affix)
    {
        bool promote = b.Tier is >= Legendary and < Unknown && roll < rules.PromotionChance;
        var product = !promote ? b.Product : b.Product switch
        {
            Product.CompositeBow => Product.ResonanceBow, Product.Cloak => Product.WinterCoat,
            Product.Charm => Product.Compass, _ => b.Product
        };
        var tier = promote ? Unknown : b.Tier;
        var element = product switch
        {
            Product.Boots or Product.Charm => Element.Verdant,
            Product.CompositeBow or Product.ResonanceBow or Product.Kettle => Element.Ember,
            _ => Element.Frost
        };
        string[] affixes = promote ? new[] { (affix % 3) switch { 0 => "zephyr", 1 => "bastion", _ => "hearth" } } : Array.Empty<string>();
        return new(tier, element, Math.Min(5, (int)tier), tier == Unknown, affixes) { Product = product };
    }

    public static CraftIssue Craft(RpgSave s, Blueprint b, Station station, int native, Random random,
        Func<ItemExtension, string> produce)
    {
        var issue = Check(s, b, station, native);
        if (issue != CraftIssue.None) return issue;
        bool blessed = s.ForgingBlessings > 0 && b.Tier == Legendary;
        double roll = blessed ? 0 : random.NextDouble();
        if (b.Tier == Legendary && station.Hangar && station.Live && s.QuestProgress.Completed.Contains("main_ch7_airfield"))
            roll = Math.Min(roll, random.NextDouble());
        var item = Result(b, s.Rules, roll - s.PermanentPromotionBonus, random.Next(3));
        string guid = null;
        if (!new MaterialBank(s).TrySpend(b.Cost(s.Rules), () => !string.IsNullOrEmpty(guid = produce(item))))
            return CraftIssue.Inventory;
        s.ItemExtensions[guid] = item;
        if (blessed) s.ForgingBlessings--;
        if (item.Artifact && (!s.Rules.AuroraForge || station.AuroraNight)) s.QuestProgress.Forged.Add(guid);
        RpgEvents.Crafted(s, new(guid, item, b.Id));
        return CraftIssue.None;
    }

    public static bool Identify(RpgSave s, string guid)
    {
        if (!s.ItemExtensions.TryGetValue(guid, out var item) || !item.Artifact || !item.Unidentified) return false;
        s.ItemExtensions[guid] = item = item with { Unidentified = false };
        RpgEvents.Identified(s, new(guid, item, $"{item.Product}.{item.Tier}"));
        return true;
    }
}
