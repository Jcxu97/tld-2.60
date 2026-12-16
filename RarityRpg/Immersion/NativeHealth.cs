using HarmonyLib;
using Il2Cpp;
using RarityRpg.Core;
using RarityRpg.Blueprints;
using RarityRpg.Toxin;

namespace RarityRpg.Immersion;

// The native affliction enum indexes fixed-size arrays. Give frostblight its own row instead
// of aliasing a vanilla illness (which would also expose the wrong treatment buttons).
[HarmonyPatch(typeof(Panel_FirstAid), nameof(Panel_FirstAid.RefreshStatusLabels))]
internal static class NativeHealth
{
    internal static UILabel Line;
    private static void Postfix(Panel_FirstAid __instance)
    {
        var source = __instance.m_HungerStatusLabel;
        if (source == null) return;
        if (Line == null || Line.transform.parent != source.transform.parent)
        {
            if (RpgSaveStore.Active == null) return;
            var node = new GameObject("RarityRpg_Frostblight") { layer = source.gameObject.layer };
            node.transform.SetParent(source.transform.parent, false);
            Line = node.AddComponent<UILabel>();
            Line.ambigiousFont = source.ambigiousFont;
            Line.depth = source.depth + 1;
            Line.pivot = UIWidget.Pivot.Left;
            Line.transform.localPosition = source.transform.localPosition + new Vector3(646, -244, 0);
            Line.width = 472;
            Line.height = 58;
            Line.fontSize = 16;
            Line.alignment = NGUIText.Alignment.Left;
            Line.overflowMethod = UILabel.Overflow.ShrinkContent;
        }
        var s = RpgSaveStore.Active;
        Line.gameObject.SetActive(s != null);
        if (s == null) return;
        Line.color = s.ToxinLevel >= 75 ? new Color(1f, .49f, .4f) :
            s.ToxinLevel >= 40 ? new Color(1f, .79f, .55f) : new Color(.72f, .91f, 1f);
        var treatment = s.ToxinStage == Infection.Secondary ? T("血清需额外加入秘金", "Add mithril to the serum") :
            s.ToxinStage == Infection.Primary ? T("在火边用锅熬制血清", "Brew serum at a fire") :
            s.ToxinLevel > 0 ? T("请查看解毒配方", "Check your remedy") : "";
        Line.text = Status(s) + (treatment == "" ? "" : "\n" + treatment);
    }
}

[HarmonyPatch(typeof(Panel_Inventory_Examine), nameof(Panel_Inventory_Examine.Enable),
    typeof(bool), typeof(ComingFromScreenCategory))]
internal static class InspectRelic
{
    private static void Postfix(Panel_Inventory_Examine __instance, bool __0)
    {
        if (!__0 || RpgSaveStore.Active is not { } s) return;
        var gear = __instance.m_GearItem;
        if (gear != null && gear.m_InPlayerInventory && GearBridge.Saved(gear) is { Artifact: true, Unidentified: true })
            Workshop.Identify(s, gear);
    }
}
