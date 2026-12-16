using Il2Cpp;
using Il2CppTLD.AI;
using MelonLoader;
using RarityRpg.Blueprints;
using RarityRpg.Core;
using RarityRpg.Quests;
using RarityRpg.Toxin;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Settings = RarityRpg.Core.Settings;

namespace RarityRpg.Wildlife;

internal static class WorldBossRuntime
{
    private static readonly Dictionary<(string Id, int Index), BossActor> actors = new();
    private static readonly Dictionary<Species, AsyncOperationHandle<GameObject>> prefabs = new();
    private static readonly HashSet<string> warnings = new();
    private static float nextScan;
    internal static IEnumerable<BossActor> Actors => actors.Values;
    internal static bool Enabled(WorldBossDef def) => Settings.Instance.IsBossEnabled(def.Id, def.Twin);
    internal static int Days(WorldBossDef def) => Settings.Instance.RespawnDays(def.Id, def.DefaultRespawnDays);
    internal static bool Cougars => QuestRuntime.Dlc && GameManager.GetCougarManager()?.IsEnabled == true;

    internal static void Clear()
    {
        foreach (var actor in actors.Values) actor.Restore();
        actors.Clear();
        foreach (var handle in prefabs.Values)
            if (handle.IsValid()) Addressables.Release(handle);
        prefabs.Clear();
        warnings.Clear();
        nextScan = 0;
    }

