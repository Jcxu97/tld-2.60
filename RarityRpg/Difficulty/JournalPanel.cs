using HarmonyLib;
using Il2Cpp;
using RarityRpg.Core;
using RarityRpg.Quests;
using RarityRpg.Wildlife;
using UnityEngine;

namespace RarityRpg.Difficulty;

internal static partial class RpgPanel
{
    private enum Section { Story, Tales, Side, Archive }
    private static Section section;
    private static QuestDef pendingNote, selection;
    private static Vector2 listScroll, textScroll, bossScroll;
    private static bool scrollToEntry;
    private static GUIStyle small, row, tracker, copy;
    internal static void RequestNote(QuestDef q) => pendingNote = q;

    internal static void ResetJournal()
    {
        pendingNote = selection = null;
        listScroll = textScroll = bossScroll = Vector2.zero;
        section = Section.Story;
    }

    private static void OpenJournal(RpgSave s)
    {
        tab = Tab.Journal;
        var engine = QuestRuntime.Engine;
        selection = pendingNote ?? engine?.All.FirstOrDefault(q => q.Id == s.TrackedQuestId) ?? engine?.Main;
        section = pendingNote != null ? Section.Archive : selection is DlcQuestDef ? Section.Tales :
            selection is SideQuestDef ? Section.Side : Section.Story;
        listScroll = textScroll = Vector2.zero;
        scrollToEntry = true;
        pendingNote = null;
    }

    private static void JournalStyles()
    {
        small ??= new GUIStyle(label) { fontSize = 15 };
        row ??= new GUIStyle(button) { fontSize = 15, alignment = TextAnchor.MiddleLeft };
        tracker ??= new GUIStyle(small) { alignment = TextAnchor.MiddleRight, wordWrap = false, clipping = TextClipping.Clip };
        copy ??= new GUIStyle(label) { fontSize = 17, alignment = TextAnchor.UpperLeft };
    }

    private static string ProgressText(QuestEngine e, QuestDef q)
    {
        if (e.Done(q)) return T("已完成", "Complete");
        if (!e.Available(q)) return T("未开启", "Locked");
        if (!e.Read(q) && q.RequireAction is not ("kill_boss_and_pages" or "artifact_and_checkin"))
            return e.CanCopy(q) ? T("可抄录", "Copy note") : T("找纸条 [0/1]", "Find note [0/1]");
        var (n, goal) = e.Progress(q);
        return $"[{Math.Min(n, goal):0.#}/{goal}]";
    }

