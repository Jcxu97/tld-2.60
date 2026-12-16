using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.IntBackedUnit;
using MelonLoader;
using RarityRework.Affixes;
using RarityRework.Utilities;
using UnityEngine;

namespace RarityRework.Patches;

// Anomaly effects of the ？？？ tier. Each works while its item is held, worn, carried or placed.
internal static class AnomalyPatches
{
	private static HarmonyLib.Harmony harmony;

	private static readonly HashSet<string> wanted = new HashSet<string>();

	private static readonly HashSet<string> hooked = new HashSet<string>();

	private static readonly HashSet<string> held = new HashSet<string>();

	private static readonly HashSet<string> worn = new HashSet<string>();

	private static readonly HashSet<string> carried = new HashSet<string>();

	private static readonly List<GearItem> wardHeaters = new List<GearItem>();

	private static float nextRefresh;

	private static float lastShot = -999f;

	private static readonly Queue<(int Frame, Vector3 Origin, Vector3 Forward, float Damage, bool Thunder)> pendingShots = new();
	private static int lastGunFrame = -1;
	private static IntPtr lastGun;

	private static Fire freeFuelFire;

	private static GameObject freeMaterial;

	private static bool aimFlagsSet;

	private static bool[] savedAimFlags;

	private static int burdenCount;

	private static Encumber carryOwner;

	private static long burdenUnits;

	private static readonly long[] carryBase = new long[7];

	private static readonly long[] carryWritten = new long[7];

	private static GUIStyle sightStyle;

	// Lit once the fire burns. Before that, the real time the attempt started.
	private static readonly Dictionary<IntPtr, float> eternalFires = new Dictionary<IntPtr, float>();

	private const float Lit = -1f;

	private static bool active;

	private static readonly Dictionary<IntPtr, float> lastDose = new Dictionary<IntPtr, float>();

	private static readonly Dictionary<IntPtr, float> quiverArrows = new Dictionary<IntPtr, float>();

	private static IntPtr ripostedAi;

	private static readonly System.Random rng = new System.Random();

	private static double afterglowUntil;

	private static double afterglowLast;

	internal static void Init(HarmonyLib.Harmony h)
	{
		harmony = h;
	}

	internal static void ClearSceneActions()
	{
		pendingShots.Clear();
		lastGunFrame = -1;
		lastGun = IntPtr.Zero;
		quiverArrows.Clear();
		eternalFires.Clear();
		lastDose.Clear();
		ripostedAi = IntPtr.Zero;
		freeFuelFire = null;
		freeMaterial = null;
	}

	internal static void Reset()
	{
		ClearSceneActions();
		wardHeaters.Clear();
		active = false;
		lastShot = -999f;
		nextRefresh = 0f;
		SetAimFlags(false);
		held.Clear();
		worn.Clear();
		burdenCount = 0;
		carried.Clear();
		afterglowUntil = 0;
	}

	// ponytail: hooks go on the first time an item with that anomaly shows up and stay on for the session,
	// so players without ？？？ items pay nothing for hot methods like CanSeeTarget. Unpatching is the upgrade path.
	internal static void Ensure(GearItem gi, ItemRoll r)
	{
		if (r?.x == null || harmony == null)
		{
			return;
		}
		active = true;
		if (r.Has("ward") && gi.m_WhaleOilHeaterItem != null && !wardHeaters.Contains(gi))
		{
			wardHeaters.Add(gi);
		}
		foreach (string id in r.x)
		{
			if (wanted.Add(id))
			{
				Hook(id);
			}
		}
	}

