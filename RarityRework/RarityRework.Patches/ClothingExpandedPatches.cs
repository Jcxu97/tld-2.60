using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Il2Cpp;
using RarityRework.Affixes;
using InventoryInstantiateFlags = Il2Cpp.PlayerManager.InventoryInstantiateFlags;

namespace RarityRework.Patches;

internal static class ClothingExpandedPatches
{
	[ThreadStatic] private static ItemRoll replacementRoll;

	internal static void Apply(HarmonyLib.Harmony harmony)
	{
		var type = AccessTools.TypeByName("Toolbelts.TBFunctionalities");
		if (type == null)
		{
			return;
		}
		var transpiler = new HarmonyMethod(typeof(ClothingExpandedPatches), nameof(TransferOnReplacement));
		foreach (string name in new[] {
			"OnAttachCramponsFinished", "OnAttachCramponsUFinished", "OnDetachCramponsFinished",
			"OnAttachBeltUFinished", "OnDetachBeltFinished", "OnAttachScabbardFinished", "OnDetachScabbardFinished"
		})
		{
			harmony.Patch(AccessTools.Method(type, name), transpiler: transpiler);
		}
	}

	private static IEnumerable<CodeInstruction> TransferOnReplacement(IEnumerable<CodeInstruction> instructions)
	{
		var find = AccessTools.Method(typeof(Inventory), nameof(Inventory.GearInInventory), new[] { typeof(string), typeof(int) });
		var create = AccessTools.Method(typeof(PlayerManager), nameof(PlayerManager.InstantiateItemInPlayerInventory),
			new[] { typeof(GearItem), typeof(int), typeof(float), typeof(InventoryInstantiateFlags) });
		var replace = AccessTools.Method(typeof(ClothingExpandedPatches), nameof(InstantiateReplacement));
		CodeInstruction source = null;
		bool foundGear = false;
		foreach (CodeInstruction instruction in instructions)
		{
			// Each callback saves the piece it will consume in a local before spawning its replacement.
			if (foundGear && instruction.IsStloc())
			{
				source = instruction.opcode.Value switch
				{
					0x0A => new CodeInstruction(OpCodes.Ldloc_0),
					0x0B => new CodeInstruction(OpCodes.Ldloc_1),
					0x0C => new CodeInstruction(OpCodes.Ldloc_2),
					0x0D => new CodeInstruction(OpCodes.Ldloc_3),
					_ => new CodeInstruction(OpCodes.Ldloc, instruction.operand)
				};
			}
			foundGear = instruction.Calls(find);
			if (instruction.Calls(create) && source != null)
			{
				source.labels.AddRange(instruction.labels);
				instruction.labels.Clear();
				yield return source;
				instruction.opcode = OpCodes.Call;
				instruction.operand = replace;
				source = null;
			}
			yield return instruction;
		}
	}

	private static GearItem InstantiateReplacement(PlayerManager player, GearItem prefab, int units,
		float condition, InventoryInstantiateFlags flags, GearItem original)
	{
		ItemRoll previous = replacementRoll;
		replacementRoll = AffixStore.Get(original);
		try
		{
			return player.InstantiateItemInPlayerInventory(prefab, units, condition, flags);
		}
		finally
		{
			replacementRoll = previous;
		}
	}

	internal static ItemRoll TakeReplacementRoll(GearItem gi)
	{
		ItemRoll roll = replacementRoll;
		if (roll == null || gi == null)
		{
			return null;
		}
		replacementRoll = null;
		return AffixStore.AssignRoll(gi, roll) ? roll : null;
	}
}
