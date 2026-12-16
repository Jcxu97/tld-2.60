using HarmonyLib;
using Il2Cpp;
using RarityRpg.Core;
using RarityRpg.Toxin;

namespace RarityRpg.Blueprints;

internal static class Equipment
{
    private static readonly HashSet<Product> worn = new();
    private static readonly HashSet<string> affixes = new();
    private static float nextCheck;
    private static bool scanned;
    private static PlayerMovement quietOwner;
    private static float originalNoise;

    // AI reads the crouched range field directly. The public getter has no native callers in 2.61.
    private static void QuietSteps(PlayerMovement movement)
    {
        if (quietOwner == movement) return;
        if (quietOwner != null) quietOwner.m_FootStepRangeScaleWhenCrouched = originalNoise;
        quietOwner = movement;
        if (movement == null) return;
        originalNoise = movement.m_FootStepRangeScaleWhenCrouched;
        movement.m_FootStepRangeScaleWhenCrouched = originalNoise * EquipmentRules.Noise(true, true);
    }

    internal static float Armor => EquipmentRules.Protection(Has(Product.Cloak), Has(Product.Gauntlets), Affix("bastion"));
    internal static bool Has(Product p) => worn.Contains(p);
    internal static bool Affix(string id) => affixes.Contains(id) || Active(GearBridge.Held())?.Affixes.Contains(id) == true;

    internal static ItemExtension Active(GearItem gear)
    {
        if (gear == null || gear.IsWornOut()) return null;
        var item = GearBridge.Saved(gear);
        return item?.Active == true ? item : null;
    }

    internal static void Reset()
    {
        if (RpgSaveStore.Active is { } save) save.WearingCharm = false;
        worn.Clear();
        affixes.Clear();
        nextCheck = 0;
        scanned = false;
        QuietSteps(null);
        ArrowSource.Reset();
        CompassHud.Reset();
    }

    internal static void Tick(RpgSave s)
    {
        if (Time.unscaledTime >= nextCheck)
        {
            nextCheck = Time.unscaledTime + .5f;
            Refresh(s);
            Workshop.CheckReveal(s);
        }
        if (Has(Product.Compass)) CompassHud.Scan();
    }

    internal static void Refresh(RpgSave s)
    {
        worn.Clear();
        affixes.Clear();
        var inventory = GameManager.GetInventoryComponent();
        if (inventory == null || inventory.m_Items == null) { s.WearingCharm = false; QuietSteps(null); return; }
        foreach (var g in Workshop.InventoryItems())
        {
            if (!scanned) GearBridge.Read(g, true);
            if (g.m_ClothingItem == null || !g.m_ClothingItem.IsWearing() || Active(g) is not { } item) continue;
            worn.Add(item.Product);
            foreach (string id in item.Affixes) affixes.Add(id);
        }
        scanned = true;
        s.WearingCharm = Has(Product.Charm);
        QuietSteps(Has(Product.Boots) ? GameManager.GetPlayerMovementComponent() : null);
    }

    internal static bool Rescue(Condition condition)
    {
        if (condition == null || RpgSaveStore.Active is not { } s || GameManager.SaveIsBlockedDueToRestoreGame()) return false;
        var clock = GameManager.GetTimeOfDayComponent();
        if (clock == null) return false;
        Refresh(s);
        double now = clock.GetHoursPlayedNotPaused();
        if (!EquipmentRules.TryShield(s, Has(Product.WinterCoat), now, condition.GetAdjustedMaxHP(), out var hp)) return false;
        condition.m_CurrentHP = hp;
        ToxinRuntime.Notify(T("噬寒行者抵挡了致命伤害。免死冷却 7 天。", "Frostwalker saved you. Shield recharges in 7 days."));
        return true;
    }
}

[HarmonyPatch]
internal static class ClothingEffects
{
    private static Product Worn(ClothingItem clothing) =>
        RpgSaveStore.Active != null && clothing != null && clothing.IsWearing()
            ? Equipment.Active(clothing.GetComponent<GearItem>())?.Product ?? Product.None : Product.None;

    [HarmonyPostfix, HarmonyPatch(typeof(ClothingItem), nameof(ClothingItem.GetWarmth))]
    private static void Warmth(ClothingItem __instance, ref float __result)
    {
        Product id = Worn(__instance);
        if (id is not (Product.Cloak or Product.WinterCoat)) return;
        var clock = GameManager.GetTimeOfDayComponent();
        var weather = GameManager.GetWeatherComponent();
        __result = EquipmentRules.Warmth(id, __result, clock != null && clock.IsNight(),
            weather == null ? 0 : weather.GetCurrentTemperature(), weather != null && weather.IsBlizzard());
    }