	private static void Hook(string id)
	{
		switch (id)
		{
			case "voidclip":
				Patch(typeof(GunItem), "RemoveNextFromClip", null, nameof(VoidClipPrefix), nameof(VoidClipPostfix));
				break;
			case "homing":
			case "execute":
				Patch(typeof(ArrowItem), "Fire", null, null, nameof(ArrowFired));
				break;
			case "quiver":
				Patch(typeof(ArrowItem), "Fire", null, null, nameof(ArrowFired));
				Patch(typeof(ArrowItem), "LateUpdate", null, null, nameof(QuiverLateUpdate));
				break;
			case "masterkey":
				Patch(typeof(LockedInteraction), "IsLocked", null, null, nameof(LockedPostfix));
				Patch(typeof(SafeCracking), "Update", null, null, nameof(SafePostfix));
				break;
			case "skyfire":
				Patch(typeof(FireManager), "CalculateFireStartSuccess", null, null, nameof(FireSuccessPostfix));
				break;
			case "eternal":
				Patch(typeof(FireManager), "PlayerStartFire", null, nameof(StartFirePrefix), null, nameof(MaterialFinalizer));
				Patch(typeof(Fire), "FireShouldBlowOutFromWind", null, null, nameof(WindPostfix));
				Patch(typeof(Fire), "Update", null, nameof(EternalPrefix), nameof(EternalPostfix));
				break;
			case "riposte":
				Patch(typeof(PlayerStruggle), "Update", null, null, nameof(RipostePostfix));
				foreach (string method in new[] { "ApplyBearDamageAfflictions", "ApplyCougarDamageAfflictions" })
				{
					Patch(typeof(PlayerStruggle), method, null, nameof(RiposteSkip), null);
				}
				break;
			case "everburn":
				Patch(typeof(WhaleOilHeaterItem), "ManualUpdate", null, nameof(EverburnPrefix), null);
				break;
			case "revive":
			case "endless":
			case "afterglow":
				Patch(typeof(PlayerManager), "OnFirstAidComplete", null, nameof(FirstAidPrefix), null);
				Patch(typeof(PlayerManager), "EatingComplete_Internal", null, nameof(EatPrefix), null);
				break;
			case "phoenix":
				HookHealth();
				Patch(typeof(Condition), "PlayerDeath", null, nameof(PhoenixDeathPrefix), null);
				break;
			case "nofuel":
				Patch(typeof(FireManager), "PlayerStartFire", null, nameof(StartFirePrefix), null, nameof(MaterialFinalizer));
				Patch(typeof(PlayerManager), "ConsumeUnitFromInventory", null, nameof(ConsumePrefix), null);
				Patch(typeof(Fire), "ExitFireStarting", null, nameof(ExitFirePrefix), null, nameof(MaterialFinalizer));
				break;
			case "anywhere":
				Patch(typeof(InputManager), "CanStartFireIndoors", null, nameof(IndoorsPrefix), null);
				break;
			case "constant":
				HookHealth();
				Patch(typeof(Hypothermia), "HypothermiaStart", null, nameof(ConstantPrefix), null);
				break;
			case "dry":
				Patch(typeof(ClothingItem), "IncreaseWetnessPercent", null, nameof(DryPrefix), null);
				Patch(typeof(ClothingItem), "MaybeGetWetOnGround", null, nameof(DryPrefix), null);
				break;
			case "surefoot":
				Patch(typeof(SprainedAnkle), "SprainedAnkleStart", null, nameof(SurefootPrefix), null);
				Patch(typeof(SprainedWrist), "SprainedWristStart", null, nameof(SurefootPrefix), null);
				Patch(typeof(IceCrackingTrigger), "BreakIce", null, nameof(SurefootPrefix), null);
				Patch(typeof(IceCrackingTrigger), "FallInWater", null, nameof(SurefootPrefix), null);
				break;
			case "burden":
				Patch(typeof(Encumber), "Update", null, null, nameof(EncumberPostfix));
				break;
			case "hermit":
				Patch(typeof(BaseAi), "CanSeeTarget", null, nameof(HermitSeePrefix), null);
				Patch(typeof(BaseAi), "ScanForSmells", null, nameof(HermitSmellPrefix), null);
				Patch(typeof(BaseAi), "ScanForNewTarget", null, nameof(HermitSmellPrefix), null);
				Patch(typeof(BaseAi), "ProcessFootstepAudioEvent", null, nameof(HermitSmellPrefix), null);
				Patch(typeof(ArrowItem), "Fire", null, null, nameof(ArrowFired));
				break;
			case "ironskin":
				HookHealth();
				Patch(typeof(BloodLoss), "BloodLossStart", null, nameof(IronskinPrefix), null);
				Patch(typeof(SevereLacerations), "ApplySevereLacerations", null, nameof(IronskinPrefix), null);
				Patch(typeof(PlayerStruggle), "ApplyClothingDamagePerSecond", null, nameof(IronskinPrefix), null);
				break;
			case "tireless":
				Patch(typeof(PlayerMovement), "AddSprintStamina", null, null, nameof(TirelessPostfix));
				break;
		}
	}

