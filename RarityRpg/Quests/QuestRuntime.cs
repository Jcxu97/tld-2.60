using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.OptionalContent;
using RarityRpg.Blueprints;
using RarityRpg.Core;
using RarityRpg.Difficulty;
using RarityRpg.Toxin;

namespace RarityRpg.Quests;

internal static class QuestRuntime
{
    private static QuestEngine engine;
    private static float nextSample, nextDelivery;
    private static double lastHours = double.NaN;
    private static string scene;
    internal static QuestEngine Engine => engine;
    internal static string Scene => scene;
    internal static bool Aurora { get; private set; }
    internal static bool Fog { get; private set; }
    internal static bool Dlc { get; private set; }
    internal static bool Free { get; private set; }
    internal static bool OpenJournal() => FieldJournal.Open(engine);
    internal static bool ReadNote(QuestDef quest) => FieldNotes.Read(engine, quest);
    internal static void CloseNote() => FieldNotes.Close();

    internal static string Objective(QuestDef quest)
    {
        if (quest is MainQuestDef { Chapter: 7 } && !Dlc)
            return T("塔台最后一封电报抄送到了黑岩监狱。去传达室找《零号档案》。",
                "The tower sent a copy to Blackrock Prison. Find Archive Zero at the gatehouse.");
        if (quest is MainQuestDef { Chapter: 3 } && RpgSaveStore.Active is { } save && !save.Rules.StartsInfected)
            return T("在沿海公路找到《冻僵的实验手记》。用锅熬一份抗毒汤，或用血清清除感染。",
                "Find the frozen field notes on Coastal Highway. Cook an elemental broth or cure the infection with serum.");
        if (quest is MainQuestDef { Chapter: 9 } && RpgSaveStore.Active is { } current && !current.Rules.AuroraForge)
            return T("亲手制作一件破格装备，仔细检查它。带上它去灰烬峡谷金矿或黑岩监狱找最后一封信。",
                "Craft and examine an artifact. Carry it to the Ash Canyon gold mine or Blackrock Prison to find the last letter.");
        return T(quest.ObjectiveZh, quest.ObjectiveEn);
    }

    private static bool HasDlc()
    {
        var manager = OptionalContentManager.Instance;
        var installed = manager?.InstalledContent;
        return installed != null && (installed.ContainsKey("DLC01") || installed.ContainsKey("2091330"));
    }

    private static bool Night(TimeOfDay clock)
    {
        var a = GameManager.GetAuroraManager();
        return clock != null && clock.IsNight() && a != null && a.AuroraIsActive();
    }

    internal static void Tick(RpgSave s, TimeOfDay clock, bool free)
    {
        Free = free;
        if (Time.unscaledTime >= nextSample || engine == null)
        {
            nextSample = Time.unscaledTime + .45f;
            var player = GameManager.GetPlayerTransform();
            var weather = GameManager.GetWeatherComponent();
            if (player == null || weather == null) return;
            scene = GameManager.m_ActiveScene;
            if (string.IsNullOrEmpty(scene)) return;
            scene = GameManager.StripOptFromSceneName(scene);
            Dlc = HasDlc() || scene is "AirfieldRegion" or "MiningRegion" or "MountainPassRegion" or "AFHangar"
                or "AirfieldWoodCabinA" or "MineConcentratorBuilding";
            if (engine == null)
            {
                engine = new QuestEngine(s, Dlc);
                engine.Completed += Completed;
            }
            var p = player.position;
            Aurora = Night(clock);
            Fog = weather.IsElectrostaticFog();
            bool fire = ToxinRuntime.NearFire();
            bool fishing = fire && !s.CompletedEggs.Contains("egg_ice_angler") &&
                UnityObject.FindObjectsOfType<IceFishingHole>().Any(h => h != null && (h.transform.position - p).sqrMagnitude <= 36);
            bool relic = engine.Main?.Chapter == 9 && s.QuestProgress.Identified.Count > 0 &&
                Workshop.InventoryItems().Any(g => GearBridge.Key(g) is { } id && s.QuestProgress.Identified.Contains(id));
            double now = clock.GetHoursPlayedNotPaused();
            engine.Observe(new(scene, p.x, p.y, p.z, weather.IsIndoorScene(), Aurora, Fog, weather.IsBlizzard(),
                fire, fishing, clock.GetDayNumber() - (clock.IsNightPostMidnight() ? 1 : 0), relic),
                double.IsNaN(lastHours) ? 0 : now - lastHours, Dlc);
            lastHours = now;
            WorldNotes.Sync(engine, player, weather.IsIndoorScene());
            if (s.PendingGear.Count != 0 && Time.unscaledTime >= nextDelivery)
            {
                nextDelivery = Time.unscaledTime + 5;
                Workshop.DeliverRewards(s);
            }
        }
        if (FieldNotes.Tick(s, free))
        {
            Free = false;
            return;
        }
        WorldNotes.Interact(engine, free);
    }

