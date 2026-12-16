using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using RarityRework.Enums;
using RarityRework.Managers;
using RarityRpg.Core;

namespace RarityRpg.Elements;

// RarityRework sizes its affix pool inside Roll, before the display-tier patch runs.
[HarmonyPatch]
internal static class RewardAffixes
{
    [ThreadStatic] internal static Rarities Tier;
    internal static readonly Type Catalog = typeof(RarityManager).Assembly.GetType("RarityRework.Affixes.AffixCatalog", true);
    private static MethodBase TargetMethod() => AccessTools.DeclaredMethod(Catalog, "Roll");

    private static void Prefix(GearItem __0, out Rarities __state)
    {
        __state = Tier;
        Tier = GearBridge.Saved(__0) is { Reward: true } item ? item.Tier : Rarities.None;
    }

    private static void Finalizer(Rarities __state) => Tier = __state;
}

[HarmonyPatch]
internal static class RewardTier
{
    private static MethodBase TargetMethod() => AccessTools.DeclaredMethod(RewardAffixes.Catalog, "PickTier", new[] { typeof(double) });
    private static void Postfix(ref int __result)
    {
        if (RewardAffixes.Tier >= Rarities.Rare) __result = (int)RewardAffixes.Tier;
    }
}
