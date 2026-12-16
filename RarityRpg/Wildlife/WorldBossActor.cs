using HarmonyLib;
using UnityEngine;
using Il2Cpp;
using Il2CppTLD.AI;
using RarityRpg.Quests;
using RarityRpg.Toxin;

namespace RarityRpg.Wildlife;

internal sealed class BossActor
{
    internal readonly Mutant Mutant;
    internal readonly int Index;
    private BaseAi Ai => Mutant.Ai;
    internal bool Live => !Mutant.Dead && Ai != null && Ai.isActiveAndEnabled && WildlifeRuntime.Find(Ai) == Mutant;
    private readonly WorldBossTimer timer;
    private readonly Vector3 anchor, scale;
    private readonly float walk, run, chase, stalk, stun;
    private readonly bool ignoreCritical, spawned;
    private readonly int stoneChance;
    private readonly RabbitTerritory rabbit;
    private Vector3 previous;
    private float retry, lastSpeed;
    private bool warned, paused, trailLaid;

    // A short approach trail uses the animal's snow imprint, so weather erases it normally.
    private void ApproachTrail(Vector3 player)
    {
        if (trailLaid || !Core.Settings.Instance.immersive || (player - anchor).sqrMagnitude > 65 * 65) return;
        var trail = Ai.m_FootstepTrail;
        if (trail == null || trail.m_ImprintDef == null || FootstepTrailManager.m_Instance == null) return;
        trailLaid = true;
        var direction = Vector3.ProjectOnPlane(anchor - player, Vector3.up).normalized;
        if (direction.sqrMagnitude < .5f) direction = Vector3.forward;
        var side = Vector3.Cross(Vector3.up, direction);
        float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        for (int i = 0; i < 16; ++i)
        {
            bool left = (i & 1) != 0;
            var point = anchor - direction * (17f - i * .85f) + side * ((left ? -.13f : .13f) + .45f * Mathf.Sin(i * .5f));
            if (!Physics.Raycast(point + Vector3.up * 4, Vector3.down, out var hit, 8, ~0, QueryTriggerInteraction.Ignore) ||
                hit.normal.y < .75f || hit.collider == null || hit.collider.tag != FootstepTrailManager.SNOW_TAG) continue;
            trail.AddFootstep(Ai.transform.position, hit.point, hit.normal, yaw, left, 0, .92f);
        }
    }

    internal BossActor(Mutant mutant, int index, Vector3 center, WorldBossTimer state, bool created)
    {
        Mutant = mutant;
        Index = index;
        timer = state;
        spawned = created;
        anchor = center;
        previous = Ai.transform.position;
        scale = Ai.transform.localScale;
        Ai.transform.localScale = scale * mutant.Boss.Scale;
        Ai.m_CurrentHP = Ai.m_MaxHP * state.Health[index];
        ignoreCritical = Ai.m_IgnoreCriticalHits;
        Ai.m_IgnoreCriticalHits = true;
        (walk, run, chase, stalk) = (Ai.m_WalkSpeed, Ai.m_RunSpeed, Ai.m_ChasePlayerSpeed, Ai.m_StalkSpeed);
        stun = Ai.m_StunSeconds;
        stoneChance = Ai.m_ChanceStunFromThrownStone;
        if (mutant.Boss.ImmuneStonePickup)
        {
            rabbit = new RabbitTerritory();
            Ai.m_ChanceStunFromThrownStone = 100;
            Ai.m_StunSeconds = RabbitTerritory.StoneStun;
        }
    }

    internal void Restore()
    {
        if (Ai == null) return;
        Ai.transform.localScale = scale;
        Ai.m_IgnoreCriticalHits = ignoreCritical;
        Ai.m_ChanceStunFromThrownStone = stoneChance;
        Ai.m_StunSeconds = stun;
    }

    internal void Detach(bool disable)
    {
        Restore();
        if (Ai == null || WildlifeRuntime.Find(Ai) != Mutant) return;
        WildlifeRuntime.Removed(Ai);
        if (disable && spawned && !Mutant.Dead && Ai.GetAiMode() != AiMode.Struggle) Ai.Despawn();
    }

