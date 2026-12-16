using System.Collections.Generic;
using Il2Cpp;
using RarityRework.Utilities;

namespace RarityRework.Affixes;

// Anomalies only roll on the ？？？ tier. Each one works while its item is held, worn, placed or selected.
internal static class Anomalies
{
	internal const int BurdenKg = 200;

	internal static readonly Dictionary<string, (string Name, string Text, string En, string EnText)> Defs = new Dictionary<string, (string, string, string, string)>
	{
		["voidclip"] = ("虚空弹仓", "开火不消耗弹药，也无需装填", "Void Chamber", "Firing uses no ammo and never needs a reload"),
		["homing"] = ("追魂", "每次开火还会命中前方 200 米内最近的野兽", "Soul Seeker", "Each shot also hits the nearest animal within 200 m ahead"),
		["execute"] = ("斩首", "命中的野兽当场毙命", "Beheading", "Any animal you hit dies on the spot"),
		["thunder"] = ("惊雷", "开枪吓跑 100 米内的狼、熊和美洲狮", "Thunderclap", "Every shot scares off wolves, bears and cougars within 100 m"),
		["quiver"] = ("归巢", "射出的箭不会消耗", "Homecoming", "Arrows you shoot are not used up"),
		["steadydraw"] = ("满弓不倦", "拉弓瞄准不消耗体力，也不会晃动", "Tireless Draw", "Aiming the bow uses no stamina and does not sway"),
		["butcher"] = ("庖丁", "采集或分割尸骸的时间缩短到原来的 1%", "Master Butcher", "Harvesting or quartering a carcass takes 1% of the time"),
		["smash"] = ("摧枯拉朽", "拆解场景物件的时间缩短到原来的 1%", "Unstoppable", "Breaking down objects takes 1% of the time"),
		["riposte"] = ("反杀", "随身携带时，扑倒你的狼或美洲狮当场毙命，熊的攻击不留伤病", "Riposte", "While carried, a wolf or cougar that attacks you dies on the spot. Bear attacks leave no injuries"),
		["artisan"] = ("巧匠", "制造和修理的时间缩短到原来的 1%", "Artisan", "Crafting and repairs take 1% of the time"),
		["masterkey"] = ("万能钥匙", "随身携带时，任何上锁的门、柜子和保险箱都能直接打开", "Master Key", "While carried, any locked door, locker or safe opens"),
		["skyfire"] = ("天火", "生火必定成功，耗时缩短到原来的 10%", "Heavenfire", "Fires always start, in 10% of the time"),
		["nofuel"] = ("无中生火", "点火时不消耗火绒和初始燃料，后续添柴照常消耗", "Fire from Nothing", "Starting a fire costs no tinder or initial fuel. Adding fuel still consumes it."),
		["eternal"] = ("长明", "用它点燃的火不会被风吹灭，燃烧时间变为 3 倍", "Undying Flame", "Fires you start with it cannot be blown out by wind and burn 3 times as long"),
		["anywhere"] = ("随处生火", "随身携带时，室内任何地方都能生火", "Hearth Anywhere", "While carried, you can start a fire anywhere indoors"),
		["daylight"] = ("永昼", "电量永远是满的", "Endless Day", "The battery is always full"),
		["beast"] = ("驱兽", "强光照到的 40 米内的狼、熊和美洲狮会逃走", "Beastbane", "Wolves, bears and cougars caught in the high beam within 40 m run away"),
		["sight"] = ("洞察", "拿在手里时，能看到 50 米内所有动物的位置", "Insight", "While held, shows every animal within 50 m"),
		["everburn"] = ("永燃", "不消耗鲸油", "Everburn", "Uses no whale oil"),
		["warmfield"] = ("暖域", "取暖范围扩大到 3 倍", "Warm Realm", "Heat reaches 3 times as far"),
		["ward"] = ("篝火结界", "放置时，30 米内的狼、熊和美洲狮会逃走", "Fire Ward", "While placed, wolves, bears and cougars within 30 m run away"),
		["constant"] = ("恒温", "穿戴时不会感到寒冷", "Constant Warmth", "While worn, you never feel cold"),
		["dry"] = ("滴水不沾", "穿戴时衣物永不潮湿", "Untouched by Water", "While worn, your clothes never get wet"),
		["surefoot"] = ("如履平地", "穿戴时不会扭伤，薄冰也不会碎", "Sure Footing", "While worn, you never sprain, and thin ice never breaks"),
		["burden"] = ("负山", $"每穿戴一件，负重上限增加 {BurdenKg} 公斤", "Mountain Bearer", $"Each piece worn adds {BurdenKg} kg to carrying capacity"),
		["hermit"] = ("隐者", "穿戴时野兽看不见也闻不到你，开枪或放箭后暴露 10 秒", "Hermit", "While worn, animals cannot see or smell you. A shot reveals you for 10 seconds"),
		["ironskin"] = ("铁布衫", "穿戴时野兽伤不到你，不会失血和撕裂伤，衣物也不会被撕破", "Iron Skin", "While worn, animals cannot hurt you, you do not bleed or get lacerations, and your clothes do not tear"),
		["tireless"] = ("不倦", "穿戴时体力无限", "Tireless", "While worn, your stamina is unlimited"),
		["revive"] = ("起死回生", "服用后状态回满，并治愈所有病症", "Back from the Dead", "Restores full condition and cures every affliction"),
		["endless"] = ("取之不尽", "服用时有 75% 几率不消耗", "Bottomless", "75% chance that a dose is not used up"),
		["phoenix"] = ("涅槃", "随身携带时，状态归零会自动服用一份并回满状态", "Phoenix", "While carried, if your condition reaches 0, one dose is used and your condition is restored"),
		["afterglow"] = ("余泽", "服用后 24 小时内每小时恢复 2% 状态", "Afterglow", "After a dose, restores 2% condition every hour for 24 hours")
	};

