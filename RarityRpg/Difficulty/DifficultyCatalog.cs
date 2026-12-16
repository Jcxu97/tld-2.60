namespace RarityRpg.Difficulty;

public enum DifficultyId { Casual, Standard, Blight, Abyss }

public sealed record DifficultyRules(
    DifficultyId Id, int DeadlineDays, double MutationChance, double Health, double Damage,
    decimal BlueprintCost, double RareDrops, double PromotionChance, bool AuroraForge, int BossTraits)
{
    public bool StartsInfected => DeadlineDays > 0;
    public double HourlyRate => StartsInfected ? 100d / (24 * DeadlineDays) : 0;
    public double SpawnChance(bool auroraNight) => MutationChance * (auroraNight ? 2 : 1);
    public int Ingredients(int count) => count >= 0 ? checked((int)Math.Ceiling(count * BlueprintCost))
        : throw new ArgumentOutOfRangeException(nameof(count));
    public bool CanForgeArtifact(bool auroraNight, bool powered) => !AuroraForge || (auroraNight && powered);
}

public static class DifficultyCatalog
{
    public static readonly IReadOnlyList<DifficultyRules> All = Array.AsReadOnly(new DifficultyRules[]
    {
        new(DifficultyId.Casual,    0, .06, 1.3, 1.2,  .70m, 1.0, .02, false, 1),
        new(DifficultyId.Standard,  0, .12, 1.8, 1.4, 1.00m, 1.0, .03, false, 1),
        new(DifficultyId.Blight,   10, .20, 2.5, 1.8, 1.25m, 1.4, .05, true,  1),
        new(DifficultyId.Abyss,     7, .30, 3.5, 2.2, 1.50m, 1.8, .08, true,  2)
    });

    public static DifficultyRules Get(DifficultyId id) => All[(int)id];
}
