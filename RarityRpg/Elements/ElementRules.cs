using RarityRework.Enums;
using RarityRpg.Core;
using RarityRpg.Difficulty;
using RarityRpg.Toxin;

namespace RarityRpg.Elements;

public readonly record struct Dose(double Points, double Hours);

public static class ElementRules
{
    public static ItemExtension Roll(Rarities tier, string name, double chance, double affinity, double bonus, int variant)
    {
        double probability = tier switch
        {
            Rarities.Uncommon => .35, Rarities.Rare => .6, >= Rarities.Epic => 1, _ => 0
        };
        if (chance >= probability) return new(tier, Element.None, 0, false, Array.Empty<string>());
        int purity = tier switch
        {
            Rarities.Uncommon => 1 + variant % 2, Rarities.Rare => 2 + variant % 2,
            Rarities.Epic => 4, Rarities.Legendary => 4 + variant % 2, _ => 5
        };
        bool Has(string text) => name.Contains(text, StringComparison.OrdinalIgnoreCase);
        var preferred = Has("RoseHip") || Has("Reishi") || Has("Birch") || Has("Herb") || Has("Plant")
            ? Element.Verdant : Has("Can") || Has("Tin") || Has("Armor") || Has("Coat") ? Element.Frost :
            Has("Cooked") || Has("Coffee") || Has("Tea") || Has("Bow") ? Element.Ember : Element.None;
        Element element = preferred != Element.None && affinity < .75 ? preferred : (Element)(1 + variant % 3);
        return new(tier, element, purity, false, Array.Empty<string>())
        {
            Mithril = tier == Rarities.Legendary && bonus < .05 || tier == Rarities.Mythic && bonus < .10
        };
    }

    public static Dose Suppression(int purity, bool charm, bool elixir = false)
    {
        if (elixir) return new(25, 12);
        int rank = Math.Clamp(purity, 1, 5) - 1;
        return new((8 + 3 * rank) * (charm ? 1.15 : 1), 6 + rank * 1.5);
    }

    public static bool Cook(RpgSave s, bool fire, ItemExtension food, MaterialId first, MaterialId? second,
        Func<ItemExtension, string> produce)
    {
        if (!fire || first is < MaterialId.Ember or > MaterialId.Mithril ||
            second is < MaterialId.Ember or > MaterialId.Mithril || food?.Product > Product.None) return false;
        var bank = new MaterialBank(s);
        Dictionary<MaterialId, int> cost = new() { [first] = 1 };
        if (second is { } other) cost[other] = cost.GetValueOrDefault(other) + 1;
        var tier = cost.Keys.Select(bank.Grade).Append(food?.Tier ?? Rarities.Common).Max();
        int purity = Math.Clamp(Math.Max(food?.Purity ?? 0, (int)tier) + (second.HasValue ? 1 : 0), 1, 5);
        var meal = new ItemExtension(tier, (Element)(first + 1), purity, false, Array.Empty<string>())
        {
            Product = Product.Meal, Secondary = second is { } id ? (Element)(id + 1) : Element.None
        };
        string guid = null;
        if (!bank.TrySpend(cost, () => !string.IsNullOrEmpty(guid = produce(meal)))) return false;
        return Finish(s, guid, meal);
    }

    public static bool Purify(RpgSave s, bool fire, bool kettle, bool rawMeat, bool water, Func<ItemExtension, string> produce)
    {
        if (!fire || !kettle || !rawMeat || !water) return false;
        var elixir = new ItemExtension(Rarities.Legendary, Element.Verdant, 5, false, Array.Empty<string>()) { Product = Product.Elixir };
        return Finish(s, produce(elixir), elixir);
    }

    private static bool Finish(RpgSave s, string guid, ItemExtension item)
    {
        if (string.IsNullOrEmpty(guid)) return false;
        s.ItemExtensions[guid] = item;
        RpgEvents.Cooked(s, new(guid, item, item.Product.ToString()));
        return true;
    }

    public static bool Eat(RpgSave s, ItemExtension item, bool tea)
    {
        if (item?.Product is Product.Elixir or Product.Meal)
        {
            if (item.Product == Product.Meal && s.DifficultyId == DifficultyId.Casual)
                return ToxinEngine.Consume(s, false, item.Purity);
            return ToxinEngine.Suppress(s, Suppression(item.Purity, s.WearingCharm, item.Product == Product.Elixir));
        }
        return ToxinEngine.Consume(s, tea, item?.Element > Element.None ? item.Purity : 0);
    }
}