	internal static bool TryGetText(string id, out string name, out string text)
	{
		if (!Defs.TryGetValue(id, out var def))
		{
			name = text = null;
			return false;
		}
		bool zh = I18n.Zh;
		name = zh ? def.Name : def.En;
		text = zh ? def.Text : def.EnText;
		return true;
	}

	internal static List<string> PoolFor(GearItem gi, GearKind kind)
	{
		List<string> pool = new List<string>();
		switch (kind)
		{
			case GearKind.Gun:
				GunType type = gi.m_GunItem.m_GunType;
				pool.Add("voidclip");
				pool.Add("thunder");
				if (type != GunType.FlareGun)
				{
					pool.Add("homing");
					pool.Add("execute");
				}
				break;
			case GearKind.Bow:
				pool.AddRange(new[] { "homing", "quiver", "steadydraw", "execute" });
				break;
			case GearKind.Blade:
				if (gi.m_BodyHarvestItem != null)
				{
					pool.Add("butcher");
				}
				if (gi.m_BreakDownItem != null)
				{
					pool.Add("smash");
				}
				if (gi.m_StruggleBonus != null)
				{
					pool.Add("riposte");
				}
				if (gi.m_ToolsItem != null)
				{
					pool.Add("artisan");
				}
				if (gi.name.Contains("Prybar"))
				{
					pool.Add("masterkey");
				}
				break;
			case GearKind.FireStarter:
				pool.AddRange(new[] { "skyfire", "nofuel", "eternal", "anywhere" });
				break;
			case GearKind.Light:
				pool.AddRange(new[] { "daylight", "beast", "sight" });
				break;
			case GearKind.Heater:
				pool.AddRange(new[] { "everburn", "warmfield", "ward" });
				break;
			case GearKind.Clothing:
				pool.AddRange(new[] { "constant", "dry", "surefoot", "burden", "hermit", "ironskin", "tireless" });
				break;
			case GearKind.Medicine:
				pool.AddRange(new[] { "revive", "endless", "phoenix", "afterglow" });
				break;
		}
		return pool;
	}
}