    internal void Tick(Vector3 player)
    {
        var mode = Ai.GetAiMode();
        if (mode == AiMode.Dead) { Mutant.Death(); return; }
        if (Ai.m_CurrentHP <= 0) return;
        ApproachTrail(player);
        timer.Health[Index] = Mathf.Clamp01(Ai.m_CurrentHP / Ai.m_MaxHP);
        timer.RageSeconds = Math.Max(0, timer.RageSeconds - Time.deltaTime);
        float speed = timer.RageSeconds > 0 ? 1.55f : 1;
        if (Mutant.Boss.Id == "wb_coastal_wolf") speed *= 1.35f;
        if (Mutant.Boss.Id == "wb_airfield_timberwolf" && (QuestRuntime.Fog || QuestRuntime.Aurora)) speed *= 1.35f;
        if (lastSpeed != speed)
        {
            lastSpeed = speed;
            Ai.m_WalkSpeed = walk * speed;
            Ai.m_RunSpeed = run * speed;
            Ai.m_ChasePlayerSpeed = chase * speed;
            Ai.m_StalkSpeed = stalk * speed;
        }
        var pos = Ai.transform.position;
        if (Mutant.Data.Species == Species.Cougar && !warned && (pos - player).sqrMagnitude <= 2500)
        {
            warned = true;
            if (!string.IsNullOrEmpty(Ai.m_EnterStalkingAudio)) GameAudioManager.PlaySound(Ai.m_EnterStalkingAudio, Ai.gameObject);
            ToxinRuntime.Notify(T("附近传来低吼。", "A low growl nearby."));
        }
        if (mode is AiMode.Stunned or AiMode.Struggle or AiMode.Attack or AiMode.PassingAttack) { previous = pos; return; }
        float distance = (pos - anchor).magnitude;
        var action = rabbit?.Step(distance, (pos - previous).magnitude, mode == AiMode.Flee,
            Time.deltaTime, Mutant.Boss.LeashRadius) ?? (distance > 125 ? RabbitMove.Return : RabbitMove.Normal);
        previous = pos;
        if (paused && action == RabbitMove.Normal && mode == AiMode.Idle) Ai.SetAiMode(AiMode.Wander);
        paused = action == RabbitMove.Pause;
        switch (action)
        {
            case RabbitMove.Return when Time.time >= retry:
                retry = Time.time + 1;
                Ai.GoToPoint(anchor, AiMode.Wander, Ai.m_RunSpeed);
                break;
            case RabbitMove.Recover:
                Ai.SetPosition(anchor);
                Ai.SetAiMode(AiMode.Wander);
                previous = anchor;
                break;
            case RabbitMove.Pause:
                if (mode != AiMode.Idle) Ai.SetAiMode(AiMode.Idle);
                Ai.MoveAgentStop();
                break;
        }
    }
}

[HarmonyPatch]
internal static class WorldBossPatches
{
    // Settle before native despawn can remove the actor. Death() also guards the base and cougar paths.
    [HarmonyPrefix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.EnterDead))]
    private static void BossDeath(BaseAi __instance)
    {
        if (WildlifeRuntime.Find(__instance) is { Boss: not null } m) m.Death();
    }

    [HarmonyPrefix, HarmonyPatch(typeof(AiCougar), nameof(AiCougar.EnterDead))]
    private static void CougarDeath(AiCougar __instance) => WildlifeRuntime.Find(__instance)?.Death();

    [HarmonyPrefix, HarmonyPatch(typeof(BaseAi), nameof(BaseAi.EnterStunned))]
    private static void RabbitStun(BaseAi __instance)
    {
        if (WildlifeRuntime.Find(__instance)?.Boss?.ImmuneStonePickup == true)
            __instance.m_StunSeconds = RabbitTerritory.StoneStun;
    }

    private static bool AllowPickup(BaseAi ai)
    {
        var m = WildlifeRuntime.Find(ai);
        if (m == null || RabbitTerritory.CanPickup(m.Boss, m.Dead || ai.GetAiMode() == AiMode.Dead)) return true;
        ToxinRuntime.Notify(T("兔王体型过大，无法徒手抓起！", "The Rabbit King is too large to pick up by hand!"));
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(WildlifeItemInteraction), nameof(WildlifeItemInteraction.PerformInteraction))]
    private static bool Interaction(WildlifeItemInteraction __instance) => AllowPickup(__instance.m_BaseAi);

    [HarmonyPrefix, HarmonyPatch(typeof(WildlifeItem), nameof(WildlifeItem.PickupWildlifeItem))]
    private static bool Pickup(WildlifeItem __instance) => AllowPickup(__instance.m_BaseAi);
}
