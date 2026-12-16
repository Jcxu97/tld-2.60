using RarityRework.Enums;
using RarityRpg.Core;
using RarityRpg.Difficulty;
using static RarityRpg.Core.MaterialId;

namespace RarityRpg.Wildlife;

public static class LootTable
{
    private static readonly MaterialId[] Grazers = { SpiritFur, LuminousAntler, VitalGland };
    private static readonly MaterialId[] Wolves = { PrismFang, FuryTendon, AuroraPelt };
    private static readonly MaterialId[] Giants = { MoltenHeart, FrostBone, HeavyHide };
    private static readonly MaterialId[] Bosses = { UnformedCore, Mithril, EncryptedPage };
    private static readonly MaterialId[] Elements = { Ember, Verdant, Frost };

    public static Dictionary<MaterialId, int> Roll(Mutation m, DifficultyRules rules, Random random, double bonus = 0)
    {
        var items = new Dictionary<MaterialId, int>();
        if (m.Tier < Rarities.Uncommon) return items;
        var table = m.Boss ? Bosses : m.Species switch
        {
            Species.Rabbit or Species.Stag => Grazers, Species.Wolf => Wolves, _ => Giants
        };
        double weight = (1 + .20 * m.Rank) * rules.RareDrops * (1 + bonus);
        int quantity = (int)weight + (random.NextDouble() < weight % 1 ? 1 : 0);
        items[table[0]] = quantity;
        if (m.Boss || random.NextDouble() < .45 * weight) items[table[1]] = quantity;
        if (random.NextDouble() < .20 * weight) items[table[2]] = 1;
        if (m.Boss)
        {
            int omit = random.Next(3);
            for (int i = 0; i < 3; ++i)
                if (i != omit) items[Elements[i]] = quantity;
        }
        else
        {
            items[m.Element switch
            {
                Element.Ember => Ember, Element.Verdant => Verdant, Element.Frost => Frost,
                _ => throw new ArgumentException("Missing wildlife element")
            }] = quantity;
        }
        if (m.Elite && !m.Boss && random.NextDouble() < .15 * weight) items[RecipePage] = 1;
        return items;
    }
}
