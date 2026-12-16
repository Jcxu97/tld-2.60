using HarmonyLib;
using Il2Cpp;
using RarityRpg.Difficulty;
using UnityEngine;

namespace RarityRpg.Quests;

[HarmonyPatch]
internal static class WorldNotes
{
    private sealed record Paper(GameObject Object, Material Surface);
    private static readonly Dictionary<QuestDef, Paper> papers = new();
    internal static QuestDef Focus { get; private set; }

    internal static Vector3 Point(float[] xyz) => new(xyz[0], xyz[1], xyz[2]);
    internal static bool SnapToGround(Vector3 point, Transform player, bool inside, out Vector3 result)
    {
        float height = inside ? 1.4f : 6f;
        var hits = Physics.RaycastAll(point + Vector3.up * height, Vector3.down,
            height + (inside ? 3 : 18), ~0, QueryTriggerInteraction.Ignore);
        result = default;
        float best = float.MaxValue;
        foreach (var hit in hits)
        {
            if (hit.collider == null || hit.normal.y < .72f || hit.collider.transform.IsChildOf(player)
                || hit.collider.attachedRigidbody != null) continue;
            // The forge roof and weather volumes can sit above an otherwise valid outdoor anchor.
            if (hit.collider.name.Contains("ParticleKiller", StringComparison.OrdinalIgnoreCase)
                || hit.collider.name == "MaximumBoost" || hit.collider.name.StartsWith("WILDLIFE_", StringComparison.Ordinal)
                || hit.collider.GetComponentInParent<BaseAi>() != null || hit.collider.GetComponentInParent<GearItem>() != null) continue;
            float distance = Math.Abs(hit.point.y - point.y);
            if (distance >= best) continue;
            best = distance;
            result = hit.point + Vector3.up * .025f;
        }
        return best < float.MaxValue;
    }

    internal static void Sync(QuestEngine engine, Transform player, bool inside)
    {
        foreach (var q in papers.Keys.ToArray())
            if (papers[q].Object == null || engine.Read(q) || !engine.Available(q) || engine.Anchor(q) == null)
                Remove(q);
        foreach (var q in engine.All)
        {
            if (!engine.Available(q) || engine.Read(q) || papers.ContainsKey(q) || engine.Anchor(q) is not { } xyz) continue;
            var origin = inside ? player.position + player.forward * 1.4f : Point(xyz);
            if ((origin - player.position).sqrMagnitude > 120 * 120) continue;
            if (papers.Values.Any(p => (p.Object.transform.position - origin).sqrMagnitude < 2)) origin += Vector3.right * .45f;
            if (!SnapToGround(origin, player, inside, out var position)) continue;
            var go = FieldNotes.Model();
            Material surface = null;
            if (go == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.localScale = new Vector3(.24f, .01f, .32f);
                go.GetComponent<Collider>().enabled = false;
                var renderer = go.GetComponent<Renderer>();
                var shader = Shader.Find("Unlit/Color");
                surface = shader == null ? renderer.material : new Material(shader);
                renderer.sharedMaterial = surface;
                surface.color = new Color(.94f, .87f, .63f);
            }
            go.name = "RarityRpg." + q.NoteId;
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0, 17, 0) * go.transform.rotation;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = .75f;
            light.intensity = .4f;
            light.color = new Color(.63f, .94f, .95f);
            light.shadows = LightShadows.None;
            papers.Add(q, new(go, surface));
        }
    }

    private static bool Blocked(Vector3 eye, Vector3 delta)
    {
        var direction = delta.normalized;
        float range = delta.magnitude - .08f;
        if (!Physics.Raycast(eye, direction, range, ~0, QueryTriggerInteraction.Ignore)) return false;
        // Looking down can hit the player's own capsule before the paper.
        var player = GameManager.GetPlayerTransform();
        foreach (var hit in Physics.RaycastAll(eye, direction, range, ~0, QueryTriggerInteraction.Ignore))
        {
            var c = hit.collider;
            if (c == null || c.transform.IsChildOf(player) || c.name == "MaximumBoost" ||
                c.name.Contains("ParticleKiller", StringComparison.OrdinalIgnoreCase)) continue;
            return true;
        }
        return false;
    }

    internal static void Interact(QuestEngine engine, bool free)
    {
        Focus = null;
        if (!free || papers.Count == 0) return;
        var camera = GameManager.GetMainCamera();
        if (camera == null) return;
        Vector3 eye = camera.transform.position;
        float best = .955f;
        foreach (var (q, paper) in papers)
        {
            if (paper.Object == null || !engine.CanCopy(q)) continue;
            var delta = paper.Object.transform.position - eye;
            if (delta.sqrMagnitude > 9) continue;
            float dot = Vector3.Dot(camera.transform.forward, delta.normalized);
            if (dot <= best || Blocked(eye, delta)) continue;
            best = dot;
            Focus = q;
        }
        if (Focus == null) return;
        var player = GameManager.GetPlayerManagerComponent();
        if (player == null || player.HasInteractiveObjectUnderCrossHair())
        {
            Focus = null;
            return;
        }
        if (!(InputManager.GetInteractPressed(player) ||
            Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0))) return;
        if (!QuestRuntime.ReadNote(Focus))
        {
            if (!engine.Collect(Focus)) return;
            RpgPanel.RequestNote(Focus);
        }
        Remove(Focus);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.UpdateHUDText))]
    private static void Prompt(Panel_HUD __0)
    {
        if (Focus == null || !QuestRuntime.Free || __0 == null || !papers.TryGetValue(Focus, out var paper)
            || paper.Object == null || __0.IsShowingCollectibleNote()) return;
        __0.SetHoverText(T("阅读《" + Focus.NoteTitleZh + "》", "Read " + Focus.NoteTitleEn),
            paper.Object, HoverTextState.CanInteract);
    }

    private static void Remove(QuestDef q)
    {
        if (!papers.Remove(q, out var paper)) return;
        if (paper.Object != null) UnityObject.Destroy(paper.Object);
        if (paper.Surface != null) UnityObject.Destroy(paper.Surface);
        if (Focus == q) Focus = null;
    }

    internal static void Clear()
    {
        foreach (var q in papers.Keys.ToArray()) Remove(q);
        Focus = null;
    }
}
