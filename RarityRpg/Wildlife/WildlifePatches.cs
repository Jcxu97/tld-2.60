using HarmonyLib;
using Il2Cpp;
using RarityRpg.Blueprints;
using RarityRework.Enums;
using RarityRpg.Core;
using static RarityRpg.Wildlife.WildlifeRuntime;

namespace RarityRpg.Wildlife;

[HarmonyPatch]
internal static class WildlifePatches
{
    // Registration can precede slot selection and deferred deserialization. Roll on the next ready tick.
    [HarmonyPostfix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.Start))]
    private static void Started() => Added();

    [HarmonyPrefix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.OnDestroy))]
    private static void Destroy(BaseAi __instance) => Removed(__instance);

    [HarmonyPostfix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.EnterDead))]
    private static void Died(BaseAi __instance) => Find(__instance)?.Death();

    // A held rabbit spawns its carcass and despawns directly, bypassing EnterDead.
    [HarmonyPrefix, HarmonyPatch(typeof(WildlifeItem), nameof(WildlifeItem.OnKilled))]
    private static void HeldKill(WildlifeItem __instance) => Find(__instance.m_BaseAi)?.Death(true);

    [HarmonyPrefix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.MaybeHoldGroundForAttack))]
    private static bool TorchAttack(BaseAi __instance, BaseAi.HoldGroundReason __0) =>
        Find(__instance)?.Data.Elite != true || __0 is not (BaseAi.HoldGroundReason.Torch or BaseAi.HoldGroundReason.TorchOnGround);

    [HarmonyPrefix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.MaybeHoldGroundForTorch))]
    private static bool Torch(BaseAi __instance) => Find(__instance)?.Data.Elite != true;

    [HarmonyPrefix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.MaybeHoldGroundForTorchOnGround))]
    private static bool Ground(BaseAi __instance) => Find(__instance)?.Data.Elite != true;

    [HarmonyPrefix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.MaybeFleeDueToTorchSwing))]
    private static bool Swing(BaseAi __instance) => Find(__instance)?.Data.Elite != true;

    [HarmonyPrefix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.CurrentAiModeAllowFleeFromThrownItem))]
    private static bool Thrown(BaseAi __instance, GearItem __0)
    {
        if (Find(__instance)?.Data.Elite != true) return true;
        if (__0 == null || __0.m_TorchItem != null || __0.m_FlareItem != null) return false;
        var item = GearBridge.Read(__0);
        return item is { Unidentified: false } && (item.Element == Element.Ember || item.Tier >= Rarities.Epic);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.MaybeFleeOrAttackFromProjectileHit))]
    private static bool Projectile(BaseAi __instance, WeaponSource __0) => CanRepel(__instance, __0 == WeaponSource.FlareGun);

    [HarmonyPrefix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.MaybeFleeFromArrow))]
    private static bool Arrow(BaseAi __instance) => CanRepel(__instance, false);

    [HarmonyPrefix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.AttackOrFleeAfterNearMissGunshot))]
    private static bool NearMiss(BaseAi __instance, GunType __0) => CanRepel(__instance, __0 == GunType.FlareGun);

    private static bool CanRepel(BaseAi ai, bool flare)
    {
        var mutant = Find(ai);
        if (mutant?.Data.Elite != true) return true;
        var gear = GearBridge.Read(GearBridge.Held());
        return mutant.Data.CanRepel(flare, gear is { Unidentified: false, Element: Element.Ember }, gear?.Unidentified == true ? Rarities.None : gear?.Tier ?? Rarities.None);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.SetupDamageForAnim))]
    private static void Region(BaseAi __instance, LocalizedDamage __2)
    {
        if (Find(__instance) is not { } m) return;
        m.Part = __2 == null ? null : __2.m_BodyPart;
        m.HitFrame = Time.frameCount;
    }
}

[HarmonyPatch(typeof(BaseAi), nameof(BaseAi.Serialize))]
internal static class VanillaHealth
{
    // The vanilla proxy stores absolute HP. Preserve its native scale for reload and mod removal.
    private static void Prefix(BaseAi __instance, out float? __state)
    {
        __state = null;
        if (WildlifeRuntime.Find(__instance) is not { } m) return;
        __state = __instance.m_CurrentHP;
        __instance.m_CurrentHP /= m.HpScale;
    }

    private static void Postfix(BaseAi __instance, float? __state)
    {
        if (__state.HasValue) __instance.m_CurrentHP = __state.Value;
    }
}

[HarmonyPatch(typeof(FlareGunRoundItem), nameof(FlareGunRoundItem.InflictDamage))]
internal static class SignalHit
{
    [ThreadStatic] private static int depth;
    internal static bool Active => depth > 0;
    private static void Prefix() => depth++;
    private static void Finalizer() => depth--;
}

[HarmonyPatch(typeof(BaseAi), nameof(BaseAi.ApplyDamage), typeof(float), typeof(float), typeof(DamageSource), typeof(string))]
internal static class WeakPoint
{
    private static void Prefix(BaseAi __instance, ref float __0, DamageSource __2, string __3, out float __state)
    {
        __state = 0;
        var m = WildlifeRuntime.Find(__instance);
        if (m == null || m.Dead || __0 <= 0 || __2 is not (DamageSource.Player or DamageSource.Burns)) return;
        bool player = __2 == DamageSource.Player;
        var part = m.HitFrame == Time.frameCount ? m.Part : null;
        m.Part = null;
        Zone zone = part switch
        {
            BodyPart.head => Zone.Head, BodyPart.torso or BodyPart.hips => Zone.Torso,
            null when !string.IsNullOrEmpty(__3) && (__3.Contains("head", StringComparison.OrdinalIgnoreCase) ||
                __3.Contains("eye", StringComparison.OrdinalIgnoreCase)) => Zone.Head,
            null when player => Zone.Torso,
            _ => Zone.Other
        };
        var shot = ArrowSource.Current;
        bool fire = !player || SignalHit.Active || (shot.Arrow ? shot.Element == Element.Ember :
            GearBridge.Read(GearBridge.Held()) is { Unidentified: false, Element: Element.Ember });
        __0 *= (float)m.Data.DamageTaken(zone, fire);
        if (player && RpgSaveStore.Active is { } save)
        {
            var hit = new Hunt(m.Data, shot.Arrow, shot.Bow, zone == Zone.Head, SignalHit.Active);
            m.LastHit = hit;
            if (hit.Weakpoint)
            {
                // True damage is added after weak-point and frost-armor multipliers.
                __0 = EquipmentRules.Crit(shot.Bow, __0, __instance.m_MaxHP);
                RpgEvents.Crit(save, hit);
            }
        }
        __state = m.Data.Species == Species.Cougar && zone == Zone.Head &&
            __instance.GetAiMode() is AiMode.PassingAttack or AiMode.Attack
            ? 1.5f : (float)MutationRules.StunSeconds(zone, Random.Shared.NextDouble());
    }

    private static void Postfix(BaseAi __instance, float __state, float __0, DamageSource __2)
    {
        var mutant = WildlifeRuntime.Find(__instance);
        if (__state > 0) mutant?.Stun(__state);
        else if (__0 > 0 && __2 == DamageSource.Player && mutant?.Boss?.ImmuneStonePickup == true &&
            !mutant.Dead && __instance.m_CurrentHP > 0 && __instance.GetAiMode() is not (AiMode.Flee or AiMode.Stunned or AiMode.Dead))
        {
            var player = GameManager.GetPlayerTransform();
            if (player != null) __instance.FleeFrom(player);
        }
    }
}
