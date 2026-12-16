using System.Reflection;
using Il2Cpp;
using RarityRework.Enums;
using RarityRework.Managers;
using RarityRpg.Elements;

namespace RarityRpg.Core;

internal static class GearBridge
{
    private static Func<T, Rarities> Bind<T>() => typeof(RarityManager)
        .GetMethod("GetRarity", BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(T) }, null)
        .CreateDelegate<Func<T, Rarities>>();
    private static readonly Func<GearItem, Rarities> Lookup = Bind<GearItem>();
    private static readonly Func<string, Rarities> Catalog = Bind<string>();

    internal static string Key(GearItem gear, bool create = false)
    {
        if (gear == null) return null;
        string guid = ObjectGuid.MaybeGetGuidFromGameObject(gear.gameObject);
        if (string.IsNullOrEmpty(guid) && create)
        {
            ObjectGuid.MaybeAttachObjectGuidAndRegister(gear.gameObject, Guid.NewGuid().ToString());
            guid = ObjectGuid.MaybeGetGuidFromGameObject(gear.gameObject);
        }
        if (create && gear.m_ObjectGuid == null) gear.m_ObjectGuid = ObjectGuid.GetObjectGuidFromGO(gear.gameObject);
        return guid;
    }

    internal static ItemExtension Saved(GearItem gear) =>
        RpgSaveStore.Active is { } save && Key(gear) is { Length: > 0 } guid ? save.ItemExtensions.GetValueOrDefault(guid) : null;

    // In random mode RarityRework deliberately excludes food from the affix pool.
    internal static Rarities Tier(GearItem gear)
    {
        if (gear == null) return Rarities.None;
        var tier = Lookup(gear);
        return tier != Rarities.None ? tier : Catalog(gear.name.Replace("(Clone)", "").Trim());
    }

    internal static ItemExtension Read(GearItem gear, bool pickup = false)
    {
        if (gear == null || NativeMaterials.MaterialRuntime.IsMaterial(gear) || RpgSaveStore.Active is not { } s || GameManager.SaveIsBlockedDueToRestoreGame()) return null;
        var guid = Key(gear);
        ItemExtension item = string.IsNullOrEmpty(guid) ? null : s.ItemExtensions.GetValueOrDefault(guid);
        // Inspection may precede RarityRework's random roll at pickup.
        var tier = item == null || pickup && item.Product == Product.None ? Tier(gear) : item.Tier;
        if (item == null || tier != Rarities.None && tier != item.Tier)
        {
            if (tier < Rarities.Common || !gear.gameObject.scene.IsValid()) return null;
            guid = Key(gear, true);
            if (string.IsNullOrEmpty(guid)) return null;
            var rng = Random.Shared;
            item = ElementRules.Roll(tier, gear.name, rng.NextDouble() / (1 + s.PermanentDropBonus),
                rng.NextDouble(), rng.NextDouble() / (1 + s.PermanentDropBonus), rng.Next(6))
                with { MithrilCollected = item?.MithrilCollected == true };
            s.ItemExtensions[guid] = item;
        }
        if (pickup && item.Mithril && !item.MithrilCollected)
        {
            s.ItemExtensions[guid] = item = item with { MithrilCollected = true };
            RpgSaveStore.Materials.Grant(new Dictionary<MaterialId, int> { [MaterialId.Mithril] = 1 }, item.Tier);
        }
        return item;
    }

    internal static GearItem Held()
    {
        var player = GameManager.GetPlayerManagerComponent();
        return player == null ? null : player.m_ItemInHands;
    }

    internal static bool IsTea(GearItem gear) =>
        gear.name.StartsWith("GEAR_RoseHipTea", StringComparison.OrdinalIgnoreCase)
        || gear.name.StartsWith("GEAR_ReishiTea", StringComparison.OrdinalIgnoreCase);
}