	private static void HookHealth()
	{
		Patch(typeof(Condition), "AddHealth", new[] { typeof(float), typeof(DamageSource) }, nameof(HealthPrefix), null);
		Patch(typeof(Condition), "AddHealth", new[] { typeof(float), typeof(DamageSource), typeof(bool) }, nameof(HealthPrefix), null);
		Patch(typeof(Condition), "AddHealthWithNoHudNotification", null, nameof(HealthNoHudPrefix), null);
	}

	private static void Patch(Type type, string method, Type[] args, string prefix, string postfix, string finalizer = null)
	{
		string key = $"{type.Name}.{method}({args?.Length})|{prefix}|{postfix}";
		if (!hooked.Add(key))
		{
			return;
		}
		try
		{
			var target = AccessTools.Method(type, method, args);
			harmony.Patch(target, prefix == null ? null : new HarmonyMethod(typeof(AnomalyPatches), prefix),
				postfix == null ? null : new HarmonyMethod(typeof(AnomalyPatches), postfix),
				finalizer: finalizer == null ? null : new HarmonyMethod(typeof(AnomalyPatches), finalizer));
		}
		catch (Exception e)
		{
			MelonLogger.Warning($"[RarityRework] could not hook {type.Name}.{method}: {e.Message}");
		}
	}

	private static bool Has(GearItem gi, string id)
	{
		return gi != null && AffixStore.Get(gi)?.Has(id) == true;
	}

	private static GearItem Hand => GameManager.GetPlayerManagerComponent()?.m_ItemInHands;

	internal static void Tick()
	{
		if (pendingShots.Count != 0)
		{
			if (!AffixStore.Enabled || GameManager.IsMainMenuActive() || GameManager.IsEmptySceneActive()
				|| InterfaceManager.IsPanelEnabled<Panel_Loading>())
				pendingShots.Clear();
			while (pendingShots.TryPeek(out var shot) && shot.Frame != Time.frameCount)
			{
				pendingShots.Dequeue();
				try
				{
					if (shot.Damage > 0f) HomingHit(shot.Origin, shot.Forward, shot.Damage);
					if (shot.Thunder) ScarePredators(shot.Origin, 100f);
				}
				catch (Exception ex) { MelonLogger.Warning($"[RarityRework] Shot effect: {ex}"); }
			}
		}
		if (!active || Time.unscaledTime < nextRefresh)
		{
			return;
		}
		nextRefresh = Time.unscaledTime + 0.25f;
		Refresh();
		GearItem hand = Hand;
		GunItem gun = hand?.m_GunItem;
		if (gun != null && held.Contains("voidclip") && !gun.IsSwappingAmmo && gun.NumRoundsInClip() == 0 && gun.m_ClipSize > 0)
		{
			gun.m_SpentCasingsInClip = 0;
			gun.AddRoundsToClip(gun.m_ClipSize - gun.m_Clip.Count, 100);
		}
		SetAimFlags(hand?.m_BowItem != null && held.Contains("steadydraw"));
		FlashlightItem light = hand?.m_FlashlightItem;
		if (light != null)
		{
			if (held.Contains("daylight"))
			{
				light.m_CurrentBatteryCharge = 1f;
			}
			vp_FPSCamera cam = GameManager.GetVpFPSCamera();
			if (held.Contains("beast") && light.m_State == FlashlightItem.State.High && cam != null)
			{
				ScarePredators(cam.transform.position, 40f, cam.transform.forward, 0.9f);
			}
		}
		if (afterglowUntil > 0)
		{
			Afterglow();
		}
		if (worn.Contains("constant"))
		{
			Freezing freezing = GameManager.GetFreezingComponent();
			if (freezing != null)
			{
				freezing.m_CurrentFreezing = 0f;
			}
		}
		if (worn.Contains("dry"))
		{
			DryWornClothes();
		}
		for (int i = wardHeaters.Count - 1; i >= 0; i--)
		{
			GearItem heater = wardHeaters[i];
			if (heater == null)
			{
				wardHeaters.RemoveAt(i);
			}
			else if (!heater.m_InPlayerInventory && heater.gameObject.activeInHierarchy)
			{
				ScarePredators(heater.transform.position, 30f);
			}
		}
	}

