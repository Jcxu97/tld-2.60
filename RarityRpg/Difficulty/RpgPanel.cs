using Il2Cpp;
using RarityRpg.Core;
using RarityRpg.Toxin;
using UnityEngine;
using Settings = RarityRpg.Core.Settings;

namespace RarityRpg.Difficulty;

internal static partial class RpgPanel
{
    private enum Page { Hidden, Select, Supplies }
    private static Page page;
    private static int selected;
    private static RpgSave choosing;
    private static Panel_Confirmation.CallbackDelegate accept;
    private static bool previousCursor;
    private static CursorLockMode previousLock;
    private static PlayerManager owner;
    private static GUIStyle label, heading, button;
    private static readonly Color Purple = new(.74f, .45f, 1f);
    private static readonly Color Slate = new(.045f, .065f, .10f, .98f);

    internal static void Update(RpgSave s, bool free)
    {
        if (page != Page.Hidden)
        {
            if (owner == null || owner.GetControlMode() != PlayerControlMode.Locked || GameManager.m_IsPaused)
            {
                Close();
                return;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (page == Page.Supplies && tab < Tab.Journal && Time.unscaledTime >= refreshAt) RefreshWorkshop(s);
            if (page == Page.Supplies && (Input.GetKeyDown(KeyCode.F8) || Input.GetKeyDown(KeyCode.Escape) ||
                tab == Tab.Journal && Input.GetKeyDown(KeyCode.J))) Close();
            else if (page == Page.Supplies && Input.GetKeyDown(KeyCode.J)) OpenJournal(s);
            return;
        }
        if (!free) return;
        if (s.DifficultyId == null)
        {
            if (Settings.Instance.immersive && NativeChoice(s)) return;
            selected = Math.Clamp(Settings.Instance.preset, 0, 3);
            page = Page.Select;
        }
        else if (pendingNote == null && Input.GetKeyDown(KeyCode.J) && Quests.QuestRuntime.OpenJournal()) return;
        else if (pendingNote != null || Input.GetKeyDown(KeyCode.J))
        {
            page = Page.Supplies;
            OpenJournal(s);
        }
        else if (Input.GetKeyDown(KeyCode.F8))
        {
            page = Page.Supplies;
            tab = Tab.Materials;
            message = "";
            RefreshWorkshop(s);
        }
        else return;
        previousCursor = Cursor.visible;
        previousLock = Cursor.lockState;
        owner = GameManager.GetPlayerManagerComponent();
        if (owner == null) { page = Page.Hidden; return; }
        owner.SetControlMode(PlayerControlMode.Locked);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private static bool NativeChoice(RpgSave save)
    {
        var panel = InterfaceManager.LoadPanel<Panel_Confirmation>();
        if (panel == null) return false;
        if (panel.IsEnabled() || panel.m_ConfirmationRequests.Count > 0) return true;
        // The second native button dismisses the page. Show the next option once control returns.
        selected = choosing == save ? (selected + 1) % DifficultyCatalog.All.Count : Math.Clamp(Settings.Instance.preset, 0, 3);
        choosing = save;
        var choice = (DifficultyId)selected;
        accept = (Action)(() =>
        {
            if (choosing != save || RpgSaveStore.Current != save || selected != (int)choice) return;
            var clock = GameManager.GetTimeOfDayComponent();
            if (clock == null || !save.Choose(choice, clock.GetHoursPlayedNotPaused())) return;
            choosing = null;
            accept = null;
            RpgSaveStore.Save();
        });
        panel.AddConfirmation(Panel_Confirmation.ConfirmationType.Confirm, "RPG_IntroTitle" + choice, "RPG_Intro" + choice,
            null, Panel_Confirmation.ButtonLayout.Button_2, "RPG_Begin", "RPG_Next",
            Panel_Confirmation.Background.Transperent, accept, null);
        return true;
    }

    internal static void Close()
    {
        choosing = null;
        accept = null;
        if (page == Page.Hidden) return;
        page = Page.Hidden;
        foods.Clear();
        equipment.Clear();
        if (owner != null && owner.GetControlMode() == PlayerControlMode.Locked)
            owner.ReturnToNormalControlMode(PlayerControlMode.Locked);
        owner = null;
        Cursor.lockState = previousLock;
        Cursor.visible = previousCursor;
    }

    internal static void Draw()
    {
        if (RpgSaveStore.Current is not { } s || GameManager.IsMainMenuActive() || GameManager.IsEmptySceneActive() ||
            GameManager.s_IsGameplaySuspended || InterfaceManager.IsPanelEnabled<Panel_Loading>()) return;
        bool status = InterfaceManager.IsPanelEnabled<Panel_Affliction>() || InterfaceManager.IsPanelEnabled<Panel_FirstAid>();
        if (page == Page.Hidden && (!s.DifficultyId.HasValue || !status &&
            (GameManager.m_IsPaused || InterfaceManager.IsOverlayActiveImmediate()))) return;
        if (page == Page.Hidden && !status && (!InterfaceManager.TryGetPanel<Panel_HUD>(out var hud) ||
            hud == null || hud.m_HudDisplayMode is HudDisplayMode.Off or HudDisplayMode.ScreenShot or HudDisplayMode.Subtitles)) return;
        float scale = Math.Min(Screen.width / 1280f, Screen.height / 720f);
        if (scale <= 0) return;
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, richText = true, alignment = TextAnchor.MiddleLeft };
            button = new GUIStyle(GUI.skin.button) { fontSize = 17, wordWrap = true, richText = true };
            foreach (var family in new[] { "Microsoft YaHei", "SimHei", "SimSun" })
            {
                try
                {
                    Font font = Font.CreateDynamicFontFromOSFont(family, 22);
                    if (font == null || !font.HasCharacter('寒')) continue;
                    UnityObject.DontDestroyOnLoad(font);
                    label.font = button.font = font;
                    break;
                }
                catch (Exception) { /* Keep the game's GUI skin when OS fonts are unavailable. */ }
            }
        }
        heading ??= new GUIStyle(label) { fontSize = 23, alignment = TextAnchor.MiddleCenter };
        var matrix = GUI.matrix;
        var color = GUI.color;
        int depth = GUI.depth;
        try
        {
            GUI.color = Color.white;
            GUI.depth = -300;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float w = Screen.width / scale, h = Screen.height / scale;
            if (page == Page.Hidden) DrawHud(s, w, h, status);
            else
            {
                float x = (w - 720) / 2, y = (h - 530) / 2;
                Fill(new Rect(x, y, 720, 530), Slate);
                Fill(new Rect(x, y, 720, 4), Purple);
                x += 30;
                y += 18;
                if (page == Page.Select) Choose(s, x, y);
                else WorkshopPanel(s, x, y);
            }
        }
        finally { GUI.matrix = matrix; GUI.color = color; GUI.depth = depth; }
    }

