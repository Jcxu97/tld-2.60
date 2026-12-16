using System.Text.Json;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppTLD.Gear;
using Il2CppTLD.IntBackedUnit;
using LocalizationUtilities;
using MelonLoader;
using RarityRework.Enums;
using RarityRework.Managers;
using RarityRpg.Blueprints;
using RarityRpg.Core;
using RarityRpg.Elements;
using UnityEngine.AddressableAssets;

namespace RarityRpg.NativeMaterials;

[HarmonyPatch]
internal static class MaterialRuntime
{
    private sealed record Spec(string Carrier, float Kg, string Zh, string En);
    private static readonly Spec[] Specs =
    {
        new("GEAR_ScrapMetal", .04f, "掌心仍能感到余温。与翠灵、霜核一同熬制血清。", "Warm even here. Combine with Verdant and Frost to brew serum."),
        new("GEAR_OldMansBeardHarvested", .03f, "叶脉间的冷光还在流动。血清和抗毒护符的原料。", "Light moves along the veins. Used in serum and protective charms."),
        new("GEAR_ScrapMetal", .05f, "火边也不融化的结晶。用来制备血清、罗盘和防具。", "A crystal that survives a fire. Used in serum, compasses and armour."),
        new("GEAR_ScrapMetal", .02f, "难得的金属碎屑。用于高阶锻造和复发后的血清。", "Rare filings for advanced forging and treating a relapse."),
        new("GEAR_RabbitPeltDried", .06f, "变异动物留下的轻绒。适合缝进靴子内衬。", "Soft underfur for lining a pair of boots."),
        new("GEAR_CrowFeather", .12f, "在暗处会发微光。可用于轻靴和异常感知罗盘。", "A faint glow in the dark. Used in boots and the anomaly compass."),
        new("GEAR_GutDried", .08f, "尚有活性的腺体。可用于抗毒护符和提纯壶。", "The tissue still pulses. Used in charms and the elemental kettle."),
        new("GEAR_CrowFeather", .03f, "犬齿表面泛着彩光。斗篷与共振猎弓的原料。", "Light scatters across the enamel. Used in the cloak and resonance bow."),
        new("GEAR_GutDried", .12f, "强韧的筋腱。可用来制作复合猎弓。", "Unusually resilient sinew for a composite bow."),
        new("GEAR_WolfPeltDried", .40f, "极光下毛色会变化。可制作斗篷和噬寒行者大衣。", "Shifts colour under the aurora. Used in the cloak and Frostwalker coat."),
        new("GEAR_GutDried", .25f, "心室里有熔红的硬块。用于复合猎弓和共振猎弓。", "A red-hot nodule sits inside. Used in composite and resonance bows."),
        new("GEAR_ScrapMetal", .22f, "骨面布满霜纹。用来加固重甲手套。", "Frost curls along the surface. Reinforces heavy gauntlets."),
        new("GEAR_BearHideDried", .55f, "厚实而不透风。用于重甲手套和噬寒行者大衣。", "Heavy and windproof. Used in gauntlets and the Frostwalker coat."),
        new("GEAR_ScrapMetal", .10f, "形态随极光改变。四件破格装备都需要这种核心。", "Its shape changes under the aurora. Needed for all four artifacts."),
        new("GEAR_Cloth", .01f, "字迹像是某种暗码。在工坊研读，寻找隐藏蓝图线索。", "An encoded diagram. Study at the workbench for hidden clues."),
        new("GEAR_Cloth", .01f, "纸角有装订痕迹。研读可解锁一张传说图纸。", "Torn from a binder. Study to learn a legendary blueprint.")
    };
    private static readonly GearItem[] Templates = new GearItem[Specs.Length];
    private static readonly GearItemData[] Definitions = new GearItemData[Specs.Length];
    private static GameObject root;
    private static float retryAt;
    private static string Loc(MaterialId id) => "GAMEPLAY_RpgMat_" + id;
    internal static void Register()
    {
        var map = new Dictionary<string, Dictionary<string, string>>();
        void Add(string key, string zh, string en) => map[key] = new()
            { ["English"] = en, ["Simplified Chinese"] = zh, ["Traditional Chinese"] = zh };
        foreach (var id in Enum.GetValues<MaterialId>())
        {
            var spec = Specs[(int)id];
            Add(Loc(id), NameOf(id, true), NameOf(id, false));
            Add(Loc(id) + "_Desc", spec.Zh, spec.En);
        }
        LocalizationManager.LoadJsonLocalization(JsonSerializer.Serialize(map));
    }