    internal static void Tick(RpgSave save, TimeOfDay clock)
    {
        if (QuestRuntime.Scene == null) return;
        var player = GameManager.GetPlayerTransform();
        if (player == null) return;
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 1;
            var now = clock.GetHoursPlayedNotPaused();
            bool cougar = Cougars;
            foreach (var def in ContentCatalog.Load().WorldBosses)
            {
                var timer = WorldBossEngine.Timer(save, def, now, Days(def));
                var site = WorldBossEngine.Site(def, QuestRuntime.Dlc, cougar);
                bool here = Enabled(def) && site.Available && site.Scene == QuestRuntime.Scene;
                for (int i = 0; i < def.Species.Count; i++)
                {
                    var key = (def.Id, i);
                    if (actors.TryGetValue(key, out var actor))
                    {
                        if (here && timer.Alive(i) && actor.Live && actor.Mutant.Data.Species == site.Species[i]) continue;
                        actors.Remove(key);
                        actor.Detach(!here || actor.Mutant.Data.Species != site.Species[i]);
                    }
                    if (!here || !timer.Alive(i)) continue;
                    Vector3 point = WorldNotes.Point(site.Anchor);
                    if (def.Twin) point += Vector3.right * (i == 0 ? -6 : 6);
                    try
                    {
                        var found = Bind(save, def, timer, i, site.Species[i], point, player);
                        if (found != null) actors[key] = found;
                    }
                    catch (Exception e) { Warn(def.Id, e.Message); }
                }
            }
        }
        foreach (var actor in actors.Values)
            if (actor.Live) actor.Tick(player.position);
    }

    private static void Warn(string key, string reason)
    {
        if (warnings.Add(key)) MelonLogger.Warning($"[RarityRpg] {key}: {reason}");
    }

    private static bool Matches(BaseAi ai, Species species) => species switch
    {
        Species.Timberwolf => ai.TryCast<AiTimberwolf>() != null,
        Species.Cougar => ai.TryCast<AiCougar>() != null,
        Species.Wolf => ai.m_AiSubType == AiSubType.Wolf && ai.TryCast<AiTimberwolf>() == null && ai.TryCast<AiCougar>() == null,
        Species.Bear => ai.m_AiSubType == AiSubType.Bear,
        Species.Moose => ai.m_AiSubType == AiSubType.Moose,
        Species.Rabbit => ai.m_AiSubType == AiSubType.Rabbit,
        _ => false
    };

    private static BaseAi Spawn(Species species, Vector3 pos)
    {
        if (!prefabs.TryGetValue(species, out var handle))
        {
            string name = species switch
            {
                Species.Timberwolf => "WILDLIFE_Wolf_grey",
                Species.Cougar => "WILDLIFE_CougarA",
                _ => "WILDLIFE_" + species
            };
            prefabs[species] = Addressables.LoadAssetAsync<GameObject>((Il2CppSystem.Object)name);
            return null;
        }
        if (!handle.IsDone) return null;
        var prefab = handle.Result;
        if (prefab == null || prefab.GetComponent<BaseAi>() is not { } template || !Matches(template, species))
        {
            Warn(species.ToString(), "No matching native wildlife prefab");
            return null;
        }
        var go = UnityObject.Instantiate(prefab, pos, Quaternion.identity);
        try
        {
            var ai = go.GetComponent<BaseAi>();
            go.SetActive(true);
            ai.m_SpawnPos = pos;
            if (ai.GetMoveAgent() == null && !BaseAiManager.CreateMoveAgent(go.transform, ai, pos))
                throw new InvalidOperationException("Could not place wildlife on navmesh");
            ai.SetPosition(pos);
            ai.SetAiMode(AiMode.Wander);
            return ai;
        }
        catch
        {
            UnityObject.Destroy(go);
            throw;
        }
    }

    private static BossActor Bind(RpgSave save, WorldBossDef def, WorldBossTimer timer, int index, Species species,
        Vector3 anchor, Transform player)
    {
        var list = BaseAiManager.m_BaseAis;
        if (list == null) return null;
        BaseAi chosen = null;
        float nearest = 65 * 65;
        bool known = false;
        for (int i = 0; i < list.Count; i++)
        {
            var ai = list[i];
            if (ai == null || !Matches(ai, species)) continue;
            string guid = ObjectGuid.MaybeGetGuidFromGameObject(ai.gameObject);
            bool same = !string.IsNullOrEmpty(guid) && guid == timer.Guids[index];
            if (ai.m_RequiresDeferredDeserialize || !ai.isActiveAndEnabled || ai.GetAiMode() == AiMode.Struggle)
            {
                if (same) return null;
                continue;
            }
            if (ai.m_MaxHP <= 0 || ai.m_CurrentHP <= 0 || ai.GetAiMode() is AiMode.Dead or AiMode.ScriptedSequence ||
                !string.IsNullOrEmpty(ai.m_MissionIdSerialized) || WildlifeRuntime.Find(ai)?.Boss != null) continue;
            if (same) { chosen = ai; known = true; break; }
            if (def.Twin && !string.IsNullOrEmpty(guid) && guid == timer.Guids[1 - index]) continue;
            float distance = (ai.transform.position - anchor).sqrMagnitude;
            if (distance >= nearest || ai.GetAiMode() is AiMode.Attack or AiMode.PassingAttack) continue;
            nearest = distance;
            chosen = ai;
        }
        if (!known && (anchor - player.position).sqrMagnitude > 200 * 200) return null;
        Vector3 point = anchor;
        if (WorldNotes.SnapToGround(anchor, player, false, out var ground)) point = ground;
        if ((!AiUtils.FindNearestGroundAndNavmeshFor(point, out _, out var nav) ||
            (nav - anchor).sqrMagnitude > 35 * 35) &&
            (!AiUtils.GetClosestNavmeshPos(out nav, point, point, 30, 60) || (nav - anchor).sqrMagnitude > 35 * 35))
        {
            if (chosen == null)
            {
                Warn(def.Id, "No nearby navigable ground. Will retry while the region is loaded.");
                return null;
            }
            nav = chosen.transform.position;
        }
        bool spawned = chosen == null;
        if (spawned) chosen = Spawn(species, nav);
        if (chosen == null) return null;
        if (!known && !spawned) chosen.SetPosition(nav);
        string key = ObjectGuid.MaybeGetGuidFromGameObject(chosen.gameObject);
        if (string.IsNullOrEmpty(key))
        {
            ObjectGuid.MaybeAttachObjectGuidAndRegister(chosen.gameObject, Guid.NewGuid().ToString());
            key = ObjectGuid.MaybeGetGuidFromGameObject(chosen.gameObject);
        }
        timer.Guids[index] = key;
        var data = WorldBossEngine.Mutation(def, index, species, save.Rules.StartsInfected);
        var mutant = WildlifeRuntime.Promote(chosen, key, data, save, def);
        return new BossActor(mutant, index, nav, timer, spawned);
    }

    internal static void Died(Mutant mutant, RpgSave save)
    {
        var actor = actors.Values.FirstOrDefault(x => x.Mutant == mutant);
        if (actor == null || !Enabled(mutant.Boss)) return;
        var def = mutant.Boss;
        var hunt = mutant.LastHit ?? new Hunt(mutant.Data, false, Product.None, false);
        var time = GameManager.GetTimeOfDayComponent();
        int before = save.PendingGear.Count;
        bool won = WorldBossEngine.Kill(save, def, actor.Index, time == null ? save.LastHours : time.GetHoursPlayedNotPaused(),
            Days(def), true, Random.Shared);
        EquipmentRules.OnKill(save, hunt.Equipment);
        RpgEvents.Killed(save, hunt);
        var title = T(def.TitleZh, def.TitleEn);
        if (!won)
        {
            ToxinRuntime.Notify(title + T(" · 另一只激怒 15 秒！", " · Survivor enraged for 15 s!"));
            return;
        }
        var loot = def.Materials.Where(x => def.Id != "wb_canyon_cougar" || save.Rules.StartsInfected || x.Key != "UnformedCore")
            .Select(x => NameOf(Enum.Parse<MaterialId>(x.Key)) + " ×" + x.Value);
        var gear = save.PendingGear.Skip(before).Take(def.GearCount).Select(g => Elements.ItemText.Tier(g.Tier));
        ToxinRuntime.Notify(T("讨伐完成 · ", "Victory · ") + title + " · " + string.Join(" · ", loot.Concat(gear)));
    }
}
