using Il2Cpp;
using RarityRework.Enums;
using RarityRpg.Core;
using RarityRpg.Wildlife;
using UnityEngine;

namespace RarityRpg.Blueprints;

internal static class CompassHud
{
    private readonly record struct Mark(Vector3 Point, Color Tint, string Symbol);
    private static readonly List<Mark> marks = new();
    private static float next;

    internal static void Reset() { marks.Clear(); next = 0; }
    private static Color ColorOf(Rarities tier) => tier switch
    {
        Rarities.Epic => new(.8f, .5f, 1), Rarities.Legendary => new(1, .8f, .25f),
        Rarities.Mythic => new(1, .36f, .45f), _ => Color.HSVToRGB(Time.unscaledTime % 1, .65f, 1)
    };

    internal static void Scan()
    {
        if (Time.unscaledTime < next) return;
        marks.Clear();
        next = Time.unscaledTime + 1;
        var player = GameManager.GetPlayerTransform();
        if (player == null) return;
        var origin = player.position;
        var animals = BaseAiManager.m_BaseAis;
        if (animals != null)
            for (int i = 0; i < animals.Count; i++)
            {
                var ai = animals[i];
                if (WildlifeRuntime.Find(ai) is not { Dead: false } mutant || !ai.isActiveAndEnabled || ai.m_CurrentHP <= 0) continue;
                Vector3 p = ai.transform.position;
                if (!EquipmentRules.Detect((p - origin).sqrMagnitude, true, mutant.Data.Tier)) continue;
                Color color = mutant.Data.Element switch
                {
                    Element.Ember => new(1, .42f, .22f), Element.Verdant => new(.36f, 1, .56f),
                    Element.Frost => new(.45f, .8f, 1), _ => ColorOf(Rarities.Unknown)
                };
                marks.Add(new(p, color, "◆"));
            }
        var gear = GearManager.m_Gear;
        if (gear != null)
            for (int i = 0; i < gear.Count; i++)
            {
                var g = gear[i];
                if (g == null || g.m_InPlayerInventory || g.m_InsideContainer || g.m_IsHidden || !g.gameObject.activeInHierarchy) continue;
                Vector3 p = g.transform.position;
                if ((p - origin).sqrMagnitude > 6400) continue;
                var tier = GearBridge.Tier(g);
                if (tier >= Rarities.Epic) marks.Add(new(p, ColorOf(tier), "●"));
            }
        var containers = ContainerManager.m_Containers;
        if (containers == null) return;
        for (int i = 0; i < containers.Count; i++)
        {
            var c = containers[i];
            if (c == null || !c.gameObject.activeInHierarchy) continue;
            Vector3 p = c.transform.position;
            if ((p - origin).sqrMagnitude > 6400) continue;
            var tier = Contents(c);
            if (tier >= Rarities.Epic) marks.Add(new(p, ColorOf(tier), "■"));
        }
    }

    internal static Rarities Contents(Container c)
    {
        var best = Rarities.None;
        var list = c.m_Items;
        if (list != null)
            for (int j = 0; j < list.Count; ++j)
            {
                var tier = GearBridge.Tier(list[j]?.m_GearItem);
                if (tier > best) best = tier;
            }
        return best;
    }

    internal static void Draw(float width, float height, GUIStyle style)
    {
        if (!Equipment.Has(Product.Compass) || marks.Count == 0) return;
        var camera = GameManager.GetMainCamera();
        if (camera == null) return;
        var t = camera.transform;
        var origin = t.position;
        var right = t.right;
        var forward = Vector3.Cross(right, Vector3.up);
        var old = GUI.color;
        foreach (var m in marks)
        {
            Vector3 d = m.Point - origin;
            float x = Vector3.Dot(d, right), y = -Vector3.Dot(d, forward);
            float norm = Math.Max(Math.Abs(x) / (width * .5f - 46), Math.Abs(y) / (height * .5f - 22));
            if (norm < .001f || d.sqrMagnitude > 6400) continue;
            GUI.color = m.Tint;
            GUI.Label(new Rect(width * .5f + x / norm - 36, height * .5f + y / norm - 16, 84, 32),
                $"{m.Symbol} {d.magnitude:0}m", style);
        }
        GUI.color = old;
    }
}
