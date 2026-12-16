using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using ModData;
using RarityRpg.Toxin;

namespace RarityRpg.Core;

public static class RpgSaveStore
{
    private static readonly ModDataManager Data = new("RarityRpg", false);
    private static string slot;
    public static RpgSave Current { get; private set; }
    public static MaterialBank Materials { get; private set; }
    internal static RpgSave Active => Current?.DifficultyId != null ? Current : null;

    internal static bool Ready(bool canLoad)
    {
        string name = SaveGameSystem.GetCurrentSaveName();
        if (string.IsNullOrEmpty(name)) return false;
        if (slot == name) return Current != null;
        if (slot != null) Mod.Reset();
        if (!canLoad) return false;
        slot = name;
        try
        {
            Current = RpgSave.FromJson(Data.Load("state"));
            Materials = new MaterialBank(Current);
            return true;
        }
        catch (Exception e)
        {
            // Leave the slot untouched on read failure, including subsequent autosaves.
            MelonLogger.Error($"[RarityRpg] Cannot read this slot: {e}");
            return false;
        }
    }

    internal static void Reset()
    {
        Current = null;
        Materials = null;
        slot = null;
    }

    internal static void Save()
    {
        if (Active == null || SaveGameSystem.GetCurrentSaveName() != slot) return;
        try
        {
            var clock = GameManager.GetTimeOfDayComponent();
            if (clock != null) ToxinEngine.Advance(Current, clock.GetHoursPlayedNotPaused());
            if (!Data.Save(Current.ToJson(), "state")) MelonLogger.Error("[RarityRpg] ModData rejected save");
        }
        catch (Exception e) { MelonLogger.Error($"[RarityRpg] Save failed: {e}"); }
    }

    [HarmonyPatch(typeof(SaveGameSlots), nameof(SaveGameSlots.WriteSlotToDisk), typeof(SlotData), typeof(SaveGameSlots.Timestamp))]
    private static class Write
    {
        private static void Prefix() => Save();
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.LoadMainMenu))]
    private static class Menu
    {
        private static void Prefix() => Mod.Reset();
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.LoadSaveGameSlot), typeof(string), typeof(int))]
    private static class Reload
    {
        private static void Prefix() => Mod.Reset();
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.LoadSaveGameSlot), typeof(SaveSlotInfo))]
    private static class ReloadFromMenu
    {
        private static void Prefix() => Mod.Reset();
    }
}
