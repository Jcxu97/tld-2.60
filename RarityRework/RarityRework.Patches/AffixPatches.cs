using System;
using System.Text;
using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.IntBackedUnit;
using RarityRework.Affixes;
using RarityRework.Properties;
using RarityRework.Utilities;

namespace RarityRework.Patches;

internal static class AffixPatches
{
	private static readonly Random misfireRng = new Random();

	internal static void OnSceneInitialized()
	{
		AffixStore.ClearKeyCache();
		if (!AffixStore.Enabled || GameManager.IsMainMenuActive())
		{
			return;
		}
		Inventory inv = GameManager.GetInventoryComponent();
		if (inv == null || inv.m_Items == null)
		{
			return;
		}
		for (int i = 0; i < inv.m_Items.Count; i++)
		{
			GearItem gi = inv.m_Items[i]?.m_GearItem;
			AffixApplier.Apply(gi, AffixStore.GetOrRoll(gi));
		}
	}

	private static float DurationFactor(GearItem tool, string id)
	{
		ItemRoll r = AffixStore.Get(tool);
		if (r == null)
		{
			return 1f;
		}
		return id == "harvest" && r.Has("butcher") ? 0.01f : 1f - r.Get(id);
	}

	[HarmonyPatch(typeof(Inventory), "AddGear")]
	private static class InventoryAddGear
	{
		private static void Postfix(GearItem gi)
		{
			AffixApplier.Apply(gi, ClothingExpandedPatches.TakeReplacementRoll(gi) ?? AffixStore.GetOrRoll(gi));
		}
	}

	private static bool SameRoll(GearItem stack, GearItem incoming)
	{
		if (!AffixStore.Enabled) return true;
		ItemRoll a = AffixStore.GetOrRoll(stack);
		ItemRoll b = AffixStore.GetOrRoll(incoming);
		if (a == b) return true;
		if (a == null || b == null || a.t != b.t || a.m != b.m || a.d != b.d || a.n != b.n || a.a.Count != b.a.Count) return false;
		foreach (var pair in a.a)
			if (!b.a.TryGetValue(pair.Key, out float value) || value != pair.Value) return false;
		return System.Linq.Enumerable.SequenceEqual(a.x ?? new(), b.x ?? new());
	}

	[HarmonyPatch(typeof(StackableItem), "CanStackItems")]
	private static class CanStackItems
	{
		private static void Postfix(GearItem gearStack, GearItem gearToAdd, ref bool __result)
		{
			if (__result && !SameRoll(gearStack, gearToAdd)) __result = false;
		}
	}

	// Both player pickup and container transfer call this directly in 2.61.
	[HarmonyPatch(typeof(StackableItem), "GetClosestMatchStackable")]
	private static class ClosestStack
	{
		private static void Postfix(GearItem gearToAdd, ref GearItem __result)
		{
			if (__result != null && !SameRoll(__result, gearToAdd)) __result = null;
		}
	}

	// Inventory.Deserialize combines units by name here, bypassing both StackableItem checks.
	[HarmonyPatch(typeof(Inventory), "TryStackingItem")]
	private static class RestoreMedicineStacks
	{
		private static bool Prefix(GearItem gi, ref bool __result)
		{
			if (!AffixStore.Enabled || AffixCatalog.KindOf(gi) != GearKind.Medicine) return true;
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(GearItem), "InstantiateStackable")]
	private static class SplitStack
	{
		private static void Postfix(GearItem __instance, GearItem __result)
		{
			AffixStore.CopyRoll(__instance, __result);
			AffixApplier.Apply(__result, AffixStore.Get(__result));
		}
	}

	[HarmonyPatch(typeof(GearItem), "Deserialize")]
	private static class GearItemDeserialize
	{
		private static void Postfix(GearItem __instance)
		{
			ItemRoll r = AffixStore.Get(__instance);
			if (r != null)
			{
				MelonLoader.MelonLogger.Msg($"[RarityRework] applied {__instance.name} guid {ObjectGuid.MaybeGetGuidFromGameObject(__instance.gameObject)}: tier {r.t}");
				AffixApplier.Apply(__instance, r);
			}
		}
	}

