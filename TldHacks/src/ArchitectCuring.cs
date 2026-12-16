#if !STORY_EDITION && !EP5_EDITION
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace TldHacks;

internal static class ArchitectCuring
{
    private static FieldInfo _trigger;
    private static readonly List<Collider> Pending = new();

    internal static void Install(HarmonyLib.Harmony harmony)
    {
        try
        {
            var interior = AccessTools.TypeByName("Architect.Interior");
            if (interior == null) return;
            var create = AccessTools.Method(interior, "CreateNewInteriorTrigger");
            _trigger = AccessTools.Field(create.GetParameters()[0].ParameterType, "interiorTrigger");
            if (_trigger == null) return;
            harmony.Patch(create, postfix: new HarmonyMethod(typeof(ArchitectCuring), nameof(OnCreated)));
        }
        catch (Exception ex) { ModMain.Log?.Warning($"[Architect] Curing: {ex.Message}"); }
    }

    // EvolveItem.Awake snapshots indoor colliders. Architect creates one per floor tile, often after Awake.
    private static void OnCreated(object __0)
    {
        var trigger = _trigger.GetValue(__0) as IndoorSpaceTrigger;
        if (trigger == null) return;
        var collider = trigger.GetComponent<Collider>();
        if (collider == null) return;
        Pending.Add(collider);
        if (Pending.Count == 1) MelonCoroutines.Start(RefreshItems());
    }

    private static IEnumerator RefreshItems()
    {
        yield return null;
        var added = Pending.ToArray();
        Pending.Clear();
        // Inactive inventory items may already have run Awake before being picked up.
        foreach (var item in UnityEngine.Object.FindObjectsOfType<EvolveItem>(true))
        {
            if (item == null || !item.m_RequireIndoors) continue;
            var list = item.m_IndoorSpaceTriggerColliders;
            if (list == null) continue;
            for (int i = list.Count - 1; i >= 0; i--)
                if (list[i] == null) list.RemoveAt(i);
            foreach (var collider in added)
                if (collider != null && !list.Contains(collider)) list.Add(collider);
        }
    }
}
#endif
