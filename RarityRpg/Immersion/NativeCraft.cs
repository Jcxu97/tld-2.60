using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Gear;
using RarityRework.Enums;
using RarityRpg.Blueprints;
using RarityRpg.Core;
using RarityRpg.Elements;
using RarityRpg.NativeMaterials;
using RarityRpg.Toxin;
using MelonLoader;

namespace RarityRpg.Immersion;

// Keep temporary entries on the open panel. Never put our slot-specific recipes in the global blueprint save.
internal static class NativeCraft
{
    private sealed record Entry(Blueprint Recipe, BlueprintData Data, bool Study)
    {
        internal string Title => (Study ? T("研读 · ", "Study: ") : "") + ItemText.Name(Recipe.Product) + " · " + ItemText.Tier(Recipe.Tier);
    }

    private static readonly Dictionary<IntPtr, Entry> entries = new();
    private static Entry Find(BlueprintData data) => data == null ? null : entries.GetValueOrDefault(data.Pointer);

    internal static void Clear()
    {
        foreach (var entry in entries.Values) if (entry.Data != null) UnityObject.Destroy(entry.Data);
        entries.Clear();
    }

    private static bool Can(RpgSave s, Entry entry, Station station)
    {
        if (entry.Study) return !s.UnlockedBlueprints.Contains(entry.Recipe.Id)
            && (RpgSaveStore.Materials.Count(MaterialId.RecipePage) > 0 || RpgSaveStore.Materials.Count(MaterialId.EncryptedPage) > 0);
        return BlueprintBook.Check(s, entry.Recipe, station, Workshop.NativeCount(entry.Recipe)) == CraftIssue.None;
    }

    private static Entry Make(RpgSave s, Blueprint recipe, BlueprintData source, bool study)
    {
        var gear = FieldWork.Gear(Workshop.Carrier(recipe.Product));
        if (gear == null) return null;
        var data = UnityObject.Instantiate(source);
        try
        {
            data.name = "RarityRpg." + recipe.Id;
            data.m_CraftedResultGear = gear;
            data.m_CraftingIcon = gear.m_GearItemData.m_CoverFlowMainTexture;
            data.m_CraftedResultCount = 1;
            data.m_DurationMinutes = study ? 10 : recipe.Hidden ? 90 : 45;
            data.m_RequiredCraftingLocation = study ? CraftingLocation.Anywhere : CraftingLocation.Workbench;
            data.m_RequiresLitFire = data.m_AppearsInStoryOnly = data.m_Locked = false;
            if (study)
            {
                var page = RpgSaveStore.Materials.Count(MaterialId.RecipePage) > 0 ? MaterialId.RecipePage : MaterialId.EncryptedPage;
                FieldWork.Requirements(data, new() { [page] = 1 });
            }
            else FieldWork.Requirements(data, recipe.Cost(s.Rules),
                recipe.Native == null ? null : FieldWork.Gear(recipe.Native), recipe.NativeCount(s.Rules));
            return entries[data.Pointer] = new(recipe, data, study);
        }
        catch { UnityObject.Destroy(data); throw; }
    }

    [HarmonyPatch(typeof(Panel_Crafting), nameof(Panel_Crafting.ApplyFilter))]
    private static class Filter
    {
        private static void Prefix(Panel_Crafting __instance)
        {
            if (RpgSaveStore.Active is not { } s || __instance.m_Blueprints is not { } list) return;
            try
            {
                for (int i = list.Count - 1; i >= 0; i--) if (Find(list[i]) != null) list.RemoveAt(i);
                var all = BlueprintManager.Instance.m_AllBlueprints;
                BlueprintData source = null;
                for (int i = 0; i < all.Count; i++)
                    if (all[i]?.m_CraftedResultGear?.name.Contains("Snare") == true) { source = all[i]; break; }
                if (source == null) return;
                MaterialRuntime.Sync(s);
                Workshop.CheckReveal(s);
                foreach (var recipe in BlueprintBook.All)
                {
                    bool study = !s.UnlockedBlueprints.Contains(recipe.Id);
                    if (study && (recipe.Tier != Rarities.Legendary ||
                        RpgSaveStore.Materials.Count(MaterialId.RecipePage) + RpgSaveStore.Materials.Count(MaterialId.EncryptedPage) == 0)) continue;
                    var entry = entries.Values.FirstOrDefault(e => e.Recipe == recipe && e.Study == study);
                    entry ??= Make(s, recipe, source, study);
                    if (entry == null) continue;
                    if (study)
                    {
                        var page = RpgSaveStore.Materials.Count(MaterialId.RecipePage) > 0 ? MaterialId.RecipePage : MaterialId.EncryptedPage;
                        entry.Data.m_RequiredGear[0].m_Item = MaterialRuntime.Prefab(page);
                    }
                    else entry.Data.m_RequiredCraftingLocation = __instance.GetCurrentCraftingLocation() == CraftingLocation.Forge
                        ? CraftingLocation.Forge : CraftingLocation.Workbench;
                    list.Add(entry.Data);
                }
            }
            catch (Exception ex) { MelonLogger.Error("[RarityRpg] Workbench: " + ex); }
        }
    }

