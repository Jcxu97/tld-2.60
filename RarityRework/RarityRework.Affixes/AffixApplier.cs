using System.Collections.Generic;
using Il2Cpp;
using RarityRework.Utilities;
using UnityEngine;

namespace RarityRework.Affixes;

internal static class AffixApplier
{
	// Values captured from the first untouched instance of each GEAR name. Every apply writes base * factor,
	// so applying twice to one object, or once to a fresh copy after a scene load, gives the same result.
	private static readonly Dictionary<string, float> baseValues = new Dictionary<string, float>();

	private static readonly Dictionary<string, long> baseFuel = new Dictionary<string, long>();

	private static MaterialPropertyBlock block;

	private static float Base(GearItem gi, string field, float current)
	{
		string key = gi.name + "|" + field;
		if (!baseValues.TryGetValue(key, out float v))
		{
			v = current;
			baseValues[key] = v;
		}
		return v;
	}

	// Unit and field per affix for the description line. Affixes that are pure rate multipliers
	// (wear, sway, harvest time and so on) have no useful absolute number and show the percent only.
	private static readonly Dictionary<string, (string field, string unit, string unitEn, bool fraction)> Shown = new Dictionary<string, (string, string, string, bool)>
	{
		["warmth"] = ("warmth", "°C", "°C", false),
		["wetwarmth"] = ("wetwarmth", "°C", "°C", false),
		["windproof"] = ("windproof", "°C", "°C", false),
		["waterproof"] = ("waterproof", "%", "%", true),
		["tough"] = ("tough", "%", "%", true),
		["dry"] = ("dry", "%/小时", "%/h", false),
		["sprint"] = ("sprint", "%", "%", true),
		["bowdamage"] = ("bowdamage", " 倍", "x", false),
		["quickuse"] = ("use", " 秒", " s", false),
		["heal"] = ("heal", "%", "%", true),
		["heat"] = ("heat0", "°C", "°C", false)
	};

	// With a known base value the line shows before and after, for example "温暖加成 1°C → 1.2°C（+20%）".
	// Without one it says the change in words, for example "状态损耗 减少 43%".
	internal static string Describe(GearItem gi, string id, float v)
	{
		if (!AffixCatalog.Defs.TryGetValue(id, out AffixDef def))
		{
			return null;
		}
		bool zh = I18n.Zh;
		if (def.Points)
		{
			return zh ? $"{def.Name} 提高 {v:0.#} 个百分点" : $"{def.En} +{v:0.#} percentage points";
		}
		if (id == "damage" && gi.m_GunItem.m_GunType != GunType.Shotgun)
		{
			float damage = gi.m_GunItem.m_DamageHP;
			return zh ? $"基础伤害 {damage:0.#} → {damage * (1f + v):0.#}（+{v * 100f:0}%）" : $"Base damage {damage:0.#} → {damage * (1f + v):0.#} (+{v * 100f:0}%)";
		}
		if (id == "craft")
		{
			string action = gi.m_ToolsItem.m_ToolType switch
			{
				ToolsItem.ToolType.CraftOnly => I18n.T("制造时间", "Crafting time"),
				ToolsItem.ToolType.RepairOnly => I18n.T("修理时间", "Repair time"),
				_ => def.Label
			};
			return zh ? $"{action} 减少 {v * 100f:0}%" : $"{action} -{v * 100f:0}%";
		}
		if (!Shown.TryGetValue(id, out var shown) || !baseValues.TryGetValue(gi.name + "|" + shown.field, out float b) || b == 0f)
		{
			return zh ? $"{def.Name} {(def.Lower ? "减少" : "提高")} {v * 100f:0}%" : $"{def.En} {(def.Lower ? "-" : "+")}{v * 100f:0}%";
		}
		float after = b * (def.Lower ? 1f - v : 1f + v);
		if (id == "waterproof")
		{
			after = Mathf.Min(1f, after);
		}
		// Fields stored as 0..1 are shown as percent like the vanilla clothing panel.
		float scale = shown.fraction && Mathf.Abs(b) <= 1f ? 100f : 1f;
		string unit = zh ? shown.unit : shown.unitEn;
		string change = $"{(def.Lower ? "-" : "+")}{v * 100f:0}%";
		return zh ? $"{def.Name} {b * scale:0.#}{unit} → {after * scale:0.#}{unit}（{change}）" : $"{def.En} {b * scale:0.#}{unit} → {after * scale:0.#}{unit} ({change})";
	}

