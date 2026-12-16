using RarityRpg.Core;
using RarityRpg.Elements;
using RarityRpg.Difficulty;

namespace RarityRpg.Toxin;

public enum Severity { Latent, Eroding, Critical, Fatal }
public readonly record struct Effects(double Stamina, double SprintFatigue, double Cooling, double Sway, double SleepHealing, double Movement);

public static class ToxinEngine
{
    public static Severity Phase(double level) => level switch
    {
        >= 100 => Severity.Fatal, >= 75 => Severity.Critical, >= 40 => Severity.Eroding, _ => Severity.Latent
    };

    public static Effects Penalties(double level) => Phase(level) switch
    {
        Severity.Eroding => new(.8, 1.25, 1, 1, 1, 1),
        Severity.Critical or Severity.Fatal => new(.8, 1.25, 1.35, 1.4, .5, .9),
        _ => new(1, 1, 1, 1, 1, 1)
    };

    // The game adds this modifier to the base stamina, including when the modifier is zero.
    public static double SprintModifier(double level, double baseline, double modifier) =>
        (baseline + modifier) * Penalties(level).Stamina - baseline;

    private static double Resistance(RpgSave s) => s.ToxinStage is Infection.Resistant or Infection.Secondary ? .5 : 1;
    public static double Rate(RpgSave s) => s.ToxinStage is Infection.Primary or Infection.Secondary
        ? s.Rules.HourlyRate * Resistance(s) * (s.WearingCharm ? .8 : 1) : 0;

    public static double Remaining(RpgSave s)
    {
        if (s.ToxinLevel >= 100) return 0;
        double rate = Rate(s);
        if (rate == 0) return double.PositiveInfinity;
        return Math.Max(0, s.ToxinPausedUntilHours - s.LastHours) + (100 - s.ToxinLevel) / rate;
    }

    public static void Advance(RpgSave s, double hours)
    {
        if (!s.DifficultyId.HasValue || hours < s.LastHours || s.ToxinLevel >= 100) return;
        double start = s.LastHours;
        s.LastHours = hours;
        if (s.ToxinStage == Infection.Resistant && s.NextRelapseHours > 0 && hours >= s.NextRelapseHours)
        {
            start = Math.Max(start, s.NextRelapseHours);
            s.NextRelapseHours = 0;
            s.ToxinStage = Infection.Secondary;
        }
        double active = Math.Max(0, hours - Math.Max(start, s.ToxinPausedUntilHours));
        Add(s, active * Rate(s));
        if (s.ToxinPausedUntilHours <= hours) s.ToxinPausedUntilHours = 0;
    }

    private static void Add(RpgSave s, double dose)
    {
        double value = s.ToxinLevel + dose;
        // Repeated fractional game ticks should hit exact stage boundaries at 40, 75 and 100.
        s.ToxinLevel = value >= 100 - 1e-9 ? 100 : Math.Abs(value - 75) < 1e-9 ? 75
            : Math.Abs(value - 40) < 1e-9 ? 40 : value;
    }

    public static void Hit(RpgSave s, bool venom)
    {
        if (s.ToxinStage == Infection.Healthy) s.ToxinStage = Infection.Primary;
        // The two low difficulties have no natural growth. A normal bite gives a mild infection.
        Add(s, ((s.Rules.StartsInfected ? 0 : 5) + (venom ? 15 : 0)) * Resistance(s));
    }

    public static bool Consume(RpgSave s, bool herbalTea, int purity)
    {
        if (s.ToxinLevel >= 100 || (!herbalTea && purity <= 0) || s.DifficultyId == DifficultyId.Standard) return false;
        if (s.DifficultyId == DifficultyId.Casual)
        {
            if (s.ToxinLevel == 0) return false;
            Clear(s, Infection.Healthy);
        }
        else
        {
            return Suppress(s, ElementRules.Suppression(purity, s.WearingCharm));
        }
        return true;
    }

    internal static bool Suppress(RpgSave s, Dose dose)
    {
        if (s.ToxinLevel >= 100 || s.ToxinLevel == 0 && Rate(s) == 0) return false;
        s.ToxinLevel = Math.Max(0, s.ToxinLevel - dose.Points);
        s.ToxinPausedUntilHours = Math.Max(s.ToxinPausedUntilHours, s.LastHours + dose.Hours);
        if (s.ToxinLevel < 40) s.NextCoughHours = 0;
        RpgEvents.Suppressed(s);
        return true;
    }

    public static Dictionary<MaterialId, int> Recipe(RpgSave s, MaterialId choice)
    {
        if (s.DifficultyId == DifficultyId.Casual || !s.DifficultyId.HasValue) return new();
        if (s.DifficultyId == DifficultyId.Standard)
            return choice is MaterialId.Ember or MaterialId.Verdant or MaterialId.Frost or MaterialId.Mithril
                ? new() { [choice] = 1 } : new();
        var recipe = new Dictionary<MaterialId, int>
        {
            [MaterialId.Ember] = 1, [MaterialId.Verdant] = 1, [MaterialId.Frost] = 1
        };
        if (s.ToxinStage == Infection.Secondary) recipe[MaterialId.Mithril] = 1;
        return recipe;
    }

    public static bool Brew(RpgSave s, MaterialId choice, bool nearFire, Func<bool> useWater)
    {
        if (!nearFire || s.ToxinLevel >= 100 || (s.ToxinLevel <= 0 && Rate(s) == 0)) return false;
        if (!new MaterialBank(s).TrySpend(Recipe(s, choice), useWater)) return false;
        if (s.DifficultyId == DifficultyId.Abyss && s.ToxinStage == Infection.Primary)
            s.NextRelapseHours = s.LastHours + 15 * 24;
        Clear(s, s.Rules.StartsInfected ? Infection.Resistant : Infection.Healthy);
        return true;
    }

    private static void Clear(RpgSave s, Infection stage)
    {
        s.ToxinLevel = s.ToxinPausedUntilHours = s.NextCoughHours = 0;
        s.ToxinStage = stage;
        RpgEvents.Cured(s);
    }

    public static bool CoughDue(RpgSave s, Random random)
    {
        if (s.ToxinLevel < 40 || s.ToxinLevel >= 100)
        {
            s.NextCoughHours = 0;
            return false;
        }
        if (s.NextCoughHours > s.LastHours) return false;
        bool due = s.NextCoughHours > 0;
        s.NextCoughHours = s.LastHours + (20 + random.NextDouble() * 20) / 60;
        return due;
    }
}
