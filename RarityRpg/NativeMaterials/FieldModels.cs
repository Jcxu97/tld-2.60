using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using RarityRpg.Core;
using UnityEngine;

namespace RarityRpg.NativeMaterials;

internal static class FieldModels
{
    private const string Node = "RarityRpg.FieldModel";
    private static readonly Dictionary<string, Mesh> meshes = new();
    private static Material surface;

    // Faces have separate vertices for crisp edges. Sample one opaque texel per face;
    // all models share a single palette, including the field notes.
    private static void Load()
    {
        var shader = Shader.Find("Unlit/Texture") ?? Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Standard");
        if (shader == null) throw new InvalidOperationException("No opaque gear shader");
        using var stream = typeof(FieldModels).Assembly.GetManifestResourceStream("RarityRpg.FieldModels");
        using var reader = new BinaryReader(stream);
        const int side = 128;
        var pixels = new Color32[side * side];
        int cursor = 0;
        Vector3 Point() => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        int count = reader.ReadInt32();
        for (int m = 0; m < count; m++)
        {
            var key = System.Text.Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadInt32()));
            int faces = reader.ReadInt32();
            var vertices = new Vector3[faces * 3];
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i += 3)
            {
                var color = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), 255);
                var a = vertices[i] = Point();
                var b = vertices[i+1] = Point();
                var c = vertices[i+2] = Point();
                var normal = Vector3.Cross(b - a, c - a).normalized;
                float k = .82f + .18f * Vector3.Dot(normal, new Vector3(-.4f, .8f, .44f));
                pixels[cursor] = new Color32((byte)(color.r*k), (byte)(color.g*k), (byte)(color.b*k), 255);
                uv[i] = uv[i+1] = uv[i+2] = new Vector2((cursor % side + .5f) / side, (cursor / side + .5f) / side);
                cursor++;
            }
            var mesh = new Mesh
            {
                name = "RarityRpg." + key, hideFlags = HideFlags.HideAndDontSave,
                vertices = (Il2CppStructArray<Vector3>)vertices,
                uv = (Il2CppStructArray<Vector2>)uv,
                triangles = (Il2CppStructArray<int>)Enumerable.Range(0, vertices.Length).ToArray()
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshes[key] = mesh;
        }
        var palette = new Texture2D(side, side, TextureFormat.RGBA32, false)
        {
            name = "RarityRpg.Palette", filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave
        };
        palette.SetPixels32((Il2CppStructArray<Color32>)pixels);
        palette.Apply(false, true);
        surface = new Material(shader) { name = "RarityRpg.Field", hideFlags = HideFlags.HideAndDontSave, mainTexture = palette };
        MelonLogger.Msg($"[RarityRpg] {count} field models, {cursor} faces ({shader.name})");
    }

    private static GameObject Create(string key)
    {
        if (surface == null) Load();
        var go = new GameObject(Node);
        go.AddComponent<MeshFilter>().sharedMesh = meshes[key];
        go.AddComponent<MeshRenderer>().sharedMaterial = surface;
        return go;
    }

    internal static GameObject Paper() => Create("FieldNote");

    // Gear is deserialized before ModData on a cold load, including items in containers.
    private static readonly List<GearItem> pending = new();
    internal static void Clear() => pending.Clear();

    internal static void Restore(GearItem gear)
    {
        if (gear.m_ObjectGuid == null) return;
        if (RpgSaveStore.Active == null) pending.Add(gear);
        else if (GearBridge.Saved(gear) is { Product: not Product.None } item) Bind(gear, item.Product.ToString());
    }

    internal static void RestoreProducts(RpgSave save)
    {
        if (pending.Count == 0) return;
        if (save.ItemExtensions.Count > 0)
            foreach (var gear in pending)
                if (gear != null) Restore(gear);
        pending.Clear();
    }

    internal static void Bind(GearItem gear, string key)
    {
        if (gear.transform.Find(Node) != null) return;
        var go = Create(key);
        var bounds = meshes[key].bounds;
        var size = bounds.size;
        var scale = gear.transform.localScale;
        // The native prefab still owns mechanics and serialization. Hide only its instance
        // renderers, including alternate meshes that inspection can reactivate.
        foreach (var old in gear.GetComponentsInChildren<MeshRenderer>(true)) old.forceRenderingOff = true;
        foreach (var old in gear.GetComponentsInChildren<SkinnedMeshRenderer>(true)) old.forceRenderingOff = true;
        go.layer = gear.gameObject.layer;
        go.transform.SetParent(gear.transform, false);
        go.transform.localScale = new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);
        gear.m_MeshRenderers = new[] { go.GetComponent<MeshRenderer>() };
        if (gear.m_Inspect is { } inspect)
        {
            inspect.m_Angles = new Vector3(-54, 0, -12);
            inspect.m_RndAngles = Vector3.zero;
            inspect.m_Offset = Vector3.zero;
            inspect.m_Scale = scale * (.18f / Math.Max(size.x, Math.Max(size.y, size.z)));
            inspect.m_DistanceFromCamera = .5f;
        }
        if (MaterialRuntime.IsMaterial(gear) && gear.GetComponent<BoxCollider>() is { } box)
        {
            box.center = Vector3.Scale(bounds.center, go.transform.localScale);
            box.size = Vector3.Scale(new Vector3(size.x, Math.Max(size.y, .015f), size.z), go.transform.localScale);
        }
    }
}
