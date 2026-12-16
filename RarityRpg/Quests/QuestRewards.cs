using RarityRework.Enums;
using RarityRpg.Blueprints;
using RarityRpg.Core;
using static RarityRpg.Core.MaterialId;
using static RarityRework.Enums.Rarities;

namespace RarityRpg.Quests;

public static class QuestRewards
{
    private static readonly Product[] Equipment = { Product.Boots, Product.Charm, Product.Cloak, Product.CompositeBow, Product.Gauntlets };
    private static readonly Product[] Relics = { Product.ResonanceBow, Product.WinterCoat, Product.Compass, Product.Kettle };
    private static readonly string[] Affixes = { "zephyr", "bastion", "hearth" };

    public static void Deliver(RpgSave save, Func<ItemExtension, bool> receive)
    {
        for (int i = 0; i < save.PendingGear.Count;)
        {
            if (receive(save.PendingGear[i])) save.PendingGear.RemoveAt(i);
            else i++;
        }
    }

    // Keep the rolled item in the slot until the native inventory accepts it.
    public static void Queue(RpgSave save, Rarities tier, Random random, Product product = Product.None)
    {
        var pool = tier == Unknown ? Relics : Equipment;
        if (product == Product.None) product = pool[random.Next(pool.Length)];
        var element = (Element)random.Next(1, 4);
        save.PendingGear.Add(new(tier, element, Math.Min(5, (int)tier), tier == Unknown,
            new[] { Affixes[random.Next(Affixes.Length)] }) { Product = product, Reward = true });
    }

    internal static void Grant(RpgSave s, QuestDef quest, Random random)
    {
        Dictionary<MaterialId, int> materials = new();
        void Tool(Rarities min) => Queue(s, (Rarities)random.Next((int)min, (int)Mythic + 1), random,
            random.Next(2) == 0 ? Product.Knife : Product.Hatchet);
        switch (quest.Id)
        {
            case "main_ch1_warning": materials[Verdant] = 1; break;
            case "main_ch2_dam": materials[Ember] = materials[Frost] = 1; break;
            case "main_ch3_coastal": materials[RecipePage] = 1; break;
            case "main_ch4_signal": case "dlc_act1_drift": materials[Frost] = 2; break;
            case "main_ch5_summit": materials[UnformedCore] = materials[Mithril] = 1; break;
            case "main_ch6_forge":
                BlueprintBook.Unlock(s, BlueprintBook.Cipher);
                materials[EncryptedPage] = 1;
                break;
            case "main_ch7_airfield": materials[EncryptedPage] = 1; materials[Frost] = 2; break;
            case "main_ch8_king":
                foreach (var b in BlueprintBook.All.Where(b => b.Hidden)) BlueprintBook.Unlock(s, b.Id);
                break;
            case "main_ch9_finale": s.PermanentDropBonus = .15; break;
            case "dlc_act2_contamination": materials[Mithril] = 2; materials[EncryptedPage] = 1; break;
            case "dlc_act3_pass":
                Queue(s, Mythic, random);
                materials[UnformedCore] = 1;
                s.PermanentColdBonus = 2;
                break;
            case "side_lighthouse": materials[Frost] = 2; materials[RecipePage] = 1; break;
            case "side_goldmine": materials[Mithril] = 2; Tool(Epic); break;
            case "side_railroad": BlueprintBook.Discover(s, LuminousAntler); materials[Verdant] = 2; break;
            case "side_swift_shadow": materials[VitalGland] = 2; break;
            case "side_fearless_fire": materials[AuroraPelt] = materials[PrismFang] = 2; break;
            case "side_crimson_beast": materials[MoltenHeart] = materials[EncryptedPage] = 1; break;
            case "side_night_sweeper": materials[EncryptedPage] = 2; materials[Mithril] = 1; break;
            case "side_herbal_pot": materials[Ember] = materials[Verdant] = materials[Frost] = 2; break;
            case "side_cold_smith": s.ForgingBlessings++; materials[RecipePage] = 1; break;
            case "side_element_collector": s.PermanentPromotionBonus = .01; break;
            case "side_unsigned_coords":
                Queue(s, (Rarities)random.Next((int)Epic, (int)Mythic + 1), random);
                materials[Mithril] = 1;
                break;
            case "side_aurora_echo": materials[UnformedCore] = 1; break;
            case "egg_sardines": materials[Verdant] = 2; break;
            case "egg_channel_404": materials[EncryptedPage] = 1; break;
            case "egg_ice_angler": materials[Frost] = 2; Tool(Rare); break;
            case "egg_hardcase": Queue(s, Epic, random, Product.Firestriker); s.ForgingBlessings++; break;
            default: throw new ArgumentException(quest.Id);
        }
        if (materials.Count != 0) new MaterialBank(s).Grant(materials, Legendary);
    }
}
