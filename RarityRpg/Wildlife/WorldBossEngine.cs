using RarityRework.Enums;
using RarityRpg.Core;
using RarityRpg.Quests;

namespace RarityRpg.Wildlife;

public sealed class WorldBossTimer
{
    public int DeadMask { get; set; }
    public int Kills { get; set; }
    public double LastKillHours { get; set; }
    public double RespawnHours { get; set; }
    public float RageSeconds { get; set; }
    public string[] Guids { get; set; } = new string[2];
    public float[] Health { get; set; } = new[] { 1f, 1f };
    public bool Alive(int index) => (DeadMask & (1 << index)) == 0;
}

public readonly record struct BossSite(string Scene, float[] Anchor, Species[] Species)
{
    public bool Available => !string.IsNullOrEmpty(Scene);
}

public static class WorldBossEngine
{
    public static BossSite Site(WorldBossDef def, bool dlc, bool cougar)
    {
        bool relocate = def.Dlc && !dlc;
        bool substitute = (!dlc || !cougar) && def.Species.Contains("Cougar");
        var species = substitute ? def.FallbackSpecies : def.Species;
        return new(relocate ? def.FallbackScene : def.Scene, relocate ? def.FallbackAnchor : def.Anchor,
            species.Select(Enum.Parse<Species>).ToArray());
    }

    public static WorldBossTimer Timer(RpgSave s, WorldBossDef def, double hours, int days)
    {
        if (!s.WorldBossTimers.TryGetValue(def.Id, out var state)) s.WorldBossTimers[def.Id] = state = new();
        if (state.RespawnHours <= 0) return state;
        state.RespawnHours = Math.Min(state.RespawnHours, state.LastKillHours + 24 * Math.Clamp(days, 1, 30));
        if (hours >= state.RespawnHours)
        {
            state.RespawnHours = 0;
            state.DeadMask = 0;
            Array.Fill(state.Health, 1f);
            Array.Clear(state.Guids);
        }
        return state;
    }

    public static bool Kill(RpgSave s, WorldBossDef def, int index, double hours, int days, bool enabled, Random random)
    {
        if (!enabled || index < 0 || index >= def.Species.Count) return false;
        var state = Timer(s, def, hours, days);
        if (!state.Alive(index)) return false;
        state.DeadMask |= 1 << index;
        state.Guids[index] = null;
        state.Health[index] = 0;
        if (def.Twin && state.DeadMask != 3)
        {
            state.RageSeconds = 15;
            return false;
        }
        state.RageSeconds = 0;
        state.Kills++;
        state.LastKillHours = hours;
        state.RespawnHours = hours + 24 * Math.Clamp(days, 1, 30);
        bool high = s.Rules.StartsInfected;
        foreach (var tier in Drops(def, high, random)) QuestRewards.Queue(s, tier, random);
        var loot = def.Materials.ToDictionary(p => Enum.Parse<MaterialId>(p.Key), p => p.Value);
        if (!high && def.Id == "wb_canyon_cougar") loot.Remove(MaterialId.UnformedCore);
        new MaterialBank(s).Grant(loot, Rarities.Mythic);
        return true;
    }

    public static Rarities[] Drops(WorldBossDef def, bool high, Random random)
    {
        var min = Enum.Parse<Rarities>(def.MinDropTier);
        var max = Enum.Parse<Rarities>(def.MaxDropTier);
        var result = new Rarities[def.GearCount];
        for (int i = 0; i < result.Length; ++i)
            result[i] = def.Twin && min == Rarities.Legendary && max == Rarities.Mythic
                ? (i == 0 ? min : max) : (Rarities)random.Next((int)min, (int)max + 1);
        if (high && random.NextDouble() < def.UnknownUpgradeChanceHigh) result[^1] = Rarities.Unknown;
        return result;
    }

    public static Mutation Mutation(WorldBossDef def, int index, Species species, bool high)
    {
        Trait traits = Trait.None;
        foreach (var name in def.Twin ? def.Affixes.Skip(index).Take(1) : def.Affixes)
            traits |= name switch
            {
                "Frenzied" => Trait.Frenzy, "Venomous" => Trait.Venom, "FrostArmor" => Trait.FrostArmor,
                "AuroraLeech" => Trait.AuroraDrain, _ => Trait.None
            };
        if (!high && def.Id == "wb_dam_wolf") traits &= ~Trait.Venom;
        if (!high && def.Id == "wb_airfield_timberwolf") traits &= ~Trait.AuroraDrain;
        Element element = def.Id switch
        {
            "wb_lake_rabbit" or "wb_coastal_wolf" => Element.Verdant,
            "wb_summit_bear" => Element.Ember,
            "wb_twin_bears" => index == 0 ? Element.Ember : Element.Frost,
            "wb_cannery_moose" or "wb_twin_moose" => Element.Frost,
            _ => Element.Mithril
        };
        return new(species, Rarities.Unknown, element, traits);
    }
}

public enum RabbitMove { Normal, Return, Pause, Recover }
public sealed class RabbitTerritory
{
    private float sprint, pause, outside;
    public static bool CanPickup(WorldBossDef boss, bool dead) => boss?.ImmuneStonePickup != true || dead;
    public const float StoneStun = 2;
    public RabbitMove Step(float distance, float moved, bool fleeing, float dt, float leash)
    {
        if (distance > leash)
        {
            sprint = pause = 0;
            outside += dt;
            return outside >= 3 || distance > leash + 15 ? RabbitMove.Recover : RabbitMove.Return;
        }
        outside = 0;
        if (pause > 0)
        {
            pause = Math.Max(0, pause - dt);
            return pause > 0 ? RabbitMove.Pause : RabbitMove.Normal;
        }
        if (!fleeing) { sprint = 0; return RabbitMove.Normal; }
        sprint += moved;
        if (sprint < 15) return RabbitMove.Normal;
        sprint = 0;
        pause = 2.5f;
        return RabbitMove.Pause;
    }
}
