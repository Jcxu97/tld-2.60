using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Cooking;
using Il2CppTLD.Gear;
using LocalizationUtilities;
using MelonLoader;
using RarityRpg.Blueprints;
using RarityRpg.Core;
using RarityRpg.Difficulty;
using RarityRpg.NativeMaterials;
using RarityRpg.Toxin;
using System.Text.Json;

namespace RarityRpg.Immersion;

internal static class NativeCooking
{
    private enum Kind { Serum, Broth, Purify }
    private sealed record Dish(Kind Kind, MaterialId Element)
    {
        internal string Key => "GAMEPLAY_Rpg_" + Kind + "_" + Element;
        internal string Title(bool zh) => Kind switch
        {
            Kind.Purify => zh ? "提纯解毒药剂" : "Purified antidote",
            Kind.Broth => NameOf(Element, zh) + (zh ? "抗毒汤" : " broth"),
            _ => (zh ? "寒毒血清" : "Frostblight serum") + (Element == MaterialId.Ember ? "" : " · " + NameOf(Element, zh))
        };
        internal string Description(bool zh) => Kind switch
        {
            Kind.Purify => zh ? "已鉴定提纯壶，生肉一份和 0.25 升雪水或净水。压制寒毒 12 小时。" :
                "Requires an identified kettle, raw meat and 0.25 L of water. Suppresses frostblight for 12 hours.",
            Kind.Broth => zh ? "加入 0.25 升净水。饮用后暂时压制寒毒。" :
                "Add 0.25 L of potable water. Temporarily suppresses frostblight.",
            _ => zh ? "加入 0.25 升净水。熬好立即饮用，清除当前感染。" :
                "Add 0.25 L of potable water. Drink immediately to clear the current infection."
        };
        internal Dictionary<MaterialId, int> Cost(RpgSave s) => Kind switch
        {
            Kind.Serum => ToxinEngine.Recipe(s, Element),
            Kind.Broth => new() { [Element] = 1 },
            _ => new()
        };
        internal bool Ready(RpgSave s)
        {
            if (Kind == Kind.Purify)
                return (ToxinRuntime.HasWater() || ToxinRuntime.HasWater(LiquidQuality.NonPotable)) &&
                    Workshop.Foods(true).Any() && Workshop.InventoryItems().Any(g => !g.IsWornOut() &&
                        GearBridge.Saved(g) is { Active: true, Product: Product.Kettle });
            if (Kind == Kind.Serum && (s.ToxinLevel >= 100 || s.ToxinLevel <= 0 && ToxinEngine.Rate(s) == 0)) return false;
            return ToxinRuntime.HasWater() && RpgSaveStore.Materials.CanSpend(Cost(s));
        }
        internal bool Make(RpgSave s) => Kind switch
        {
            Kind.Serum => ToxinRuntime.Brew(s, Element),
            Kind.Broth => Workshop.Cook(s, null, Element, null),
            _ => Workshop.Purify(s)
        };
    }

    private static readonly Dictionary<Dish, RecipeData> recipes = new();
    private static IEnumerable<Dish> Menu()
    {
        for (int i = 0; i < 4; i++) yield return new(Kind.Serum, (MaterialId)i);
        for (int i = 0; i < 4; i++) yield return new(Kind.Broth, (MaterialId)i);
        yield return new(Kind.Purify, MaterialId.Ember);
    }

    internal static void Register()
    {
        var names = new Dictionary<string, Dictionary<string, string>>();
        foreach (var dish in Menu())
        {
            void Add(string key, Func<bool,string> text) => names[key] = new()
                { ["English"] = text(false), ["Simplified Chinese"] = text(true), ["Traditional Chinese"] = text(true) };
            Add(dish.Key, dish.Title);
            Add(dish.Key + "_Desc", dish.Description);
        }
        LocalizationManager.LoadJsonLocalization(JsonSerializer.Serialize(names));
    }

    internal static void Clear()
    {
        foreach (var recipe in recipes.Values)
            if (recipe != null) { UnityObject.Destroy(recipe.m_DishBlueprint); UnityObject.Destroy(recipe); }
        recipes.Clear();
    }

    private static Dish Find(RecipeData recipe)
    {
        if (recipe == null) return null;
        foreach (var (dish, data) in recipes) if (data.Pointer == recipe.Pointer) return dish;
        return null;
    }

    private static RecipeData Create(RecipeData source, Dish dish)
    {
        var data = UnityObject.Instantiate(source);
        data.name = dish.Key;
        data.m_RecipeName = data.m_RecipeShortName = new LocalizedString { m_LocalizationID = dish.Key };
        data.m_RecipeDescription = new LocalizedString { m_LocalizationID = dish.Key + "_Desc" };
        data.m_RequiredSkillLevel = 0;
        var bp = UnityObject.Instantiate(source.m_DishBlueprint);
        data.m_DishBlueprint = bp;
        bp.name = dish.Key + "_BP";
        bp.m_DurationMinutes = dish.Kind == Kind.Serum ? 15 : 10;
        return data;
    }

