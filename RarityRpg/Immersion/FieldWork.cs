using Il2Cpp;
using Il2CppTLD.Gear;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RarityRpg.Core;
using RarityRpg.NativeMaterials;
using RarityRpg.Toxin;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace RarityRpg.Immersion;

internal static class FieldWork
{
    private static readonly Dictionary<string, AsyncOperationHandle<GameObject>> assets = new();
    private static OnExitDelegate pending;

    internal static GearItem Gear(string name)
    {
        if (!assets.TryGetValue(name, out var asset))
            assets[name] = asset = Addressables.LoadAssetAsync<GameObject>((Il2CppSystem.Object)name);
        return asset.WaitForCompletion()?.GetComponent<GearItem>();
    }

    internal static void Clear()
    {
        pending = null;
        NativeCraft.Clear();
        NativeCooking.Clear();
        foreach (var handle in assets.Values)
            if (handle.IsValid()) Addressables.Release(handle);
        assets.Clear();
    }

    internal static void Requirements(BlueprintData recipe, Dictionary<MaterialId, int> items, GearItem native = null, int count = 0)
    {
        var parts = new List<BlueprintData.RequiredGearItem>();
        foreach (var (id, number) in items)
        {
            var model = MaterialRuntime.Prefab(id);
            if (model == null) throw new InvalidOperationException("Missing material: " + id);
            parts.Add(new() { m_Item = model, m_Count = number });
        }
        if (count > 0 && native == null) throw new InvalidOperationException("Missing crafting ingredient");
        if (native != null) parts.Add(new() { m_Item = native, m_Count = count });
        recipe.m_RequiredGear = new Il2CppReferenceArray<BlueprintData.RequiredGearItem>(parts.ToArray());
        recipe.m_RequiredPowder = new Il2CppReferenceArray<BlueprintData.RequiredPowder>(0);
        recipe.m_RequiredLiquid = new Il2CppReferenceArray<BlueprintData.RequiredLiquid>(0);
        recipe.m_RequiredTool = null;
        recipe.m_OptionalTools = new Il2CppReferenceArray<ToolsItem>(0);
    }

    internal static string Missing(Dictionary<MaterialId, int> cost, string other = null)
    {
        var missing = new List<string>();
        foreach (var (id, quantity) in cost)
        {
            int need = quantity - RpgSaveStore.Materials.Count(id);
            if (need > 0) missing.Add($"{NameOf(id)} ×{need}");
        }
        if (other != null) missing.Add(other);
        return missing.Count == 0 ? "" : "\n" + T("还缺：", "Missing: ") + string.Join(T("、", ", "), missing);
    }

    // The native progress bar can be cancelled. Revalidate and spend once, on success only.
    internal static void Begin(RpgSave save, string title, int minutes, Action close, Func<bool> finish)
    {
        if (pending != null) return;
        var panel = InterfaceManager.LoadPanel<Panel_GenericProgressBar>();
        if (panel == null || panel.IsEnabled()) return;
        OnExitDelegate done = null;
        done = (Action<bool, bool, float>)((success, cancelled, _) =>
        {
            if (pending != done) return;
            pending = null;
            if (!success || cancelled || RpgSaveStore.Active != save) return;
            MaterialRuntime.Sync(save);
            if (!finish()) ToxinRuntime.Notify(T("条件已改变，未完成制作。", "Conditions changed. Nothing was made."));
        });
        close();
        pending = done;
        try { panel.Launch(title, 2.5f, minutes, 0, false, done); }
        catch { pending = null; throw; }
    }
}
