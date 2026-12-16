using RarityRework.Enums;
using RarityRpg.Core;
using RarityRpg.Wildlife;

namespace RarityRpg.Quests;

public sealed class QuestProgress
{
    public HashSet<string> CheckedIn { get; set; } = new();
    public HashSet<string> Completed { get; set; } = new();
    public Dictionary<string, double> Counts { get; set; } = new();
    public HashSet<string> Forged { get; set; } = new();
    public HashSet<string> Identified { get; set; } = new();
    public HashSet<Element> Meals { get; set; } = new();
    public int EncryptedPages { get; set; }
    public int Night { get; set; } = -1;
    public bool Cured { get; set; }
    public bool MedicalRecordRead { get; set; }
}

public readonly record struct Field(string Scene, float X, float Y, float Z, bool Indoor = false,
    bool Aurora = false, bool Fog = false, bool Blizzard = false, bool Fire = false, bool Hole = false,
    int Night = 0, bool CarryingRelic = false)
{
    public bool Near(float[] point) => point.Length == 3 &&
        (X - point[0]) * (X - point[0]) + (Z - point[2]) * (Z - point[2]) +
        (Y - point[1]) * (Y - point[1]) <= 25 * 25;
}

public sealed class QuestEngine : IDisposable
{
    private readonly RpgSave save;
    private readonly QuestProgress progress;
    private readonly M5CatalogData data;
    private readonly Random random;
    private readonly Queue<double> toggles = new();
    private Field field;
    public bool Dlc { get; private set; }
    public event Action<QuestDef> Completed;
    public IEnumerable<QuestDef> All => data.MainQuests.Cast<QuestDef>()
        .Concat(Dlc ? data.DlcQuests : Enumerable.Empty<DlcQuestDef>()).Concat(data.SideQuests).Concat(data.EasterEggs);
    public MainQuestDef Main => data.MainQuests.FirstOrDefault(q => !Done(q));
    public DlcQuestDef Act => Dlc ? data.DlcQuests.FirstOrDefault(q => !Done(q)) : null;
    public bool Done(QuestDef q) => progress.Completed.Contains(q.Id);
    public bool Read(QuestDef q) => save.CollectedNotes.Contains(q.NoteId);
    public bool Available(QuestDef q) => q != null && !Done(q) && (q is SideQuestDef || q == Main || q == Act);
    public bool CanCopy(QuestDef q) => Available(q) && !Read(q) && progress.CheckedIn.Contains(q.Id)
        && (q is not MainQuestDef { Chapter: 9 } || field.CarryingRelic && At(q));
    private bool Started(QuestDef q) => Available(q) && (q is MainQuestDef || Read(q));
    public double Count(string key) => progress.Counts.GetValueOrDefault(key);
    private void Add(string key, double n = 1) => progress.Counts[key] = Count(key) + n;
    public QuestEngine(RpgSave s, bool dlc, Random rng = null)
    {
        save = s;
        progress = s.QuestProgress;
        Dlc = dlc;
        data = ContentCatalog.Load();
        random = rng ?? Random.Shared;
        progress.EncryptedPages = Math.Max(progress.EncryptedPages, s.MaterialInventory.GetValueOrDefault(MaterialId.EncryptedPage));
        progress.Cured |= s.ToxinStage is Infection.Resistant or Infection.Secondary;
        foreach (var (key, item) in s.ItemExtensions)
            if (item.Artifact && !item.Unidentified && progress.Forged.Contains(key)) progress.Identified.Add(key);
        RpgEvents.OnMaterialGranted += Material;
        RpgEvents.OnToxinSuppressed += Suppressed;
        RpgEvents.OnToxinCured += Cured;
        RpgEvents.OnMutantKilled += Hunt;
        RpgEvents.OnWeakpointCrit += Crit;
        RpgEvents.OnElementMealCooked += Cook;
        RpgEvents.OnBlueprintCrafted += Craft;
        RpgEvents.OnArtifactIdentified += Identify;
    }

    public void Dispose()
    {
        RpgEvents.OnMaterialGranted -= Material;
        RpgEvents.OnToxinSuppressed -= Suppressed;
        RpgEvents.OnToxinCured -= Cured;
        RpgEvents.OnMutantKilled -= Hunt;
        RpgEvents.OnWeakpointCrit -= Crit;
        RpgEvents.OnElementMealCooked -= Cook;
        RpgEvents.OnBlueprintCrafted -= Craft;
        RpgEvents.OnArtifactIdentified -= Identify;
    }

