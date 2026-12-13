using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace TldIlFix;

internal static class ReleaseFixes
{
    internal static bool Apply(string path, string output)
    {
        string mod = Path.GetFileNameWithoutExtension(path);
        if (mod is not ("ComplexLogger" or "SaveManager" or "ModComponent" or "CoastalFulmar" or "AfflictionsAndBuffs")) return false;
        using var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path), "..", "MelonLoader", "Il2CppAssemblies")));
        using var module = ModuleDefinition.ReadModule(path, new ReaderParameters { AssemblyResolver = resolver });
        var methods = new System.Collections.Generic.List<MethodDefinition>();
        foreach (var type in module.GetTypes())
            methods.AddRange(type.Methods.Where(m => m.HasBody));
        if (mod == "ModComponent")
        {
            var body = methods.Single(m => m.DeclaringType.Name == "AssetBundleProcessor" && m.Name == "TestCatalog").Body;
            var il = body.GetILProcessor();
            var prefab = body.Instructions.Single(i => i.Operand as string == ".prefab");
            var unknown = (Instruction)prefab.Next.Next.Operand;
            var load = (GenericInstanceMethod)prefab.Next.Next.Next.Next.Operand;
            var core = new AssemblyNameReference("UnityEngine.AnimationModule", new Version(0, 0, 0, 0));
            module.AssemblyReferences.Add(core);
            var controller = new GenericInstanceMethod(load.ElementMethod);
            controller.GenericArguments.Add(new TypeReference("UnityEngine", "RuntimeAnimatorController", module, core));
            // The new branch pushes the previous short leave beyond its signed-byte range.
            unknown.Previous.OpCode = OpCodes.Leave;
            var start = il.Create(OpCodes.Ldloc_1);
            prefab.Next.Next.Operand = start;
            il.InsertBefore(unknown, start);
            il.InsertBefore(unknown, il.Create(OpCodes.Ldstr, ".controller"));
            il.InsertBefore(unknown, il.Create(OpCodes.Call, (MethodReference)prefab.Next.Operand));
            il.InsertBefore(unknown, il.Create(OpCodes.Brfalse, unknown));
            il.InsertBefore(unknown, il.Create(OpCodes.Ldloc_2));
            il.InsertBefore(unknown, il.Create(OpCodes.Call, controller));
            // Both validation paths check UnityEngine.Object for null and a name.
            var store = prefab.Next.Next.Next.Next.Next;
            var objectType = ((MethodReference)store.Next.Next.Next.Operand).DeclaringType;
            ((VariableDefinition)store.Operand).VariableType = objectType;
            il.InsertBefore(unknown, il.Create(OpCodes.Br, store));
        }
        else if (mod == "AfflictionsAndBuffs")
        {
            // The menu has a player object but no HUD atlas. Exit the delayed buff before it creates an icon.
            var body = methods.Single(m => m.Name == "MoveNext" && m.DeclaringType.DeclaringType?.Name == "Determination"
                && m.DeclaringType.Name.StartsWith("<DoStartBuffNextFrame>")).Body;
            var player = body.Instructions.Single(i => i.Operand is MethodReference r && r.Name == "GetPlayerObject");
            var manager = ((MethodReference)player.Operand).DeclaringType;
            var menu = new MethodReference("IsMainMenuActive", module.TypeSystem.Boolean, manager);
            var il = body.GetILProcessor();
            il.InsertBefore(player, il.Create(OpCodes.Call, menu));
            il.InsertBefore(player, il.Create(OpCodes.Brfalse_S, player));
            il.InsertBefore(player, il.Create(OpCodes.Ldc_I4_0));
            il.InsertBefore(player, il.Create(OpCodes.Ret));
        }
        else if (mod == "CoastalFulmar")
        {
            var body = methods.Single(m => m.Name == "CaptureAndTrim").Body;
            var first = body.Instructions.Single(i => i.Operand is GenericInstanceMethod g && g.Name == "First");
            ((GenericInstanceMethod)first.Operand).ElementMethod.Name = "FirstOrDefault";
            var il = body.GetILProcessor();
            var next = first.Next.Next;
            il.InsertBefore(next, il.Create(OpCodes.Ldloc_2));
            il.InsertBefore(next, il.Create(OpCodes.Brtrue, next));
            il.InsertBefore(next, il.Create(OpCodes.Call, methods.Single(m => m.DeclaringType.Name == "BoatLayout" && m.Name == "Clear")));
            il.InsertBefore(next, il.Create(OpCodes.Ret));
        }
        else
        {
            var calls = new System.Collections.Generic.List<Instruction>();
            foreach (var method in methods.Where(m => m.Name == "WriteLogBlock"))
                calls.AddRange(method.Body.Instructions.Where(i => i.Operand is MethodReference r &&
                    r.FullName == "System.String MelonLoader.Pastel.ConsoleExtensions::Pastel(System.String,System.Drawing.Color)"));
            if (calls.Count != (mod == "ComplexLogger" ? 1 : 2)) throw new InvalidDataException(mod + ": unexpected Pastel overloads");
            foreach (var call in calls)
            {
                // Drop the unsupported Color argument, keeping the original message on the stack.
                call.OpCode = OpCodes.Pop;
                call.Operand = null;
            }
        }
        module.Write(Path.Combine(output, Path.GetFileName(path)));
        Console.WriteLine(mod + " fixed");
        return true;
    }
}
