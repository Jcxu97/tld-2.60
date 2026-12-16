using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AsmResolver.DotNet;
using AsmResolver.DotNet.Cloning;
using AsmResolver.PE.DotNet.Cil;

namespace TldIlFix;

// 用法: ilfix <输出目录> <mod.dll>...
// 把 mod 里调用已删除方法的指令改指到克隆进来的 TldFixCalls,其余字节不动
internal static class Program
{
    private static readonly Dictionary<string, string> Redirects = new()
    {
        ["Il2Cpp.GearItem Il2Cpp.GearItem::LoadGearItemPrefab(System.String)"] = nameof(TldFixCalls.LoadGearItemPrefab),
        ["System.Boolean Il2Cpp.GameManager::IsBootSceneActive()"] = nameof(TldFixCalls.IsBootSceneActive),
        ["UnityEngine.GameObject Il2Cpp.Panel_Inventory_Examine::get_m_SafehouseCustomizationRepairPanel()"] = nameof(TldFixCalls.get_m_SafehouseCustomizationRepairPanel),
        ["Il2CppTLD.Scenes.RegionSpecification Il2CppTLD.Gameplay.SandboxBaseConfig::GetRandomRegionFromAllAvailable()"] = nameof(TldFixCalls.GetRandomRegionFromAllAvailable),
        ["Il2Cpp.GearItem Il2Cpp.PlayerManager::InstantiateItemAtLocation(Il2Cpp.GearItem, System.Int32, UnityEngine.Vector3, System.Boolean)"] = nameof(TldFixCalls.InstantiateItemAtLocation),
        ["System.String Il2Cpp.GameManager::get_m_ActiveScene()"] = nameof(TldFixCalls.ActiveScene),
        ["System.Void Il2Cpp.ObjectAnim::Start()"] = nameof(TldFixCalls.ObjectAnimStart),
    };

    // (mod 文件名, 方法名, 旧字符串, 新字符串):界面路径改名时只换这一处字面量
    // 2.61 按键设置页 GameObject/LeftSide/Button_Rebinding 改成了 GameObject/Left/Button_Rebinding
    private static readonly (string mod, string method, string from, string to)[] Literals =
    {
        ("ModSettings", "MakeKeyEntryPrefab", "LeftSide", "Left"),
    };

    private static int Main(string[] args)
    {
        string outDir = args[0];
        Directory.CreateDirectory(outDir);
        ModuleDefinition helperModule = ModuleDefinition.FromFile(typeof(TldFixCalls).Assembly.Location);
        TypeDefinition helperType = helperModule.TopLevelTypes.First(t => t.Name == nameof(TldFixCalls));

        foreach (string path in args.Skip(1))
        {
            if (ReleaseFixes.Apply(path, outDir)) continue;
            ModuleDefinition module = ModuleDefinition.FromFile(path);
            // MelonLoader 跑在 .NET 6 上,以前 net8 版 ilfix 克隆进去的 System.Runtime 8.0 引用加载不了。
            // 要在克隆前改,不然克隆时按名字会挑中 8.0 那条。不能删,AsmResolver 拿它当 corlib
            foreach (AssemblyReference r in module.AssemblyReferences.Where(r => r.Name == "System.Runtime" && r.Version.Major > 6))
                r.Version = new Version(6, 0, 0, 0);
            // 已经修过的 dll 再跑一次时,旧克隆要换掉,不然同名类型重复,MelonLoader 加载失败
            var old = module.TopLevelTypes.Where(t => t.FullName == helperType.FullName).ToHashSet();
            var sites = new List<(CilInstruction ins, string target)>();
            string modName = Path.GetFileNameWithoutExtension(path);
            int edits = 0;
            foreach (TypeDefinition type in module.GetAllTypes())
            {
                if (old.Contains(type)) continue;
                foreach (MethodDefinition method in type.Methods)
                {
                    if (method.CilMethodBody == null) continue;
                    if (modName == "ModSettings" && GuardMissingSettingsPage(method)) edits++;
                    foreach (CilInstruction ins in method.CilMethodBody.Instructions)
                    {
                        if (ins.OpCode == CilOpCodes.Ldstr && ins.Operand is string str)
                        {
                            foreach (var l in Literals)
                                if (l.mod == modName && l.method == method.Name && l.from == str) { ins.Operand = l.to; edits++; }
                        }
                        else if (ins.Operand is IMethodDescriptor md && Redirects.TryGetValue(md.FullName, out string target))
                            sites.Add((ins, target));
                        else if (ins.Operand is MethodDefinition od && od.DeclaringType != null && old.Contains(od.DeclaringType))
                            sites.Add((ins, od.Name));
                    }
                }
            }
            foreach (TypeDefinition t in old) module.TopLevelTypes.Remove(t);
            if (sites.Count == 0)
            {
                if (edits > 0) module.Write(Path.Combine(outDir, Path.GetFileName(path)));
                Console.WriteLine($"{Path.GetFileName(path)}: {(edits > 0 ? $"{edits} edit(s)" : "nothing to fix")}");
                continue;
            }

            var cloner = new MemberCloner(module);
            cloner.Include(helperType, true);
            MemberCloneResult result = cloner.Clone();
            foreach (TypeDefinition t in result.ClonedTopLevelTypes)
                module.TopLevelTypes.Add(t);
            TypeDefinition cloned = (TypeDefinition)result.ClonedTopLevelTypes.First();

            foreach (var (ins, target) in sites)
            {
                ins.OpCode = CilOpCodes.Call;
                ins.Operand = cloned.Methods.First(m => m.Name == target);
            }
            string outPath = Path.Combine(outDir, Path.GetFileName(path));
            module.Write(outPath);
            Console.WriteLine($"{Path.GetFileName(path)}: {sites.Count} call(s) -> {string.Join(", ", sites.Select(s => s.target).Distinct())}");
        }
        return 0;
    }

    // If the mod page failed to build, Back and Confirm must still work on vanilla pages.
    private static bool GuardMissingSettingsPage(MethodDefinition method)
    {
        string lookup = (method.DeclaringType.Name.ToString(), method.Name.ToString()) switch
        {
            ("ModSettingsPatches", "GetSettingsTab" or "GetModSettingsGUI") => "Find",
            ("AddModSettingsButton", "ShowModSettings") => "GetModSettingsGUI",
            ("DisableModSettingsWhenBackPressed", "Prefix") => "GetSettingsTab",
            ("CallModConfirmWhenButtonPressed", "Prefix") => "GetModSettingsGUI",
            _ => null
        };
        if (lookup == null) return false;
        var code = method.CilMethodBody.Instructions;
        var call = code.Single(i => i.Operand is IMethodDescriptor m && m.Name == lookup);
        int at = code.IndexOf(call) + 1;
        if (code[at].OpCode == CilOpCodes.Dup) return false;
        var resume = code[at].CreateLabel();
        code.Insert(at++, new CilInstruction(CilOpCodes.Dup));
        code.Insert(at++, new CilInstruction(CilOpCodes.Brtrue_S, resume));
        code.Insert(at++, new CilInstruction(CilOpCodes.Pop));
        if (lookup == "Find") code.Insert(at++, new CilInstruction(CilOpCodes.Ldnull));
        else if (method.DeclaringType.Name == "CallModConfirmWhenButtonPressed")
            code.Insert(at++, new CilInstruction(CilOpCodes.Ldc_I4_1));
        code.Insert(at, new CilInstruction(CilOpCodes.Ret));
        return true;
    }
}