	private static void Refresh()
	{
		held.Clear();
		worn.Clear();
		burdenCount = 0;
		carried.Clear();
		Inventory inv = GameManager.IsMainMenuActive() ? null : GameManager.GetInventoryComponent();
		if (inv == null || inv.m_Items == null)
		{
			return;
		}
		AddAll(held, AffixStore.Get(Hand));
		for (int i = 0; i < inv.m_Items.Count; i++)
		{
			GearItem gi = inv.m_Items[i]?.m_GearItem;
			ItemRoll r = gi == null ? null : AffixStore.Get(gi);
			if (r?.x == null)
			{
				continue;
			}
			if (gi.m_ClothingItem == null)
			{
				AddAll(carried, r);
			}
			else if (gi.m_ClothingItem.IsWearing())
			{
				AddAll(worn, r);
				if (r.Has("burden")) burdenCount++;
			}
		}
	}

	private static void AddAll(HashSet<string> set, ItemRoll r)
	{
		if (r?.x != null)
		{
			set.UnionWith(r.x);
		}
	}

	private static void DryWornClothes()
	{
		Inventory inv = GameManager.GetInventoryComponent();
		for (int i = 0; i < inv.m_Items.Count; i++)
		{
			ClothingItem c = inv.m_Items[i]?.m_GearItem?.m_ClothingItem;
			if (c != null && c.m_PercentWet > 0f && c.IsWearing())
			{
				c.m_PercentWet = 0f;
			}
		}
	}

	// The aim flags are global. They are saved when the bow comes out and put back when it goes away.
	private static void SetAimFlags(bool on)
	{
		if (on == aimFlagsSet)
		{
			return;
		}
		if (on)
		{
			savedAimFlags = new[] { vp_FPSWeapon.m_DisableAimSway, vp_FPSWeapon.m_DisableAimStamina, vp_FPSWeapon.m_DisableAimShake, vp_FPSWeapon.m_DisableAimBreathing };
		}
		vp_FPSWeapon.m_DisableAimSway = on || savedAimFlags[0];
		vp_FPSWeapon.m_DisableAimStamina = on || savedAimFlags[1];
		vp_FPSWeapon.m_DisableAimShake = on || savedAimFlags[2];
		vp_FPSWeapon.m_DisableAimBreathing = on || savedAimFlags[3];
		aimFlagsSet = on;
	}

	private static bool LiveAnimal(BaseAi ai)
	{
		return ai != null && ai.isActiveAndEnabled && ai.m_StartHasBeenCalled && !ai.m_Imposter
			&& ai.m_AiType != AiType.Human && ai.m_CurrentHP > 0f
			&& ai.m_CurrentMode is not (AiMode.None or AiMode.Disabled or AiMode.Dead or AiMode.Struggle or AiMode.ScriptedSequence);
	}

	private static void ScarePredators(Vector3 center, float range, Vector3 forward = default, float minDot = -2f)
	{
		var ais = BaseAiManager.m_BaseAis;
		if (ais == null)
		{
			return;
		}
		float range2 = range * range;
		for (int i = 0; i < ais.Count; i++)
		{
			BaseAi ai = ais[i];
			if (!LiveAnimal(ai) || ai.m_AiSubType is not (AiSubType.Wolf or AiSubType.Bear or AiSubType.Cougar))
			{
				continue;
			}
			if (ai.m_CurrentMode is AiMode.Flee or AiMode.Sleep or AiMode.Stunned)
			{
				continue;
			}
			Vector3 to = ai.transform.position - center;
			if (to.sqrMagnitude <= range2 && (minDot < -1f || Vector3.Dot(forward, to.normalized) >= minDot))
			{
				ai.ClearTarget();
				ai.SetAiMode(AiMode.Flee);
			}
		}
	}

	// Damage can change AI state or kill the target. Leave the firing callback first and keep no Unity objects.
	private static void QueueShot(float damage, bool thunder)
	{
		if (!float.IsFinite(damage) || damage <= 0f) damage = 0f;
		if (damage == 0f && !thunder) return;
		vp_FPSCamera cam = GameManager.GetVpFPSCamera();
		if (cam == null) return;
		var view = cam.transform;
		pendingShots.Enqueue((Time.frameCount, view.position, view.forward, damage, thunder));
	}

