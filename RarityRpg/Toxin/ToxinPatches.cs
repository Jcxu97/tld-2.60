using HarmonyLib;
using Il2Cpp;
using RarityRpg.Core;

namespace RarityRpg.Toxin;

[HarmonyPatch]
internal static class ToxinPatches
{
    [HarmonyPostfix, HarmonyPatch(typeof(PlayerMovement), nameof(PlayerMovement.GetMaxSprintStaminaModifier))]
    private static void Stamina(PlayerMovement __instance, ref float __result)
    {
        if (RpgSaveStore.Active is { ToxinLevel: >= 40 } s)
            __result = (float)ToxinEngine.SprintModifier(s.ToxinLevel, __instance.m_MaxSprintStamina, __result);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Fatigue), nameof(Fatigue.CalculateFatigueIncrease))]
    private static void FatigueDelta(ref float __result)
    {
        var scale = ToxinRuntime.Effects.SprintFatigue;
        if (scale <= 1 || __result <= 0) return;
        var player = GameManager.GetPlayerManagerComponent();
        if (player != null && player.PlayerIsSprinting())
            __result *= (float)scale;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(PlayerMovement), nameof(PlayerMovement.GetBodyCarryMovementMultiplier))]
    private static void Walking(ref float __result) => __result *= (float)ToxinRuntime.Effects.Movement;

    [HarmonyPrefix, HarmonyPatch(typeof(Condition), nameof(Condition.AddHealth), typeof(float), typeof(DamageSource), typeof(bool))]
    private static void RestHeal(ref float __0, DamageSource __1)
    {
        if (__0 > 0 && __1 == DamageSource.Sleeping) __0 *= (float)ToxinRuntime.Effects.SleepHealing;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.EatingComplete_Internal))]
    private static void Eating(PlayerManager __instance, bool __0, bool __1)
    {
        if (!__0 || __1) return;
        Quests.QuestRuntime.Eating(__instance.m_FoodItemEaten);
        ToxinRuntime.Eat(__instance.m_FoodItemEaten);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.FirstAidConsumed))]
    private static void Medicine(GearItem __0)
    {
        if (__0 != null && (GearBridge.IsTea(__0) || GearBridge.Saved(__0)?.Product == Product.Elixir)) ToxinRuntime.Eat(__0);
    }
}

// DoAiming interpolates these two amplitudes. Leave the animation frequency and ambient camera alone.
[HarmonyPatch(typeof(vp_FPSWeapon), nameof(vp_FPSWeapon.DoAiming))]
internal static class AimPatch
{
    private static void Prefix(vp_FPSWeapon __instance, out (bool changed, float min, float max) __state)
    {
        __state = default;
        float scale = (float)ToxinRuntime.Effects.Sway;
        if (scale == 1 || (__instance.m_GunItem == null && __instance.m_BowItem == null)) return;
        __state = (true, __instance.m_AimingMinYawDegrees, __instance.m_AimingMaxYawDegrees);
        __instance.m_AimingMinYawDegrees *= scale;
        __instance.m_AimingMaxYawDegrees *= scale;
    }

    private static void Postfix(vp_FPSWeapon __instance, (bool changed, float min, float max) __state)
    {
        if (!__state.changed) return;
        __instance.m_AimingMinYawDegrees = __state.min;
        __instance.m_AimingMaxYawDegrees = __state.max;
    }
}

// UpdateFreezingStatus writes the total directly. Only amplify the cold delta, never warming.
[HarmonyPatch(typeof(Freezing), nameof(Freezing.UpdateFreezingStatus))]
internal static class CoolingPatch
{
    private static void Prefix(Freezing __instance, out float __state) => __state = __instance.m_CurrentFreezing;

    private static void Postfix(Freezing __instance, float __state)
    {
        float delta = __instance.m_CurrentFreezing - __state;
        var scale = ToxinRuntime.Effects.Cooling;
        if (delta > 0 && scale > 1)
            __instance.m_CurrentFreezing = Math.Min(__instance.m_MaxFreezing, __state + delta * (float)scale);
    }
}
