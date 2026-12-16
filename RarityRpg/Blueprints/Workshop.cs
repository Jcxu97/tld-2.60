using Il2Cpp;
using Il2CppTLD.Electrostatic;
using MelonLoader;
using RarityRework.Enums;
using RarityRpg.Core;
using RarityRpg.Elements;
using RarityRpg.Toxin;

namespace RarityRpg.Blueprints;

internal static class Workshop
{
    internal static void CheckReveal(RpgSave s)
    {
        if (!BlueprintBook.All.Any(b => b.Hidden && !s.UnlockedBlueprints.Contains(b.Id))) return;
        var clock = GameManager.GetTimeOfDayComponent();
        var aurora = GameManager.GetAuroraManager();
        if (clock == null || !clock.IsNight() || aurora == null || !aurora.AuroraIsActive() || !ElectrostaticForce.IsActive) return;
        var station = Location();
        if (station.Live) BlueprintBook.Reveal(s, station);
    }

    internal static Station Location()
    {
        var player = GameManager.GetPlayerTransform();
        var clock = GameManager.GetTimeOfDayComponent();
        var aurora = GameManager.GetAuroraManager();
        if (player == null || clock == null) return default;
        bool Near(Behaviour b) => b != null && b.isActiveAndEnabled && (b.transform.position - player.position).sqrMagnitude <= 9;
        bool station = UnityObject.FindObjectsOfType<WorkBench>().Any(b => Near(b)) ||
            UnityObject.FindObjectsOfType<Forge>().Any(b => Near(b));
        // WorkBench and Forge have no independent switch. The game's electrical network is scene-wide.
        return new(station, clock.IsNight() && aurora != null && aurora.AuroraIsActive(), ElectrostaticForce.IsActive,
            GameManager.IsActiveScene("AFHangar"));
    }

    internal static IEnumerable<GearItem> InventoryItems()
    {
        var inv = GameManager.GetInventoryComponent();
        if (inv == null || inv.m_Items == null) yield break;
        var list = inv.m_Items;
        for (int i = 0; i < list.Count; i++)
        {
            var gear = list[i]?.m_GearItem;
            if (gear != null) yield return gear;
        }
    }

    internal static IEnumerable<GearItem> Foods(bool rawOnly = false) =>
        InventoryItems().Where(g => g.m_FoodItem != null && g.m_FoodItem.m_CaloriesRemaining > 0 &&
            !g.IsWornOut() && g.m_MissionObject == null && (!rawOnly || g.m_FoodItem.m_IsRawMeat) &&
            GearBridge.Saved(g)?.Product is null or Product.None);

    private static int Units(GearItem g) => g.m_StackableItem == null ? 1 : g.m_StackableItem.m_Units;
    private static IEnumerable<GearItem> Parts(string name) => InventoryItems().Where(g =>
        g.name.Replace("(Clone)", "").Trim() == name && !NativeMaterials.MaterialRuntime.IsMaterial(g) && !g.IsWornOut() && g.m_MissionObject == null);

    internal static int NativeCount(Blueprint b) => b.Native == null ? 0 : Parts(b.Native).Sum(Units);

    internal static string Carrier(Product p) => p switch
    {
        Product.Boots => "GEAR_DeerSkinBoots", Product.Charm => "GEAR_EarMuffs",
        Product.Cloak => "GEAR_WolfSkinCape", Product.Gauntlets => "GEAR_Gauntlets",
        Product.CompositeBow or Product.ResonanceBow => "GEAR_Bow", Product.WinterCoat => "GEAR_DownParka",
        Product.Compass => "GEAR_EarMuffs", Product.Kettle => "GEAR_CookingPot",
        Product.Meal => "GEAR_GranolaBar", Product.Elixir => "GEAR_Soda",
        Product.Knife => "GEAR_Knife", Product.Hatchet => "GEAR_Hatchet", Product.Firestriker => "GEAR_Firestriker",
        _ => throw new ArgumentOutOfRangeException(nameof(p))
    };

