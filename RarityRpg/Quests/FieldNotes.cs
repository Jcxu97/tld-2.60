using Il2Cpp;
using RarityRpg.Core;
using RarityRpg.Difficulty;
using UnityEngine;

namespace RarityRpg.Quests;

internal static class FieldNotes
{
    private static GearItem stationery;
    private static Panel_HUD reader;
    private static PlayerManager owner;
    private static QuestDef requested, current;
    private static float readyAt;
    private static int openedFrame;
    private static bool tried;
    private static readonly FieldTextLayout layout = new();
    private static UITexture backing, rule;

    internal static void Request(QuestDef quest) => requested = quest;

    // Only the reader and the journal need a vanilla carrier. Registering a real backer note
    // in the save would grant unrelated collectibles and duplicate them on the next visit.
    internal static GearItem Paper()
    {
        if (stationery != null || tried) return stationery;
        tried = true;
        foreach (string name in new[] { "GEAR_BackerNote1A", "GEAR_CanyonDeadClimberNote" })
        {
            var item = GearItem.InstantiateGearItem(name);
            if (item == null) continue;
            GearManager.Remove(item);
            item.gameObject.SetActive(false);
            if (item.m_NarrativeCollectibleItem != null)
            {
                stationery = item;
                break;
            }
            UnityObject.Destroy(item.gameObject);
        }
        return stationery;
    }

    internal static GameObject Model() => NativeMaterials.FieldModels.Paper();

    private static UITexture Backdrop(UILabel title, string name, int width, int height, float y, Color color)
    {
        var strip = NGUITools.AddWidget<UITexture>(title.transform.parent.gameObject, title.depth - 1);
        strip.name = name;
        strip.mainTexture = Texture2D.whiteTexture;
        strip.width = width;
        strip.height = height;
        strip.color = color;
        strip.transform.localPosition = new Vector3(0, y, 0);
        return strip;
    }

    private static void FormatNote(Panel_HUD hud, string heading, string contents)
    {
        var title = hud.m_CollectibleNoteObjectTitle;
        var body = hud.m_CollectibleNoteObjectText;
        // The scroll panel's top edge is at +220. Keep the title outside its clip area.
        backing = Backdrop(title, "FieldNotePaper", 686, 564, 18, new Color(.065f, .086f, .09f, .95f));
        rule = Backdrop(title, "FieldNoteRule", 590, 2, 237, new Color(.8f, .72f, .56f, .8f));
        rule.depth = title.depth;
        layout.Size(title, 25, 590, 42);
        title.transform.localPosition = new Vector3(0, 266, 0);
        title.alignment = NGUIText.Alignment.Left;
        title.text = heading;
        title.ProcessText();
        layout.Size(body, 19, 590, 450);
        body.overflowMethod = UILabel.Overflow.ResizeHeight;
        body.spacingY = 3;
        body.alignment = NGUIText.Alignment.Left;
        body.text = contents;
        body.ProcessText();
        hud.m_CollectibleNoteScrollView?.ResetPosition();
    }

    internal static string ReportTitle => T("卡特水电站 · 值班医嘱", "Carter Hydro Dam · Medical report");

    internal static string Report(RpgSave save)
    {
        int days = save.Rules.DeadlineDays;
        var prognosis = !save.Rules.StartsInfected
            ? T("你的样本暂时呈阴性。别徒手碰那些发光的组织。", "Your sample was clear. Do not touch the glowing tissue with bare hands.")
            : T($"你咳出的血里也有那些结晶。按现在的速度，你还剩大约 {days} 天。",
                $"I found the same crystals in the blood you coughed up. At this rate you have about {days} days.");
        return T("12 月 14 日，夜班\n\n第三名患者已经失去意识。样本在零下仍有活性。\n\n",
                   "December 14 · Night shift\n\nThe third patient lost consciousness. The samples are still active below freezing.\n\n") +
            prognosis + T("\n\n我把交接单留在神秘湖的营地办公室。去找它。路上留意发光的动物，带一份样本回来。\n\n—— 值班员",
                "\n\nI left my handover at the Camp Office on Mystery Lake. Find it. Watch for glowing animals on the way and bring back a sample.\n\n– Duty officer");
    }

