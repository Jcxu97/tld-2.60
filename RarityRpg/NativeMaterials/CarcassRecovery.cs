using HarmonyLib;
using Il2Cpp;
using RarityRpg.Core;
using RarityRpg.Toxin;
using RarityRpg.Wildlife;

namespace RarityRpg.NativeMaterials;

[HarmonyPatch]
internal static class CarcassRecovery
{
    internal static string Key(BodyHarvest body, bool create)
    {
        if (body == null) return null;
        var go = body.gameObject;
        string id = ObjectGuid.MaybeGetGuidFromGameObject(go);
        if (string.IsNullOrEmpty(id) && create)
        {
            ObjectGuid.MaybeAttachObjectGuidAndRegister(go, Guid.NewGuid().ToString());
            id = ObjectGuid.MaybeGetGuidFromGameObject(go);
        }
        return string.IsNullOrEmpty(id) ? null : id;
    }

    // The native pickup is a different, independently saved object from the original animal.
    private static void Transfer(BaseAi ai, GearItem pickup)
    {
        if (ai == null || pickup == null || RpgSaveStore.Active is not { } save) return;
        var mutant = WildlifeRuntime.Find(ai);
        string prior = mutant?.CarcassKey ?? Key(ai.m_BodyHarvest, false);
        if (mutant == null && (prior == null || !save.CarcassLoot.ContainsKey(prior))) return;
        var id = GearBridge.Key(pickup, true);
        if (string.IsNullOrEmpty(id)) return;
        if (mutant != null) mutant.CarcassKey = id;
        if (prior != null && prior != id && save.CarcassLoot.Remove(prior, out var loot))
            save.CarcassLoot[id] = loot;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.SpawnCarcassPickup))]
    private static void Pickup(BaseAi __instance, GearItem __result) => Transfer(__instance, __result);

    [HarmonyPostfix, HarmonyPatch(typeof(WildlifeItem), nameof(WildlifeItem.SpawnCarcass))]
    private static void Held(WildlifeItem __instance, GearItem __result) => Transfer(__instance.m_BaseAi, __result);

    [HarmonyPrefix, HarmonyPatch(typeof(BodyHarvest), nameof(BodyHarvest.OnHarvestActionSuccess))]
    private static void Harvest(BodyHarvest __instance) => Claim(__instance);

    [HarmonyPrefix, HarmonyPatch(typeof(Panel_BodyHarvest), nameof(Panel_BodyHarvest.QuarterSuccessful))]
    private static void Quarter(Panel_BodyHarvest __instance) => Claim(__instance.m_BodyHarvest);

    [HarmonyPrefix, HarmonyPatch(typeof(Panel_BodyHarvest), nameof(Panel_BodyHarvest.HarvestSuccessful))]
    private static void Completed(Panel_BodyHarvest __instance) => Claim(__instance.m_BodyHarvest);

    private static void Claim(BodyHarvest body)
    {
        if (RpgSaveStore.Active is not { } save || save.CarcassLoot.Count == 0 ||
            Key(body, false) is not { } key || !save.CarcassLoot.Remove(key, out var loot)) return;
        RpgSaveStore.Materials.Grant(loot.Items, loot.Tier);
        ToxinRuntime.Notify(string.Join(" · ", loot.Items.Select(p => $"{NameOf(p.Key)} ×{p.Value}")));
    }
}
