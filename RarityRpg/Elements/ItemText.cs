using Il2Cpp;
using RarityRework.Enums;
using RarityRpg.Core;
using RarityRpg.Blueprints;
using RarityRpg.Difficulty;

namespace RarityRpg.Elements;

internal static class ItemText
{
    internal static string Name(Product p) => p switch
    {
        Product.Boots => T("荧光鹿筋轻靴", "Luminous deerskin boots"),
        Product.Charm => T("翠灵抗毒护符", "Verdant charm"),
        Product.Cloak => T("极光狼皮斗篷", "Aurora wolf cloak"),
        Product.CompositeBow => T("熔核复合猎弓", "Molten composite bow"),
        Product.Gauntlets => T("霜纹重甲手套", "Frostbone gauntlets"),
        Product.ResonanceBow => T("共振猎弓", "Resonance bow"),
        Product.WinterCoat => T("噬寒行者大衣", "Frostwalker coat"),
        Product.Compass => T("异常感知罗盘", "Anomaly compass"),
        Product.Kettle => T("元素提纯壶", "Elemental kettle"),
        Product.Meal => T("元素抗毒汤", "Elemental broth"),
        Product.Elixir => T("高纯度解毒药剂", "Purified antidote"),
        Product.Hatchet => T("探险手斧", "Expedition hatchet"),
        Product.Knife => T("探险猎刀", "Expedition knife"),
        Product.Firestriker => T("旧箱里的打火器", "Hardcase firestriker"),
        _ => ""
    };

    internal static string Name(ItemExtension item) => item.Unidentified
        ? T("未鉴定的 ??? 造物", "Unidentified ??? Relic") : (item.Artifact ? "??? " : "") + Name(item.Product);

    internal static string Tier(Rarities tier) => tier switch
    {
        Rarities.Common => T("普通", "Common"), Rarities.Uncommon => T("优秀", "Uncommon"),
        Rarities.Rare => T("精良", "Rare"), Rarities.Epic => T("史诗", "Epic"),
        Rarities.Legendary => T("传说", "Legendary"), Rarities.Mythic => T("神话", "Mythic"),
        _ => "???"
    };

    internal static string Effect(Product p) => p switch
    {
        Product.Boots => T("冲刺消耗 -20%，潜行脚步 -35%，防风 +0.5°C", "Sprint cost −20%, crouched noise −35%, wind +0.5°C"),
        Product.Charm => T("毒素自然增速 -20%，食物降毒 +15%", "Toxin growth −20%, food suppression +15%"),
        Product.Cloak => T("防风 +4°C，夜间 +3°C，护甲 +10%，磨损减半，威慑狼群", "Wind +4°C, night +3°C, armor +10%, half wear, deters wolves"),
        Product.CompositeBow => T("拉弓速度 +30%，变异弱点伤害 +35%", "Draw speed +30%, mutant weak points +35%"),
        Product.Gauntlets => T("护甲 +25%，搏斗进度 +30%，免疫冻伤风险", "Armor +25%, struggle +30%, prevents frostbite"),
        Product.ResonanceBow => T("弱点引爆 15% 最大生命，猎杀变异降毒 10，箭损 -80%", "Weak points +15% max HP, mutant kill −10 toxin, arrow wear −80%"),
        Product.WinterCoat => T("越冷越暖，暴风雪保暖防风翻倍。免死回复 30% 生命并降毒 30，冷却 7 天",
            "Colder air adds warmth. Blizzard doubles warmth and wind. Fatal hit: 30% HP, −30 toxin, 7d cooldown"),
        Product.Compass => T("标记 80 米内变异动物和史诗以上战利品", "Marks mutants and Epic or better loot within 80 m"),
        Product.Kettle => T("携带时在火旁提纯生肉与水。降毒 25，暂停 12 小时", "Refine raw meat and water by a fire: −25 toxin, pause 12h"),
        _ => ""
    };

    internal static string Info(ItemExtension item)
    {
        if (item.Unidentified) return T("表面有细小的刻痕。打开背包，仔细检查这件物品。", "Fine marks run across the surface. Examine it in your pack.");
        string text = Effect(item.Product);
        if (item.Product == Product.WinterCoat && RpgSaveStore.Active is { } s)
        {
            double left = s.ArtifactCooldowns.GetValueOrDefault(EquipmentRules.Shield) - s.LastHours;
            text += left > 0 ? T($" · 冷却 {left:F1} 小时", $" · {left:F1}h left") : T(" · 就绪", " · Ready");
        }
        foreach (var affix in item.Affixes)
            text += affix switch
            {
                "zephyr" => T(" · 疾风：冲刺消耗 -25%", " · Zephyr: sprint cost −25%"),
                "bastion" => T(" · 壁垒：护甲 +15%", " · Bastion: armor +15%"),
                "hearth" => T(" · 炉心：保暖 +5°C", " · Hearth: warmth +5°C"),
                _ => ""
            };
        return text;
    }