    // Keep the stock serialization reference so the game can
    // deserialize a dropped or stored stack before the RPG save slot is loaded.
    private static GearItemData Definition(MaterialId id, GearItem carrier)
    {
        if (Definitions[(int)id] != null) return Definitions[(int)id];
        var spec = Specs[(int)id];
        var data = UnityObject.Instantiate(carrier.GearItemData);
        data.name = "GEAR_RpgMat_" + id;
        data.m_Type = GearType.Material;
        data.m_DailyHPDecay = 0;
        data.m_ScentIntensity = 0;
        data.m_BaseWeight = ItemWeight.FromKilograms(spec.Kg);
        data.m_LocalizedName = new LocalizedString { m_LocalizationID = Loc(id) };
        data.m_LocalizedDescription = new LocalizedString { m_LocalizationID = Loc(id) + "_Desc" };
        data.hideFlags = HideFlags.HideAndDontSave;
        var texture = LoadIcon(id.ToString());
        if (texture != null)
        {
            var icon = ScriptableObject.CreateInstance<GearItemInventoryIconSimpleData>();
            icon.hideFlags = HideFlags.HideAndDontSave;
            icon.m_Icon = texture;
            data.m_IconData = icon;
        }
        return Definitions[(int)id] = data;
    }

    private static Texture2D LoadIcon(string id)
    {
        using var png = typeof(MaterialRuntime).Assembly.GetManifestResourceStream("RarityRpg.Materials." + id + ".png");
        if (png == null) return null;
        using var reader = new BinaryReader(png);
        var buffer = reader.ReadBytes((int)png.Length);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            { name = "ico_GearItem__RpgMat_" + id, hideFlags = HideFlags.HideAndDontSave };
        if (UnityEngine.ImageConversion.LoadImage(texture, (Il2CppStructArray<byte>)buffer, false)) return texture;
        UnityObject.Destroy(texture);
        return null;
    }

    private static readonly Dictionary<Product, Texture2D> productIcons = new();
    internal static Texture2D ProductIcon(Product product)
    {
        if (product == Product.None) return null;
        if (!productIcons.TryGetValue(product, out var icon) || icon == null)
            productIcons[product] = icon = LoadIcon(product.ToString());
        return icon;
    }

    internal static GearItem Prefab(MaterialId id)
    {
        if (Templates[(int)id] != null) return Templates[(int)id];
        if (root == null)
        {
            root = new GameObject("RarityRpgMaterials");
            root.SetActive(false);
            UnityObject.DontDestroyOnLoad(root);
        }
        string name = Specs[(int)id].Carrier;
        var source = Addressables.LoadAssetAsync<GameObject>(name).WaitForCompletion();
        if (source == null) throw new InvalidOperationException($"Cannot resolve {name} for {id}");
        var template = UnityObject.Instantiate(source, root.transform).GetComponent<GearItem>();
        template.name = "GEAR_RpgMat_" + id;
        Apply(template, id);
        return Templates[(int)id] = template;
    }

    internal static GearItemData Data(MaterialId id) => Definitions[(int)id] != null ? Definitions[(int)id] : Prefab(id).GearItemData;

    private static void Apply(GearItem item, MaterialId id)
    {
        item.m_GearItemData = Definition(id, item);
        item.WeightKG = item.m_GearItemData.m_BaseWeight;
        item.m_Harvest = null;
        item.m_Repairable = null;
        FieldModels.Bind(item, id.ToString());
    }

    // Native restoration and stack merges happen before ModData becomes readable. Keep the
    // material and grade in a reserved namespace of the native persistent ID, not an instance ID.
    private const string Prefix = "fb1a7e02-";
    private static void Assign(GearItem gear, MaterialId id, Rarities tier)
    {
        var guid = $"{Prefix}{(byte)id:x2}{(byte)tier:x2}" + Guid.NewGuid().ToString()[13..];
        ObjectGuid.MaybeAttachObjectGuidAddOrReplace(gear.gameObject, guid);
        gear.m_ObjectGuid = ObjectGuid.GetObjectGuidFromGO(gear.gameObject);
        Apply(gear, id);
    }