	private static void HomingHit(Vector3 pos, Vector3 forward, float damage)
	{
		var ais = BaseAiManager.m_BaseAis;
		if (ais == null) return;
		BaseAi best = null;
		float bestDist = 200f;
		for (int i = 0; i < ais.Count; i++)
		{
			BaseAi ai = ais[i];
			if (!LiveAnimal(ai))
			{
				continue;
			}
			Vector3 to = ai.transform.position - pos;
			float dist = to.magnitude;
			if (!float.IsFinite(dist) || dist < 0.01f || dist > bestDist || Vector3.Dot(forward, to / dist) < 0.5f)
			{
				continue;
			}
			bestDist = dist;
			best = ai;
		}
		// The game's three-argument entry dispatches the virtual overload with zero bleed time.
		if (best != null) best.ApplyDamage(damage, DamageSource.Player, "");
	}

	internal static void OnGunFired(GunItem gun, ItemRoll r, float damage)
	{
		lastShot = Time.time;
		if (r?.x == null) return;
		// The shooter calls Fired for every pellet in one synchronous loop.
		if (lastGunFrame == Time.frameCount && lastGun == gun.Pointer) return;
		lastGunFrame = Time.frameCount;
		lastGun = gun.Pointer;
		QueueShot(r.Has("homing") ? damage : 0f, r.Has("thunder"));
	}

	private static void ArrowFired(ArrowItem __instance, float bowDamageMultiplier)
	{
		lastShot = Time.time;
		ItemRoll r = AffixStore.Get(Hand);
		if (r?.x == null)
		{
			return;
		}
		// Fire resets this multiplier on each release. Keep the effect on this arrow even after a gear switch.
		float damage = __instance.m_VictimDamage * bowDamageMultiplier;
		if (r.Has("execute") && damage > 0f && __instance.m_VictimDamage > 0f)
		{
			damage = 9999f;
			__instance.m_BowDamageMultiplier = damage / __instance.m_VictimDamage;
		}
		if (r.Has("homing")) QueueShot(damage, false);
		if (!r.Has("quiver")) return;
		GearItem arrow = __instance.GetComponent<GearItem>();
		if (arrow != null)
		{
			GameManager.GetPlayerManagerComponent().InstantiateItemInPlayerInventory(arrow.name.Replace("(Clone)", "").Trim(), 1, 1f, PlayerManager.InventoryInstantiateFlags.None);
			quiverArrows[__instance.Pointer] = Time.time;
		}
	}

	// The inventory already got a fresh arrow, so the shot one must vanish once it stops, or it can be picked up again.
	private static void QuiverLateUpdate(ArrowItem __instance)
	{
		if (quiverArrows.Count == 0 || !quiverArrows.TryGetValue(__instance.Pointer, out float firedAt))
		{
			return;
		}
		float age = Time.time - firedAt;
		bool landed = __instance.m_ContactCount > 0 && !__instance.InFlight(false);
		if (age < 0.2f || (!landed && age < 20f))
		{
			return;
		}
		quiverArrows.Remove(__instance.Pointer);
		ArrowManager.m_ArrowItems?.Remove(__instance);
		UnityEngine.Object.Destroy(__instance.gameObject);
	}

	private static bool VoidClipPrefix(GunItem __instance)
	{
		// UnloadPreviousAmmoType returns film until the clip is empty. It must make progress.
		return __instance.IsSwappingAmmo || !Has(__instance.m_GearItem, "voidclip");
	}

	// The double-barrel shotgun counts a spent casing per shot here. The clip did not shrink, so keep casings within the free slots.
	private static void VoidClipPostfix(GunItem __instance)
	{
		if (!__instance.IsSwappingAmmo && Has(__instance.m_GearItem, "voidclip"))
		{
			int free = __instance.m_ClipSize - __instance.m_Clip.Count;
			if (__instance.m_SpentCasingsInClip > free)
			{
				__instance.m_SpentCasingsInClip = Math.Max(0, free);
			}
		}
	}

	private static void LockedPostfix(LockedInteraction __instance, ref bool __result)
	{
		if (__result && carried.Contains("masterkey"))
		{
			__result = false;
			Lock lk = __instance.Lock;
			if (lk != null)
			{
				lk.m_LockState = LockState.Unlocked;
			}
		}
	}

	private static void SafePostfix(SafeCracking __instance)
	{
		if (!__instance.m_Cracked && carried.Contains("masterkey"))
		{
			__instance.UnlockSafe();
		}
	}