    private static void Choose(RpgSave s, float x, float y)
    {
        GUI.Label(new Rect(x, y, 660, 54), T("选择 RPG 难度", "Choose RPG difficulty"), heading);
        GUI.Label(new Rect(x, y + 58, 660, 42), T("确认后本存档不能更改难度。", "Your choice is permanent for this save."), label);
        foreach (var r in DifficultyCatalog.All)
        {
            string deadline = r.StartsInfected ? T($"开局中毒 · {r.DeadlineDays} 天", $"Infected · {r.DeadlineDays} days")
                : r.Id == DifficultyId.Casual ? T("草药茶解毒", "Herbal tea cures") : T("单元素解毒", "One-element cure");
            string title = DifficultyName(r.Id, Zh) + "    " + deadline + T($"    变异率 {r.MutationChance:P0}", $"    Mutants {r.MutationChance:P0}");
            float top = y + 110 + (int)r.Id * 74;
            if (selected == (int)r.Id) Fill(new Rect(x - 6, top, 5, 54), Purple);
            if (GUI.Button(new Rect(x, top, 660, 54), title, button)) selected = (int)r.Id;
        }
        if (!Click(x, y + 440, 660, T("确认并锁定 · ", "Confirm and lock · ") + DifficultyName((DifficultyId)selected, Zh))) return;
        var clock = GameManager.GetTimeOfDayComponent();
        if (clock == null || !s.Choose((DifficultyId)selected, clock.GetHoursPlayedNotPaused())) return;
        RpgSaveStore.Save();
        Close();
    }