    public float[] Anchor(QuestDef q)
    {
        if (q is MainQuestDef { Chapter: 7 } && !Dlc)
            return q.FallbackScenes.Contains(field.Scene) ? q.FallbackAnchor : null;
        if (!q.Scenes.Contains(field.Scene)) return null;
        if (q is MainQuestDef { Chapter: 2 } && field.Scene == "DamRiverTransitionZoneB") return q.FallbackAnchor;
        if (q is MainQuestDef { Chapter: 9 } && field.Scene.StartsWith("Blackrock")) return q.FallbackAnchor;
        if (q is MainQuestDef { Chapter: 6 } && field.Scene == "MarshRegion") return q.FallbackAnchor;
        return q.Anchor;
    }

    public bool At(QuestDef q) => Anchor(q) is { } p && (field.Indoor || field.Near(p));
    public bool Collect(QuestDef q)
    {
        if (!CanCopy(q) || !save.CollectedNotes.Add(q.NoteId)) return false;
        Check(q);
        return true;
    }

    public void Observe(Field current, double elapsedHours, bool dlc)
    {
        Dlc = dlc;
        var old = field;
        field = current;
        if (!field.Aurora) toggles.Clear();
        double hours = old.Scene == field.Scene ? Math.Max(0, elapsedHours) : 0;
        if (progress.Night != field.Night && !progress.Completed.Contains("side_night_sweeper"))
        {
            progress.Night = field.Night;
            progress.Counts["side_night_sweeper"] = 0;
        }
        if (field.Fire && field.Hole && old.Fire && old.Hole && !save.CompletedEggs.Contains("egg_ice_angler"))
        {
            Add("egg_ice_angler", hours);
            if (Count("egg_ice_angler") >= 2) Egg("egg_ice_angler");
        }
        if (field.Scene == "MountainTownRegion" && field.Near(data.EasterEggs.First(q => q.Id == "egg_hardcase").Anchor))
            Egg("egg_hardcase");
        foreach (var q in new QuestDef[] { Main, Act }.Concat(data.SideQuests))
        {
            if (q == null || Done(q)) continue;
            if (At(q) && (q.RequireAction != "artifact_and_checkin" || field.CarryingRelic && progress.Identified.Count > 0))
                progress.CheckedIn.Add(q.Id);
            if (!Started(q)) continue;
            switch (q.RequireAction)
            {
                case "airfield_fog_2h" when field.Scene == "AirfieldRegion" && (field.Fog || field.Aurora) && (old.Fog || old.Aurora):
                case "outdoor_storm_4h" when !field.Indoor && !old.Indoor && (field.Blizzard || field.Aurora) && (old.Blizzard || old.Aurora):
                    Add(q.Id, hours);
                    break;
                case "riddle_3_spots":
                    int i = (int)Count(q.Id);
                    var clue = i switch
                    {
                        0 => (QuestDef)data.MainQuests[0],
                        1 => data.MainQuests[2],
                        _ => data.MainQuests[3]
                    };
                    if (At(clue)) Add(q.Id);
                    break;
                case "fire_in_scene" when field.Fire && q.Scenes.Contains(field.Scene):
                case "aurora_checkin" when field.Aurora && At(q):
                    progress.Counts[q.Id] = 1;
                    break;
            }
            Check(q);
        }
    }

    public void Eat(string name, bool indoors, bool fire)
    {
        if (indoors && fire && name?.Replace("(Clone)", "").Trim() is "GEAR_CannedSardines" or "GEAR_Sardines")
            Egg("egg_sardines");
    }

    public void Toggle(double seconds, bool auroraNight)
    {
        if (!auroraNight) { toggles.Clear(); return; }
        while (toggles.Count > 0 && seconds - toggles.Peek() > 8) toggles.Dequeue();
        toggles.Enqueue(seconds);
        if (toggles.Count >= 3) { Egg("egg_channel_404"); toggles.Clear(); }
    }

    private void Egg(string id)
    {
        if (!save.CompletedEggs.Add(id)) return;
        var egg = data.EasterEggs.First(e => e.Id == id);
        save.CollectedNotes.Add(egg.NoteId);
        Finish(egg);
    }

    private void Material(RpgSave s, MaterialId id, int n)
    {
        if (save != s) return;
        if (id == MaterialId.EncryptedPage) progress.EncryptedPages += n;
        if (id <= MaterialId.Mithril) Suppressed(s);
        Check(Main);
        foreach (var q in data.SideQuests)
            if (q.RequireAction is "hold_all_4_elements" or "hold_mithril_1") Check(q);
    }

