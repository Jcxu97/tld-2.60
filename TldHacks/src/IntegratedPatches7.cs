using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
#if !STORY_EDITION
using Il2CppTLD.Gear;
#endif
using UnityEngine;

namespace TldHacks;

// ─── 手电筒无限电量 (DynamicPatch 注册,不常驻) ───
internal static class Patch_FlashInfiniteBattery
{
    public static void Postfix(FlashlightItem __instance)
    {
        try
        {
            if (__instance.m_CurrentBatteryCharge >= 0.999f) return;
            __instance.m_CurrentBatteryCharge = 1f;
        }
        catch { }
    }
}

// ═══════════════════════════════════════════════════════════════════
//   v3.0.4 IntegratedPatches7
//   chunk 3c: StackManager v1.0.6 — 核心 GearItem.Awake + 默认列表
// ═══════════════════════════════════════════════════════════════════

// ═══════════════════════════════════════════════════════════════════
//   StackManager — GearItem.Awake 给指定物品添加 StackableItem 组件
// ═══════════════════════════════════════════════════════════════════

internal static class StackManagerData
{
    // 复制自 StackManager v1.0.6 SetupDefaultConfig (StackManager.decompiled.cs:225-229)
    internal static readonly System.Collections.Generic.HashSet<string> AddStackableComponent = new()
    {
        "GEAR_Potato",
        "GEAR_StumpRemover",
    };

    internal static readonly System.Collections.Generic.HashSet<string> StackMerge = new()
    {
        "GEAR_BirchSaplingDried", "GEAR_BearHideDried", "GEAR_BottleAntibiotics", "GEAR_BottlePainKillers",
        "GEAR_Carrot", "GEAR_CoffeeTin", "GEAR_GreenTeaPackage", "GEAR_GutDried",
        "GEAR_CougarHide", "GEAR_CougarHideDried",
        "GEAR_LeatherDried", "GEAR_LeatherHideDried", "GEAR_MapleSaplingDried", "GEAR_MooseHideDried",
        "GEAR_PackMatches", "GEAR_Potato", "GEAR_RabbitPeltDried", "GEAR_StumpRemover",
        "GEAR_WolfPeltDried", "GEAR_WoodMatches",
    };

    internal static string Normalize(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        // 去 (Clone) 后缀
        int idx = name.IndexOf("(Clone)");
        return idx >= 0 ? name.Substring(0, idx) : name;
    }
}

#if !STORY_EDITION
internal static class Patch_StackMgr_Match
{
    static void Prefix(Il2CppSystem.Collections.Generic.List<GearItemObject> gearObjects, GearItem gearToAdd, ref float stackCondition)
    {
        if (gearToAdd == null || gearObjects == null || !StackManagerData.StackMerge.Contains(StackManagerData.Normalize(gearToAdd.name))) return;
        // 2.61 用非正值跳过这一次耐久差检查，不修改物品本身或入包时的实际耐久。
        if (gearObjects.Pointer == GameManager.GetInventoryComponent()?.m_Items?.Pointer) stackCondition = 0f;
    }

    static void Postfix(GearItem gearToAdd, ref GearItem __result)
    {
        if (__result == null || gearToAdd == null || StackManagerData.Normalize(gearToAdd.name) != "GEAR_CougarHide"
            || gearToAdd.m_EvolveItem == null || __result.m_EvolveItem == null) return;
        if (!Mathf.Approximately(gearToAdd.m_EvolveItem.GetEvolveProgressValue(), __result.m_EvolveItem.GetEvolveProgressValue()))
            __result = null;
    }
}

internal readonly struct StackMergeState
{
    private readonly GearItem _stack;
    private readonly int _units;
    private readonly float _condition;

    private StackMergeState(GearItem stack, int units, float condition)
    {
        _stack = stack;
        _units = units;
        _condition = condition;
    }

    internal static StackMergeState Capture(Il2CppSystem.Collections.Generic.List<GearItemObject> items, GearItem gear, float condition)
    {
        if (items == null || gear == null || !StackManagerData.StackMerge.Contains(StackManagerData.Normalize(gear.name))) return default;
        var stack = StackableItem.GetClosestMatchStackable(items, gear, condition);
        if (stack == null || stack.m_StackableItem == null || condition <= stack.GetNormalizedCondition()) return default;
        return new StackMergeState(stack, stack.m_StackableItem.m_Units, condition);
    }

    internal void Apply(bool merged)
    {
        if (!merged || _stack == null) return;
        var stackable = _stack.m_StackableItem;
        if (stackable == null || stackable.m_Units <= _units) return;
        if (_stack.GetNormalizedCondition() < _condition)
            _stack.CurrentHP = _stack.m_GearItemData.MaxHP * _condition;
    }
}

