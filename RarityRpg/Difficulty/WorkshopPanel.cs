using Il2Cpp;
using RarityRework.Enums;
using RarityRpg.Blueprints;
using RarityRpg.Core;
using RarityRpg.Elements;
using RarityRpg.Toxin;
using UnityEngine;

namespace RarityRpg.Difficulty;

internal static partial class RpgPanel
{
    private enum Tab { Materials, Kitchen, Forge, Gear, Journal, Bosses }
    private static Tab tab;
    private static int recipeIndex, foodIndex, gearIndex, first, second;
    private static string message;
    private static float refreshAt;
    private static Station station;
    private static bool fire;
    private static readonly List<GearItem> foods = new(), equipment = new();

    private static void RefreshWorkshop(RpgSave s)
    {
        refreshAt = Time.unscaledTime + 1;
        station = Workshop.Location();
        BlueprintBook.Reveal(s, station);
        fire = ToxinRuntime.NearFire();
        foods.Clear();
        foods.AddRange(Workshop.Foods());
        equipment.Clear();
        equipment.AddRange(Workshop.InventoryItems().Where(g =>
            GearBridge.Saved(g)?.Product is > Product.None and < Product.Meal));
        foodIndex = Math.Min(foodIndex, foods.Count);
        gearIndex = Math.Clamp(gearIndex, 0, Math.Max(0, equipment.Count - 1));
    }

    private static void WorkshopPanel(RpgSave s, float x, float y)
    {
        for (int i = 0; i < 6; ++i)
        {
            var title = (Tab)i switch
            {
                Tab.Materials => T("材料血清", "Serum"), Tab.Kitchen => T("烹饪", "Cooking"),
                Tab.Forge => T("工坊研读", "Workshop"), Tab.Gear => T("装备鉴定", "Gear"),
                Tab.Journal => T("任务日志", "Journal"), _ => T("世界首领", "Bosses")
            };
            if (GUI.Button(new Rect(x + 110 * i, y, 107, 38), title, button))
            {
                tab = (Tab)i;
                message = "";
                if (tab == Tab.Journal) OpenJournal(s);
                else if (tab < Tab.Journal) RefreshWorkshop(s);
            }
            if (i == (int)tab) Fill(new Rect(x + 110 * i, y + 38, 107, 3), Purple);
        }
        switch (tab)
        {
            case Tab.Materials: Supplies(s, x, y); break;
            case Tab.Kitchen: Kitchen(s, x, y); break;
            case Tab.Forge: ForgePage(s, x, y); break;
            case Tab.Gear: GearPage(s, x, y); break;
            case Tab.Journal: Journal(s, x, y); break;
            case Tab.Bosses: Bosses(s, x, y); break;
        }
        if (tab is > Tab.Materials and < Tab.Journal) GUI.Label(new Rect(x, y + 382, 660, 54), message, label);
        if (Click(x, y + 440, 660, DifficultyName(s.Rules.Id, Zh) + T("   ·   关闭  F8", "   ·   Close  F8"))) Close();
    }

    private static void Cycle(float x, float y, string title, ref int index, int count)
    {
        GUI.Label(new Rect(x + 60, y, 540, 50), title, heading);
        int step = Click(x, y, 56, "◀") ? -1 : Click(x + 604, y, 56, "▶") ? 1 : 0;
        if (step == 0) return;
        index = (index + count + step) % count;
        message = "";
    }