	private static void FireSuccessPostfix(FireStarterItem starter, ref float __result)
	{
		// The result is a percent, not 0..1.
		if (Has(starter?.GetComponent<GearItem>(), "skyfire"))
		{
			__result = 100f;
		}
	}

	// 2.61 consumes tinder here, then fuel in Fire.ExitFireStarting (which can run inside PlayerStartFire).
	private static void StartFirePrefix(Fire fire, FireStarterItem starter, FuelSourceItem tinder, out GameObject __state)
	{
		__state = freeMaterial;
		freeMaterial = null;
		freeFuelFire = null;
		if (fire == null)
		{
			return;
		}
		ItemRoll r = AffixStore.Get(starter?.GetComponent<GearItem>());
		if (r?.Has("nofuel") == true)
		{
			freeFuelFire = fire;
			if (tinder != null) freeMaterial = tinder.gameObject;
		}
		// Every attempt decides again, so a normal starter on a failed eternal attempt lights an ordinary fire.
		if (r?.Has("eternal") == true)
		{
			eternalFires[fire.Pointer] = Time.unscaledTime;
		}
		else
		{
			eternalFires.Remove(fire.Pointer);
		}
	}

	private static void WindPostfix(Fire __instance, ref bool __result)
	{
		if (__result && eternalFires.TryGetValue(__instance.Pointer, out float state) && state == Lit)
		{
			__result = false;
		}
	}

	// ponytail: eternal fires are kept by pointer for this session only, so a reload or scene change turns them back
	// into normal fires. Saving the fire guid in ModData would make it last.
	private static void EternalPrefix(Fire __instance, out float __state)
	{
		__state = -1f;
		if (!eternalFires.TryGetValue(__instance.Pointer, out float state))
		{
			return;
		}
		bool burning = __instance.IsBurning();
		if (burning && state != Lit)
		{
			eternalFires[__instance.Pointer] = Lit;
		}
		else if (!burning && (state == Lit || Time.unscaledTime - state > 120f))
		{
			// The fire went out, or the attempt failed. A later fire in the same place is an ordinary one.
			eternalFires.Remove(__instance.Pointer);
			return;
		}
		__state = burning ? __instance.m_ElapsedOnTODSeconds : -1f;
	}

	private static void EternalPostfix(Fire __instance, float __state)
	{
		float now = __instance.m_ElapsedOnTODSeconds;
		if (__state >= 0f && now > __state)
		{
			__instance.m_ElapsedOnTODSeconds = __state + (now - __state) / 3f;
		}
	}

	private static void RipostePostfix(PlayerStruggle __instance)
	{
		BaseAi ai = __instance.m_PartnerBaseAi;
		if (ai == null || ai.Pointer == ripostedAi || !carried.Contains("riposte"))
		{
			return;
		}
		if (ai.m_AiSubType is AiSubType.Wolf or AiSubType.Cougar)
		{
			ripostedAi = ai.Pointer;
			ai.ApplyDamage(9999f, 0f, DamageSource.Player, "");
		}
	}

	private static bool RiposteSkip()
	{
		return !carried.Contains("riposte");
	}

	private static void EverburnPrefix(WhaleOilHeaterItem __instance, ref float deltaTODHours)
	{
		if (Has(__instance.GetComponent<GearItem>(), "everburn"))
		{
			deltaTODHours = 0f;
		}
	}

	private static void FirstAidPrefix(PlayerManager __instance, bool success, bool playerCancel)
	{
		if (success && !playerCancel)
		{
			OnDose(__instance.m_FirstAidItemUsed?.GetComponent<GearItem>());
		}
	}

	private static void EatPrefix(PlayerManager __instance, bool success, bool playerCancel)
	{
		if (success && !playerCancel)
		{
			OnDose(__instance.m_FoodItemEaten);
		}
	}

