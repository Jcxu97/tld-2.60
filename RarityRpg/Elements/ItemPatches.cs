using HarmonyLib;
using Il2Cpp;
using RarityRework.Enums;
using RarityRework.Managers;
using RarityRpg.Core;

namespace RarityRpg.Elements;

[HarmonyPatch]
internal static class ItemPatches
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(Inventory), nameof(Inventory.AddGear))]
    private static void Added(GearItem __0)
    {
        if (__0 == null) return;
        if (__0.m_ArrowItem != null) Blueprints.ArrowSource.Remove(__0.m_ArrowItem);
        GearBridge.Read(__0, true);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(RarityManager), "GetRarity", typeof(GearItem))]
    private static void CraftedTier(GearItem __0, ref Rarities __result)
    {
        if (GearBridge.Saved(__0) is { } item && (item.Product != Product.None || __result == Rarities.None && __0.m_FoodItem != null))
            __result = item.Tier;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.EnterInspectGearMode), typeof(GearItem), typeof(Container), typeof(IceFishingHole), typeof(Harvestable), typeof(CookingPotItem))]
    private static void Inspect(GearItem __0) => GearBridge.Read(__0);

    [HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(GearItem), "get_Description")]
    private static void Description(GearItem __instance, ref string __result)
    {
        var item = GearBridge.Read(__instance);
        if (item == null || item.Element == Element.None && item.Product == Product.None) return;
        var details = ItemText.Details(item, __instance.m_FoodItem != null);
        __result = item.Product == Product.None ? details + "\n" + __result : details;
    }

    [HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(GearItem), "get_DisplayName")]
    private static void Name(GearItem __instance, ref string __result) => Decorate(__instance, ref __result);

    [HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(GearItem), "get_DisplayNameWithCondition")]
    private static void ConditionName(GearItem __instance, ref string __result) => Decorate(__instance, ref __result);

    private static void Decorate(GearItem gear, ref string text)
    {
        if (GearBridge.Saved(gear) is not { Product: not Product.None } item) return;
        text = ItemText.Name(item);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(GearItem), nameof(GearItem.GetInventoryIconTexture))]
    private static void ProductIcon(GearItem __instance, ref Texture2D __result)
    {
        if (__instance.m_ObjectGuid == null || GearBridge.Saved(__instance) is not { } item) return;
        var icon = NativeMaterials.MaterialRuntime.ProductIcon(item.Product);
        if (icon != null) __result = icon;
    }

    [HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ItemDescriptionPage), nameof(ItemDescriptionPage.UpdateGearItemDescription))]
    private static void Detail(ItemDescriptionPage __instance, GearItem __0) => ItemText.Track(__instance, GearBridge.Saved(__0));

    private static bool Compatible(GearItem a, GearItem b)
    {
        if (RpgSaveStore.Active == null) return true;
        var x = GearBridge.Read(a);
        var y = GearBridge.Read(b);
        if (x == null || y == null) return x == y;
        return x.Product == Product.None && y.Product == Product.None && x.Tier == y.Tier &&
            x.Element == y.Element && x.Purity == y.Purity && !x.Mithril && !y.Mithril;
    }

    [HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(StackableItem), nameof(StackableItem.CanStackItems))]
    private static void Stack(GearItem __0, GearItem __1, ref bool __result)
    {
        if (__result && !Compatible(__0, __1)) __result = false;
    }

    [HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(StackableItem), nameof(StackableItem.GetClosestMatchStackable))]
    private static void Match(GearItem __1, ref GearItem __result)
    {
        if (__result != null && !Compatible(__result, __1)) __result = null;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Inventory), nameof(Inventory.TryStackingItem))]
    private static bool Restore(GearItem __0, ref bool __result)
    {
        if (__0 == null || __0.m_FoodItem == null && GearBridge.Saved(__0)?.Element is not > Element.None) return true;
        __result = false;
        return false;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(GearItem), nameof(GearItem.InstantiateStackable))]
    private static void Split(GearItem __instance, GearItem __result)
    {
        if (__result == null || GearBridge.Saved(__instance) is not { } item) return;
        if (GearBridge.Key(__result, true) is { Length: > 0 } key)
            RpgSaveStore.Active.ItemExtensions[key] = item with { MithrilCollected = true };
    }
}