    private static void Kitchen(RpgSave s, float x, float y)
    {
        GUI.Label(new Rect(x, y + 47, 660, 43), fire ? T("火源已点燃 · 选一种食材，再选 1 至 2 份元素", "Fire lit · Choose a base and one or two elements")
            : T("请靠近燃烧的营火或灶台（3 米内）", "Move within 3 m of a lit fire or stove"), label);
        var baseItem = foodIndex == 0 ? null : foods[foodIndex - 1];
        string title = baseItem == null ? T("净水 0.25 L", "Potable water 0.25 L") : baseItem.DisplayName;
        Cycle(x, y + 94, title, ref foodIndex, foods.Count + 1);
        string Ingredient(int i) => NameOf((MaterialId)i) + $" ×{RpgSaveStore.Materials.Count((MaterialId)i)}";
        if (Click(x, y + 150, 326, "① " + Ingredient(first))) first = (first + 1) % 4;
        if (Click(x + 334, y + 150, 326, "② " + (second == 0 ? T("不加", "None") : Ingredient(second - 1))))
            second = (second + 1) % 5;
        if (Click(x, y + 205, 660, T("烹制元素抗毒汤", "Cook elemental broth")))
        {
            bool ok = Workshop.Cook(s, baseItem, (MaterialId)first, second == 0 ? null : (MaterialId)(second - 1));
            message = ok ? T("抗毒汤已放入背包，食用时生效。", "Broth added to inventory. Eat to suppress toxin.")
                : T("制作失败。请检查火源、食材和元素数量。", "Check the fire, base and element quantities.");
            foodIndex = 0;
            RefreshWorkshop(s);
        }
        GUI.Label(new Rect(x, y + 255, 660, 64), T("携带已鉴定的提纯壶：消耗 1 份生肉和 0.25 L 雪水或净水。先用雪水。",
            "Carry an identified kettle. Uses one raw meat and 0.25 L of unsafe or potable water, unsafe first."), label);
        if (Click(x, y + 326, 660, T("提纯解毒药剂 · 降毒 25，暂停 12 小时", "Purify antidote · −25 toxin, pause 12h")))
        {
            message = Workshop.Purify(s) ? T("药剂已放入背包。", "Antidote added to inventory.")
                : T("需要火源、已鉴定的提纯壶、生肉和水。", "Requires fire, identified kettle, raw meat and water.");
            RefreshWorkshop(s);
        }
    }

    private static string Riddle(Product p, bool clues) => p switch
    {
        Product.ResonanceBow => clues ? T("熔核熊心与炫彩狼牙，在弦上共振。", "A molten heart and prism fangs ring on a string.")
            : T("巨兽的心跳藏在弦上。", "A giant heart beats on a string."),
        Product.WinterCoat => clues ? T("缝合变异重皮与极光狼皮。", "Stitch heavy hide to aurora pelt.")
            : T("以暴风雪作衬里。", "Lined with a blizzard."),
        Product.Compass => clues ? T("荧光鹿角在霜核旁指向北方。", "Luminous antlers point north beside a frost core.")
            : T("谁能为极光指路？", "What guides the aurora?"),
        _ => clues ? T("生机腺体在焰晶上沸腾。", "A vital gland boils over ember crystals.")
            : T("在火上把毒变成药。", "Turn poison to medicine over flame.")
    };

    private static string Explain(CraftIssue issue) => issue switch
    {
        CraftIssue.Locked => T("配方尚未解锁。", "Recipe locked."),
        CraftIssue.Station => T("请靠近工作台或锻造炉（3 米内）。", "Move within 3 m of a workbench or forge."),
        CraftIssue.Aurora => T("需要夜晚且极光已激活。", "Requires an active aurora at night."),
        CraftIssue.Power => T("极光已出现，请等待工作台或锻造炉通电。", "Aurora present. Wait for power at the workbench or forge."),
        CraftIssue.Materials => T("材料不足。", "Not enough materials."),
        CraftIssue.Inventory => T("无法放入背包。", "Could not add item to inventory."),
        _ => T("已满足制作条件。", "Ready to craft.")
    };