    private static void Journal(RpgSave s, float x, float y)
    {
        var e = QuestRuntime.Engine;
        if (e == null) return;
        JournalStyles();
        if (!e.Dlc && section == Section.Tales) section = Section.Story;
        float width = 660f / (e.Dlc ? 4 : 3);
        int col = 0;
        foreach (var part in Enum.GetValues<Section>())
        {
            if (!e.Dlc && part == Section.Tales) continue;
            string name = part switch
            {
                Section.Story => T("主线 · 9", "Story · 9"), Section.Tales => T("远领土 · 3", "Tales · 3"),
                Section.Side => T("委托 · 12", "Side · 12"), _ => T("纸条与彩蛋", "Archive")
            };
            var area = new Rect(x + width * col++, y + 50, width - 4, 34);
            if (GUI.Button(area, name, button))
            {
                section = part;
                selection = part == Section.Story ? e.Main : part == Section.Tales ? e.Act : null;
                listScroll = textScroll = Vector2.zero;
                scrollToEntry = true;
            }
            if (section == part) Fill(new Rect(area.x, area.yMax, area.width, 2), Purple);
        }
        var entries = e.All.Where(q => section switch
        {
            Section.Story => q is MainQuestDef, Section.Tales => q is DlcQuestDef,
            Section.Side => q is SideQuestDef, _ => e.Read(q)
        }).ToList();
        if (entries.Count == 0)
        {
            GUI.Label(new Rect(x, y + 100, 660, 70), T("还没有读过的纸条。", "No notes collected yet."), label);
            return;
        }
        if (!entries.Contains(selection)) selection = entries[0];
        if (scrollToEntry)
        {
            listScroll.y = Math.Max(0, entries.IndexOf(selection) - 3) * 48;
            scrollToEntry = false;
        }
        listScroll = GUI.BeginScrollView(new Rect(x, y + 96, 232, 334), listScroll, new Rect(0, 0, 210, entries.Count * 48));
        for (int i = 0; i < entries.Count; ++i)
        {
            var q = entries[i];
            string name = section == Section.Archive ? T(q.NoteTitleZh, q.NoteTitleEn) : T(q.TitleZh, q.TitleEn);
            string prefix = s.TrackedQuestId == q.Id ? "◆ " : e.Done(q) ? "✓ " : e.CanCopy(q) ? "● " : "";
            if (GUI.Button(new Rect(4, i * 48, 206, 45), prefix + name, row))
            {
                selection = q;
                textScroll = Vector2.zero;
            }
            if (selection == q) Fill(new Rect(0, i * 48, 4, 45), Purple);
        }
        GUI.EndScrollView();
        var selected = selection;
        float right = x + 246;
        var title = T(selected.TitleZh, selected.TitleEn);
        string text = title + "  " + ProgressText(e, selected) + "\n\n";
        if (selected is not EasterEggDef) text += QuestRuntime.Objective(selected) + "\n\n";
        if (e.Read(selected)) text += "《" + T(selected.NoteTitleZh, selected.NoteTitleEn) + "》\n" +
            T(selected.NoteBodyZh, selected.NoteBodyEn) + "\n\n";
        text += T("奖励 · ", "Reward · ") + T(selected.RewardZh, selected.RewardEn);
        float height = copy.CalcHeight(new GUIContent(text), 390) + 14;
        textScroll = GUI.BeginScrollView(new Rect(right, y + 96, 414, 277), textScroll, new Rect(0, 0, 392, height));
        GUI.Label(new Rect(0, 0, 390, height), text, copy);
        GUI.EndScrollView();
        if (e.CanCopy(selected) && Click(right, y + 382, 208, T("抄录现场记录", "Copy field note")))
        {
            e.Collect(selected);
            textScroll = Vector2.zero;
        }
        if (e.Available(selected) && Click(right + 214, y + 382, 198,
            s.TrackedQuestId == selected.Id ? T("取消追踪", "Unpin") : T("固定追踪", "Pin quest")))
            s.TrackedQuestId = s.TrackedQuestId == selected.Id ? "" : selected.Id;
    }

    private static string Region(string scene) => scene switch
    {
        "LakeRegion" => T("神秘湖", "Mystery Lake"), "CoastalRegion" => T("沿海公路", "Coastal Highway"),
        "CrashMountainRegion" => T("林狼雪山", "Timberwolf Mtn"), "CanneryRegion" => T("荒凉水湾", "Bleak Inlet"),
        "AshCanyonRegion" => T("灰烬峡谷", "Ash Canyon"), "AirfieldRegion" => T("被遗忘的机场", "Airfield"),
        "BlackrockRegion" => T("黑岩监狱", "Blackrock"), "MarshRegion" => T("孤寂沼泽", "Forlorn Muskeg"),
        "RuralRegion" => T("宜人山谷", "Pleasant Valley"), "MountainPassRegion" => T("断绝通道", "Sundered Pass"),
        "WhalingStationRegion" => T("荒芜据点", "Desolation Point"), _ => "DLC"
    };

