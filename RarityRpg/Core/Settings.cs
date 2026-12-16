using LocalizationUtilities;
using ModSettings;
using RarityRpg.Difficulty;
using System.Text.Json;

namespace RarityRpg.Core;

internal sealed class Settings : JsonModSettings
{
    internal static readonly Settings Instance = new();

    [Section("RPG_SecCore")]
    [Name("RPG_Default", Localize = true)]
    [Description("RPG_DefaultHint")]
    [Choice(new[] { "RPG_Casual", "RPG_Standard", "RPG_Blight", "RPG_Abyss" }, Localize = true)]
    public int preset = (int)DifficultyId.Standard;

    [Name("RPG_Immersion", Localize = true)]
    public bool immersive = true;

    [Section("RPG_SecBossMaster")]
    [Name("RPG_EnableSoloBoss", Localize = true)]
    public bool enableSoloBosses = true;

    [Name("RPG_EnableTwinBoss", Localize = true)]
    public bool enableTwinBosses = true;

    [Section("RPG_SecSoloBoss")]
    [Name("RPG_wb_lake_rabbit_on", Localize = true)] public bool wbLakeRabbit = true;
    [Name("RPG_wb_lake_rabbit_days", Localize = true)] [Slider(1, 30)] public int wbLakeRabbitDays = 8;

    [Name("RPG_wb_dam_wolf_on", Localize = true)] public bool wbDamWolf = true;
    [Name("RPG_wb_dam_wolf_days", Localize = true)] [Slider(1, 30)] public int wbDamWolfDays = 10;

    [Name("RPG_wb_coastal_wolf_on", Localize = true)] public bool wbCoastalWolf = true;
    [Name("RPG_wb_coastal_wolf_days", Localize = true)] [Slider(1, 30)] public int wbCoastalWolfDays = 10;

    [Name("RPG_wb_summit_bear_on", Localize = true)] public bool wbSummitBear = true;
    [Name("RPG_wb_summit_bear_days", Localize = true)] [Slider(1, 30)] public int wbSummitBearDays = 12;

    [Name("RPG_wb_cannery_moose_on", Localize = true)] public bool wbCanneryMoose = true;
    [Name("RPG_wb_cannery_moose_days", Localize = true)] [Slider(1, 30)] public int wbCanneryMooseDays = 12;

    [Name("RPG_wb_canyon_cougar_on", Localize = true)] public bool wbCanyonCougar = true;
    [Name("RPG_wb_canyon_cougar_days", Localize = true)] [Slider(1, 30)] public int wbCanyonCougarDays = 14;

    [Name("RPG_wb_airfield_timberwolf_on", Localize = true)] public bool wbAirfieldTimberwolf = true;
    [Name("RPG_wb_airfield_timberwolf_days", Localize = true)] [Slider(1, 30)] public int wbAirfieldTimberwolfDays = 15;

    [Section("RPG_SecTwinBoss")]
    [Name("RPG_wb_twin_wolves_on", Localize = true)] public bool wbTwinWolves = true;
    [Name("RPG_wb_twin_wolves_days", Localize = true)] [Slider(1, 30)] public int wbTwinWolvesDays = 12;

    [Name("RPG_wb_twin_moose_on", Localize = true)] public bool wbTwinMoose = true;
    [Name("RPG_wb_twin_moose_days", Localize = true)] [Slider(1, 30)] public int wbTwinMooseDays = 14;

    [Name("RPG_wb_twin_bears_on", Localize = true)] public bool wbTwinBears = true;
    [Name("RPG_wb_twin_bears_days", Localize = true)] [Slider(1, 30)] public int wbTwinBearsDays = 14;

    [Name("RPG_wb_twin_cougars_on", Localize = true)] public bool wbTwinCougars = true;
    [Name("RPG_wb_twin_cougars_days", Localize = true)] [Slider(1, 30)] public int wbTwinCougarsDays = 16;

    internal bool IsBossEnabled(string id, bool twin)
    {
        if (twin && !enableTwinBosses) return false;
        if (!twin && !enableSoloBosses) return false;
        return id switch
        {
            "wb_lake_rabbit" => wbLakeRabbit,
            "wb_dam_wolf" => wbDamWolf,
            "wb_coastal_wolf" => wbCoastalWolf,
            "wb_summit_bear" => wbSummitBear,
            "wb_cannery_moose" => wbCanneryMoose,
            "wb_canyon_cougar" => wbCanyonCougar,
            "wb_airfield_timberwolf" => wbAirfieldTimberwolf,
            "wb_twin_wolves" => wbTwinWolves,
            "wb_twin_moose" => wbTwinMoose,
            "wb_twin_bears" => wbTwinBears,
            "wb_twin_cougars" => wbTwinCougars,
            _ => true
        };
    }

    internal int RespawnDays(string id, int fallback) => Math.Clamp(id switch
    {
        "wb_lake_rabbit" => wbLakeRabbitDays,
        "wb_dam_wolf" => wbDamWolfDays,
        "wb_coastal_wolf" => wbCoastalWolfDays,
        "wb_summit_bear" => wbSummitBearDays,
        "wb_cannery_moose" => wbCanneryMooseDays,
        "wb_canyon_cougar" => wbCanyonCougarDays,
        "wb_airfield_timberwolf" => wbAirfieldTimberwolfDays,
        "wb_twin_wolves" => wbTwinWolvesDays,
        "wb_twin_moose" => wbTwinMooseDays,
        "wb_twin_bears" => wbTwinBearsDays,
        "wb_twin_cougars" => wbTwinCougarsDays,
        _ => fallback
    }, 1, 30);

