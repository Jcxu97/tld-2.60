using HarmonyLib;
using Il2Cpp;
using RarityRpg.Core;
using UnityEngine;
using MissionList = Il2CppSystem.Collections.Generic.List<Il2Cpp.Panel_Log.LogMissionInfo>;

namespace RarityRpg.Quests;

// The same prefabs are reused for story missions, challenges and ordinary notes.
internal sealed class FieldTextLayout
{
    private readonly Dictionary<int, Action> originals = new();

    internal void Keep(GameObject control)
    {
        if (control == null || originals.ContainsKey(control.GetInstanceID())) return;
        var visible = control.activeSelf;
        var position = control.transform.localPosition;
        originals.Add(control.GetInstanceID(), () =>
        {
            if (control == null) return;
            control.transform.localPosition = position;
            control.SetActive(visible);
        });
    }

    internal void Keep(UILabel label)
    {
        if (label == null || originals.ContainsKey(label.GetInstanceID())) return;
        var text = label.text;
        var pos = label.transform.localPosition;
        var font = label.mFontSize;
        var asian = label.fontSizeAsianOverride;
        var width = label.width;
        var height = label.height;
        var overflow = label.overflowMethod;
        var alignment = label.alignment;
        var spacing = label.spacingY;
        var pivot = label.pivot;
        originals.Add(label.GetInstanceID(), () =>
        {
            if (label == null) return;
            label.fontSize = font;
            label.fontSizeAsianOverride = asian;
            label.spacingY = spacing;
            label.overflowMethod = overflow;
            label.pivot = pivot;
            label.alignment = alignment;
            label.width = width;
            label.height = height;
            label.transform.localPosition = pos;
            label.text = text;
            label.ProcessText();
        });
    }

    internal void Size(UILabel label, int font, int width, int height)
    {
        if (label == null) return;
        Keep(label);
        label.fontSize = font;
        label.fontSizeAsianOverride = font;
        label.overflowMethod = UILabel.Overflow.ShrinkContent;
        label.width = width;
        label.height = height;
    }

    internal void Restore()
    {
        foreach (var restore in originals.Values) restore();
        originals.Clear();
    }
}

// The challenge log has one native page. Give it a temporary list only for this
// visit; UpdateMissionInfo clears the list it receives, including vanilla entries.
[HarmonyPatch]
internal static class FieldJournal
{
    private static Panel_Log panel;
    private static MissionList original;
    private static bool entering, reading;
    private static int index, openedFrame;
    private static (bool Toggle, Panel_Log.CollectionsType Section, int Row, int Cell)? bookmark;
    private static readonly List<QuestDef> entries = new();
    private static readonly FieldTextLayout layout = new();
    private static Vector3 objectivesPosition;

    private static IEnumerable<QuestDef> Active(QuestEngine engine) =>
        engine.All.Where(q => engine.Available(q) &&
            (q is not SideQuestDef || engine.Read(q) || engine.CanCopy(q)));

    internal static string Preview(RpgSave save)
    {
        if (QuestRuntime.Engine is not { } engine) return "";
        var active = Active(engine);
        var q = active.FirstOrDefault(q => q.Id == save.TrackedQuestId) ?? active.FirstOrDefault();
        return q == null ? T("调查已经结束。翻开笔记，重读沿途留下的记录。",
            "The investigation is over. Open the journal to revisit the records.") :
            T(q.TitleZh, q.TitleEn) + "\n\n" + QuestRuntime.Objective(q);
    }

    private static void Rebuild(QuestEngine engine)
    {
        entries.Clear();
        entries.AddRange(Active(engine));
        entries.AddRange(engine.All.Where(engine.Done));
        entries.Add(null); // The first medical report is always available for re-reading.
    }

    internal static bool Open(QuestEngine engine) => Show(engine, null);

