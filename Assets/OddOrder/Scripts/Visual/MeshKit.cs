using System;
using System.Collections.Generic;
using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// Procedural meshes that Unity's primitives do not cover. Everything here is built by
    /// revolving a 2D outline around the Y axis, which is enough for bowls, plates, cups,
    /// cones, domes and lamp shades.
    /// </summary>
    public static class MeshKit
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        /// <summary>Editor hook: the scene generator saves generated meshes as assets through this.</summary>
        public static Func<Mesh, Mesh> PersistMesh { get; set; }

        public static void ClearCache() => Cache.Clear();

        /// <summary>
        /// Revolves a profile (x = radius, y = height) around the Y axis. Trace the outline
        /// from the bottom centre, up the outside and back down the inside so faces point outwards.
        /// Neighbouring segments within ~50 degrees are smoothed; sharper corners stay crisp.
        /// </summary>
        public static Mesh Lathe(string key, Vector2[] profile, int segments = 20)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            int count = profile.Length - 1;
            var flat = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                Vector2 d = profile[i + 1] - profile[i];
                flat[i] = new Vector2(d.y, -d.x).normalized;
            }

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            const float smoothCos = 0.64f;

            for (int i = 0; i < count; i++)
            {
                Vector2 startNormal = flat[i];
                Vector2 endNormal = flat[i];
                if (i > 0 && Vector2.Dot(flat[i - 1], flat[i]) > smoothCos) startNormal = (flat[i - 1] + flat[i]).normalized;
                if (i < count - 1 && Vector2.Dot(flat[i + 1], flat[i]) > smoothCos) endNormal = (flat[i + 1] + flat[i]).normalized;

                int ring = vertices.Count;
                for (int s = 0; s <= segments; s++)
                {
                    float angle = s / (float)segments * Mathf.PI * 2f;
                    float cos = Mathf.Cos(angle);
                    float sin = Mathf.Sin(angle);
                    vertices.Add(new Vector3(profile[i].x * cos, profile[i].y, profile[i].x * sin));
                    normals.Add(new Vector3(startNormal.x * cos, startNormal.y, startNormal.x * sin));
                    vertices.Add(new Vector3(profile[i + 1].x * cos, profile[i + 1].y, profile[i + 1].x * sin));
                    normals.Add(new Vector3(endNormal.x * cos, endNormal.y, endNormal.x * sin));
                }

                for (int s = 0; s < segments; s++)
                {
                    int a = ring + s * 2;      // lower, this column
                    int c = a + 1;             // upper, this column
                    int b = a + 2;             // lower, next column
                    int d = a + 3;             // upper, next column
                    triangles.Add(a); triangles.Add(c); triangles.Add(b);
                    triangles.Add(b); triangles.Add(c); triangles.Add(d);
                }
            }

            var mesh = new Mesh { name = "Lathe_" + key };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            if (PersistMesh != null) mesh = PersistMesh(mesh);
            Cache[key] = mesh;
            return mesh;
        }

        // ------------------------------------------------------------ ready-made outlines

        /// <summary>Cone or tapered cylinder, closed at both ends, base at y = 0.</summary>
        public static Vector2[] Taper(float bottomRadius, float topRadius, float height) => new[]
        {
            new Vector2(0f, 0f), new Vector2(bottomRadius, 0f), new Vector2(topRadius, height), new Vector2(0f, height)
        };

        /// <summary>Open bowl with wall thickness, base at y = 0.</summary>
        public static Vector2[] Bowl(float radius, float height, float thickness = 0.03f)
        {
            float foot = radius * 0.45f;
            return new[]
            {
                new Vector2(0f, 0f), new Vector2(foot, 0f),
                new Vector2(radius * 0.8f, height * 0.4f), new Vector2(radius, height),
                new Vector2(radius - thickness, height),
                new Vector2(radius * 0.8f - thickness, height * 0.45f), new Vector2(foot * 0.8f, thickness * 1.5f),
                new Vector2(0f, thickness * 1.5f)
            };
        }

        /// <summary>Shallow plate with a raised rim, base at y = 0.</summary>
        public static Vector2[] Plate(float radius, float height = 0.04f) => new[]
        {
            new Vector2(0f, 0f), new Vector2(radius * 0.6f, 0f), new Vector2(radius, height),
            new Vector2(radius * 0.96f, height * 1.15f), new Vector2(radius * 0.62f, height * 0.5f), new Vector2(0f, height * 0.5f)
        };

        /// <summary>Half-sphere dome, flat side down at y = 0.</summary>
        public static Vector2[] Dome(float radius, float height, int steps = 6)
        {
            var points = new List<Vector2> { new Vector2(0f, 0f) };
            for (int i = 0; i <= steps; i++)
            {
                float a = i / (float)steps * Mathf.PI * 0.5f;
                points.Add(new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * height));
            }
            return points.ToArray();
        }

        /// <summary>Thick disc with rounded edge (patties, cheese wheels, stools), base at y = 0.</summary>
        public static Vector2[] Puck(float radius, float height)
        {
            float bevel = Mathf.Min(height * 0.35f, radius * 0.3f);
            return new[]
            {
                new Vector2(0f, 0f), new Vector2(radius - bevel, 0f), new Vector2(radius, bevel),
                new Vector2(radius, height - bevel), new Vector2(radius - bevel, height), new Vector2(0f, height)
            };
        }

        /// <summary>Flat ring lying on the ground, facing up (highlights, burner rings).</summary>
        public static Vector2[] Ring(float outerRadius, float innerRadius) => new[]
        {
            new Vector2(outerRadius, 0f), new Vector2(innerRadius, 0f)
        };

        /// <summary>Hollow lamp shade, open at the bottom, top at y = height.</summary>
        public static Vector2[] Shade(float bottomRadius, float topRadius, float height) => new[]
        {
            new Vector2(bottomRadius, 0f), new Vector2(topRadius, height), new Vector2(0f, height),
            new Vector2(0f, height - 0.01f), new Vector2(topRadius - 0.02f, height - 0.02f), new Vector2(bottomRadius - 0.02f, 0f)
        };
    }
}
