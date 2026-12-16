using System.Collections.Generic;
using System.IO;

namespace RarityRework.Affixes;

internal static class RelicNames
{
	// Negative IDs refer to TSV rows. Append new rows without reordering existing ones.
	private const int EditionSize = 65536;
	private static readonly List<(string Zh, string En)> Names = new();
	private static readonly Dictionary<string, List<int>> ByModel = new(System.StringComparer.OrdinalIgnoreCase);

	static RelicNames()
	{
		using var reader = new StreamReader(typeof(RelicNames).Assembly.GetManifestResourceStream("RarityRework.Resources.RelicNames.tsv"));
		while (reader.ReadLine() is string line)
		{
			string[] row = line.Split('\t');
			if (!ByModel.TryGetValue(row[0], out var ids)) ByModel.Add(row[0], ids = new());
			ids.Add(Names.Count);
			Names.Add((row[1], row[2]));
		}
	}

	internal static int? ClaimForModel(string model, uint seed, HashSet<int> taken)
	{
		if (!ByModel.TryGetValue(model, out var ids)) return null;
		int start = (int)(seed % ids.Count);
		for (int edition = 0; ; edition++)
		{
			for (int j = 0; j < ids.Count; j++)
			{
				int index = ~(ids[(start + j) % ids.Count] + edition * EditionSize);
				if (taken.Add(index)) return index;
			}
		}
	}

	// Indices are saved with the roll, so keep the order of both tables stable.
	private static readonly (string Zh, string En)[] Places =
	{
		("北岬", "North Cape"), ("雪线", "Snowline"), ("暮雪", "Duskfall"), ("长夜", "Long Night"),
		("霜湾", "Frost Bay"), ("沉湖", "Sunken Lake"), ("断桥", "Broken Bridge"), ("孤峰", "Lone Peak"),
		("白桦", "White Birch"), ("荒原", "Barrens"), ("寒松", "Frostpine"), ("极昼", "Midnight Sun"),
		("黑潮", "Black Tide"), ("残月", "Waning Moon"), ("风口", "Windgap"), ("冰原", "Icefield"),
		("落星", "Starfall"), ("松涛", "Whispering Pines"), ("灰烬", "Ashfall"), ("冻土", "Permafrost"),
		("旧港", "Old Harbor"), ("雾岭", "Mist Ridge"), ("赤霞", "Red Sky"), ("蓝冰", "Blue Ice"),
		("雪谷", "Snow Vale"), ("深林", "Deepwood"), ("夜航", "Night Passage"), ("极光", "Aurora"),
		("暗礁", "Hidden Reef"), ("冷杉", "Silver Fir"), ("雷山", "Thunder Mountain"), ("冬至", "Midwinter"),
		("狼烟", "Signal Fire"), ("银湾", "Silver Bay"), ("霜河", "Frost River"), ("薄暮", "Twilight"),
		("星海", "Sea of Stars"), ("雪幕", "Whiteout"), ("空谷", "Hollow Vale"), ("海崖", "Sea Cliff"),
		("远山", "Far Hills"), ("晨雾", "Dawn Mist"), ("北辰", "North Star"), ("寒潮", "Cold Front"),
		("静海", "Still Sea"), ("永夜", "Polar Night"), ("孤岛", "Lost Isle"), ("冰川", "Glacier")
	};