// 原版合并会保留已有那堆的状态。只有原版确实合并后，才把较高的状态写回去。
internal static class Patch_StackMgr_PlayerMerge
{
    static void Prefix(GearItem gearToAdd, float normalizedCondition, out StackMergeState __state) =>
        __state = StackMergeState.Capture(GameManager.GetInventoryComponent()?.m_Items, gearToAdd, normalizedCondition);

    static void Postfix(bool __result, StackMergeState __state) => __state.Apply(__result);
}
#endif

[HarmonyPatch(typeof(GearItem), "Awake")]
internal static class Patch_StackMgr_GearAwake
{
    static void Prefix(GearItem __instance)
    {
        try
        {
            if (ModMain.Settings == null || !ModMain.Settings.Stack_AddComponent) return;
            if (__instance == null || GameManager.IsMainMenuActive()) return;
            string n = ((UnityEngine.Object)__instance).name;
            if (string.IsNullOrEmpty(n)) return;
            n = StackManagerData.Normalize(n);
            if (__instance.m_StackableItem != null) return;
            if (((UnityEngine.Component)__instance).gameObject.GetComponent<StackableItem>() != null) return;
            if (!StackManagerData.AddStackableComponent.Contains(n)) return;

            var si = ((UnityEngine.Component)__instance).gameObject.AddComponent<StackableItem>();
#if STORY_EDITION
            si.m_UnitsPerItem = 1;          // 2.24 字段名
#else
            si.m_DefaultUnitsInItem = 1;
#endif
            si.m_StackSpriteName = string.Empty;
            si.m_ShareStackWithGear = new Il2CppReferenceArray<StackableItem>(0L);
            if (si.m_Units == 0) si.m_Units = 1;
            __instance.m_StackableItem = si;
        }
        catch { }
    }

    static void Postfix(GearItem __instance)
    {
        try
        {
            var s = ModMain.Settings;
            if (s == null) return;
            // v7.7 加总开关早退:这是个静态 [HarmonyPatch],挂在 GearItem.Awake(高频)上,
            //   原先无论 Stack_* 开关是什么状态都会往下跑,连带下面的「防腐」也是无条件生效
            //   (关掉堆叠功能后咖啡罐/绿茶/胡萝卜/土豆照样永不腐坏,且 HP 被改写)。
            if (!s.Stack_AddComponent) return;
            if (__instance == null || GameManager.IsMainMenuActive()) return;
            string n = ((UnityEngine.Object)__instance).name;
            if (string.IsNullOrEmpty(n)) return;
            n = StackManagerData.Normalize(n);
            // 防腐物品(高 HP)—— 这是「添加堆叠组件」的配套行为(堆叠靠 HP 一致性合并,
            //   所以这几样要锁 HP),跟随 Stack_AddComponent 开关。
#if STORY_EDITION
            // 2.24 属性名是 m_CurrentHP(2.55 才加了无前缀的 CurrentHP)
            if (n == "GEAR_CoffeeTin") { __instance.SetHaltDecay(true); __instance.m_CurrentHP = 1000f; }
            else if (n == "GEAR_GreenTeaPackage") { __instance.SetHaltDecay(true); __instance.m_CurrentHP = 1500f; }
            else if (n == "GEAR_Carrot") { __instance.SetHaltDecay(true); __instance.m_CurrentHP = 50f; }
            else if (n == "GEAR_Potato") { __instance.SetHaltDecay(true); __instance.m_CurrentHP = 100f; }
#else
            if (n == "GEAR_CoffeeTin") { __instance.SetHaltDecay(true); __instance.CurrentHP = 1000f; }
            else if (n == "GEAR_GreenTeaPackage") { __instance.SetHaltDecay(true); __instance.CurrentHP = 1500f; }
            else if (n == "GEAR_Carrot") { __instance.SetHaltDecay(true); __instance.CurrentHP = 50f; }
            else if (n == "GEAR_Potato") { __instance.SetHaltDecay(true); __instance.CurrentHP = 100f; }
#endif
        }
        catch { }
    }
}