	// Runs before the game takes the dose, so one extra unit keeps the stack size the same.
	private static void OnDose(GearItem gi)
	{
		ItemRoll r = AffixStore.Get(gi);
		if (r?.x == null || (lastDose.TryGetValue(gi.Pointer, out float at) && Time.unscaledTime - at < 1f))
		{
			return;
		}
		// Pills made as food with a first-aid part go through both the eating and the first-aid callback.
		lastDose[gi.Pointer] = Time.unscaledTime;
		if (r.Has("endless") && gi.m_StackableItem != null && rng.NextDouble() < 0.75)
		{
			gi.m_StackableItem.m_Units++;
		}
		if (r.Has("revive"))
		{
			Condition c = GameManager.GetConditionComponent();
			c.m_CurrentHP = c.m_MaxHP;
			try
			{
				ConsoleManager.CONSOLE_afflictions_cure();
			}
			catch (Exception e)
			{
				MelonLogger.Warning($"[RarityRework] cure failed: {e.Message}");
			}
		}
		if (r.Has("afterglow"))
		{
			afterglowLast = Hours();
			afterglowUntil = afterglowLast + 24.0;
		}
	}

	private static double Hours()
	{
		return GameManager.GetTimeOfDayComponent().GetHoursPlayedNotPaused();
	}

	private static void Afterglow()
	{
		Condition c = GameManager.GetConditionComponent();
		double now = Hours();
		double hours = Math.Min(now, afterglowUntil) - afterglowLast;
		if (c != null && hours > 0)
		{
			c.m_CurrentHP = Mathf.Min(c.m_MaxHP, c.m_CurrentHP + c.m_MaxHP * 0.02f * (float)hours);
			afterglowLast = now;
		}
		if (now >= afterglowUntil || now < afterglowLast)
		{
			afterglowUntil = 0;
		}
	}

	private static bool TryPhoenix(Condition c)
	{
		if (!carried.Contains("phoenix"))
		{
			return false;
		}
		Inventory inv = GameManager.GetInventoryComponent();
		for (int i = 0; i < inv.m_Items.Count; i++)
		{
			GearItem gi = inv.m_Items[i]?.m_GearItem;
			if (Has(gi, "phoenix"))
			{
				GameManager.GetPlayerManagerComponent().ConsumeUnitFromInventory(gi.gameObject);
				c.m_CurrentHP = c.m_MaxHP;
				HUDMessage.AddMessage(I18n.T("涅槃：你从死亡边缘回来了", "Phoenix: you came back from the edge of death"), true, true);
				nextRefresh = 0f;
				return true;
			}
		}
		return false;
	}

	private static bool PhoenixDeathPrefix(Condition __instance)
	{
		return !TryPhoenix(__instance);
	}

	private static void ExitFirePrefix(Fire __instance, bool success, out GameObject __state)
	{
		__state = freeMaterial;
		freeMaterial = null;
		if (__instance != freeFuelFire) return;
		freeFuelFire = null;
		if (success && __instance.m_FuelUsedToStart != null)
			freeMaterial = __instance.m_FuelUsedToStart.gameObject;
	}

	private static void MaterialFinalizer(GameObject __state)
	{
		freeMaterial = __state;
	}

	private static bool ConsumePrefix(GameObject go)
	{
		if (freeMaterial == null || go != freeMaterial) return true;
		freeMaterial = null;
		return false;
	}

	private static bool IndoorsPrefix(ref bool __result)
	{
		if (!carried.Contains("anywhere"))
		{
			return true;
		}
		__result = true;
		return false;
	}

	private static bool Blocked(float hp, DamageSource cause)
	{
		if (hp > 0f)
		{
			return false;
		}
		if (worn.Contains("constant") && cause is DamageSource.Freezing or DamageSource.Hypothermia or DamageSource.FrostBite)
		{
			return true;
		}
		return worn.Contains("ironskin") && cause is DamageSource.Wolf or DamageSource.Bear or DamageSource.Cougar;
	}

	private static bool HealthPrefix(Condition __instance, float hp, DamageSource cause)
	{
		return !Blocked(hp, cause) && !(hp < 0f && __instance.m_CurrentHP + hp <= 1f && TryPhoenix(__instance));
	}

	private static bool HealthNoHudPrefix(Condition __instance, float hp, DamageSource damageSource)
	{
		return HealthPrefix(__instance, hp, damageSource);
	}

	private static bool ConstantPrefix()
	{
		return !worn.Contains("constant");
	}

	private static bool DryPrefix(ClothingItem __instance)
	{
		return !worn.Contains("dry") || !__instance.IsWearing();
	}

	private static bool SurefootPrefix()
	{
		return !worn.Contains("surefoot");
	}

	private static bool IronskinPrefix()
	{
		return !worn.Contains("ironskin");
	}