	[HarmonyPatch(typeof(SaveGameSlots), "WriteSlotToDisk", new Type[] { typeof(SlotData), typeof(SaveGameSlots.Timestamp) })]
	private static class WriteSlotToDisk
	{
		// ModData writes its cache in a Postfix of this method, so the entry must be handed over before that.
		private static void Prefix()
		{
			AffixStore.Save();
		}
	}

	[HarmonyPatch(typeof(GameManager), "LoadMainMenu")]
	private static class LoadMainMenu
	{
		private static void Postfix()
		{
			AffixStore.Reset();
			AnomalyPatches.Reset();
		}
	}

	[HarmonyPatch(typeof(GearItem), "Degrade")]
	private static class GearItemDegrade
	{
		private static bool Prefix(GearItem __instance, ref float hp)
		{
			ItemRoll r = AffixStore.Get(__instance);
			if (r == null)
			{
				return true;
			}
			if (r.Top)
			{
				return false;
			}
			hp *= 1f - r.Get(__instance.m_ClothingItem != null ? "wear" : "durable");
			return true;
		}
	}

	[HarmonyPatch(typeof(GearItem), "WearOut")]
	private static class GearItemWearOut
	{
		private static bool Prefix(GearItem __instance)
		{
			return AffixStore.Get(__instance)?.Top != true;
		}
	}

	[HarmonyPatch(typeof(GearItem), "DegradeOnUse")]
	private static class GearItemDegradeOnUse
	{
		private static bool Prefix(GearItem __instance)
		{
			return AffixStore.Get(__instance)?.Top != true;
		}
	}

	[HarmonyPatch(typeof(GearItem), "SetNormalizedHP")]
	private static class GearItemSetHP
	{
		private static void Prefix(GearItem __instance, ref float condition)
		{
			if (AffixStore.Get(__instance)?.Top == true)
			{
				condition = 1f;
			}
		}
	}

	private static bool IsTopExamined(Panel_Inventory_Examine panel)
	{
		return AffixStore.Get(panel?.m_GearItem)?.Top == true;
	}

	[HarmonyPatch(typeof(Panel_Inventory_Examine), "CanHarvest")]
	private static class ExamineCanHarvest
	{
		private static void Postfix(Panel_Inventory_Examine __instance, ref bool __result)
		{
			if (__result && IsTopExamined(__instance))
			{
				__result = false;
			}
		}
	}

	[HarmonyPatch(typeof(Panel_Inventory_Examine), "StartHarvest")]
	private static class ExamineStartHarvest
	{
		private static bool Prefix(Panel_Inventory_Examine __instance)
		{
			if (!IsTopExamined(__instance))
			{
				return true;
			}
			HUDMessage.AddMessage(I18n.T("？？？ 无法被拆解", "??? items cannot be harvested"), false, false);
			return false;
		}
	}

	[HarmonyPatch(typeof(GearItem), "GetItemWeightKG", new Type[] { typeof(float), typeof(bool) })]
	private static class GearItemWeight
	{
		private static void Postfix(GearItem __instance, bool ignoreClothingBonus, ref ItemWeight __result)
		{
			// 2.61 requests raw weight for recipe checks and ingredient removal, but not for encumbrance.
			if (ignoreClothingBonus) return;
			ItemRoll r = AffixStore.Get(__instance);
			if (r != null && r.a.ContainsKey("weight"))
			{
				__result = __result * (1f - r.Get("weight"));
			}
		}
	}

