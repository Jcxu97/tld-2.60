using Il2Cpp;
using UnityEngine;
using RarityRpg.Core;

namespace RarityRpg.Wildlife;

internal sealed class MutantGlow : IDisposable
{
    private readonly List<(Renderer Renderer, int Index, Material Original, Material Copy)> surfaces = new();
    private GameObject anchor;
    private Light light;
    private ParticleSystem motes;
    private Material moteMaterial;
    private float nextFrame;
    private Color tint;

    internal void Attach(BaseAi ai, Mutation data)
    {
        Transform head = null;
        foreach (var part in ai.GetComponentsInChildren<LocalizedDamage>(true))
            if (part != null && part.m_BodyPart == BodyPart.head) { head = part.transform; break; }
        if (head == null)
            foreach (var bone in ai.GetComponentsInChildren<Transform>(true))
                if (bone != null && bone.name.Contains("head", StringComparison.OrdinalIgnoreCase))
                { head = bone; break; }
        anchor = new GameObject("RarityRpg.Glow");
        anchor.transform.SetParent(head == null ? ai.transform : head, false);
        if (head == null) anchor.transform.position = ai.GetEyePos();
        light = anchor.AddComponent<Light>();
        light.type = LightType.Point;
        light.shadows = LightShadows.None;
        light.renderMode = LightRenderMode.ForceVertex;
        light.range = data.Boss ? 3.2f : 1.65f;
        light.intensity = data.Boss ? 2.5f : 1.55f;
        tint = data.Element switch
        {
            Element.Verdant => new Color(.15f, 1, .38f),
            Element.Ember => new Color(1, .26f, .05f),
            _ => new Color(.27f, .64f, 1)
        };
        foreach (var renderer in ai.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (renderer == null) continue;
            var materials = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < materials.Length; ++i)
            {
                var original = materials[i];
                if (original == null || !original.HasProperty("_EmissionColor")) continue;
                string region = (renderer.name + "/" + original.name).ToLowerInvariant();
                if (!region.Contains("head") && !region.Contains("eye") && !region.Contains("spine") &&
                    !region.Contains("teeth") && !region.Contains("antler")) continue;
                var copy = new Material(original);
                surfaces.Add((renderer, i, original, copy));
                copy.EnableKeyword("_EMISSION");
                materials[i] = copy;
                changed = true;
            }
            if (changed) renderer.sharedMaterials = materials;
        }
        // Some species have one full-body material. A tiny luminous head marker keeps the body untouched.
        var shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            motes = anchor.AddComponent<ParticleSystem>();
            var main = motes.main;
            main.maxParticles = 6;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.55f);
            main.startSize = new ParticleSystem.MinMaxCurve(.032f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.22f);
            var shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .095f;
            var emission = motes.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(6f);
            moteMaterial = new Material(shader);
            motes.GetComponent<ParticleSystemRenderer>().sharedMaterial = moteMaterial;
            motes.Play();
            var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.transform.SetParent(anchor.transform, false);
            marker.transform.localPosition = new Vector3(0, .055f, .045f);
            marker.transform.localScale = Vector3.one * (data.Species == Species.Rabbit ? .065f : .145f);
            var collider = marker.GetComponent<Collider>();
            if (collider != null) { collider.enabled = false; UnityObject.Destroy(collider); }
            var renderer = marker.GetComponent<Renderer>();
            var copy = new Material(shader);
            surfaces.Add((renderer, 0, null, copy));
            renderer.sharedMaterial = copy;
        }
        Update(data);
    }

    internal void Update(Mutation data)
    {
        if (light == null || Time.unscaledTime < nextFrame) return;
        nextFrame = Time.unscaledTime + .067f;
        var color = data.Boss && data.Element == Element.Mithril
            ? Color.HSVToRGB(Time.unscaledTime * .4f % 1f, .85f, 1f) : tint;
        light.color = color;
        if (moteMaterial != null) moteMaterial.color = color;
        float intensity = 1.8f + .25f * Mathf.Sin(Time.unscaledTime * 2);
        foreach (var (_, _, original, copy) in surfaces)
        {
            if (copy == null) continue;
            if (original == null) copy.color = color * intensity;
            else copy.SetColor("_EmissionColor", color * intensity);
        }
    }

    public void Dispose()
    {
        foreach (var (renderer, index, original, copy) in surfaces)
        {
            if (renderer != null && original != null)
            {
                var materials = renderer.sharedMaterials;
                if (index < materials.Length && materials[index] == copy)
                {
                    materials[index] = original;
                    renderer.sharedMaterials = materials;
                }
            }
            if (copy != null) UnityObject.Destroy(copy);
        }
        surfaces.Clear();
        if (moteMaterial != null) UnityObject.Destroy(moteMaterial);
        moteMaterial = null;
        motes = null;
        if (anchor != null) UnityObject.Destroy(anchor);
        anchor = null;
        light = null;
    }
}
