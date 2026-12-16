using RarityRework.Enums;
using RarityRpg.Core;
using RarityRpg.Difficulty;

namespace RarityRpg.Wildlife;

public enum Species { Rabbit, Stag, Wolf, Bear, Moose, Timberwolf, Cougar }
[Flags] public enum Trait { None = 0, Frenzy = 1, Venom = 2, FrostArmor = 4, AuroraDrain = 8 }
public enum Zone { Torso, Head, Other }

public sealed record Mutation(Species Species, Rarities Tier, Element Element, Trait Traits)
{
    public bool Has(Trait trait) => (Traits & trait) != 0;
    public bool Elite => Tier >= Rarities.Epic;
    public bool Boss => Tier == Rarities.Unknown;
    public int Rank => (int)Tier - (int)Rarities.Uncommon;
    public double Perception => 1.30 + .06 * Rank;
    public double Speed => Has(Trait.Frenzy) ? 1.25 : 1;
    public double Health(DifficultyRules rules) => rules.Health * (1 + Rank * .10);
    public double Damage(DifficultyRules rules) => rules.Damage * (1 + Rank * .05);
    public double Regeneration(bool aurora, double maxHp, double seconds) =>
        Has(Trait.AuroraDrain) && aurora ? maxHp * .01 * seconds : 0;

    public double DamageTaken(Zone zone, bool fire)
    {
        double scale = zone switch
        {
            Zone.Head => 2.5,
            Zone.Torso => 1 - (.30 + .04 * Rank) - (Has(Trait.FrostArmor) ? .2 : 0),
            _ => 1
        };
        return fire && Has(Trait.FrostArmor) ? scale * 1.5 : scale;
    }

    public bool CanRepel(bool signal, bool ember, Rarities tier) => !Elite || signal || ember || tier >= Rarities.Epic;
}

public static class MutationRules
{
    public static bool ShouldSpawn(DifficultyRules rules, bool auroraNight, double roll)
        => roll < rules.SpawnChance(auroraNight);

    public static Rarities Tier(bool auroraNight, double roll) => roll switch
    {
        < .06 when auroraNight => Rarities.Unknown,
        < .10 => Rarities.Mythic, < .22 => Rarities.Legendary, < .40 => Rarities.Epic,
        < .65 => Rarities.Rare, _ => Rarities.Uncommon
    };

    public static Mutation Roll(Species species, DifficultyRules rules, bool auroraNight, Random random)
    {
        if (!ShouldSpawn(rules, auroraNight, random.NextDouble()))
            return new(species, Rarities.Common, Element.None, Trait.None);
        var tier = Tier(auroraNight, random.NextDouble());
        var element = tier == Rarities.Unknown ? Element.Mithril :
            species is Species.Rabbit or Species.Stag ? Element.Verdant :
            random.Next(2) == 0 ? Element.Ember : Element.Frost;
        var traits = Trait.None;
        if (tier >= Rarities.Epic)
        {
            int first = random.Next(4);
            traits = (Trait)(1 << first);
            if (rules.BossTraits == 2 && tier == Rarities.Unknown)
                traits |= (Trait)(1 << ((first + random.Next(1, 4)) % 4));
        }
        return new(species, tier, element, traits);
    }

    public static double StunSeconds(Zone zone, double roll) => zone == Zone.Head && roll < .4 ? 1.5 : 0;
}