    private static void Supplies(RpgSave s, float x, float y)
    {
        GUI.Label(new Rect(x, y + 45, 660, 45), Status(s), label);
        foreach (var id in Enum.GetValues<MaterialId>())
        {
            int i = (int)id;
            GUI.Label(new Rect(x + 165 * (i / 4), y + 92 + i % 4 * 42, 164, 42),
                $"{NameOf(id)}  × {RpgSaveStore.Materials.Count(id)}", label);
        }
        if (s.Rules.Id == DifficultyId.Casual)
            GUI.Label(new Rect(x, y + 290, 660, 88), T("饮用玫瑰果茶、灵芝茶或食用元素食物可清毒。",
                "Drink rose hip or reishi tea, or eat elemental food to cure the infection."), label);
        else
        {
            bool standard = s.Rules.Id == DifficultyId.Standard;
            string formula = standard ? T("任一元素", "Any element") : T("焰晶 + 翠灵 + 霜核", "Ember + verdant + frost");
            if (s.ToxinStage == Infection.Secondary) formula += T(" + 秘金碎屑", " + mithril");
            GUI.Label(new Rect(x, y + 282, 660, 40), formula + T(" + 净水 0.25 L · 靠近火源", " + 0.25 L potable water · near fire"), label);
            for (int i = 0; i < (standard ? 4 : 1); i++)
            {
                var id = (MaterialId)i;
                string text = standard ? NameOf(id) : T("熬制并饮用血清", "Brew and drink serum");
                if (Click(x + i * 165, y + 330, standard ? 162 : 660, text))
                {
                    if (ToxinRuntime.Brew(s, id)) { Close(); return; }
                    failureUntil = Time.unscaledTime + 3;
                }
            }
            if (Time.unscaledTime < failureUntil)
                GUI.Label(new Rect(x, y + 380, 660, 52), T("需已感染、材料和净水充足，且在燃烧火源 3 米内。",
                    "Requires infection, ingredients, potable water and a lit fire within 3 m."), label);
        }

    }

    private static float failureUntil;
    private static bool Click(float x, float y, float w, string text) => GUI.Button(new Rect(x, y, w, 46), text, button);

    private static void DrawHud(RpgSave s, float w, float h, bool details)
    {
        var slot = new Rect(310, h - 87, 128, 56);
        bool hover = slot.Contains(Event.current.mousePosition);
        if (Event.current.type != EventType.Repaint) return;
        if (!details) Blueprints.CompassHud.Draw(w, h, label);
        if (!details) DrawQuestHud(s, w, h);
        if (s.ToxinLevel >= 40 && !details)
        {
            float alpha = (.5f + .5f * Mathf.Sin(Time.unscaledTime * 2.3f)) * (s.ToxinLevel >= 75 ? .42f : .20f);
            for (int i = 0; i < 6; ++i)
            {
                var tint = new Color(.57f, .12f, .85f, alpha * (6 - i) / 6);
                Fill(new Rect(i * 5, 0, 5, h), tint);
                Fill(new Rect(w - (i + 1) * 5, 0, 5, h), tint);
            }
        }
        if (Settings.Instance.immersive && (!details || InterfaceManager.IsPanelEnabled<Panel_FirstAid>())) return;
        Fill(slot, Slate);
        Fill(new Rect(slot.x + 8, slot.y + 44, 112, 5), new Color(.21f, .18f, .28f));
        Fill(new Rect(slot.x + 8, slot.y + 44, (float)s.ToxinLevel * 1.12f, 5), Purple);
        GUI.color = Purple;
        GUI.Label(new Rect(slot.x + 8, slot.y + 3, 118, 38), $"◆ {s.ToxinLevel:0.0}  F8", label);
        GUI.color = Color.white;
        if (!hover && !details) return;
        var hint = new Rect(slot.x, slot.y - 61, 650, 56);
        Fill(hint, Slate);
        GUI.Label(hint, Status(s), label);
    }

    private static void Fill(Rect area, Color tint)
    {
        var old = GUI.color;
        GUI.color = tint;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