    private void Advance(string action)
    {
        var q = Main?.RequireAction == action ? Main : Act?.RequireAction == action ? (QuestDef)Act :
            data.SideQuests.FirstOrDefault(x => x.RequireAction == action);
        if (!Started(q)) return;
        Add(q.Id);
        Check(q);
    }

    private void Suppressed(RpgSave s) { if (save == s) Advance("suppress_or_element"); }
    private void Cured(RpgSave s)
    {
        if (save != s) return;
        progress.Cured = true;
        Advance("cure_or_cook");
    }

    private void Cook(RpgSave s, Creation e)
    {
        if (save != s) return;
        if (!s.Rules.StartsInfected) Advance("cure_or_cook");
        if (e.Item is { Product: Product.Meal, Element: not Element.None } &&
            save.CollectedNotes.Contains("note_side_cook") && progress.Meals.Add(e.Item.Element)) Advance("cook_meals_3");
        if (field.Scene is "TracksRegion" or "MaintenanceShedA") Advance("fire_in_scene");
    }

    private void Craft(RpgSave s, Creation e)
    {
        if (save == s && e.Item.Tier >= Rarities.Rare) Advance("craft_gear_2");
    }

    private void Identify(RpgSave s, Creation e)
    {
        if (save == s && e.Item.Artifact && !e.Item.Unidentified && progress.Forged.Contains(e.Guid))
            progress.Identified.Add(e.Guid);
    }

    private void Crit(RpgSave s, Hunt hit)
    {
        if (save == s && hit.Weakpoint) Advance("crit_5_kill_titan_1");
    }

    private void Hunt(RpgSave s, Hunt hit)
    {
        if (save != s) return;
        var target = hit.Target;
        Advance("kill_mutant_1");
        if (target.Boss) Advance("kill_boss_and_pages");
        if (target.Species is Species.Wolf or Species.Timberwolf)
        {
            if (field.Scene == "MiningRegion") Advance("kill_mutant_wolf_1");
            if (target.Elite && (hit.Signal || hit.Weakpoint)) Advance("kill_elite_wolf_3");
        }
        if (hit.Arrow && target.Species is Species.Stag or Species.Rabbit) Advance("bow_kill_prey_3");
        if (field.Aurora) Advance("aurora_kill_2");
        if (target.Species is Species.Bear or Species.Moose)
        {
            var q = data.SideQuests.First(x => x.RequireAction == "crit_5_kill_titan_1");
            if (Started(q)) { progress.Counts["titan"] = 1; Check(q); }
        }
    }

    public (double value, int goal) Progress(QuestDef q)
    {
        double n = Count(q.Id);
        int Held(MaterialId id) => save.MaterialInventory.GetValueOrDefault(id) > 0 ? 1 : 0;
        return q.RequireAction switch
        {
            "suppress_or_element" => (Math.Max(n, Enumerable.Range(0, 4).Max(i => Held((MaterialId)i))), 1),
            "cure_or_cook" => (progress.Cured ? 1 : n, 1),
            "kill_boss_and_pages" => (Math.Min(1, n) + Math.Min(2, progress.EncryptedPages), 3),
            "artifact_and_checkin" => (progress.Identified.Count > 0 && field.CarryingRelic ? 1 : 0, 1),
            "checkin_only" => (Read(q) ? 1 : 0, 1),
            "hold_mithril_1" => (Held(MaterialId.Mithril), 1),
            "hold_all_4_elements" => (Enumerable.Range(0, 4).Sum(i => Held((MaterialId)i)), 4),
            "crit_5_kill_titan_1" => (Math.Min(5, n) + Count("titan"), 6),
            "airfield_fog_2h" or "aurora_kill_2" or "craft_gear_2" => (n, 2),
            "riddle_3_spots" or "bow_kill_prey_3" or "kill_elite_wolf_3" or "cook_meals_3" => (n, 3),
            "outdoor_storm_4h" => (n, 4),
            _ => (n, 1)
        };
    }

    private void Check(QuestDef q)
    {
        if (!Started(q)) return;
        var (value, goal) = Progress(q);
        if (value < goal) return;
        if (q.RequireAction == "kill_boss_and_pages") save.CollectedNotes.Add(q.NoteId);
        if (Read(q)) Finish(q);
    }

    private void Finish(QuestDef q)
    {
        // Granting material emits more quest events synchronously.
        if (!progress.Completed.Add(q.Id)) return;
        if (save.TrackedQuestId == q.Id) save.TrackedQuestId = "";
        QuestRewards.Grant(save, q, random);
        Completed?.Invoke(q);
    }
}
