using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OddOrder
{
    /// <summary>The diner's colour script: warm amber light, teal and coral accents, midnight blues.</summary>
    public static class Palette
    {
        public static readonly Color Night = Hex("0E1330");
        public static readonly Color NightSoft = Hex("1B2350");
        public static readonly Color Plum = Hex("3B2A52");
        public static readonly Color Ink = Hex("231B30");

        public static readonly Color Teal = Hex("2EC4B6");
        public static readonly Color TealDeep = Hex("17807C");
        public static readonly Color TealPale = Hex("A8ECE4");
        public static readonly Color Coral = Hex("FF6B5E");
        public static readonly Color CoralDeep = Hex("C9453F");
        public static readonly Color CoralPale = Hex("FFB4A8");

        public static readonly Color Amber = Hex("FFB23F");
        public static readonly Color Butter = Hex("FFDD8C");
        public static readonly Color Cream = Hex("FFF3DE");
        public static readonly Color Paper = Hex("F7E7CC");

        public static readonly Color Wood = Hex("9B6442");
        public static readonly Color WoodDark = Hex("6B4230");
        public static readonly Color Steel = Hex("AEB9C8");
        public static readonly Color SteelDark = Hex("5E687C");
        public static readonly Color Charcoal = Hex("34303F");

        public static readonly Color Leaf = Hex("6BCB5A");
        public static readonly Color Good = Hex("58D68D");
        public static readonly Color Warn = Hex("FFC145");
        public static readonly Color Bad = Hex("FF5A5F");

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.magenta;
        }

        public static Color WithAlpha(this Color c, float a) => new Color(c.r, c.g, c.b, a);
        public static Color Darker(this Color c, float amount = 0.25f) => Color.Lerp(c, Color.black, amount).WithAlpha(c.a);
        public static Color Lighter(this Color c, float amount = 0.25f) => Color.Lerp(c, Color.white, amount).WithAlpha(c.a);
    }

    public enum Finish
    {
        /// <summary>Soft toon shading.</summary>
        Matte,
        /// <summary>Toon shading with a highlight (metal, glaze, eyes).</summary>
        Glossy,
        /// <summary>Lit, plus self-illumination. Strength = emission amount.</summary>
        Emissive,
        /// <summary>Unlit solid colour. Strength = brightness.</summary>
        Glow,
        /// <summary>Unlit soft-edged translucent blob (halos, steam). Strength = opacity.</summary>
        GlowSoft,
        /// <summary>Unlit additive soft blob (light spill, sparkles). Strength = brightness.</summary>
        GlowAdd,
        /// <summary>Translucent toon shading (the ghost). Strength = opacity.</summary>
        Ghost
    }

    /// <summary>
    /// Tiny procedural art toolbox: tinted materials from five base materials and primitive
    /// building blocks. Used by the editor scene generator and by runtime spawned models, so
    /// placeholder art has one consistent look and is easy to replace later.
    /// </summary>
    public static class ArtKit
    {
        private static readonly Dictionary<long, Material> Materials = new Dictionary<long, Material>();
        private static readonly Dictionary<PrimitiveType, Mesh> Primitives = new Dictionary<PrimitiveType, Mesh>();

        /// <summary>Base materials. Set by GameManager on load and by the scene generator.</summary>
        public static ArtLibrary Library { get; set; }

        /// <summary>Editor hook: the scene generator saves generated materials as assets through this.</summary>
        public static Func<Material, Material> PersistMaterial { get; set; }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly int GlossId = Shader.PropertyToID("_Gloss");
        private static readonly int RimId = Shader.PropertyToID("_RimStrength");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        public static void ClearCache()
        {
            Materials.Clear();
        }

        public static Material Mat(Color color, Finish finish = Finish.Matte, float strength = 1f)
        {
            Color32 c = color;
            long key = ((long)c.r << 40) | ((long)c.g << 32) | ((long)c.b << 24) | ((long)finish << 16)
                       | (long)Mathf.Clamp(Mathf.RoundToInt(strength * 100f), 0, 65535);
            if (Materials.TryGetValue(key, out var cached) && cached != null) return cached;

            var material = Build(color, finish, strength);
            material.name = $"M_{finish}_{ColorUtility.ToHtmlStringRGB(color)}_{Mathf.RoundToInt(strength * 100f)}";
            if (PersistMaterial != null) material = PersistMaterial(material);
            Materials[key] = material;
            return material;
        }

        private static Material Build(Color color, Finish finish, float strength)
        {
            var lib = Library;
            Material source = null;
            if (lib != null)
            {
                switch (finish)
                {
                    case Finish.Glow: source = lib.glow; break;
                    case Finish.GlowSoft: source = lib.glowBlend; break;
                    case Finish.GlowAdd: source = lib.glowAdditive; break;
                    case Finish.Ghost: source = lib.toonTransparent; break;
                    default: source = lib.toonBase; break;
                }
            }

            Material m;
            if (source != null)
            {
                m = new Material(source);
            }
            else
            {
                // Safety net if the base materials are missing: still render something sensible.
                var shader = Shader.Find(finish == Finish.Glow || finish == Finish.GlowSoft || finish == Finish.GlowAdd ? "OddOrder/Glow" : "OddOrder/Toon");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                m = new Material(shader);
                ConfigureBlend(m, finish);
            }

            switch (finish)
            {
                case Finish.Matte:
                    m.SetColor(BaseColorId, color.WithAlpha(1f));
                    break;
                case Finish.Glossy:
                    m.SetColor(BaseColorId, color.WithAlpha(1f));
                    m.SetFloat(GlossId, 0.65f);
                    m.SetFloat(RimId, 0.35f);
                    break;
                case Finish.Emissive:
                    m.SetColor(BaseColorId, color.WithAlpha(1f));
                    m.SetColor(EmissionId, color * strength);
                    break;
                case Finish.Glow:
                    m.SetColor(BaseColorId, color.WithAlpha(1f));
                    m.SetFloat(IntensityId, strength);
                    break;
                case Finish.GlowSoft:
                    m.SetColor(BaseColorId, color.WithAlpha(Mathf.Clamp01(strength)));
                    m.SetFloat(IntensityId, 1f);
                    break;
                case Finish.GlowAdd:
                    m.SetColor(BaseColorId, color.WithAlpha(1f));
                    m.SetFloat(IntensityId, strength);
                    break;
                case Finish.Ghost:
                    m.SetColor(BaseColorId, color.WithAlpha(Mathf.Clamp01(strength)));
                    m.SetFloat(RimId, 0.6f);
                    break;
            }
            return m;
        }

        /// <summary>Sets blend state for a finish. Also used when the base material assets are created.</summary>
        public static void ConfigureBlend(Material m, Finish finish)
        {
            bool blend = finish == Finish.GlowSoft || finish == Finish.Ghost;
            bool additive = finish == Finish.GlowAdd;
            if (additive)
            {
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.One);
                m.SetFloat("_ZWrite", 0f);
                m.renderQueue = (int)RenderQueue.Transparent + 10;
            }
            else if (blend)
            {
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", finish == Finish.Ghost ? 1f : 0f);
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                m.SetFloat("_SrcBlend", (float)BlendMode.One);
                m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                m.SetFloat("_ZWrite", 1f);
                m.renderQueue = (int)RenderQueue.Geometry;
            }
            if (m.HasProperty("_Soft")) m.SetFloat("_Soft", finish == Finish.GlowSoft || additive ? 1f : 0f);
        }

        public static Mesh PrimitiveMesh(PrimitiveType type)
        {
            if (Primitives.TryGetValue(type, out var mesh) && mesh != null) return mesh;

            mesh = Resources.GetBuiltinResource<Mesh>(type + ".fbx");
            if (mesh == null)
            {
                var temp = GameObject.CreatePrimitive(type);
                mesh = temp.GetComponent<MeshFilter>().sharedMesh;
                if (Application.isPlaying) UnityEngine.Object.Destroy(temp);
                else UnityEngine.Object.DestroyImmediate(temp);
            }
            Primitives[type] = mesh;
            return mesh;
        }

        public static Transform Group(string name, Transform parent, Vector3 localPosition = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go.transform;
        }

        /// <summary>Creates a mesh object (no collider). Scale and rotation are local.</summary>
        public static GameObject Part(Mesh mesh, Transform parent, string name, Vector3 position, Vector3 scale, Material material, Vector3 euler = default)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            bool solid = material == null || material.renderQueue < (int)RenderQueue.Transparent;
            bool glow = material != null && material.shader != null && material.shader.name.Contains("Glow");
            renderer.shadowCastingMode = solid && !glow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = solid;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        public static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, Vector3 euler = default)
            => Part(PrimitiveMesh(PrimitiveType.Cube), parent, name, position, size, material, euler);

        public static GameObject Ball(Transform parent, string name, Vector3 position, Vector3 size, Material material, Vector3 euler = default)
            => Part(PrimitiveMesh(PrimitiveType.Sphere), parent, name, position, size, material, euler);

        /// <summary>Cylinder with the given diameter (x/z) and full height (y).</summary>
        public static GameObject Cyl(Transform parent, string name, Vector3 position, float diameter, float height, Material material, Vector3 euler = default)
            => Part(PrimitiveMesh(PrimitiveType.Cylinder), parent, name, position, new Vector3(diameter, height * 0.5f, diameter), material, euler);

        /// <summary>Capsule with the given diameter and full height.</summary>
        public static GameObject Capsule(Transform parent, string name, Vector3 position, float diameter, float height, Material material, Vector3 euler = default)
            => Part(PrimitiveMesh(PrimitiveType.Capsule), parent, name, position, new Vector3(diameter, height * 0.5f, diameter), material, euler);

        /// <summary>A lathed (revolved) shape - bowls, plates, cones, lamp shades. See MeshKit.Lathe.</summary>
        public static GameObject Lathe(Transform parent, string name, Vector3 position, string meshKey, Vector2[] profile, Material material, int segments = 20, Vector3 euler = default)
            => Part(MeshKit.Lathe(meshKey, profile, segments), parent, name, position, Vector3.one, material, euler);

        public static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