	private static readonly (string Id, string Zh, string En, string AltZh, string AltEn)[] Titles =
	{
		("burden", "驮山客", "Mountain Bearer", "行者", "Wayfarer"),
		("constant", "余温", "Ember", "守炉人", "Hearthkeeper"),
		("dry", "避雨客", "Rainwalker", "晴空", "Clear Sky"),
		("surefoot", "踏冰者", "Icewalker", "渡客", "Ferryman"),
		("hermit", "隐士", "Hermit", "无踪客", "Quiet One"),
		("ironskin", "壁垒", "Bulwark", "守卫", "Warden"),
		("tireless", "旅人", "Traveler", "信使", "Courier"),
		("homing", "寻踪者", "Tracker", "猎影", "Shadow"),
		("execute", "丧钟", "Death Knell", "裁决", "Verdict"),
		("voidclip", "回声", "Echo", "无尽曲", "Endless Song"),
		("thunder", "惊雷", "Thunder", "咆哮", "Roar"),
		("quiver", "归雁", "Wild Goose", "归途", "Homecoming"),
		("steadydraw", "静弦", "Still String", "凝望", "Vigil"),
		("butcher", "解骨师", "Carver", "白刃", "Pale Edge"),
		("smash", "破晓", "Daybreak", "碎岩者", "Stonebreaker"),
		("riposte", "逆鳞", "Defiance", "复仇者", "Avenger"),
		("artisan", "匠心", "Craft", "铸梦人", "Dreamsmith"),
		("masterkey", "密钥", "Key", "开路人", "Pathfinder"),
		("skyfire", "天火", "Skyfire", "流星", "Meteor"),
		("nofuel", "盗火者", "Fire Thief", "火种", "Spark"),
		("eternal", "长明灯", "Everlight", "不熄焰", "Undying Flame"),
		("anywhere", "流火", "Wildfire", "游牧人", "Nomad"),
		("daylight", "白昼", "Daylight", "曙光", "First Light"),
		("beast", "逐狼者", "Wolfbane", "威仪", "Majesty"),
		("sight", "鹰眼", "Hawkeye", "瞭望者", "Lookout"),
		("everburn", "心火", "Heartfire", "红莲", "Red Lotus"),
		("warmfield", "暖流", "Warm Current", "春汛", "Spring Tide"),
		("ward", "守夜人", "Nightwatch", "庇护所", "Haven"),
		("revive", "新生", "Rebirth", "回春", "Renewal"),
		("endless", "涌泉", "Wellspring", "甘露", "Nectar"),
		("phoenix", "不死鸟", "Phoenix", "还魂曲", "Requiem"),
		("afterglow", "余晖", "Afterglow", "晨星", "Morning Star"),
		("Chest", "守望者", "Sentinel", "披风", "Mantle"),
		("Hands", "巧手", "Artisan", "铁拳", "Iron Fist"),
		("Feet", "足迹", "Footprints", "追风者", "Windrunner"),
		("Legs", "远征者", "Explorer", "跋涉者", "Trekker"),
		("Head", "王冠", "Crown", "先知", "Seer"),
		("Neck", "围猎者", "Huntsman", "低语", "Whisper"),
		("Face", "面纱", "Veil", "无面者", "Faceless One"),
		("Accessory", "护符", "Charm", "遗物", "Keepsake")
	};

	internal static int Claim(ItemRoll roll, string region, uint model, uint seed, HashSet<int> taken)
	{
		const int preferred = 12 * 2;
		int variants = Places.Length * 2;
		int start = (int)(model % Places.Length) * 2;
		int effects = roll.x?.Count ?? 0;
		int count = System.Math.Max(1, effects + (region == null ? 0 : 1));
		int[] titles = new int[count];
		for (int i = 0; i < count; i++)
		{
			string key = i == effects ? region : roll.x[i];
			int title = System.Array.FindIndex(Titles, t => t.Id == key);
			titles[i] = title >= 0 ? title : (int)(seed % Titles.Length);
		}
		// Exhaust the model's own dozen places before looking further afield.
		int first = (int)(seed % (preferred * count));
		for (int cycle = 0; ; cycle++)
		{
			for (int j = 0; j < variants * count; j++)
			{
				int pick = j < preferred * count ? (first + j) % (preferred * count) : j;
				int title = titles[pick % count];
				int index = (cycle * Titles.Length + title) * variants + (start + pick / count) % variants;
				if (taken.Add(index)) return index;
			}
		}
	}

	internal static string Get(int index, bool zh)
	{
		if (index < 0)
		{
			var pair = Names[~index % EditionSize];
			int edition = ~index / EditionSize;
			string titleName = zh ? pair.Zh : pair.En;
			return edition == 0 ? titleName : titleName + " " + (edition + 1);
		}
		var place = Places[index / 2 % Places.Length];
		var title = Titles[index / (2 * Places.Length) % Titles.Length];
		bool alt = index % 2 != 0;
		string name = zh ? place.Zh + (alt ? title.AltZh : title.Zh)
			: place.En + " " + (alt ? title.AltEn : title.En);
		int cycle = index / (2 * Places.Length * Titles.Length);
		return cycle == 0 ? name : name + " " + (cycle + 1);
	}
}
