using RarityRpg.Core;

namespace RarityRpg.Blueprints;

public static class EquipmentRules
{
    public const string Shield = "WinterCoat";
    public static float Sprint(bool boots, bool zephyr) => (boots ? .8f : 1) * (zephyr ? .75f : 1);
    public static float Noise(bool boots, bool crouched) => boots && crouched ? .65f : 1;
    public static float Struggle(bool gloves) => gloves ? 1.3f : 1;
    public static bool AllowFrostbite(bool gloves, float damage) => !gloves || damage <= 0;
    public static float WolfFlee(bool cloak) => cloak ? 5 : 0;
    public static float Protection(bool cloak, bool gloves, bool bastion) =>
        (cloak ? .10f : 0) + (gloves ? .25f : 0) + (bastion ? .15f : 0);
    public static float Wear(Product id) => id == Product.Cloak ? .5f : 1;
    public static float Draw(Product id) => id == Product.CompositeBow ? 1.3f : 1;
    public static float ArrowWear(Product id) => id == Product.ResonanceBow ? .2f : 1;
    public static float Crit(Product id, float scaled, float maximum) => id switch
    {
        Product.CompositeBow => scaled * 1.35f,
        Product.ResonanceBow => scaled + maximum * .15f,
        _ => scaled
    };

    public static void OnKill(RpgSave s, Product id)
    {
        if (id == Product.ResonanceBow) s.ToxinLevel = Math.Max(0, s.ToxinLevel - 10);
    }

    public static float Warmth(Product id, float baseline, bool night, float celsius, bool blizzard) => id switch
    {
        Product.Cloak when night => baseline + 3,
        Product.WinterCoat => (baseline + Math.Max(0, -celsius) * .2f) * (blizzard ? 2 : 1),
        _ => baseline
    };

    public static float Wind(Product id, float baseline, bool blizzard) => id switch
    {
        Product.Boots => baseline + .5f, Product.Cloak => baseline + 4,
        Product.WinterCoat when blizzard => baseline * 2, _ => baseline
    };

    public static bool TryShield(RpgSave s, bool coat, double now, float maximum, out float restore)
    {
        restore = 0;
        if (!coat || maximum <= 0 || s.ArtifactCooldowns.GetValueOrDefault(Shield) > now) return false;
        s.ArtifactCooldowns[Shield] = now + 7 * 24;
        s.ToxinLevel = Math.Max(0, s.ToxinLevel - 30);
        restore = maximum * .3f;
        return true;
    }

    public static bool Detect(float distanceSquared, bool mutant, RarityRework.Enums.Rarities tier) =>
        distanceSquared <= 80 * 80 && (mutant || tier >= RarityRework.Enums.Rarities.Epic);
}