    internal static void Register()
    {
        var map = new Dictionary<string, Dictionary<string, string>>();
        void Add(string key, string zh, string en) => map[key] = new()
        {
            ["Simplified Chinese"] = zh, ["Traditional Chinese"] = zh, ["English"] = en
        };
        Add("RPG_SecCore", "基础设置", "Core Settings");
        Add("RPG_Default", "新档预选难度", "New save preset");
        Add("RPG_DefaultHint", "只影响尚未选择难度的存档。进入游戏确认后锁定。按 F8 打开 RPG 面板。",
            "Applies only to saves without a difficulty. Confirm in game to lock it. Press F8 for the RPG panel.");
        foreach (var rule in DifficultyCatalog.All)
            Add("RPG_" + rule.Id, DifficultyName(rule.Id, true), DifficultyName(rule.Id, false));
        Add("RPG_Begin", "锁定难度", "Lock difficulty");
        Add("RPG_Next", "下一难度", "Next difficulty");
        Add("RPG_IntroTitleCasual", "霜蚀纪元 · 休闲探索  ·  1/4", "Frostblight Era · Casual  ·  1/4");
        Add("RPG_IntroCasual", "\n\n发光的动物很少见。染上寒毒后，喝一杯草药茶就能痊愈。", "\n\nGlowing animals are rare. A cup of herbal tea will cure frostblight.");
        Add("RPG_IntroTitleStandard", "霜蚀纪元 · 标准生存  ·  2/4", "Frostblight Era · Standard  ·  2/4");
        Add("RPG_IntroStandard", "\n\n醒来时你还很健康。若受伤感染，用任意一种元素和净水熬制血清。", "\n\nYou start healthy. If infected, boil any one element with potable water to make serum.");
        Add("RPG_IntroTitleBlight", "霜蚀纪元 · 寒毒劫难  ·  3/4", "Frostblight Era · Blight  ·  3/4");
        Add("RPG_IntroBlight", "\n\n你咳出了冰碴。你还有十天时间找到焰晶、翠灵和霜核，熬出血清。", "\n\nYou cough up ice. You have ten days to find ember, verdant and frost and brew the serum.");
        Add("RPG_IntroTitleAbyss", "霜蚀纪元 · 深渊灾变  ·  4/4", "Frostblight Era · Abyss  ·  4/4");
        Add("RPG_IntroAbyss", "\n\n寒毒已经入肺。你只剩七天。即使痊愈，十五天后还会复发。", "\n\nThe cold is in your lungs. You have seven days. Even if cured, you will relapse fifteen days later.");

        Add("RPG_Immersion", "沉浸模式（隐藏首领血条与常驻寒毒条）", "Immersive mode (hide boss bars and frostblight HUD)");
        Add("RPG_SecBossMaster", "世界首领总开关", "World Boss Master");
        Add("RPG_EnableSoloBoss", "启用单体世界首领（7 位）", "Enable Solo World Bosses (7)");
        Add("RPG_EnableTwinBoss", "启用双子同场首领（4 组）", "Enable Twin World Bosses (4 pairs)");

        Add("RPG_SecSoloBoss", "单体世界首领（独立开关与重生天数）", "Solo World Bosses (Toggle & Respawn Days)");
        Add("RPG_SecTwinBoss", "双子世界首领（独立开关与重生天数）", "Twin World Bosses (Toggle & Respawn Days)");

        void AddBoss(string id, string zh, string en)
        {
            Add($"RPG_{id}_on", $"启用：{zh}", $"Enable: {en}");
            Add($"RPG_{id}_days", $"{zh} 重生天数", $"{en} Respawn Days");
        }

        AddBoss("wb_lake_rabbit", "湖畔翠影兔王（神秘湖）", "Emerald Rabbit King (Mystery Lake)");
        AddBoss("wb_dam_wolf", "大坝裂电狼王（大坝）", "Dam Arc-Fang Alpha (Carter Dam)");
        AddBoss("wb_coastal_wolf", "孤岛幽影头狼（沿海）", "Jackrabbit Phantom Wolf (Coastal)");
        AddBoss("wb_summit_bear", "雪山坠星巨熊（林狼雪岭）", "Starfall Summit Bear (Timberwolf Mtn)");
        AddBoss("wb_cannery_moose", "荒湾噬冰驼鹿（荒凉水湾）", "Frost-Eater Moose (Bleak Inlet)");
        AddBoss("wb_canyon_cougar", "幽谷噬光美洲狮（灰烬峡谷）", "Lumen-Stalker Cougar (Ash Canyon)");
        AddBoss("wb_airfield_timberwolf", "跑道畸变霸主·森林狼王（机场）", "Runway Timberwolf Overlord (Airfield)");
        AddBoss("wb_twin_wolves", "黑岩双狼（黑岩监狱）", "Blackrock Twin Hounds (Blackrock)");
        AddBoss("wb_twin_moose", "沼泽双鹿（孤寂沼地）", "Muskeg Twin Moose (Forlorn Muskeg)");
        AddBoss("wb_twin_bears", "山谷双熊（宜人山谷）", "Valley Twin Bears (Pleasant Valley)");
        AddBoss("wb_twin_cougars", "断绝双豹（破碎山道）", "Sundered Twin Cougars (Sundered Pass)");

        LocalizationManager.LoadJsonLocalization(JsonSerializer.Serialize(map));
        Instance.AddToModSettings("Rarity RPG");
    }
}