    [HarmonyPatch(typeof(BlueprintData), nameof(BlueprintData.GetDisplayedNameWithCount))]
    private static class Caption
    {
        private static void Postfix(BlueprintData __instance, ref string __result)
        {
            if (Find(__instance) is { } e) __result = e.Title;
        }
    }

    [HarmonyPatch(typeof(Panel_Crafting), nameof(Panel_Crafting.CanCraftBlueprint))]
    private static class Available
    {
        private static bool Prefix(BlueprintData __0, ref bool __result)
        {
            if (Find(__0) is not { } e) return true;
            __result = RpgSaveStore.Active is { } s && Can(s, e, CurrentStation());
            return false;
        }
    }

    [HarmonyPatch(typeof(Panel_Crafting), nameof(Panel_Crafting.CanCraftSelectedBlueprint))]
    private static class Selected
    {
        private static bool Prefix(Panel_Crafting __instance, ref bool __result)
        {
            if (Find(__instance.SelectedBPI) is not { } e) return true;
            __result = RpgSaveStore.Active is { } s && Can(s, e, CurrentStation());
            return false;
        }
    }

    private static Station place;
    private static int frame = -1;
    private static Station CurrentStation()
    {
        if (frame != Time.frameCount) { place = Workshop.Location(); frame = Time.frameCount; }
        return place;
    }

    [HarmonyPatch(typeof(Panel_Crafting), nameof(Panel_Crafting.RefreshSelectedBlueprint))]
    private static class Details
    {
        private static void Postfix(Panel_Crafting __instance)
        {
            if (Find(__instance.SelectedBPI) is not { } e || RpgSaveStore.Active is not { } s) return;
            __instance.m_SelectedName.text = e.Title;
            __instance.m_SelectedImage.mainTexture = MaterialRuntime.ProductIcon(e.Recipe.Product);
            __instance.m_SelectedDescription.text = e.Study ? T("消耗一张残页，解锁这张图纸。", "Study one page to learn this pattern.") :
                e.Recipe.Hidden && s.Rules.StartsInfected ? T("极光夜，在通电的工作台或锻炉制作。检查成品以鉴定。", "Craft during an aurora at a powered bench or forge. Examine to identify.") :
                T("在工作台或锻炉制作。", "Craft at a workbench or forge.");
            if (!e.Study)
            {
                var recipe = e.Recipe;
                int missing = recipe.NativeCount(s.Rules) - Workshop.NativeCount(recipe);
                string extra = missing > 0 ? $"{FieldWork.Gear(recipe.Native).DisplayName} ×{missing}" : null;
                __instance.m_SelectedDescription.text += FieldWork.Missing(recipe.Cost(s.Rules), extra);
            }
        }
    }

    [HarmonyPatch(typeof(Panel_Crafting), nameof(Panel_Crafting.OnBeginCrafting))]
    private static class Begin
    {
        private static bool Prefix(Panel_Crafting __instance)
        {
            if (Find(__instance.SelectedBPI) is not { } e) return true;
            if (RpgSaveStore.Active is not { } s) return false;
            MaterialRuntime.Sync(s);
            if (!Can(s, e, Workshop.Location())) { GameAudioManager.PlayGUIError(); return false; }
            FieldWork.Begin(s, e.Title, e.Data.m_DurationMinutes, __instance.OnBackButton, () =>
                e.Study ? BlueprintBook.Study(s, e.Recipe) : Workshop.Craft(s, e.Recipe) == CraftIssue.None);
            return false;
        }
    }
}