    [HarmonyPostfix, HarmonyPatch(typeof(ClothingItem), nameof(ClothingItem.GetWindproof))]
    private static void Wind(ClothingItem __instance, ref float __result)
    {
        Product id = Worn(__instance);
        if (id == Product.None) return;
        var weather = GameManager.GetWeatherComponent();
        __result = EquipmentRules.Wind(id, __result, weather != null && weather.IsBlizzard());
    }

    [HarmonyPostfix, HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.UpdateBonusValuesFromWornClothing))]
    private static void Bonus(PlayerManager __instance)
    {
        if (RpgSaveStore.Active is { } s)
        {
            if (Equipment.Affix("hearth")) __instance.m_WarmthBonusFromClothing += 5;
            __instance.m_WarmthBonusFromClothing += s.PermanentColdBonus;
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.GetModifiedAttackChance))]
    private static void Wolves(BaseAi __instance, ref float __result)
    {
        if (__instance.m_AiSubType != AiSubType.Wolf || !Equipment.Has(Product.Cloak)) return;
        var target = __instance.m_CurrentTarget;
        if (target != null && target.IsPlayer()) __result *= 1 - EquipmentRules.WolfFlee(true) / 100;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Frostbite), nameof(Frostbite.DealFrostbiteDamageToLocation))]
    private static bool FrostbiteDamage(float __0) => EquipmentRules.AllowFrostbite(Equipment.Has(Product.Gauntlets), __0);

    [HarmonyPostfix, HarmonyPatch(typeof(PlayerAnimation), nameof(PlayerAnimation.UpdateAnimatorSpeed))]
    private static void Draw(PlayerAnimation __instance)
    {
        if (RpgSaveStore.Active == null || __instance.m_Animator == null || !__instance.IsEnteringAiming()) return;
        __instance.m_Animator.speed *= EquipmentRules.Draw(Equipment.Active(GearBridge.Held())?.Product ?? Product.None);
    }

    [HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(Condition), nameof(Condition.AddHealth), typeof(float), typeof(DamageSource), typeof(bool))]
    private static bool Lethal(Condition __instance, ref float __0, DamageSource __1)
    {
        if (__0 >= 0 || __instance.m_CurrentHP <= 0 || RpgSaveStore.Active == null) return true;
        if (__1 is DamageSource.Wolf or DamageSource.Bear or DamageSource.Cougar or DamageSource.Falling
            or DamageSource.BulletWound or DamageSource.NoiseMaker)
            __0 *= 1 - Equipment.Armor;
        if (__instance.m_CurrentHP + __0 > 0) return true;
        return !Equipment.Rescue(__instance);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Condition), nameof(Condition.PlayerDeath))]
    private static bool Death(Condition __instance) => !Equipment.Rescue(__instance);
}

[HarmonyPatch(typeof(PlayerMovement), nameof(PlayerMovement.Update))]
internal static class Boots
{
    private static void Prefix(PlayerMovement __instance, out float __state)
    {
        __state = __instance.m_SprintStaminaUsagePerSecond;
        if (RpgSaveStore.Active == null) return;
        __instance.m_SprintStaminaUsagePerSecond *= EquipmentRules.Sprint(Equipment.Has(Product.Boots), Equipment.Affix("zephyr"));
    }
    private static void Finalizer(PlayerMovement __instance, float __state) => __instance.m_SprintStaminaUsagePerSecond = __state;
}

[HarmonyPatch(typeof(PlayerStruggle), nameof(PlayerStruggle.DoTap))]
internal static class StruggleBonus
{
    private static void Prefix(PlayerStruggle __instance, out (float flat, float fatigue) __state)
    {
        __state = (__instance.m_TapIncrement, __instance.m_TapIncrementThatScalesWithFatigue);
        var scale = EquipmentRules.Struggle(Equipment.Has(Product.Gauntlets));
        __instance.m_TapIncrement *= scale;
        __instance.m_TapIncrementThatScalesWithFatigue *= scale;
    }
    private static void Finalizer(PlayerStruggle __instance, (float flat, float fatigue) __state)
    {
        __instance.m_TapIncrement = __state.flat;
        __instance.m_TapIncrementThatScalesWithFatigue = __state.fatigue;
    }
}