	// Fired receives each projectile after the shooter sets its base damage, before it resolves the hit.
	[HarmonyPatch(typeof(GunItem), nameof(GunItem.Fired))]
	private static class GunDamage
	{
		[HarmonyPriority(Priority.Last)]
		private static void Postfix(GunItem __instance, UnityEngine.GameObject projectile)
		{
			if (projectile == null || __instance.m_GunType == GunType.Camera) return;
			ItemRoll roll = AffixStore.Get(__instance.m_GearItem);
			vp_Bullet bullet = projectile.GetComponent<vp_Bullet>();
			float damage = bullet != null ? bullet.Damage : __instance.m_DamageHP;
			if (roll != null && damage > 0f)
			{
				damage = roll.Has("execute") ? 9999f : damage * (1f + roll.Get("damage"));
				if (bullet != null) bullet.Damage = damage;
			}
			AnomalyPatches.OnGunFired(__instance, roll, damage);
		}
	}

	// The shooter can inline RollForMisfire. The chance table is called in both paths.
	[HarmonyPatch(typeof(MisfireTable), nameof(MisfireTable.DoesMisfire))]
	private static class GunMisfire
	{
		private static void Postfix(MisfireTable __instance, ref bool __result)
		{
			if (!__result || !AffixStore.Enabled)
			{
				return;
			}
			GearItem gear = GameManager.GetPlayerManagerComponent()?.m_ItemInHands;
			if (gear == null || gear.m_GunItem?.m_MisfireTable != __instance)
			{
				return;
			}
			float reduction = AffixStore.Get(gear)?.Get("reliable") ?? 0f;
			if (reduction > 0f && misfireRng.NextDouble() < reduction)
			{
				__result = false;
			}
		}
	}

	[HarmonyPatch(typeof(PlayerAnimation), "UpdateAnimatorSpeed")]
	private static class GunReloadSpeed
	{
		// The revolver loads one round per pass of a looping state. Each round goes in about 0.6 s of real time
		// into a pass, whatever the playback speed, so above about 1.8x the pass restarts first and no round loads.
		// Tested in game: 1.67x loads all 6, 1.9x loads none. Capping only the looping state still loaded none,
		// so guns that load one round at a time into a larger clip are capped for the whole reload.
		private const float SingleRoundSpeedCap = 1.6f;

		private static void Postfix(PlayerAnimation __instance)
		{
			if (!AffixStore.Enabled || __instance.m_State != PlayerAnimation.State.Reloading)
			{
				return;
			}
			GearItem gear = GameManager.GetPlayerManagerComponent()?.m_ItemInHands;
			float factor = DurationFactor(gear, "reload");
			if (factor < 1f && __instance.m_Animator != null)
			{
				float speed = 1f / factor;
				GunItem gun = gear.m_GunItem;
				// The revolver drops its spent casings on a real-time step too. A faster start skips it and the casings vanish.
				if (gun != null && gun.m_SpentCasingsInClip > 0)
				{
					return;
				}
				if (gun != null && gun.RoundsToReloadPerClip == 1 && gun.m_ClipSize > 1)
				{
					speed = Math.Min(speed, SingleRoundSpeedCap);
				}
				__instance.m_Animator.speed *= speed;
			}
		}
	}

	[HarmonyPatch(typeof(FireManager), nameof(FireManager.PlayerCalculateFireStartTime))]
	private static class FireStartTime
	{
		private static void Postfix(FireStarterItem starter, ref float __result)
		{
			if (starter != null && __result > 0f)
			{
				GearItem gi = starter.GetComponent<GearItem>();
				float factor = DurationFactor(gi, "firefast");
				__result *= AffixStore.Get(gi)?.Has("skyfire") == true ? Math.Min(factor, 0.1f) : factor;
			}
		}
	}

	[HarmonyPatch(typeof(Panel_BodyHarvest), "GetHarvestDurationMinutes")]
	private static class HarvestDuration
	{
		private static void Postfix(Panel_BodyHarvest __instance, ref float __result)
		{
			__result *= DurationFactor(__instance.GetSelectedTool(), "harvest");
		}
	}