    private static string ElementName(Element e)
    {
        string hex = e switch { Element.Ember => "FF8048", Element.Verdant => "55DF94", Element.Frost => "83CEFF", _ => "FFD15A" };
        return $"[{hex}]{NameOf((MaterialId)((int)e - 1))}[-]";
    }

    internal static string Details(ItemExtension item, bool edible)
    {
        if (item.Unidentified) return Rainbow(Name(item)) + "\n" + Info(item);
        string text = item.Product == Product.None ? "" : (item.Artifact ? Rainbow(Name(item)) : Name(item)) + " · " + Tier(item.Tier) + "\n";
        if (item.Element != Element.None) text += ElementName(item.Element) + T($" 纯度 {item.Purity}/5", $" purity {item.Purity}/5");
        if (item.Secondary != Element.None) text += " + " + ElementName(item.Secondary);
        if (item.Mithril) text += " + " + ElementName(Element.Mithril);
        if (edible && RpgSaveStore.Active is { } s)
        {
            var dose = ElementRules.Suppression(item.Purity, s.WearingCharm, item.Product == Product.Elixir);
            text += s.DifficultyId == DifficultyId.Casual && item.Product != Product.Elixir ? T(" · 彻底清毒", " · Full cure") :
                s.DifficultyId == DifficultyId.Standard && item.Product == Product.None ? T(" · 搭配元素烹饪后降毒", " · Cook with an element to suppress toxin") :
                T($" · 降毒 {dose.Points:0.##}，暂停 {dose.Hours:0.#} 小时", $" · −{dose.Points:0.##} toxin, pause {dose.Hours:0.#}h");
        }
        if (item.Active && !edible) text += "\n" + Info(item);
        return text;
    }

    internal static string Rainbow(string name, bool gui = false)
    {
        if (Settings.Instance.immersive) return name;
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            Color c = Color.HSVToRGB((Time.unscaledTime * .25f + .055f * i) % 1, .58f, 1);
            string hex = $"{(byte)(c.r * 255):X2}{(byte)(c.g * 255):X2}{(byte)(c.b * 255):X2}";
            text.Append(gui ? $"<color=#{hex}>{name[i]}</color>" : $"[{hex}]{name[i]}[-]");
        }
        return text.ToString();
    }

    private static ItemDescriptionPage page;
    private static ItemExtension current;
    private static string previousName, previousDescription, rawName;
    private static float next;
    internal static void Track(ItemDescriptionPage target, ItemExtension item)
    {
        if (target == null || target.m_ItemNameLabel == null || target.m_ItemDescLabel == null) return;
        if (item?.Element > Element.None) target.m_ItemDescLabel.supportEncoding = true;
        if (item?.Artifact != true || Settings.Instance.immersive) { if (page == target) Reset(); return; }
        page = target;
        current = item;
        rawName = target.m_ItemNameLabel.text;
        target.m_ItemNameLabel.supportEncoding = true;
        previousName = previousDescription = null;
        next = 0;
        Animate();
    }

    internal static void Reset() { page = null; current = null; }

    internal static void Animate()
    {
        if (page == null || Time.unscaledTime < next || !page.gameObject.activeInHierarchy) return;
        next = Time.unscaledTime + .10f;
        var name = page.m_ItemNameLabel;
        var desc = page.m_ItemDescLabel;
        if (name == null || desc == null || previousName != null && name.text != previousName) { Reset(); return; }
        string title = Name(current);
        string glow = Rainbow(title);
        string tail = rawName?.StartsWith(title) == true ? rawName[title.Length..] : "";
        name.text = previousName = glow + tail;
        string original = desc.text;
        if (original == null || !original.Contains('\n')) return;
        if (previousDescription == null) previousDescription = original.Split('\n')[0];
        if (previousDescription.Length > 0 && original.StartsWith(previousDescription))
        {
            int end = previousDescription.LastIndexOf("[-]", StringComparison.Ordinal);
            if (end < 0) return;
            previousDescription = glow + previousDescription[(end + 3)..];
            desc.text = previousDescription + original[original.IndexOf('\n')..];
        }
    }
}