    private static bool Show(QuestEngine engine, Panel_Log archive)
    {
        var save = RpgSaveStore.Active;
        if (engine == null || save == null || panel != null) return false;
        var log = archive ?? InterfaceManager.LoadPanel<Panel_Log>();
        if (log == null || log.IsEnabled() != (archive != null) ||
            log.m_MissionsSectionObject == null || log.m_MissionNameLabel == null ||
            log.m_MissionDescriptionLabel == null || log.m_ChecklistEntries == null) return false;

        Rebuild(engine);
        index = Math.Max(0, entries.FindIndex(q => engine.Available(q) && q.Id == save.TrackedQuestId));
        if (archive != null) bookmark = (log.m_CollectionsToggle, log.m_CollectionsCurrType,
            log.m_LogGridNumRowsScrolled, log.m_LogGridItemIndex);
        reading = false;
        panel = log;
        original = log.m_MissionsInfoList;
        layout.Keep(log.m_TimerObject);
        if (log.m_ObjectiveTransform != null)
        {
            objectivesPosition = log.m_ObjectiveTransform.localPosition;
            layout.Keep(log.m_ObjectiveTransform.gameObject);
        }
        foreach (var row in log.m_ChecklistEntries)
        {
            if (row == null) continue;
            layout.Keep(row.gameObject);
            layout.Keep(row.m_ActiveSpriteObj);
            layout.Keep(row.m_CompletedSpriteObj);
            layout.Keep(row.m_CountLabel?.transform.parent.gameObject);
            layout.Keep(row.m_NameLabel);
            layout.Keep(row.m_CountLabel);
        }
        layout.Keep(log.m_PageHeader);
        layout.Keep(log.m_MainObjectiveLabel);
        layout.Keep(log.m_MissionNameLabel);
        layout.Keep(log.m_MissionNameHeaderLabel);
        layout.Keep(log.m_MissionDescriptionLabel);
        log.m_MissionsInfoList = new MissionList();
        openedFrame = Time.frameCount;
        entering = true;
        try
        {
            if (archive == null) log.EnableFromRadial(PanelLogState.DayListStats);
            log.EnterState(PanelLogState.Missions);
            if (log.IsEnabled() && log.m_State == PanelLogState.Missions)
            {
                Render(engine, save);
                return true;
            }
        }
        finally
        {
            entering = false;
            if (log == null || !log.IsEnabled() || log.m_State != PanelLogState.Missions) Clear();
        }
        return log.IsEnabled();
    }