    internal static bool TryRead(GearItem gear, out MaterialId id, out Rarities tier)
    {
        id = default;
        tier = default;
        if (gear == null || gear.m_ObjectGuid == null) return false;
        var key = gear.m_ObjectGuid.GetPDID();
        if (key == null || key.Length != 36 || !key.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)
            || !ushort.TryParse(key.AsSpan(9, 4), System.Globalization.NumberStyles.HexNumber, null, out var code)) return false;
        id = (MaterialId)(code >> 8);
        tier = (Rarities)(code & 255);
        return (int)id < Specs.Length && tier is >= Rarities.Common and <= Rarities.Unknown;
    }

    internal static bool IsMaterial(GearItem gear) => TryRead(gear, out _, out _);

    // A material has no secondary action. The HUD otherwise retains the prefab's
    // "EQUIP IT" prompt when the first inspection follows a collectible note.
    [HarmonyPostfix, HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.EnterInspectGearMode),
        typeof(GearItem), typeof(Container), typeof(IceFishingHole), typeof(Harvestable), typeof(CookingPotItem))]
    private static void MaterialPrompt(GearItem __0)
    {
        if (IsMaterial(__0) && InterfaceManager.TryGetPanel<Panel_HUD>(out var hud))
            hud.m_InspectMode_Equip?.gameObject.SetActive(false);
    }

    internal static void Tick(RpgSave save)
    {
        if (save?.DifficultyId == null || save != RpgSaveStore.Active) return;
        if (save.Bag == null) Sync(save);
        FieldModels.RestoreProducts(save);
        if (save.Undelivered.Count > 0 && Time.unscaledTime >= retryAt)
        {
            retryAt = Time.unscaledTime + 5;
            save.Bag?.Deliver();
        }
        if (save.Bag is Backpack bag) bag.Refresh();
    }

    internal static void Sync(RpgSave save)
    {
        if (save == null || save != RpgSaveStore.Active || GameManager.GetInventoryComponent() == null) return;
        save.Bag ??= new Backpack(save);
        ((Backpack)save.Bag).Refresh(true);
    }

    internal static void Clear()
    {
        if (RpgSaveStore.Active is { } s) s.Bag = null;
        retryAt = 0;
        FieldModels.Clear();
    }

    private static void Dirty()
    {
        if (RpgSaveStore.Active?.Bag is Backpack bag) bag.Dirty = true;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(GearItem), nameof(GearItem.Deserialize))]
    private static void Restore(GearItem __instance)
    {
        if (__instance.m_ObjectGuid == null) __instance.m_ObjectGuid = ObjectGuid.GetObjectGuidFromGO(__instance.gameObject);
        if (!TryRead(__instance, out var id, out _))
        {
            FieldModels.Restore(__instance);
            return;
        }
        Apply(__instance, id);
        Dirty();
    }

    [HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(GearItem), nameof(GearItem.InstantiateStackable))]
    private static void Split(GearItem __instance, GearItem __result)
    {
        if (__result == null || __result == __instance || !TryRead(__instance, out var id, out var tier)) return;
        Assign(__result, id, tier);
        Dirty();
    }

    [HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(RarityManager), "GetRarity", typeof(GearItem))]
    private static void Grade(GearItem __0, ref Rarities __result)
    {
        if (TryRead(__0, out _, out var tier)) __result = tier;
    }

    [HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(GearItem), "get_Description")]
    private static void Description(GearItem __instance, ref string __result)
    {
        if (!TryRead(__instance, out var id, out var tier)) return;
        var spec = Specs[(int)id];
        __result = ItemText.Tier(tier) + " · " + T(spec.Zh, spec.En);
    }

    private static bool Same(GearItem a, GearItem b)
    {
        bool x = TryRead(a, out var id, out var tier), y = TryRead(b, out var other, out var grade);
        return x == y && (!x || id == other && tier == grade);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(StackableItem), nameof(StackableItem.CanStackItems))]
    private static void Stack(GearItem __0, GearItem __1, ref bool __result)
    {
        if (__result && !Same(__0, __1)) __result = false;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(StackableItem), nameof(StackableItem.GetClosestMatchStackable))]
    private static void Match(GearItem __1, ref GearItem __result)
    {
        if (__result != null && !Same(__result, __1)) __result = null;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Inventory), nameof(Inventory.AddGear))]
    private static void Added() => Dirty();

    [HarmonyPostfix, HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveUnits))]
    private static void Used() => Dirty();

    [HarmonyPostfix, HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveGear), typeof(GameObject), typeof(bool))]
    private static void Removed() => Dirty();

    [HarmonyPostfix, HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveGear), typeof(GameObject))]
    private static void Moved() => Dirty();

    private sealed class Backpack(RpgSave save) : IMaterialBag
    {
        private readonly Dictionary<MaterialId, int> counts = new();
        private readonly Dictionary<MaterialId, Dictionary<Rarities, int>> grades = new();
        private readonly List<(GearItem gear, MaterialId id, Rarities tier)> stacks = new();
        internal bool Dirty = true;
        public Dictionary<MaterialId, int> Counts { get { Refresh(); return counts; } }
        public Dictionary<MaterialId, Dictionary<Rarities, int>> Grades { get { Refresh(); return grades; } }
        private static int Units(GearItem item) => item.m_StackableItem == null ? 1 : item.m_StackableItem.m_Units;

        internal void Refresh(bool force = false)
        {
            if (!Dirty && !force) return;
            Dirty = false;
            stacks.Clear();
            counts.Clear();
            grades.Clear();
            foreach (var g in Workshop.InventoryItems())
            {
                if (!TryRead(g, out var id, out var tier)) continue;
                if (g.m_GearItemData != Definitions[(int)id]) Apply(g, id);
                int n = Units(g);
                stacks.Add((g, id, tier));
                counts[id] = counts.GetValueOrDefault(id) + n;
                if (!grades.TryGetValue(id, out var map)) grades[id] = map = new();
                map[tier] = map.GetValueOrDefault(tier) + n;
            }
        }

        public void Deliver()
        {
            var inv = GameManager.GetInventoryComponent();
            if (inv == null || save != RpgSaveStore.Active) return;
            foreach (var id in save.Undelivered.Keys.ToArray())
            {
                var grade = save.UndeliveredGrades.GetValueOrDefault(id);
                while (save.Undelivered.TryGetValue(id, out int amount) && amount > 0)
                {
                    var tier = grade is { Count: > 0 } ? grade.Keys.Max() : Rarities.Common;
                    if (grade != null) amount = Math.Min(amount, grade.GetValueOrDefault(tier, amount));
                    int added = Give(inv, id, tier, amount);
                    if (added < 1) break;
                    if ((save.Undelivered[id] -= added) <= 0) save.Undelivered.Remove(id);
                    if (grade != null && grade.ContainsKey(tier) && (grade[tier] -= added) <= 0) grade.Remove(tier);
                    if (grade?.Count == 0) save.UndeliveredGrades.Remove(id);
                }
            }
        }

        private int Give(Inventory inv, MaterialId id, Rarities tier, int amount)
        {
            GearItem item = null;
            int previous = Grades.GetValueOrDefault(id)?.GetValueOrDefault(tier) ?? 0;
            try
            {
                item = GearItem.InstantiateGearItem(Specs[(int)id].Carrier);
                if (item == null) return 0;
                Assign(item, id, tier);
                if (!IsMaterial(item)) throw new InvalidOperationException("Missing persistent gear ID");
                item.SetNormalizedHP(1f, false);
                if (item.m_StackableItem != null) item.m_StackableItem.m_Units = amount;
                else amount = 1;
                inv.AddGear(item, false);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[RarityRpg] Cannot deliver {id}: {ex.Message}");
            }
            Refresh(true);
            int added = (grades.GetValueOrDefault(id)?.GetValueOrDefault(tier) ?? 0) - previous;
            if (added <= 0 && item != null && !item.m_InPlayerInventory) UnityObject.Destroy(item.gameObject);
            return Math.Clamp(added, 0, amount);
        }

        public bool Spend(IReadOnlyDictionary<MaterialId, int> cost, Func<bool> consumeNative)
        {
            var inv = GameManager.GetInventoryComponent();
            if (inv == null || save != RpgSaveStore.Active || cost.Count == 0) return false;
            Refresh(true);
            if (cost.Any(p => p.Value < 1 || counts.GetValueOrDefault(p.Key) < p.Value)) return false;
            var parts = stacks.Where(x => cost.ContainsKey(x.id)).OrderByDescending(x => x.tier).ToArray();
            if (consumeNative?.Invoke() == false) return false;
            var left = new Dictionary<MaterialId, int>(cost);
            foreach (var (gear, id, _) in parts)
            {
                int n = Math.Min(left[id], Units(gear));
                if (n <= 0) continue;
                inv.RemoveUnits(gear, n);
                left[id] -= n;
            }
            Refresh(true);
            return true;
        }
    }
}
