using HarmonyLib;
using Il2Cpp;
using RarityRpg.Core;

namespace RarityRpg.Quests;

// The journal rebuilds this UI list from Inventory each time it scrolls. Only project
// the archive into that list. Never insert a quest note into Inventory or its save data.
[HarmonyPatch]
internal static class FieldArchive
{
    private static readonly List<QuestDef> notes = new();
    private static Panel_Log owner;
    private static GearItem paper;
    private static int start;

    private static bool IsNotes(Panel_Log log) =>
        !log.m_CollectionsToggle || log.m_CollectionsCurrType == Panel_Log.CollectionsType.Notes;

    [HarmonyPostfix, HarmonyPatch(typeof(Panel_Log), nameof(Panel_Log.BuildCollectibleList))]
    private static void AddNotes(Panel_Log __instance)
    {
        var log = __instance;
        if (QuestRuntime.Engine is not { } engine || RpgSaveStore.Active is not { } save ||
            GameManager.IsMainMenuActive() || !IsNotes(log) || log.m_CollectibleGearItems == null ||
            log.m_LogGridItemList == null || log.m_NumColumns <= 0) return;
        Clear();
        if (save.QuestProgress.MedicalRecordRead) notes.Add(null);
        notes.AddRange(engine.All.Where(engine.Read));
        if (FieldNotes.Paper() is not { } carrier || carrier == null) return;
        owner = log;
        paper = carrier;
        var list = log.m_CollectibleGearItems;
        start = list.Count;
        int overflow = Math.Max(0, start + notes.Count + 1 - log.m_NumGridItemsVisible);
        int maxRow = (overflow + log.m_NumColumns - 1) / log.m_NumColumns;
        log.m_LogGridNumRowsScrolled = Math.Clamp(log.m_LogGridNumRowsScrolled, 0, maxRow);
        int offset = log.m_LogGridNumRowsScrolled * log.m_NumColumns;
        // The first projected item is the casebook, even before the first note is read.
        for (int i = 0; i <= notes.Count; ++i)
        {
            int slot = list.Count - offset;
            list.Add(paper);
            if (slot >= 0 && slot < log.m_NumGridItemsVisible && slot < log.m_LogGridItemList.Count)
                log.m_LogGridItemList[slot].SetupAsCollectibleEntry(list.Count, paper);
        }
        var scrollbar = log.m_ScrollbarCollectibles;
        if (scrollbar == null || maxRow == 0) return;
        // Vanilla sizes the slider from inventory notes alone, before the archive is appended.
        // Setting value here would re-enter BuildCollectibleList via the change callback.
        var slider = scrollbar.GetComponentInChildren<UIProgressBar>(true);
        if (slider != null)
        {
            slider.numberOfSteps = maxRow + 1;
            slider.mValue = (float)log.m_LogGridNumRowsScrolled / maxRow;
            slider.mIsDirty = true;
        }
        scrollbar.SetActive(true);
    }

    private static int Selection(Panel_Log log)
    {
        if (owner != log || paper == null || !IsNotes(log) || RpgSaveStore.Active == null) return -1;
        int index = log.GetCollectibleListTrueIndex() - start;
        return index >= 0 && index <= notes.Count && log.GetSelectedCollectibleGearItem() == paper ? index : -1;
    }

    internal static bool IsCasebook(Panel_Log log) => Selection(log) == 0;

    private static bool Selected(Panel_Log log, out string title, out string body)
    {
        title = body = "";
        int index = Selection(log);
        if (index < 0 || RpgSaveStore.Active is not { } save) return false;
        if (index == 0)
        {
            title = T("霜蚀纪元 · 调查笔记", "Frostblight Era · Field Journal");
            body = FieldJournal.Preview(save);
            return true;
        }
        var note = notes[index - 1];
        title = note == null ? FieldNotes.ReportTitle : T(note.NoteTitleZh, note.NoteTitleEn);
        body = note == null ? FieldNotes.Report(save) : T(note.NoteBodyZh, note.NoteBodyEn);
        return true;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Panel_Log), nameof(Panel_Log.UpdateCollectibleList))]
    private static void Preview(Panel_Log __instance)
    {
        if (!Selected(__instance, out var title, out var body)) return;
        __instance.m_CollectibleNameLabel.text = title;
        __instance.m_CollectibleDescLabel.text = body;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Panel_Log), nameof(Panel_Log.UpdateExamineCollectible))]
    private static void Examine(Panel_Log __instance)
    {
        if (!Selected(__instance, out var title, out var body)) return;
        __instance.m_CollectibleNameExamineLabel.text = title;
        __instance.m_CollectibleReadTextLabel.text = body;
        __instance.m_CollectibleReadTextLabel.ProcessText();
        __instance.UpdateExamineCollectibleSlider();
    }

    // Enable(false) still needs the selected gear to release the native inspect camera.
    [HarmonyPostfix, HarmonyPatch(typeof(Panel_Log), nameof(Panel_Log.Enable))]
    private static void Close(Panel_Log __instance, bool __0)
    {
        if (!__0 && owner == __instance) Clear();
    }

    internal static void Clear()
    {
        if (owner != null && paper != null && owner.m_CollectibleGearItems is { } list)
            while (list.Count > start && list[list.Count - 1] == paper)
                list.RemoveAt(list.Count - 1);
        owner = null;
        paper = null;
        notes.Clear();
    }
}