    private static void ForgePage(RpgSave s, float x, float y)
    {
        var b = BlueprintBook.All[recipeIndex];
        bool unlocked = s.UnlockedBlueprints.Contains(b.Id);
        bool hidden = b.Hidden && !unlocked;
        string name = hidden ? $"???  ▒Ψ·{recipeIndex + 1:00}·Σ▒" : b.Hidden
            ? ItemText.Rainbow("??? " + ItemText.Name(b.Product), true)
            : ItemText.Tier(b.Tier) + " · " + ItemText.Name(b.Product);
        Cycle(x, y + 52, name, ref recipeIndex, BlueprintBook.All.Length);
        var bank = RpgSaveStore.Materials;
        bool clues = s.UnlockedBlueprints.Contains(BlueprintBook.Cipher);
        GUI.Label(new Rect(x, y + 104, 660, 62), hidden ? Riddle(b.Product, clues) : ItemText.Effect(b.Product), label);
        if (hidden)
        {
            GUI.Label(new Rect(x, y + 169, 660, 75), T("未定型核心 + 秘金碎屑 + ???\n集齐材料或在极光夜靠近通电工作台，配方即显形。",
                "Unformed core + mithril + ???\nGather the ingredients or find a powered station on an aurora night."), label);
        }
        else
        {
            int row = 0;
            void Part(string text, int have, int need)
            {
                GUI.Label(new Rect(x + row % 2 * 330, y + 166 + row / 2 * 39, 325, 39),
                    $"{text}  {have}/{need}", label);
                row++;
            }
            foreach (var (id, amount) in b.Cost(s.Rules)) Part(NameOf(id), bank.Count(id), amount);
            if (b.Native != null) Part(b.Product switch
            {
                Product.Boots => T("风干鹿皮", "Cured deer hide"), Product.Charm => T("金属废料", "Scrap metal"),
                _ => T("风干枫树苗", "Cured maple sapling")
            }, Workshop.NativeCount(b), b.NativeCount(s.Rules));
        }
        string status = !unlocked && b.Discovery is { } id0 ? T("首次获得即可解锁：", "Collect to unlock: ") + NameOf(id0)
            : Explain(BlueprintBook.Check(s, b, station, Workshop.NativeCount(b)));
        GUI.Label(new Rect(x, y + 244, 660, 48), status, label);
        if (!unlocked && b.Tier == Rarities.Legendary)
        {
            if (Click(x, y + 298, 660, T("研读 1 张残页（普通优先）", "Study one page (plain first)")))
                message = BlueprintBook.Study(s, b) ? T("配方已解锁。", "Recipe unlocked.") : T("没有残页。", "No pages.");
        }
        else if (hidden && !clues)
        {
            if (Click(x, y + 298, 660, T("研读 1 张加密残页", "Decipher one encrypted page")))
                message = BlueprintBook.Decipher(s) ? T("已揭示全部线索。", "All clues revealed.") : T("没有加密残页。", "No encrypted pages.");
        }
        else if (unlocked && Click(x, y + 298, 660, T("制作", "Craft")))
        {
            var issue = Workshop.Craft(s, b);
            message = issue == CraftIssue.None ? T("已存入背包。破格装备请前往装备页鉴定。", "Added to inventory. Identify relics in Gear.") : Explain(issue);
            RefreshWorkshop(s);
        }
        GUI.Label(new Rect(x, y + 348, 660, 34), $"{recipeIndex + 1}/{BlueprintBook.All.Length}    " +
            T($"蓝图残页 {bank.Count(MaterialId.RecipePage)} · 加密残页 {bank.Count(MaterialId.EncryptedPage)}",
              $"Pages {bank.Count(MaterialId.RecipePage)} · Encrypted {bank.Count(MaterialId.EncryptedPage)}"), label);
    }

    private static void GearPage(RpgSave s, float x, float y)
    {
        if (equipment.Count == 0)
        {
            GUI.Label(new Rect(x, y + 120, 660, 110), T("还没有工坊装备。先在工坊选取蓝图。", "No crafted gear yet. Choose a blueprint in Workshop."), heading);
            return;
        }
        var gear = equipment[gearIndex];
        if (gear == null || GearBridge.Saved(gear) is not { } item) return;
        string title = ItemText.Name(item);
        Cycle(x, y + 60, item.Artifact ? ItemText.Rainbow(title, true) : title, ref gearIndex, equipment.Count);
        bool equipped = gear.m_ClothingItem != null ? gear.m_ClothingItem.IsWearing()
            : gear == GearBridge.Held() || item.Product == Product.Kettle;
        string state = item.Unidentified ? T("未鉴定", "Unidentified") : gear.IsWornOut() ? T("已损坏", "Ruined")
            : equipped ? T("已激活", "Active") : T("装配后生效", "Equip to activate");
        GUI.Label(new Rect(x, y + 124, 660, 48), $"{gearIndex + 1}/{equipment.Count}   {ItemText.Tier(item.Tier)}    {state}", heading);
        GUI.Label(new Rect(x, y + 186, 660, 117), ItemText.Info(item), label);
        if (item.Unidentified && Click(x, y + 320, 660, T("鉴定", "Identify")))
            message = Workshop.Identify(s, gear) ? T("鉴定成功，已揭示装备特效。", "Identified. Effects revealed.") :
                T("请确认造物仍在背包。", "Relic must be in your inventory.");
    }
}
