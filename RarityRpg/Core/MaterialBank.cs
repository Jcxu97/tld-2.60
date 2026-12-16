using RarityRework.Enums;
using RarityRpg.Blueprints;

namespace RarityRpg.Core;

public sealed record CarcassMaterials(Dictionary<MaterialId, int> Items, Rarities Tier);

internal interface IMaterialBag
{
    Dictionary<MaterialId, int> Counts { get; }
    Dictionary<MaterialId, Dictionary<Rarities, int>> Grades { get; }
    void Deliver();
    bool Spend(IReadOnlyDictionary<MaterialId, int> cost, Func<bool> consumeNative);
}

public sealed class MaterialBank
{
    private readonly RpgSave save;
    public MaterialBank(RpgSave save) => this.save = save;
    public int Count(MaterialId id) => save.MaterialInventory.GetValueOrDefault(id);

    public void Grant(IReadOnlyDictionary<MaterialId, int> loot, Rarities tier = Rarities.Common)
    {
        foreach (var (id, count) in loot)
        {
            if (count <= 0) continue;
            save.Undelivered[id] = checked(save.Undelivered.GetValueOrDefault(id) + count);
            if (tier > Rarities.Common && (save.Bag != null || id <= MaterialId.Mithril))
            {
                if (!save.UndeliveredGrades.TryGetValue(id, out var grades)) save.UndeliveredGrades[id] = grades = new();
                grades[tier] = grades.GetValueOrDefault(tier) + count;
            }
            save.Bag?.Deliver();
            BlueprintBook.Discover(save, id);
            RpgEvents.Granted(save, id, count);
        }
        if (save.DifficultyId.HasValue) BlueprintBook.Reveal(save, default);
    }

    // Ungraded units from older saves count as common. Spend the highest grade first.
    public Rarities Grade(MaterialId id) => Count(id) > 0 && save.MaterialGrades.TryGetValue(id, out var grades)
        ? grades.Keys.DefaultIfEmpty(Rarities.Common).Max() : Rarities.Common;

    public bool CanSpend(IReadOnlyDictionary<MaterialId, int> cost) =>
        cost.Count > 0 && cost.All(e => e.Value > 0 && Count(e.Key) >= e.Value);

    public bool TrySpend(IReadOnlyDictionary<MaterialId, int> cost, Func<bool> consumeNative = null)
    {
        if (save.Bag != null) return save.Bag.Spend(cost, consumeNative);
        if (!CanSpend(cost) || consumeNative?.Invoke() == false) return false;
        foreach (var (id, quantity) in cost)
        {
            int left = quantity;
            if (save.MaterialGrades.TryGetValue(id, out var grades))
            {
                while (left > 0 && grades.Count > 0)
                {
                    var tier = grades.Keys.Max();
                    int n = Math.Min(left, grades[tier]);
                    left -= n;
                    if ((grades[tier] -= n) == 0) grades.Remove(tier);
                }
                if (grades.Count == 0) save.MaterialGrades.Remove(id);
            }
            if ((save.MaterialInventory[id] -= quantity) == 0) save.MaterialInventory.Remove(id);
        }
        return true;
    }
}
