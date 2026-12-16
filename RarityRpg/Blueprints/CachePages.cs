using HarmonyLib;
using Il2Cpp;
using RarityRework.Enums;
using RarityRpg.Core;
using RarityRpg.Toxin;

namespace RarityRpg.Blueprints;

[HarmonyPatch(typeof(Container), nameof(Container.ShowItemsAfterSearch))]
internal static class CachePages
{
    private static void Postfix(Container __instance)
    {
        if (RpgSaveStore.Active is not { } s || !s.Rules.StartsInfected) return;
        if (__instance.GetSafe() == null && CompassHud.Contents(__instance) < Rarities.Epic) return;
        string key = ObjectGuid.MaybeGetGuidFromGameObject(__instance.gameObject);
        if (string.IsNullOrEmpty(key) || !s.SearchedCaches.Add(key)) return;
        var page = __instance.GetSafe() != null ? MaterialId.EncryptedPage : MaterialId.RecipePage;
        RpgSaveStore.Materials.Grant(new Dictionary<MaterialId, int> { [page] = 1 });
        ToxinRuntime.Notify(T("发现：", "Found: ") + NameOf(page));
    }
}
