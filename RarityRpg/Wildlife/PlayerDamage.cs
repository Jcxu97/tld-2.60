using HarmonyLib;
using Il2Cpp;
using RarityRpg.Core;
using RarityRpg.Blueprints;
using RarityRpg.Toxin;

namespace RarityRpg.Wildlife;

// AiTarget routes direct melee to Condition. The struggle subsystem applies its own separate damage.
[HarmonyPatch(typeof(BaseAi), nameof(BaseAi.MaybeApplyAttack))]
internal static class Melee
{
    [ThreadStatic] internal static Mutant Attacker;
    private static void Prefix(BaseAi __instance, out Mutant __state)
    {
        __state = Attacker;
        Attacker = WildlifeRuntime.Find(__instance);
    }
    private static void Finalizer(Mutant __state) => Attacker = __state;
}

// Discrete attacks within a struggle are separate hits from the continuous grapple damage.
[HarmonyPatch(typeof(PlayerStruggle), nameof(PlayerStruggle.MaybeReceiveAIAttack))]
internal static class StruggleBite
{
    private static void Prefix(PlayerStruggle __instance, out Mutant __state)
    {
        __state = Melee.Attacker;
        Melee.Attacker = WildlifeRuntime.Find(__instance.m_PartnerBaseAi);
    }

    private static void Finalizer(Mutant __state) => Melee.Attacker = __state;
}

[HarmonyPatch(typeof(Condition), nameof(Condition.AddHealth), typeof(float), typeof(DamageSource), typeof(bool))]
internal static class PlayerDamage
{
    private static void Prefix(Condition __instance, ref float __0, DamageSource __1,
        out (Mutant attacker, float previous, bool struggle) __state)
    {
        __state = default;
        if (__0 >= 0 || RpgSaveStore.Active == null) return;
        var m = Melee.Attacker;
        bool struggle = m == null;
        if (struggle && __1 is DamageSource.Wolf or DamageSource.Bear)
        {
            var fight = GameManager.GetPlayerStruggleComponent();
            if (fight != null && fight.InStruggle()) m = WildlifeRuntime.Find(fight.m_PartnerBaseAi);
        }
        if (m == null) return;
        __0 *= m.AttackScale;
        __state = (m, __instance.m_CurrentHP, struggle);
    }

    private static void Postfix(Condition __instance, bool __runOriginal, (Mutant attacker, float previous, bool struggle) __state)
    {
        if (__runOriginal && __state.attacker != null && __instance.m_CurrentHP < __state.previous)
            Dose(__state.attacker, __state.struggle);
    }

    internal static void Dose(Mutant mutant, bool struggle)
    {
        if (mutant == null || (struggle && mutant.StruggleDose) || RpgSaveStore.Active is not { } s) return;
        // Damage-over-time ticks from the same grapple are a single exposure.
        if (struggle) mutant.StruggleDose = true;
        var clock = GameManager.GetTimeOfDayComponent();
        if (clock == null) return;
        ToxinEngine.Advance(s, clock.GetHoursPlayedNotPaused());
        ToxinEngine.Hit(s, mutant.Data.Has(Trait.Venom));
        if (s.ToxinLevel >= 100) ToxinRuntime.Kill(GameManager.GetConditionComponent());
    }
}

[HarmonyPatch]
internal static class StrugglePatches
{
    [HarmonyPostfix, HarmonyPatch(typeof(PlayerStruggle), nameof(PlayerStruggle.InitStruggleForPartner))]
    private static void NewStruggle(PlayerStruggle __instance)
    {
        if (WildlifeRuntime.Find(__instance.m_PartnerBaseAi) is { } m) m.StruggleDose = false;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(PlayerStruggle), nameof(PlayerStruggle.GetNextAttackTime))]
    private static void AttackSpeed(PlayerStruggle __instance, ref float __result)
    {
        if (WildlifeRuntime.Find(__instance.m_PartnerBaseAi)?.Data.Has(Trait.Frenzy) != true) return;
        __result = Time.time + (__result - Time.time) / 1.25f;
    }
}

// These two native finishers calculate a health loss percentage without calling AddHealth.
[HarmonyPatch]
internal static class Mauling
{
    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(PlayerStruggle), nameof(PlayerStruggle.ApplyBearDamageAfterStruggleEnds));
        yield return AccessTools.Method(typeof(PlayerStruggle), nameof(PlayerStruggle.ApplyDamageAfterMooseAttack));
    }

    private static void Prefix(PlayerStruggle __instance, out (Mutant mutant, float bear, float moose, float hp) __state)
    {
        __state = default;
        if (RpgSaveStore.Active == null) return;
        var m = WildlifeRuntime.Find(__instance.m_PartnerBaseAi);
        float scale = (m?.AttackScale ?? 1) * (1 - Equipment.Armor);
        if (m == null && scale == 1) return;
        var condition = GameManager.GetConditionComponent();
        if (condition == null) return;
        __state = (m, __instance.m_PlayerConditionLossPercentAfterBearAttack,
            __instance.m_PlayerConditionLossPercentAfterMooseAttack, condition.m_CurrentHP);
        __instance.m_PlayerConditionLossPercentAfterBearAttack *= scale;
        __instance.m_PlayerConditionLossPercentAfterMooseAttack *= scale;
    }

    private static void Postfix(PlayerStruggle __instance, (Mutant mutant, float bear, float moose, float hp) __state)
    {
        if (__state == default) return;
        __instance.m_PlayerConditionLossPercentAfterBearAttack = __state.bear;
        __instance.m_PlayerConditionLossPercentAfterMooseAttack = __state.moose;
        var condition = GameManager.GetConditionComponent();
        if (condition != null && condition.m_CurrentHP < __state.hp) PlayerDamage.Dose(__state.mutant, true);
    }
}