	// Refresh reads the carcass field directly and caches the minutes used by both the panel and OnQuarter.
	[HarmonyPatch(typeof(Panel_BodyHarvest), "Refresh")]
	private static class QuarterDuration
	{
		private static void Prefix(Panel_BodyHarvest __instance, out (BodyHarvest Body, float Minutes) __state)
		{
			__state = default;
			if (!__instance.IsTabQuarterSelected() || __instance.m_BodyHarvest == null)
			{
				return;
			}
			float factor = DurationFactor(__instance.GetSelectedTool(), "harvest");
			if (factor < 1f)
			{
				BodyHarvest body = __instance.m_BodyHarvest;
				__state = (body, body.m_QuarterDurationMinutes);
				body.m_QuarterDurationMinutes = __state.Minutes * factor;
			}
		}

		private static void Finalizer((BodyHarvest Body, float Minutes) __state)
		{
			if (__state.Body != null)
			{
				__state.Body.m_QuarterDurationMinutes = __state.Minutes;
			}
		}
	}

	// The vanilla flashlight lights only during an aurora, so its battery and the light affixes did nothing.
	// Rolled flashlights work at any time and drain their battery outside an aurora, as Universal Tweaks does.
	private static bool Rolled(FlashlightItem light)
	{
		return AffixStore.Get(light.m_GearItem) != null;
	}

	[HarmonyPatch(typeof(FlashlightItem), "IsLit")]
	private static class FlashlightIsLit
	{
		private static bool Prefix(FlashlightItem __instance, ref bool __result)
		{
			if (!Rolled(__instance))
			{
				return true;
			}
			__result = __instance.IsOn();
			return false;
		}
	}

	[HarmonyPatch(typeof(FlashlightItem), "GetNormalizedCharge")]
	private static class FlashlightCharge
	{
		private static bool Prefix(FlashlightItem __instance, ref float __result)
		{
			if (!Rolled(__instance))
			{
				return true;
			}
			__result = __instance.m_CurrentBatteryCharge;
			return false;
		}
	}

	[HarmonyPatch(typeof(FlashlightItem), "EnableLights")]
	private static class FlashlightLights
	{
		private static bool Prefix(FlashlightItem __instance, FlashlightItem.State state)
		{
			if (!Rolled(__instance))
			{
				return true;
			}
			__instance.m_AuroraField.Enable(state == FlashlightItem.State.High);
			// The first-person model lights the beam while the flashlight is in hands.
			if (__instance.m_GearItem == GameManager.GetPlayerManagerComponent().m_ItemInHands)
			{
				state = FlashlightItem.State.Off;
			}
			bool on = state is FlashlightItem.State.Low or FlashlightItem.State.High;
			bool high = state == FlashlightItem.State.High;
			bool outdoor = GameManager.GetWeatherComponent().UseOutdoorLightingForLightSources();
			__instance.m_FxObjectLow.SetActive(state == FlashlightItem.State.Low);
			__instance.m_FxObjectHigh.SetActive(high);
			__instance.m_LightIndoor.enabled = !outdoor && on;
			__instance.m_LightIndoorHigh.enabled = !outdoor && high;
			__instance.m_LightOutdoor.enabled = outdoor && on;
			__instance.m_LightOutdoorHigh.enabled = outdoor && high;
			return false;
		}
	}

	[HarmonyPatch(typeof(FlashlightItem), "Update")]
	private static class FlashlightDrain
	{
		private static void Postfix(FlashlightItem __instance)
		{
			if (__instance.m_State is not (FlashlightItem.State.Low or FlashlightItem.State.High) || GameManager.GetAuroraManager().AuroraIsActive() || Il2CppTLD.Electrostatic.ElectrostaticForce.IsActive || !Rolled(__instance))
			{
				return;
			}
			float hours = GameManager.GetTimeOfDayComponent().GetTODHours(UnityEngine.Time.deltaTime);
			float duration = __instance.m_State == FlashlightItem.State.Low ? __instance.m_LowBeamDuration : __instance.m_HighBeamDuration;
			if (duration > 0f)
			{
				__instance.m_CurrentBatteryCharge -= hours / duration;
			}
			if (__instance.m_CurrentBatteryCharge <= 0f)
			{
				__instance.m_CurrentBatteryCharge = 0f;
				__instance.m_State = FlashlightItem.State.Off;
			}
		}
	}

