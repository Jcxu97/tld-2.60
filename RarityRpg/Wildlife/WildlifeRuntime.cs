using Il2Cpp;
using RarityRpg.Blueprints;
using MelonLoader;
using RarityRework.Enums;
using RarityRpg.Core;
using RarityRpg.Toxin;
using RarityRpg.Quests;

namespace RarityRpg.Wildlife;

internal static class WildlifeRuntime
{
    private static readonly Dictionary<IntPtr, Mutant> Active = new();
    private static readonly HashSet<IntPtr> Checked = new();
    private static bool rescan = true;
    private static float nextScan;

    internal static Mutant Find(BaseAi ai) => ai == null ? null : Active.GetValueOrDefault(ai.Pointer);
    internal static void Added() => rescan = true;

    internal static Mutant Promote(BaseAi ai, string key, Mutation data, RpgSave save, WorldBossDef boss)
    {
        Removed(ai);
        Checked.Add(ai.Pointer);
        return Active[ai.Pointer] = new Mutant(ai, key, data, save, boss);
    }

    internal static void Removed(BaseAi ai)
    {
        Checked.Remove(ai.Pointer);
        if (Active.Remove(ai.Pointer, out var m)) m.Dispose();
    }

    internal static void Clear()
    {
        foreach (var m in Active.Values) m.Dispose();
        Active.Clear();
        Checked.Clear();
        rescan = true;
        nextScan = 0;
    }

    internal static void Tick(RpgSave save, TimeOfDay clock)
    {
        var a = GameManager.GetAuroraManager();
        bool aurora = clock != null && clock.IsNight() && a != null && a.AuroraIsActive();
        if (rescan || Time.unscaledTime >= nextScan)
        {
            rescan = false;
            nextScan = Time.unscaledTime + 3;
            var list = BaseAiManager.m_BaseAis;
            if (list != null)
                for (int i = 0; i < list.Count; ++i) Register(list[i], save, aurora);
        }
        foreach (var m in Active.Values)
            if (m.Ai != null && m.Ai.isActiveAndEnabled && !m.Dead) m.Update(aurora);
    }

    private static void Register(BaseAi ai, RpgSave save, bool aurora)
    {
        if (ai == null || Checked.Contains(ai.Pointer) || !ai.isActiveAndEnabled || ai.m_RequiresDeferredDeserialize ||
            ai.m_MaxHP <= 0 || ai.m_CurrentHP <= 0 || ai.GetAiMode() == AiMode.Dead) return;
        Species? species = ai.m_AiSubType switch
        {
            AiSubType.Rabbit => Species.Rabbit, AiSubType.Stag => Species.Stag,
            AiSubType.Wolf => Species.Wolf, AiSubType.Bear => Species.Bear, AiSubType.Moose => Species.Moose,
            _ => null
        };
        if (!species.HasValue || !string.IsNullOrEmpty(ai.m_MissionIdSerialized)) return;
        Checked.Add(ai.Pointer);
        string key = ObjectGuid.MaybeGetGuidFromGameObject(ai.gameObject);
        if (string.IsNullOrEmpty(key))
        {
            ObjectGuid.MaybeAttachObjectGuidAndRegister(ai.gameObject, Guid.NewGuid().ToString());
            key = ObjectGuid.MaybeGetGuidFromGameObject(ai.gameObject);
        }
        Mutation rolled = string.IsNullOrEmpty(key) ? null : save.Wildlife.GetValueOrDefault(key);
        if (rolled == null || rolled.Species != species.Value)
        {
            rolled = MutationRules.Roll(species.Value, save.Rules, aurora, Random.Shared);
            if (!string.IsNullOrEmpty(key)) save.Wildlife[key] = rolled;
        }
        if (rolled.Tier >= Rarities.Uncommon) Active.Add(ai.Pointer, new Mutant(ai, key, rolled, save));
    }
}