    [HarmonyPatch(typeof(Panel_Cooking), nameof(Panel_Cooking.RefreshFoodList))]
    private static class List
    {
        private static void Postfix(Panel_Cooking __instance)
        {
            if (RpgSaveStore.Active is not { } s || __instance.m_FoodList is not { } list) return;
            try
            {
                for (int i = list.Count - 1; i >= 0; i--) if (Find(list[i].m_Recipe) != null) list.RemoveAt(i);
                var all = RecipeBook.Instance?.AllRecipes;
                if (all == null || all.Count == 0 || __instance.m_ShowingAsRecipeBook) return;
                RecipeData source = null;
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i]?.m_DishBlueprint?.m_CraftedResultGear == null) continue;
                    source ??= all[i];
                    if (all[i].name.Contains("Soup", StringComparison.OrdinalIgnoreCase)) { source = all[i]; break; }
                }
                if (source == null) return;
                MaterialRuntime.Sync(s);
                foreach (var dish in Menu())
                {
                    if (dish.Kind == Kind.Serum && (s.Rules.Id == DifficultyId.Casual ||
                        dish.Element != MaterialId.Ember && s.Rules.Id != DifficultyId.Standard)) continue;
                    if (dish.Kind == Kind.Purify && !Workshop.InventoryItems().Any(g => GearBridge.Saved(g)?.Product == Product.Kettle)) continue;
                    if (!recipes.TryGetValue(dish, out var recipe)) recipes[dish] = recipe = Create(source, dish);
                    FieldWork.Requirements(recipe.m_DishBlueprint, dish.Cost(s));
                    list.Add(new CookableItem(recipe));
                }
                // RefreshFoodList sizes the scroll pool before this postfix runs.
                if (__instance.m_ScrollBehaviour != null)
                    __instance.m_ScrollBehaviour.RebuildItems(list.Count);
            }
            catch (Exception ex) { MelonLogger.Error("[RarityRpg] Fire: " + ex); }
        }
    }

    [HarmonyPatch(typeof(CookableItem), nameof(CookableItem.GetRecipeCookability))]
    private static class Available
    {
        private static bool Prefix(CookableItem __instance, ref CookableItem.Cookablility __result)
        {
            if (Find(__instance.m_Recipe) is not { } dish) return true;
            __result = RpgSaveStore.Active is { } s && dish.Ready(s) ?
                CookableItem.Cookablility.Cookable : CookableItem.Cookablility.MissingIngredients;
            return false;
        }
    }

    [HarmonyPatch(typeof(Panel_Cooking), nameof(Panel_Cooking.Update))]
    private static class Selected
    {
        private static void Postfix(Panel_Cooking __instance)
        {
            if (recipes.Count == 0 || RpgSaveStore.Active == null || __instance.m_FoodList == null || __instance.m_ScrollBehaviour == null) return;
            var idx = __instance.m_ScrollBehaviour.SelectedIndex;
            if (idx < 0 || idx >= __instance.m_FoodList.Count) return;
            var recipe = __instance.m_FoodList[idx]?.m_Recipe;
            var dish = Find(recipe);
            if (dish != null && __instance.m_Label_CookedItemName.text != dish.Title(Zh))
                Content.Describe(__instance, recipe);
        }
    }

    [HarmonyPatch(typeof(Panel_Cooking), nameof(Panel_Cooking.UpdateRecipeContent))]
    private static class Content
    {
        private static void Postfix(Panel_Cooking __instance, RecipeData __0) => Describe(__instance, __0);

        internal static void Describe(Panel_Cooking __instance, RecipeData __0)
        {
            if (Find(__0) is not { } dish || RpgSaveStore.Active is not { } s) return;
            __instance.m_Label_CookedItemName.text = dish.Title(Zh);
            __instance.m_Texture_CookedItem.mainTexture = MaterialRuntime.ProductIcon(dish.Kind == Kind.Broth ? Product.Meal : Product.Elixir);
            string description = dish.Description(Zh);
            if (dish.Kind != Kind.Purify)
            {
                if (dish.Kind == Kind.Serum && s.ToxinLevel <= 0 && ToxinEngine.Rate(s) == 0)
                    description = T("目前没有需要治疗的寒毒。", "You do not need serum right now.");
                else description += FieldWork.Missing(dish.Cost(s), ToxinRuntime.HasWater() ? null : T("净水", "Potable water"));
            }
            __instance.m_Label_CookedItemDesc.text = description;
            __instance.m_Label_CookedItemCookTime.text = __0.m_DishBlueprint.m_DurationMinutes + T(" 分钟", " min");
            __instance.m_Label_CookedItemCalories.text = __instance.m_Label_CookedItemHydration.text = "";
            __instance.EnableActionButton(dish.Ready(s));
        }
    }

    [HarmonyPatch(typeof(Panel_Cooking), nameof(Panel_Cooking.OnCook))]
    private static class Cook
    {
        private static bool Prefix(Panel_Cooking __instance)
        {
            return Start(__instance, __instance.GetSelectedCookableItem()?.m_Recipe);
        }
    }

    [HarmonyPatch(typeof(Panel_Cooking), nameof(Panel_Cooking.OnCookRecipe))]
    private static class Recipe
    {
        private static bool Prefix(Panel_Cooking __instance, RecipeData __0) => Start(__instance, __0);
    }

    private static bool Start(Panel_Cooking panel, RecipeData recipe)
    {
        if (Find(recipe) is not { } dish) return true;
        if (RpgSaveStore.Active is not { } s || panel.m_ShowingAsRecipeBook) return false;
        MaterialRuntime.Sync(s);
        if (panel.m_CookingPotInteractedWith == null || !dish.Ready(s) || !ToxinRuntime.NearFire())
        { GameAudioManager.PlayGUIError(); return false; }
        FieldWork.Begin(s, dish.Title(Zh), recipe.m_DishBlueprint.m_DurationMinutes,
            panel.ExitCookingInterface, () => dish.Ready(s) && dish.Make(s));
        return false;
    }
}