    // Stage a separate native item before charging ingredients. A failed prefab load consumes nothing.
    private static string Produce(RpgSave s, ItemExtension item, Func<Inventory, bool> consume)
    {
        var inv = GameManager.GetInventoryComponent();
        if (inv == null || RpgSaveStore.Active != s) return null;
        GearItem gear = null;
        string guid = null;
        bool committed = false;
        try
        {
            gear = GearItem.InstantiateGearItem(Carrier(item.Product));
            if (gear == null || string.IsNullOrEmpty(guid = GearBridge.Key(gear, true))) return null;
            if (item.Product is Product.Meal or Product.Elixir && gear.m_FoodItem == null) return null;
            gear.SetNormalizedHP(1f, false);
            s.ItemExtensions[guid] = item;
            NativeMaterials.FieldModels.Bind(gear, item.Product.ToString());
            inv.AddGear(gear, false);
            if (!gear.m_InPlayerInventory || !consume(inv)) return null;
            committed = true;
            return guid;
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"[RarityRpg] Could not create {item.Product}: {ex.Message}");
            return null;
        }
        finally
        {
            if (!committed)
            {
                if (!string.IsNullOrEmpty(guid)) s.ItemExtensions.Remove(guid);
                if (gear != null)
                {
                    if (gear.m_InPlayerInventory) inv.DestroyGear(gear);
                    else GearManager.DestroyGearObject(gear);
                }
            }
        }
    }

    internal static void DeliverRewards(RpgSave s)
    {
        Quests.QuestRewards.Deliver(s, item =>
        {
            if (Produce(s, item, _ => true) == null) return false;
            ToxinRuntime.Notify(T("战利品：", "Loot: ") + ItemText.Tier(item.Tier) + " · " + ItemText.Name(item));
            return true;
        });
    }

    internal static CraftIssue Craft(RpgSave s, Blueprint b)
    {
        Station place = Location();
        BlueprintBook.Reveal(s, place);
        return BlueprintBook.Craft(s, b, place, NativeCount(b), Random.Shared, item =>
            Produce(s, item, inv =>
            {
                int left = b.NativeCount(s.Rules);
                if (left == 0) return true;
                var parts = Parts(b.Native).ToArray();
                if (parts.Sum(Units) < left) return false;
                foreach (var gear in parts)
                {
                    int take = Math.Min(left, Units(gear));
                    inv.RemoveUnits(gear, take);
                    if ((left -= take) == 0) break;
                }
                return left == 0;
            }));
    }

    internal static bool Cook(RpgSave s, GearItem food, MaterialId first, MaterialId? second)
    {
        if (food == null && !ToxinRuntime.HasWater() || food != null && !Foods().Any(g => g == food)) return false;
        return ElementRules.Cook(s, ToxinRuntime.NearFire(), GearBridge.Read(food), first, second, item =>
            Produce(s, item, inv =>
            {
                if (food == null) return ToxinRuntime.UseWater(LiquidQuality.Potable);
                if (!food.m_InPlayerInventory) return false;
                inv.RemoveUnits(food, 1);
                return true;
            }));
    }

    internal static bool Purify(RpgSave s)
    {
        var meat = Foods(true).FirstOrDefault();
        var quality = ToxinRuntime.HasWater(LiquidQuality.NonPotable) ? LiquidQuality.NonPotable : LiquidQuality.Potable;
        bool kettle = InventoryItems().Any(g => !g.IsWornOut() && GearBridge.Saved(g) is { Active: true, Product: Product.Kettle });
        return ElementRules.Purify(s, ToxinRuntime.NearFire(), kettle, meat != null, ToxinRuntime.HasWater(quality), item =>
            Produce(s, item, inv =>
            {
                if (meat == null || !meat.m_InPlayerInventory || !ToxinRuntime.UseWater(quality)) return false;
                inv.RemoveUnits(meat, 1);
                return true;
            }));
    }

    internal static bool Identify(RpgSave s, GearItem gear)
    {
        if (gear == null || !gear.m_InPlayerInventory || GearBridge.Key(gear) is not { Length: > 0 } key) return false;
        if (!BlueprintBook.Identify(s, key)) return false;
        Equipment.Refresh(s);
        ToxinRuntime.Notify(T("鉴定成功：", "Identified: ") + ItemText.Name(s.ItemExtensions[key]));
        return true;
    }

    internal static void Unlock(RpgSave s, string id)
    {
        if (RpgSaveStore.Active != s) return;
        var recipe = BlueprintBook.All.FirstOrDefault(b => b.Id == id);
        string title = recipe == null ? T("加密配方线索", "Encrypted clues") : ItemText.Name(recipe.Product) + " · " + ItemText.Tier(recipe.Tier);
        ToxinRuntime.Notify(T("解锁蓝图：", "Blueprint unlocked: ") + title);
    }

    internal static void Crafted(RpgSave s, Creation e)
    {
        bool promoted = e.Item.Artifact && e.Item.Affixes.Length > 0;
        ToxinRuntime.Notify((promoted ? T("元素过载变异！", "Elemental overload! ") : T("制作完成：", "Crafted: ")) + ItemText.Name(e.Item));
        Equipment.Refresh(s);
    }
}