internal sealed class Mutant : IDisposable
{
    internal readonly BaseAi Ai;
    internal readonly Mutation Data;
    internal readonly WorldBossDef Boss;
    internal readonly float HpScale, AttackScale;
    internal bool Dead, StruggleDose;
    internal string CarcassKey;
    internal Hunt? LastHit;
    internal BodyPart? Part;
    internal int HitFrame;
    private readonly string key;
    private readonly float baseHp, walk, run, chase, stalk, giveUp, interval, distance, scent, stun;
    private readonly float sight, hearing, feedingSight, feedingHearing, sleepingHearing;
    private readonly (float inner, float outer, float ground, float groundOuter) torch;
    private readonly MutantGlow glow;
    private float animationRate;
    private bool animating, stunning;

    internal Mutant(BaseAi ai, string guid, Mutation data, RpgSave save, WorldBossDef boss = null)
    {
        Ai = ai;
        key = guid;
        Data = data;
        Boss = boss;
        HpScale = (float)data.Health(save.Rules) * (boss?.HpMultiplier ?? 1);
        AttackScale = (float)data.Damage(save.Rules) * (boss?.DamageMultiplier ?? 1);
        baseHp = ai.m_MaxHP;
        walk = ai.m_WalkSpeed;
        run = ai.m_RunSpeed;
        chase = ai.m_ChasePlayerSpeed;
        stalk = ai.m_StalkSpeed;
        giveUp = ai.m_StalkingLoseInterestChance;
        interval = ai.m_StalkingLoseInterestIntervalMinutes;
        distance = ai.m_StalkingBeginChasingDistance;
        scent = ai.m_SmellRange;
        sight = ai.m_DetectionRange;
        hearing = ai.m_HearFootstepsRange;
        feedingSight = ai.m_DetectionRangeWhileFeeding;
        feedingHearing = ai.m_HearFootstepsRangeWhileFeeding;
        sleepingHearing = ai.m_HearFootstepsRangeWhileSleeping;
        torch = (ai.m_HoldGroundDistanceFromTorch, ai.m_HoldGroundOuterDistanceFromTorch,
            ai.m_HoldGroundDistanceFromTorchOnGround, ai.m_HoldGroundOuterDistanceFromTorchOnGround);
        stun = ai.m_StunSeconds;
        ai.m_MaxHP = baseHp * HpScale;
        ai.m_CurrentHP = Math.Min(ai.m_MaxHP, ai.m_CurrentHP * HpScale);
        ai.m_WalkSpeed *= (float)data.Speed;
        ai.m_RunSpeed *= (float)data.Speed;
        ai.m_ChasePlayerSpeed *= (float)data.Speed;
        ai.m_StalkSpeed *= (float)data.Speed;
        ai.m_SmellRange *= (float)data.Perception;
        // Native AI also reads these distances directly without calling the range getters.
        ai.m_DetectionRange *= (float)data.Perception;
        ai.m_HearFootstepsRange *= (float)data.Perception;
        ai.m_DetectionRangeWhileFeeding *= (float)data.Perception;
        ai.m_HearFootstepsRangeWhileFeeding *= (float)data.Perception;
        ai.m_HearFootstepsRangeWhileSleeping *= (float)data.Perception;
        if (data.Elite)
        {
            ai.m_HoldGroundDistanceFromTorch = ai.m_HoldGroundOuterDistanceFromTorch = 0;
            ai.m_HoldGroundDistanceFromTorchOnGround = ai.m_HoldGroundOuterDistanceFromTorchOnGround = 0;
        }
        ai.m_StalkingBeginChasingDistance *= (float)data.Perception;
        ai.m_StalkingLoseInterestChance /= (float)data.Perception;
        ai.m_StalkingLoseInterestIntervalMinutes *= (float)data.Perception;
        glow = new MutantGlow();
        try { glow.Attach(ai, data); }
        catch (Exception e)
        {
            glow.Dispose();
            MelonLogger.Warning($"[RarityRpg] Cannot attach glow: {e.Message}");
        }
    }