	[HarmonyPatch(typeof(GearItem), "DisplayName", MethodType.Getter)]
	private static class GearItemDisplayName
	{
		private static void Postfix(GearItem __instance, ref string __result)
		{
			ItemRoll r = AffixStore.Get(__instance);
			if (r?.Top == true && r.n is int name)
			{
				__result = NamedItem(__instance, name);
			}
			else if (r != null && !string.IsNullOrEmpty(r.m))
			{
				__result = Material(__instance, r) + " " + __result;
			}
		}
	}

	// Some panels read the condition getter directly. Use the localized base data, never the patched DisplayName.
	[HarmonyPatch(typeof(GearItem), "DisplayNameWithCondition", MethodType.Getter)]
	private static class GearItemConditionName
	{
		private static void Postfix(GearItem __instance, ref string __result)
		{
			ItemRoll r = AffixStore.Get(__instance);
			if (r?.Top == true && r.n is int name) __result = NamedItem(__instance, name);
		}
	}

	private static string NamedItem(GearItem gi, int index)
	{
		string locId = gi.m_DisplayNameOverrideLocID;
		string item = string.IsNullOrEmpty(locId) ? gi.GearItemData?.DisplayName : Localization.Get(locId);
		bool zh = I18n.Zh;
		string name = RelicNames.Get(index, zh);
		if (string.IsNullOrEmpty(item)) return name;
		return zh ? $"「{name}」{item}" : $"{name} ({item})";
	}

	private static string Material(GearItem gi, ItemRoll r)
	{
		return AffixCatalog.MaterialName(AffixCatalog.KindOf(gi), r.t, I18n.Zh);
	}

	// GetDescriptionToDisplayOnInventoryScreen has no native callers (CallerCount 0); the panels read Description.
	[HarmonyPatch(typeof(GearItem), "Description", MethodType.Getter)]
	private static class GearItemDescription
	{
		private static void Postfix(GearItem __instance, ref string __result)
		{
			ItemRoll r = AffixStore.Get(__instance);
			if (r == null || (r.a.Count == 0 && !r.Top))
			{
				return;
			}
			StringBuilder sb = new StringBuilder();
			int mode = Settings.Instance.descMode;
			if (r.Top && mode != 0 && r.d is int d && d >= 0 && d < Lore.Texts.Length)
			{
				string name = r.n is int index ? RelicNames.Get(index, I18n.Zh) : __instance.DisplayName;
				if (mode == 2)
				{
					sb.Append(__result).Append("\n\n");
				}
				sb.Append(Lore.Get(d, name));
			}
			else
			{
				sb.Append(__result);
			}
			sb.Append("\n");
			// Anomalies come before affixes, so a description too long for the panel loses affix lines first.
			if (r.Top)
			{
				sb.Append("\n").Append(I18n.T("？？？ · 不会磨损，不会损坏，无法拆解", "??? · Never wears out, never breaks, cannot be harvested"));
				foreach (string id in r.x ?? new System.Collections.Generic.List<string>())
				{
					if (Anomalies.TryGetText(id, out string anomaly, out string text))
					{
						sb.Append(I18n.T("\n[异象] ", "\n[Anomaly] ")).Append(anomaly).Append(I18n.T("：", ": ")).Append(text);
					}
				}
			}
			foreach (string id in r.a.Keys)
			{
				string line = AffixApplier.Describe(__instance, id, r.Get(id));
				if (line != null)
				{
					sb.Append("\n").Append(line);
				}
			}
			__result = sb.ToString();
		}
	}
}