    private static void Completed(QuestDef quest)
    {
        var title = T(quest.TitleZh, quest.TitleEn);
        if (InterfaceManager.TryGetPanel<Panel_HUD>(out var hud) && hud != null)
            hud.RefreshMissionMessageNoLoc(T("已完成：", "Completed: ") + title, Color.white, false);
        ToxinRuntime.Notify(title + " · " + T(quest.RewardZh, quest.RewardEn));
        if (quest is EasterEggDef) FieldNotes.Request(quest);
    }

    internal static void Eating(GearItem gear)
    {
        if (gear != null && engine != null && gear.name.Contains("Sardines", StringComparison.OrdinalIgnoreCase))
            engine.Eat(gear.name, GameManager.GetWeatherComponent()?.IsIndoorEnvironment() == true, ToxinRuntime.NearFire());
    }

    internal static void Flash(FlashlightItem item)
    {
        if (engine != null && item.m_GearItem != null && item.m_GearItem == GearBridge.Held())
            engine.Toggle(Time.unscaledTime, Night(GameManager.GetTimeOfDayComponent()));
    }

    internal static void Clear()
    {
        FlashlightToggle.Reset();
        FieldJournal.Clear();
        FieldNotes.Clear();
        WorldNotes.Clear();
        engine?.Dispose();
        engine = null;
        scene = null;
        lastHours = double.NaN;
        nextDelivery = nextSample = 0;
        Free = Aurora = Fog = Dlc = false;
        RpgPanel.ResetJournal();
    }
}

[HarmonyPatch]
internal static class FlashlightToggle
{
    private static IntPtr pending;
    private static FlashlightItem.State before;
    internal static void Reset() => pending = IntPtr.Zero;

    [HarmonyPrefix, HarmonyPatch(typeof(FlashlightItem), nameof(FlashlightItem.Toggle))]
    private static void Begin(FlashlightItem __instance)
    {
        pending = __instance.Pointer;
        before = __instance.m_State;
    }

    // First-person hands finish switching the light in an animation callback, after Toggle returns.
    [HarmonyPostfix, HarmonyPatch(typeof(FlashlightItem), nameof(FlashlightItem.OnTurnOnCompleteCallback))]
    private static void On(FlashlightItem __instance) => Count(__instance);

    [HarmonyPostfix, HarmonyPatch(typeof(FlashlightItem), nameof(FlashlightItem.OnTurnOffCompleteCallback))]
    private static void Off(FlashlightItem __instance) => Count(__instance);

    [HarmonyPostfix, HarmonyPatch(typeof(FlashlightItem), nameof(FlashlightItem.Toggle))]
    private static void Count(FlashlightItem __instance)
    {
        if (pending != __instance.Pointer || __instance.m_State == before) return;
        Reset();
        QuestRuntime.Flash(__instance);
    }
}