    internal void Update(bool aurora)
    {
        var mode = Ai.GetAiMode();
        if (mode == AiMode.Dead) { Death(); return; }
        if (Ai.m_CurrentHP <= 0) return;
        if (stunning && mode != AiMode.Stunned) { Ai.m_StunSeconds = stun; stunning = false; }
        if (Data.Has(Trait.Frenzy) && Ai.m_Animator != null)
        {
            bool attack = mode is AiMode.Attack or AiMode.PassingAttack or AiMode.Struggle;
            if (!animating && attack) animationRate = Ai.m_Animator.speed;
            if (animating != attack) Ai.m_Animator.speed = attack ? animationRate * 1.25f : animationRate;
            animating = attack;
        }
        if (aurora && Data.Has(Trait.AuroraDrain))
            Ai.m_CurrentHP = Math.Min(Ai.m_MaxHP, Ai.m_CurrentHP + (float)Data.Regeneration(true, Ai.m_MaxHP, Time.deltaTime));
        glow.Update(Data);
    }

    internal void Stun(float seconds)
    {
        if (Dead || Ai.m_CurrentHP <= 0 || Ai.GetAiMode() is AiMode.Dead or AiMode.Struggle) return;
        stunning = true;
        Ai.m_StunSeconds = seconds;
        Ai.Stun(Ai.transform.position);
    }

    internal void Death(bool heldKill = false)
    {
        if (Dead) return;
        Dead = true;
        glow.Dispose();
        if (RpgSaveStore.Active is not { } save) return;
        if (!string.IsNullOrEmpty(key)) save.Wildlife.Remove(key);
        if (Boss != null)
        {
            WorldBossRuntime.Died(this, save);
            return;
        }
        if (!heldKill && Ai.m_DamageSource != DamageSource.Player) return;
        var hunt = heldKill ? new Hunt(Data, false, Product.None, false) : LastHit ?? new Hunt(Data, false, Product.None, false);
        EquipmentRules.OnKill(save, hunt.Equipment);
        RpgEvents.Killed(save, hunt);
        var loot = LootTable.Roll(Data, save.Rules, Random.Shared, save.PermanentDropBonus);
        // A carried rabbit may already have spawned a separate GearItem by the time EnterDead returns.
        CarcassKey ??= NativeMaterials.CarcassRecovery.Key(Ai.m_BodyHarvest, true) ?? key;
        if (string.IsNullOrEmpty(CarcassKey)) return;
        save.CarcassLoot[CarcassKey] = new(loot, Data.Tier);
        ToxinRuntime.Notify(T("采集尸体可取得异常材料", "Harvest the carcass to recover unusual materials."));
    }

    public void Dispose()
    {
        glow.Dispose();
        if (Ai == null) return;
        Ai.m_MaxHP = baseHp;
        Ai.m_CurrentHP /= HpScale;
        Ai.m_WalkSpeed = walk;
        Ai.m_RunSpeed = run;
        Ai.m_ChasePlayerSpeed = chase;
        Ai.m_StalkSpeed = stalk;
        Ai.m_StalkingLoseInterestChance = giveUp;
        Ai.m_StalkingLoseInterestIntervalMinutes = interval;
        Ai.m_StalkingBeginChasingDistance = distance;
        Ai.m_SmellRange = scent;
        Ai.m_DetectionRange = sight;
        Ai.m_HearFootstepsRange = hearing;
        Ai.m_DetectionRangeWhileFeeding = feedingSight;
        Ai.m_HearFootstepsRangeWhileFeeding = feedingHearing;
        Ai.m_HearFootstepsRangeWhileSleeping = sleepingHearing;
        if (Data.Elite)
        {
            Ai.m_HoldGroundDistanceFromTorch = torch.inner;
            Ai.m_HoldGroundOuterDistanceFromTorch = torch.outer;
            Ai.m_HoldGroundDistanceFromTorchOnGround = torch.ground;
            Ai.m_HoldGroundOuterDistanceFromTorchOnGround = torch.groundOuter;
        }
        if (stunning) Ai.m_StunSeconds = stun;
        if (animating && Ai.m_Animator != null) Ai.m_Animator.speed = animationRate;
    }
}