    private static void Bosses(RpgSave s, float x, float y)
    {
        JournalStyles();
        var all = ContentCatalog.Load().WorldBosses;
        bool cougar = WorldBossRuntime.Cougars;
        bossScroll = GUI.BeginScrollView(new Rect(x, y + 52, 660, 375), bossScroll, new Rect(0, 0, 636, all.Count * 52));
        for (int i = 0; i < all.Count; i++)
        {
            var def = all[i];
            var site = WorldBossEngine.Site(def, QuestRuntime.Dlc, cougar);
            var state = WorldBossEngine.Timer(s, def, s.LastHours, WorldBossRuntime.Days(def));
            string status = !WorldBossRuntime.Enabled(def) ? T("已关闭", "Off") : !site.Available ? T("需 DLC", "DLC required") :
                state.RespawnHours > s.LastHours ? T($"重生 {(state.RespawnHours - s.LastHours) / 24:0.0} 天",
                    $"Back in {(state.RespawnHours - s.LastHours) / 24:0.0} d") :
                state.DeadMask != 0 ? T("存活 1/2", "Alive 1/2") : T("存活", "Alive");
            float top = i * 52;
            if (i % 2 == 0) Fill(new Rect(0, top, 636, 50), new Color(.12f, .15f, .2f));
            GUI.Label(new Rect(6, top, 250, 50), T(def.TitleZh, def.TitleEn), small);
            string place = Region(site.Scene);
            if (site.Available && def.Species.Contains("Cougar") && site.Species[0] != Species.Cougar)
                place += site.Species[0] == Species.Timberwolf ? T("\n森林狼", "\nTimberwolf") : T("\n狼", "\nWolf");
            GUI.Label(new Rect(260, top, 147, 50), place, small);
            GUI.Label(new Rect(411, top, 128, 50), status, small);
            GUI.Label(new Rect(540, top, 96, 50), T($"讨伐 {state.Kills}", $"Kills {state.Kills}"), small);
        }
        GUI.EndScrollView();
    }

    private static void DrawQuestHud(RpgSave s, float w, float h)
    {
        if (!QuestRuntime.Free || QuestRuntime.Engine is not { } e) return;
        JournalStyles();
        if (!string.IsNullOrEmpty(s.TrackedQuestId) && e.All.FirstOrDefault(q => q.Id == s.TrackedQuestId) is { } q)
        {
            string objective = QuestRuntime.Objective(q);
            string prefix = T(q.TitleZh, q.TitleEn) + " · ";
            string suffix = "  " + ProgressText(e, q);
            int len = Math.Min(objective.Length, Zh ? 28 : 58);
            string line = prefix + objective[..len] + (len < objective.Length ? "…" : "") + suffix;
            float width = Math.Min(w - 40, tracker.CalcSize(new GUIContent(line)).x + 18);
            Fill(new Rect(w - width - 18, 82, width, 32), new Color(.04f, .06f, .10f, .78f));
            GUI.Label(new Rect(w - width - 26, 82, width, 32), line, tracker);
        }
        if (Core.Settings.Instance.immersive) return;
        var player = GameManager.GetPlayerTransform();
        if (player == null) return;
        var near = WorldBossRuntime.Actors.Where(a => a.Live && (a.Mutant.Ai.transform.position - player.position).sqrMagnitude <= 3600)
            .OrderBy(a => a.Index).Take(2).ToArray();
        for (int i = 0; i < near.Length; ++i)
        {
            var m = near[i].Mutant;
            float hp = Mathf.Clamp01(m.Ai.m_CurrentHP / m.Ai.m_MaxHP);
            float x = w / 2 - near.Length * 190 + i * 380;
            Fill(new Rect(x, 18, 366, 45), Slate);
            GUI.Label(new Rect(x + 8, 18, 354, 35), T(m.Boss.TitleZh, m.Boss.TitleEn) +
                (m.Boss.Twin ? $" {near[i].Index + 1}" : "") + $"    {hp:P0}", small);
            Fill(new Rect(x + 7, 52, 352 * hp, 6), new Color(.87f, .26f, .19f));
        }
    }
}

[HarmonyPatch(typeof(InputManager), nameof(InputManager.GetOpenJournalPressed))]
internal static class JournalKey
{
    private static void Postfix(ref bool __result)
    {
        if (__result && QuestRuntime.Engine != null && Input.GetKeyDown(KeyCode.J)) __result = false;
    }
}