    // EnterState(Missions) would otherwise redirect straight to the official Tales tab.
    [HarmonyPrefix, HarmonyPatch(typeof(Panel_MissionsStory), nameof(Panel_MissionsStory.AreTalesAvailable))]
    private static bool StayInLog(ref bool __result)
    {
        if (!entering) return true;
        __result = false;
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Panel_Log), nameof(Panel_Log.UpdateMissionsPage))]
    private static bool Refresh(Panel_Log __instance)
    {
        if (__instance != panel || QuestRuntime.Engine == null || RpgSaveStore.Active == null) return true;
        Render(QuestRuntime.Engine, RpgSaveStore.Active);
        return false;
    }

    private static void Render(QuestEngine engine, RpgSave save)
    {
        var q = entries[index];
        bool report = q == null;
        if (report) save.QuestProgress.MedicalRecordRead = true;
        bool done = !report && engine.Done(q);
        bool read = report || engine.Read(q);
        string title = report ? FieldNotes.ReportTitle : T(q.TitleZh, q.TitleEn);
        string body = report ? FieldNotes.Report(save) :
            reading ? T(q.NoteBodyZh, q.NoteBodyEn) :
            done ? T(q.RewardZh, q.RewardEn) : QuestRuntime.Objective(q);
        string note = report ? FieldNotes.ReportTitle : T(q.NoteTitleZh, q.NoteTitleEn);
        string action = read ? T("阅读", "Read") : engine.CanCopy(q) ? T("抄录", "Copy") : "";
        string counter = $"{index + 1}/{entries.Count}";
        var keys = new List<string>();
        var values = new List<string>();
        var checks = new List<bool>();
        void Row(string text, string value, bool complete)
        {
            keys.Add(text);
            values.Add(value);
            checks.Add(complete);
        }
        if (reading) Row(T("返回目标", "Objectives"), "[R]", true);
        else if (!report)
        {
            if (q.RequireAction != "kill_boss_and_pages")
                Row(action == "" ? note : action + " · " + note, action == "" ? "" : "[R]", read);
            if (!done && q.RequireAction != "checkin_only")
            {
                var (count, goal) = engine.Progress(q);
                Row(T("进度", "Progress"), $"{Math.Min(count, goal):0.#}/{goal}", count >= goal);
            }
            if (!done) Row(save.TrackedQuestId == q.Id ? T("取消追踪", "Unpin") : T("追踪", "Track"), T("空格", "Space"), save.TrackedQuestId == q.Id);
            else Row(T("已完成", "Completed"), "", true);
        }
        Row(T("左右键翻页", "Left / right to turn page"), counter, false);
        panel.UpdateMissionInfo(title, body, keys.ToArray(), values.ToArray(), checks.ToArray());
        panel.m_MissionsSectionObject.SetActive(true);
        panel.m_TimerObject?.SetActive(false);
        if (panel.m_PageHeader != null) panel.m_PageHeader.text = T("霜蚀纪元", "Frostblight Era");
        bool longPage = report || reading;
        if (panel.m_ObjectiveTransform != null)
            panel.m_ObjectiveTransform.localPosition = objectivesPosition + new Vector3(0, longPage ? -202 : 0, 0);
        if (panel.m_MainObjectiveLabel != null)
        {
            layout.Size(panel.m_MainObjectiveLabel, 19, 340, 30);
            panel.m_MainObjectiveLabel.text = longPage ? T("调查笔记", "Field notes") :
                done ? T("结案记录", "Completed") : T("当前目标", "Objectives");
        }
        layout.Size(panel.m_MissionNameLabel, 21, 395, 32);
        layout.Size(panel.m_MissionNameHeaderLabel, 21, 395, 32);
        panel.m_MissionNameLabel.text = title;
        if (panel.m_MissionNameHeaderLabel != null) panel.m_MissionNameHeaderLabel.text = title;
        layout.Size(panel.m_MissionDescriptionLabel, 18, 394, longPage ? 312 : 118);
        panel.m_MissionDescriptionLabel.alignment = NGUIText.Alignment.Left;
        panel.m_MissionDescriptionLabel.text = body;
        panel.m_MissionDescriptionLabel.ProcessText();
        var rows = panel.m_ChecklistEntries;
        float y = -panel.m_ChallengeChecklistOffsetY;
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            if (row == null) continue;
            row.gameObject.SetActive(i < keys.Count);
            if (i >= keys.Count) continue;
            layout.Size(row.m_NameLabel, 17, 240, 26);
            layout.Size(row.m_CountLabel, 16, 74, 22);
            y += row.UpdateEntry(keys[i], values[i], checks[i], y, Math.Max(10, panel.m_ChallengeChecklistVerticalSpacing));
        }
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Panel_Log), nameof(Panel_Log.DoControlsMissions))]
    private static bool Controls(Panel_Log __instance)
    {
        if (__instance != panel || Time.frameCount == openedFrame || QuestRuntime.Engine is not { } engine ||
            RpgSaveStore.Active is not { } save) return true;
        if (Input.GetKeyDown(KeyCode.J) || InputManager.GetEscapePressed(panel))
        {
            if (bookmark.HasValue) panel.OnBack();
            else panel.ExitInterface();
            return false;
        }
        int delta = Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.PageUp) ||
            InputManager.GetLeftPressed(panel) || Input.mouseScrollDelta.y > 0 ? -1 :
            Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.PageDown) ||
            InputManager.GetRightPressed(panel) || Input.mouseScrollDelta.y < 0 ? 1 : 0;
        var q = entries[index];
        if (delta != 0)
        {
            index = (index + delta + entries.Count) % entries.Count;
            reading = false;
        }
        else if (q != null && Input.GetKeyDown(KeyCode.R) && (engine.Read(q) || engine.Collect(q)))
        {
            if (engine.Done(q))
            {
                Rebuild(engine);
                index = entries.IndexOf(q);
            }
            reading = !reading;
        }
        else if (q != null && engine.Available(q) && Input.GetKeyDown(KeyCode.Space))
            save.TrackedQuestId = save.TrackedQuestId == q.Id ? "" : q.Id;
        else return true;
        Render(engine, save);
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Panel_Log), nameof(Panel_Log.EnterState))]
    private static bool ChangePage(Panel_Log __instance, PanelLogState __0)
    {
        // Mouse clicks and controller confirmation both arrive here, via separate native paths.
        if (__0 == PanelLogState.ExamineCollectible && __instance.m_State == PanelLogState.CollectibleList &&
            FieldArchive.IsCasebook(__instance) && Show(QuestRuntime.Engine, __instance)) return false;
        if (__instance == panel && !entering && __0 != PanelLogState.Missions) Clear();
        return true;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Panel_Log), nameof(Panel_Log.OnBack))]
    private static bool Back(Panel_Log __instance)
    {
        if (__instance != panel || bookmark is not { } pos || __instance.m_State != PanelLogState.Missions)
            return true;
        Clear();
        var log = __instance;
        log.m_CollectionsCurrType = pos.Section;
        log.EnterState(PanelLogState.CollectibleList);
        // EnterState resets both the category toggle and the grid selection.
        log.m_CollectionsToggle = pos.Toggle;
        log.m_CollectionsCurrType = pos.Section;
        log.m_LogGridNumRowsScrolled = pos.Row;
        log.BuildCollectibleList(false);
        log.SetLogGridItemIndex(pos.Cell);
        log.UpdateCollectibleList();
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Panel_Log), nameof(Panel_Log.Enable))]
    private static void Disable(Panel_Log __instance, bool __0)
    {
        if (__instance == panel && !__0) Clear();
    }

    internal static void Clear()
    {
        layout.Restore();
        if (panel != null) panel.m_MissionsInfoList = original;
        original = null;
        panel = null;
        bookmark = null;
        entries.Clear();
        entering = reading = false;
    }
}