	private static bool Hidden => worn.Contains("hermit") && Time.time - lastShot > 10f;

	private static bool HermitSeePrefix(BaseAi __instance, ref bool __result)
	{
		if (!Hidden || __instance.m_CurrentTarget?.IsPlayer() != true)
		{
			return true;
		}
		__result = false;
		return false;
	}

	// Also skips new-target scans and footstep hearing, which find the player without CanSeeTarget.
	private static bool HermitSmellPrefix()
	{
		return !Hidden;
	}

	private static void TirelessPostfix(PlayerMovement __instance)
	{
		if (worn.Contains("tireless"))
		{
			__instance.m_SprintStamina = __instance.m_MaxSprintStamina;
		}
	}

	// Apply after TldHacks writes the player's custom base capacity.
	[HarmonyPriority(Priority.Last)]
	private static void EncumberPostfix(Encumber __instance)
	{
		if (carryOwner != __instance) carryOwner = null;
		if (burdenCount == 0 && carryOwner == null)
		{
			return;
		}
		if (burdenUnits == 0)
		{
			burdenUnits = ItemWeight.FromKilograms(Anomalies.BurdenKg).m_Units;
		}
		long bonus = burdenCount * burdenUnits;
		Encumber e = __instance;
		e.m_MaxCarryCapacity = Raise(e.m_MaxCarryCapacity, 0, bonus);
		e.m_MaxCarryCapacityWhenExhausted = Raise(e.m_MaxCarryCapacityWhenExhausted, 1, bonus);
		e.m_NoSprintCarryCapacity = Raise(e.m_NoSprintCarryCapacity, 2, bonus);
		e.m_NoWalkCarryCapacity = Raise(e.m_NoWalkCarryCapacity, 3, bonus);
		e.m_EncumberLowThreshold = Raise(e.m_EncumberLowThreshold, 4, bonus);
		e.m_EncumberMedThreshold = Raise(e.m_EncumberMedThreshold, 5, bonus);
		e.m_EncumberHighThreshold = Raise(e.m_EncumberHighThreshold, 6, bonus);
		carryOwner = bonus > 0 ? e : null;
	}

	// Other code may rewrite these fields every frame. A value that differs from our last write is the new base.
	private static ItemWeight Raise(ItemWeight current, int i, long bonus)
	{
		if (carryOwner == null || current.m_Units != carryWritten[i])
		{
			carryBase[i] = current.m_Units;
		}
		carryWritten[i] = carryBase[i] + bonus;
		return new ItemWeight(carryWritten[i]);
	}

	internal static void OnGUI()
	{
		if (!held.Contains("sight") || Event.current.type != EventType.Repaint)
		{
			return;
		}
		Camera cam = Camera.main;
		Transform player = GameManager.GetPlayerTransform();
		var ais = BaseAiManager.m_BaseAis;
		if (cam == null || player == null || ais == null)
		{
			return;
		}
		if (sightStyle == null)
		{
			sightStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
			sightStyle.normal.textColor = new Color(0.8f, 0.55f, 1f);
		}
		for (int i = 0; i < ais.Count; i++)
		{
			BaseAi ai = ais[i];
			if (ai == null || !ai.gameObject.activeInHierarchy || ai.m_CurrentMode == AiMode.Dead)
			{
				continue;
			}
			Vector3 p = ai.transform.position;
			float dist = Vector3.Distance(player.position, p);
			if (dist > 50f)
			{
				continue;
			}
			Vector3 s = cam.WorldToScreenPoint(p + Vector3.up);
			if (s.z > 0f)
			{
				GUI.Label(new Rect(s.x - 80f, Screen.height - s.y - 12f, 160f, 24f), $"{AnimalName(ai.m_AiSubType)} {dist:0}m", sightStyle);
			}
		}
	}

	private static string AnimalName(AiSubType type)
	{
		return type switch
		{
			AiSubType.Wolf => I18n.T("狼", "Wolf"),
			AiSubType.Bear => I18n.T("熊", "Bear"),
			AiSubType.Stag => I18n.T("鹿", "Deer"),
			AiSubType.Rabbit => I18n.T("兔子", "Rabbit"),
			AiSubType.Moose => I18n.T("驼鹿", "Moose"),
			AiSubType.Cougar => I18n.T("美洲狮", "Cougar"),
			_ => I18n.T("动物", "Animal")
		};
	}
}
