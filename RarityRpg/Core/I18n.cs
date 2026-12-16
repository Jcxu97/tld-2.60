using RarityRpg.Difficulty;
using RarityRpg.Toxin;

namespace RarityRpg.Core;

internal static class I18n
{
    private static readonly string[] NamesZh =
    {
        "焰晶", "翠灵", "霜核", "秘金碎屑", "灵韵绒毛", "荧光鹿角", "生机腺体", "炫彩狼牙",
        "狂怒筋腱", "极光狼皮", "熔核熊心", "霜纹巨骨", "变异重皮", "未定型核心", "加密蓝图残页", "蓝图残页"
    };
    private static readonly string[] NamesEn =
    {
        "Ember crystal", "Verdant spirit", "Frost core", "Mithril shard", "Spirit fur", "Luminous antler",
        "Vital gland", "Prism fang", "Fury tendon", "Aurora pelt", "Molten heart", "Frost bone",
        "Mutant heavy hide", "Unformed core", "Encrypted page", "Recipe page"
    };
    private static long nextCheck;
    private static bool chinese;
    internal static bool Zh
    {
        get
        {
            if (Environment.TickCount64 >= nextCheck)
            {
                string lang = PlayerPrefs.GetString("Language", "");
                chinese = lang.Length == 0 ? System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh"
                    : lang.Contains("Chinese", StringComparison.OrdinalIgnoreCase);
                nextCheck = Environment.TickCount64 + 1000;
            }
            return chinese;
        }
    }

    internal static string T(string zh, string en) => Zh ? zh : en;
    internal static string NameOf(MaterialId id) => NameOf(id, Zh);
    internal static string NameOf(MaterialId id, bool zh) => (zh ? NamesZh : NamesEn)[(int)id];
    internal static string DifficultyName(DifficultyId id, bool zh) => id switch
    {
        DifficultyId.Casual => zh ? "休闲探索" : "Casual",
        DifficultyId.Standard => zh ? "标准生存" : "Standard",
        DifficultyId.Blight => zh ? "寒毒劫难" : "Blight",
        _ => zh ? "深渊灾变" : "Abyss"
    };

    internal static string Guide(int days) => T(
        $"风雪里混着极光残留的寒毒，你醒来时肺部已经开始发冷。毒素将在 {days} 天内彻底侵蚀你的身体。活下去只有两条路，要么在搜刮与狩猎中找到带元素的食物拖延时间，要么迎战那些头部发光的变异野兽，凑齐三种元素核心熬出解毒血清。极光升起时，小心那些浑身流光的怪物，也别放过它们身上的秘密。",
        $"The aurora left frostblight in the snow. You wake with a chill deep in your lungs. In {days} days the toxin will consume you. Scavenge or hunt for elemental food to buy time, or face the beasts with glowing heads. Gather all three elemental cores and brew a serum. When the aurora rises, beware the creatures that shimmer in every colour. Their secrets may keep you alive.");

    internal static string Status(RpgSave s)
    {
        string phase = ToxinEngine.Phase(s.ToxinLevel) switch
        {
            Severity.Fatal => T("毒发", "Fatal"), Severity.Critical => T("危重期", "Critical"),
            Severity.Eroding => T("侵蚀期", "Eroding"),
            _ => s.ToxinLevel == 0 && ToxinEngine.Rate(s) == 0 ? T("健康", "Healthy") : T("潜伏期", "Latent")
        };
        string type = s.ToxinStage switch
        {
            Infection.Resistant => T("抗毒体质", "Resistant"),
            Infection.Secondary => T("二阶寒毒", "Frostblight II"),
            _ => T("寒毒", "Frostblight")
        };
        double remaining = ToxinEngine.Remaining(s);
        string time = double.IsInfinity(remaining) ? T("无自然增长", "No natural growth")
            : T($"预计剩余 {Duration(remaining)}", $"Time left: {Duration(remaining)}");
        if (s.NextRelapseHours > 0) time = T($"距复发 {Duration(s.NextRelapseHours - s.LastHours)}", $"Relapse in {Duration(s.NextRelapseHours - s.LastHours)}");
        if (s.ToxinPausedUntilHours > s.LastHours) time += T("（压制中）", " (suppressed)");
        return $"{type}  {s.ToxinLevel:0.0} / 100   {phase}   {time}";
    }

    private static string Duration(double hours)
    {
        int h = (int)Math.Ceiling(hours - 1e-8);
        return T($"{h / 24} 天 {h % 24} 小时", $"{h / 24}d {h % 24}h");
    }
}
