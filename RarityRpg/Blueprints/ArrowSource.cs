using HarmonyLib;
using Il2Cpp;
using RarityRpg.Core;

namespace RarityRpg.Blueprints;

// Capture the bow at release. Switching equipment while the arrow travels must not change the hit.
[HarmonyPatch(typeof(ArrowItem), nameof(ArrowItem.InflictDamage))]
internal static class ArrowSource
{
    internal readonly record struct Shot(bool Arrow, Product Bow, Element Element);
    private static readonly Dictionary<int, Shot> shots = new();
    [ThreadStatic] internal static Shot Current;

    internal static void Reset() { Current = default; shots.Clear(); }
    internal static void Fire(ArrowItem arrow)
    {
        if (RpgSaveStore.Active == null) return;
        var gear = GearBridge.Held();
        var bow = Equipment.Active(gear);
        var arrowItem = GearBridge.Saved(arrow.m_GearItem);
        var element = arrowItem?.Element == Element.Ember ? Element.Ember :
            GearBridge.Saved(gear) is { Unidentified: false } item ? item.Element : Element.None;
        shots[arrow.GetInstanceID()] = new(true, bow?.Product ?? Product.None, element);
    }
    internal static void Remove(ArrowItem arrow) => shots.Remove(arrow.GetInstanceID());
    internal static Shot Source(ArrowItem arrow) => shots.GetValueOrDefault(arrow.GetInstanceID(), new Shot(true, Product.None, Element.None));

    private static void Prefix(ArrowItem __instance, out Shot __state)
    {
        __state = Current;
        Current = Source(__instance);
    }
    private static void Finalizer(Shot __state) => Current = __state;
}

[HarmonyPatch]
internal static class ArrowPatches
{
    [HarmonyPrefix, HarmonyPatch(typeof(ArrowItem), nameof(ArrowItem.Fire))]
    private static void Shot(ArrowItem __instance) => ArrowSource.Fire(__instance);

    [HarmonyPrefix, HarmonyPatch(typeof(ArrowItem), nameof(ArrowItem.Reset))]
    private static void Clear(ArrowItem __instance) => ArrowSource.Remove(__instance);

    [HarmonyPrefix, HarmonyPatch(typeof(GearItem), nameof(GearItem.Degrade))]
    private static void Wear(GearItem __instance, ref float __0)
    {
        if (__0 <= 0 || RpgSaveStore.Active == null) return;
        if (__instance.m_ArrowItem != null)
            __0 *= EquipmentRules.ArrowWear(ArrowSource.Source(__instance.m_ArrowItem).Bow);
        else if (__instance.m_ClothingItem != null)
            __0 *= EquipmentRules.Wear(Equipment.Active(__instance)?.Product ?? Product.None);
    }
}