	private static float Up(GearItem gi, ItemRoll r, string id, string field, float current)
	{
		float bonus = r.Get(id);
		return bonus > 0f ? Base(gi, field, current) * (1f + bonus) : current;
	}

	private static float Down(GearItem gi, ItemRoll r, string id, string field, float current)
	{
		float bonus = r.Get(id);
		return bonus > 0f ? Base(gi, field, current) * (1f - bonus) : current;
	}

	internal static void Apply(GearItem gi, ItemRoll r)
	{
		if (gi == null || r == null)
		{
			return;
		}
		ClothingItem c = gi.m_ClothingItem;
		if (c != null)
		{
			c.m_Warmth = Up(gi, r, "warmth", "warmth", c.m_Warmth);
			c.m_WarmthWhenWet = Up(gi, r, "wetwarmth", "wetwarmth", c.m_WarmthWhenWet);
			c.m_Windproof = Up(gi, r, "windproof", "windproof", c.m_Windproof);
			if (r.Get("waterproof") > 0f)
			{
				c.m_Waterproofness = Mathf.Min(1f, Up(gi, r, "waterproof", "waterproof", c.m_Waterproofness));
			}
			c.m_Toughness = Up(gi, r, "tough", "tough", c.m_Toughness);
			c.m_DryPercentPerHour = Up(gi, r, "dry", "dry", c.m_DryPercentPerHour);
			c.m_DryPercentPerHourNoFire = Up(gi, r, "dry", "drynofire", c.m_DryPercentPerHourNoFire);
			c.m_SprintBarReductionPercent = Down(gi, r, "sprint", "sprint", c.m_SprintBarReductionPercent);
		}
		GunItem g = gi.m_GunItem;
		if (g != null)
		{
			g.m_SwayValueZeroFatigue = Down(gi, r, "steady", "sway0", g.m_SwayValueZeroFatigue);
			g.m_SwayValueMaxFatigue = Down(gi, r, "steady", "swaymax", g.m_SwayValueMaxFatigue);
			g.m_SwayIncreasePerSecond = Down(gi, r, "steady", "swayinc", g.m_SwayIncreasePerSecond);
			g.m_PitchRecoilMin = Down(gi, r, "recoil", "pitchmin", g.m_PitchRecoilMin);
			g.m_PitchRecoilMax = Down(gi, r, "recoil", "pitchmax", g.m_PitchRecoilMax);
			g.m_YawRecoilMin = Down(gi, r, "recoil", "yawmin", g.m_YawRecoilMin);
			g.m_YawRecoilMax = Down(gi, r, "recoil", "yawmax", g.m_YawRecoilMax);
		}
		BowItem b = gi.m_BowItem;
		if (b != null)
		{
			b.m_BowDamageMultiplier = Up(gi, r, "bowdamage", "bowdamage", b.m_BowDamageMultiplier);
			b.m_SwayValueZeroFatigue = Down(gi, r, "steady", "sway0", b.m_SwayValueZeroFatigue);
			b.m_SwayValueMaxFatigue = Down(gi, r, "steady", "swaymax", b.m_SwayValueMaxFatigue);
			b.m_SwayIncreasePerSecond = Down(gi, r, "steady", "swayinc", b.m_SwayIncreasePerSecond);
			if (r.Has("steadydraw"))
			{
				b.m_SwayValueZeroFatigue = 0f;
				b.m_SwayValueMaxFatigue = 0f;
				b.m_SwayIncreasePerSecond = 0f;
			}
		}
		StruggleBonus s = gi.m_StruggleBonus;
		if (s != null)
		{
			s.m_DamageScalePercent = Up(gi, r, "struggle", "struggle", s.m_DamageScalePercent);
			s.m_FleeChanceScale = Up(gi, r, "flee", "flee", s.m_FleeChanceScale);
		}
		ToolsItem t = gi.m_ToolsItem;
		if (t != null)
		{
			float craft = Down(gi, r, "craft", "craft", t.m_CraftingAndRepairTimeModifier);
			t.m_CraftingAndRepairTimeModifier = r.Has("artisan") ? Base(gi, "craft", craft) * 0.01f : craft;
		}
		BreakDownItem bd = gi.m_BreakDownItem;
		if (bd != null)
		{
			float breakdown = Down(gi, r, "breakdown", "breakdown", bd.m_BreakDownTimeModifier);
			bd.m_BreakDownTimeModifier = r.Has("smash") ? Base(gi, "breakdown", breakdown) * 0.01f : breakdown;
		}
		FireStarterItem f = gi.m_FireStarterItem;
		float fireChance = r.Get("firechance");
		if (f != null && fireChance > 0f)
		{
			f.m_FireStartSkillModifier = Base(gi, "firechance", f.m_FireStartSkillModifier) + fireChance;
		}
		FlashlightItem l = gi.m_FlashlightItem;
		if (l != null)
		{
			l.m_LowBeamDuration = Up(gi, r, "battery", "lowbeam", l.m_LowBeamDuration);
			l.m_HighBeamDuration = Up(gi, r, "battery", "highbeam", l.m_HighBeamDuration);
			l.m_RechargeTime = Down(gi, r, "recharge", "recharge", l.m_RechargeTime);
		}
		WhaleOilHeaterItem h = gi.m_WhaleOilHeaterItem;
		if (h != null)
		{
			var settings = h.m_Settings;
			float fuel = r.Get("fuel");
			for (int i = 0; settings != null && i < settings.Length; i++)
			{
				WhaleOilHeaterItem.HeaterSetting hs = settings[i];
				if (hs == null)
				{
					continue;
				}
				hs.m_Temperature = Up(gi, r, "heat", "heat" + i, hs.m_Temperature);
				if (fuel > 0f)
				{
					hs.m_FuelUsedPerHour = BaseVolume(gi, i, hs.m_FuelUsedPerHour) * (1f - fuel);
				}
			}
			HeatSource heat = h.m_HeatSource;
			if (heat != null && r.Has("warmfield"))
			{
				heat.m_MaxTempIncreaseInnerRadius = Base(gi, "inner", heat.m_MaxTempIncreaseInnerRadius) * 3f;
				heat.m_MaxTempIncreaseOuterRadius = Base(gi, "outer", heat.m_MaxTempIncreaseOuterRadius) * 3f;
			}
		}
		// Pills made as food (FirstAid category) use quickuse for their eating time.
		FoodItem food = gi.m_FoodItem;
		if (food != null)
		{
			food.m_TimeToEatSeconds = Down(gi, r, "quickuse", "eat", food.m_TimeToEatSeconds);
			food.m_TimeToOpenAndEatSeconds = Down(gi, r, "quickuse", "openeat", food.m_TimeToOpenAndEatSeconds);
		}
		FirstAidItem aid = gi.m_FirstAidItem;
		if (aid != null)
		{
			aid.m_HPIncrease = Up(gi, r, "heal", "heal", aid.m_HPIncrease);
			aid.m_TimeToUseSeconds = Down(gi, r, "quickuse", "use", aid.m_TimeToUseSeconds);
		}
		if (r.Top)
		{
			gi.SetNormalizedHP(1f, true);
			gi.m_WornOut = false;
			Patches.AnomalyPatches.Ensure(gi, r);
		}
		Tint(gi, r);
	}

	private static Il2CppTLD.IntBackedUnit.ItemLiquidVolume BaseVolume(GearItem gi, int setting, Il2CppTLD.IntBackedUnit.ItemLiquidVolume current)
	{
		string key = gi.name + "|fuel" + setting;
		if (!baseFuel.TryGetValue(key, out long units))
		{
			units = current.m_Units;
			baseFuel[key] = units;
		}
		return new Il2CppTLD.IntBackedUnit.ItemLiquidVolume(units);
	}

	private static void Tint(GearItem gi, ItemRoll r)
	{
		if (!AffixCatalog.TryGetTint(AffixCatalog.KindOf(gi), r.t, out Color tint))
		{
			return;
		}
		block ??= new MaterialPropertyBlock();
		foreach (Renderer renderer in gi.GetComponentsInChildren<Renderer>(true))
		{
			renderer.GetPropertyBlock(block);
			block.SetColor("_Color", tint);
			renderer.SetPropertyBlock(block);
		}
	}
}
