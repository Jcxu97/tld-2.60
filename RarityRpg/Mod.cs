extern alias UnityCore;
global using UnityCore::UnityEngine;
global using UnityObject = UnityCore::UnityEngine.Object;
global using Random = System.Random;
global using Infection = RarityRpg.Core.Infection;
global using static RarityRpg.Core.I18n;
using Il2Cpp;
using MelonLoader;
using RarityRpg.Core;
using RarityRpg.Difficulty;
using RarityRpg.Blueprints;
using RarityRpg.Elements;
using RarityRpg.Toxin;
using RarityRpg.Wildlife;
using RarityRpg.Quests;

[assembly: MelonInfo(typeof(RarityRpg.Mod), "Rarity RPG", "0.2.0", "RarityRpg")]
[assembly: MelonGame("Hinterland", "TheLongDark")]

namespace RarityRpg;

public sealed class Mod : MelonMod
{
    public override void OnInitializeMelon()
    {
        Settings.Register();
        NativeMaterials.MaterialRuntime.Register();
        Immersion.NativeCooking.Register();
        RpgEvents.OnBlueprintUnlocked += Workshop.Unlock;
        RpgEvents.OnBlueprintCrafted += Workshop.Crafted;
    }

    public override void OnUpdate()
    {
        if (GameManager.IsMainMenuActive() || GameManager.IsEmptySceneActive() || GameManager.s_IsGameplaySuspended)
            return;
        var player = GameManager.GetPlayerManagerComponent();
        var clock = GameManager.GetTimeOfDayComponent();
        var condition = GameManager.GetConditionComponent();
        if (player == null || clock == null || condition == null || GameManager.SaveIsBlockedDueToRestoreGame()) return;
        if (condition.IsConsideredDead())
        {
            RpgPanel.Close();
            return;
        }
        bool free = !GameManager.m_IsPaused && player.GetControlMode() == PlayerControlMode.Normal &&
            !InterfaceManager.IsOverlayActiveImmediate();
        if (!RpgSaveStore.Ready(free)) return;
        var s = RpgSaveStore.Current;
        ItemText.Animate();
        RpgPanel.Update(s, free);
        if (!s.DifficultyId.HasValue || GameManager.m_IsPaused) return;
        NativeMaterials.MaterialRuntime.Tick(s);
        Equipment.Tick(s);
        ToxinRuntime.Tick(s, clock.GetHoursPlayedNotPaused(), condition);
        QuestRuntime.Tick(s, clock, free);
        WorldBossRuntime.Tick(s, clock);
        WildlifeRuntime.Tick(s, clock);
    }

    public override void OnGUI() => RpgPanel.Draw();
    public override void OnSceneWasUnloaded(int buildIndex, string sceneName) => ClearScene();
    public override void OnDeinitializeMelon()
    {
        RpgEvents.OnBlueprintUnlocked -= Workshop.Unlock;
        RpgEvents.OnBlueprintCrafted -= Workshop.Crafted;
        Reset();
    }

    internal static void ClearScene()
    {
        RpgPanel.Close();
        ItemText.Reset();
        Equipment.Reset();
        Immersion.FieldWork.Clear();
        NativeMaterials.MaterialRuntime.Clear();
        QuestRuntime.Clear();
        WorldBossRuntime.Clear();
        WildlifeRuntime.Clear();
        ToxinRuntime.Reset();
    }

    internal static void Reset()
    {
        ClearScene();
        RpgSaveStore.Reset();
    }
}