    internal static bool Read(QuestEngine engine, QuestDef quest)
    {
        if (reader != null) return current == quest && reader.IsShowingCollectibleNote();
        var save = RpgSaveStore.Active;
        var player = GameManager.GetPlayerManagerComponent();
        if (save == null || engine == null || player == null ||
            player.GetControlMode() != PlayerControlMode.Normal ||
            !InterfaceManager.TryGetPanel<Panel_HUD>(out var hud) || hud == null || hud.IsShowingCollectibleNote() ||
            quest != null && !engine.Read(quest) && !engine.CanCopy(quest)) return false;
        var paper = Paper();
        if (paper == null || hud.m_CollectibleNoteObjectText == null || hud.m_CollectibleNoteObjectTitle == null)
            return false;
        hud.ShowCollectibleNote(paper);
        if (!hud.IsShowingCollectibleNote()) return false;
        reader = hud;
        current = quest;
        owner = player;
        openedFrame = Time.frameCount;
        owner.SetControlMode(PlayerControlMode.Locked);
        FormatNote(hud, quest == null ? ReportTitle : T(quest.NoteTitleZh, quest.NoteTitleEn),
            quest == null ? Report(save) : T(quest.NoteBodyZh, quest.NoteBodyEn));
        if (quest == null) save.QuestProgress.MedicalRecordRead = true;
        else if (!engine.Read(quest) && !engine.Collect(quest))
        {
            Close();
            return false;
        }
        return true;
    }

    internal static bool Tick(RpgSave save, bool free)
    {
        if (reader != null)
        {
            if (!reader.IsShowingCollectibleNote() || owner == null || owner.GetControlMode() != PlayerControlMode.Locked ||
                Time.frameCount > openedFrame && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E) ||
                Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || InputManager.GetPutBackPressed(owner) ||
                InputManager.GetPickupPressed(owner))) Close();
            else reader.UpdateCollectibleNote();
            return true;
        }
        if (!free) { readyAt = 0; return false; }
        if (requested == null && (save.QuestProgress.MedicalRecordRead || save.CollectedNotes.Count != 0)) return false;
        if (readyAt == 0) readyAt = Time.unscaledTime + 1f;
        if (Time.unscaledTime < readyAt) return false;
        var pending = requested;
        requested = null;
        readyAt = 0;
        if (QuestRuntime.ReadNote(pending)) return true;
        if (pending != null) RpgPanel.RequestNote(pending);
        return false;
    }

    internal static void Close()
    {
        layout.Restore();
        if (backing != null) UnityObject.Destroy(backing.gameObject);
        if (rule != null) UnityObject.Destroy(rule.gameObject);
        backing = rule = null;
        if (reader != null)
        {
            if (reader.IsShowingCollectibleNote()) reader.HideCollectibleNote(null);
            // HideCollectibleNote assumes that it is returning to a gear inspection.
            if (owner != null && !owner.IsInspectModeActive())
            {
                reader.m_InspectMode_StandardElementsParent?.SetActive(false);
                reader.m_InspectMode_InspectPrompts?.SetActive(false);
            }
        }
        if (owner != null && owner.GetControlMode() == PlayerControlMode.Locked)
            owner.ReturnToNormalControlMode(PlayerControlMode.Locked);
        reader = null;
        current = null;
        owner = null;
    }

    internal static void Clear()
    {
        Close();
        FieldArchive.Clear();
        if (stationery != null) UnityObject.Destroy(stationery.gameObject);
        stationery = null;
        requested = null;
        tried = false;
        readyAt = 0;
    }
}
