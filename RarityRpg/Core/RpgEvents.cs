using RarityRpg.Wildlife;

namespace RarityRpg.Core;

public readonly record struct Hunt(Mutation Target, bool Arrow, Product Equipment, bool Weakpoint, bool Signal = false);
public readonly record struct Creation(string Guid, ItemExtension Item, string BlueprintId);

public static class RpgEvents
{
    public static event Action<RpgSave, Hunt> OnMutantKilled, OnWeakpointCrit;
    public static event Action<RpgSave, Creation> OnElementMealCooked, OnBlueprintCrafted, OnArtifactIdentified;
    public static event Action<RpgSave> OnToxinSuppressed, OnToxinCured;
    public static event Action<RpgSave, string> OnBlueprintUnlocked;
    public static event Action<RpgSave, MaterialId, int> OnMaterialGranted;

    internal static void Killed(RpgSave s, Hunt e) => OnMutantKilled?.Invoke(s, e);
    internal static void Crit(RpgSave s, Hunt e) => OnWeakpointCrit?.Invoke(s, e);
    internal static void Cooked(RpgSave s, Creation e) => OnElementMealCooked?.Invoke(s, e);
    internal static void Crafted(RpgSave s, Creation e) => OnBlueprintCrafted?.Invoke(s, e);
    internal static void Identified(RpgSave s, Creation e) => OnArtifactIdentified?.Invoke(s, e);
    internal static void Suppressed(RpgSave s) => OnToxinSuppressed?.Invoke(s);
    internal static void Cured(RpgSave s) => OnToxinCured?.Invoke(s);
    internal static void Unlocked(RpgSave s, string id) => OnBlueprintUnlocked?.Invoke(s, id);
    internal static void Granted(RpgSave s, MaterialId id, int amount) => OnMaterialGranted?.Invoke(s, id, amount);
}
