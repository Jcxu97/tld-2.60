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
	private static GearItem selected;
	private static string selectedGuid;

	internal static void Apply(HarmonyLib.Harmony harmony)
	{
		var type = AccessTools.TypeByName("Toolbelts.TBFunctionalities");
		if (type == null)
		{
			return;
		}
		foreach (string action in new[] { "AttachCrampons", "DetachCrampons", "AttachBelt", "DetachBelt", "AttachScabbard", "DetachScabbard" })
		{
			harmony.Patch(AccessTools.Method(type, "On" + action),
				transpiler: new HarmonyMethod(typeof(ClothingExpandedPatches), nameof(CaptureSelection)));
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

	private static IEnumerable<CodeInstruction> CaptureSelection(IEnumerable<CodeInstruction> instructions)
	{
		// All six actions start by reading the selected GearItem, before the progress bar can change the UI.
		var code = new List<CodeInstruction>(instructions);
		code.Insert(1, CodeInstruction.Call(typeof(ClothingExpandedPatches), nameof(Remember)));
		// Attach actions select an accessory by instance, then discard it by name. Consume that instance and retire its roll.
		var remove = AccessTools.Method(typeof(Inventory), nameof(Inventory.RemoveGearFromInventory));
		for (int i = code.Count - 1; i >= 3; i--)
		{
			if (!code[i].Calls(remove)) continue;
			code.RemoveRange(i - 3, 4);
			code.Insert(i - 3, CodeInstruction.Call(typeof(ClothingExpandedPatches), nameof(ConsumeAccessory)));
		}
		return code;
	}

	private static void ConsumeAccessory(Inventory inventory, GearItem accessory)
	{
		if (accessory == null || !accessory.m_InPlayerInventory) return;
		string guid = ObjectGuid.MaybeGetGuidFromGameObject(accessory.gameObject);
		inventory.DestroyGear(accessory);
		if (accessory == null || !accessory.m_InPlayerInventory)
			AffixStore.Forget(guid);
	}

	private static GearItem Remember(GearItem item)
	{
		selected = item;
		selectedGuid = item == null ? null : ObjectGuid.MaybeGetGuidFromGameObject(item.gameObject);
		return item;
	}

	private static IEnumerable<CodeInstruction> TransferOnReplacement(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		var inventory = AccessTools.Method(typeof(GameManager), nameof(GameManager.GetInventoryComponent));
		var create = AccessTools.Method(typeof(PlayerManager), nameof(PlayerManager.InstantiateItemInPlayerInventory),
			new[] { typeof(GearItem), typeof(int), typeof(float), typeof(InventoryInstantiateFlags) });
		var remove = AccessTools.Method(typeof(Inventory), nameof(Inventory.RemoveGearFromInventory));
		// Keep ClothingExpanded's choice of prefab, replacing its two name lookups and name-based removal together.
		for (int i = 0; i < code.Count; i++)
		{
			yield return code[i];
			if (!code[i].Calls(inventory)) continue;
			int spawn = code.FindIndex(i, c => c.Calls(create));
			int end = code.FindIndex(i, c => c.Calls(remove));
			if (spawn < i + 4 || end <= spawn || code[spawn - 4].opcode != OpCodes.Ldsfld)
				throw new InvalidOperationException("Unexpected ClothingExpanded replacement block");
			yield return code[spawn - 4];
			yield return CodeInstruction.Call(typeof(ClothingExpandedPatches), nameof(Replace));
			i = end;
		}
	}

	private static void Replace(Inventory inventory, GearItem prefab)
	{
		GearItem original = selected;
		selected = null;
		if (original == null || !original.m_InPlayerInventory || prefab == null ||
			ObjectGuid.MaybeGetGuidFromGameObject(original.gameObject) != selectedGuid) return;
		ItemRoll roll = AffixStore.Get(original);
		replacementRoll = roll;
		try
		{
			var next = GameManager.GetPlayerManagerComponent().InstantiateItemInPlayerInventory(prefab, 1, 1f, InventoryInstantiateFlags.None);
			if (next == null || next == original || !next.m_InPlayerInventory) return;
			next.CurrentHP = original.CurrentHP;
			inventory.DestroyGear(original);
			if (roll != null && (original == null || !original.m_InPlayerInventory) && AffixStore.Get(next) == roll)
				AffixStore.Forget(selectedGuid, next);
		}
		finally
		{
			replacementRoll = null;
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
