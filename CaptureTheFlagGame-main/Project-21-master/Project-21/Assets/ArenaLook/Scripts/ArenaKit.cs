using System.Collections.Generic;
using UnityEngine;

namespace ArenaLook
{
    /// Shared colours, materials and small building blocks for the look of the game.
    public static class ArenaKit
    {
        public static readonly Color Red = new Color(0.90f, 0.20f, 0.16f);
        public static readonly Color Blue = new Color(0.13f, 0.42f, 0.93f);
        public static readonly Color Cream = new Color(0.96f, 0.94f, 0.88f);
        public static readonly Color Ink = new Color(0.07f, 0.09f, 0.12f);
        public static readonly Color Steel = new Color(0.24f, 0.27f, 0.32f);
        public static readonly Color Health = new Color(0.35f, 0.90f, 0.45f);
        public static readonly Color Ammo = new Color(1.00f, 0.72f, 0.23f);

        // Index matches PlayerShoot.activeGun
        public static readonly string[] GunNames = { "", "Power Blaster", "Shotgun", "Railgun", "Rocket Launcher" };
        public static readonly Color[] GunColors =
        {
            Color.white,
            new Color(0.25f, 0.88f, 0.82f),
            new Color(1.00f, 0.71f, 0.23f),
            new Color(0.71f, 0.48f, 1.00f),
            new Color(0.62f, 0.90f, 0.30f)
        };

        public static Color TeamColor(int team) { return team == 0 ? Red : Blue; }

        // ---------------------------------------------------------------- materials

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Texture2D noise;

        static Material Make(string shader)
        {
            var m = new Material(Resources.Load<Shader>(shader));
            m.hideFlags = HideFlags.DontSave;
            if (noise == null) noise = Resources.Load<Texture2D>("ArenaNoise");
            if (m.HasProperty("_NoiseTex")) m.SetTexture("_NoiseTex", noise);
            return m;
        }

        public static Material Solid(Color color, float gloss = 0.35f, float edge = 0f, float glow = 0f)
        {
            string key = "s" + color + gloss + "/" + edge + "/" + glow;
            Material m;
            if (materials.TryGetValue(key, out m) && m != null) return m;
            m = Make("ArenaSurface");
            m.SetColor("_Color", color);
            m.SetFloat("_Gloss", gloss);
            m.SetFloat("_Bump", 0f);
            m.SetFloat("_Edge", edge);
            m.SetColor("_EdgeTint", color * 1.15f);
            m.SetColor("_Emission", color * glow);
            return materials[key] = m;
        }

        /// shape: 0 line, 1 dot, 2 ring, 3 beam
        public static Material Glow(Color color, int shape)
        {
            string key = "g" + color + shape;
            Material m;
            if (materials.TryGetValue(key, out m) && m != null) return m;
            m = Make("ArenaGlow");
            m.SetColor("_Color", color);
            m.SetFloat("_Shape", shape);
            return materials[key] = m;
        }

        public static Material Cloth(Color color)
        {
            string key = "c" + color;
            Material m;
            if (materials.TryGetValue(key, out m) && m != null) return m;
            m = Make("ArenaCloth");
            m.SetColor("_Color", color);
            return materials[key] = m;
        }

        public static Material Sky(Vector3 sunDir)
        {
            var m = Make("ArenaSky");
            m.SetVector("_SunDir", sunDir);
            return m;
        }

        // ---------------------------------------------------------------- meshes

        static readonly Dictionary<PrimitiveType, Mesh> meshes = new Dictionary<PrimitiveType, Mesh>();
        static Mesh cloth;

        static Mesh Primitive(PrimitiveType type)
        {
            Mesh m;
            if (meshes.TryGetValue(type, out m) && m != null) return m;
            var go = GameObject.CreatePrimitive(type);
            m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return meshes[type] = m;
        }

        /// A 1 x 1 sheet. It hangs from its left edge at the origin and stretches along +Z.
        public static Mesh ClothMesh()
        {
            if (cloth != null) return cloth;
            const int nx = 24, ny = 10;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int y = 0; y <= ny; y++)
                for (int x = 0; x <= nx; x++)
                {
                    float fx = x / (float)nx, fy = y / (float)ny;
                    v.Add(new Vector3(0f, fy - 0.5f, fx));
                    uv.Add(new Vector2(fx, fy));
                    n.Add(Vector3.right);
                    if (x == nx || y == ny) continue;
                    int a = y * (nx + 1) + x, b = a + nx + 1;
                    t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            cloth = new Mesh { name = "Cloth", hideFlags = HideFlags.DontSave };
            cloth.SetVertices(v);
            cloth.SetUVs(0, uv);
            cloth.SetNormals(n);
            cloth.SetTriangles(t, 0);
            cloth.bounds = new Bounds(new Vector3(0f, 0f, 0.5f), new Vector3(1.2f, 1.4f, 1.4f));
            return cloth;
        }

        public static Transform Group(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go.transform;
        }

        static Transform MeshPart(Transform parent, string name, Mesh mesh, Vector3 pos, Vector3 size, Vector3 euler, Material mat)
        {
            Transform t = Group(parent, name, pos);
            t.localEulerAngles = euler;
            t.localScale = size;
            t.gameObject.layer = parent != null ? parent.gameObject.layer : 0;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return t;
        }

        /// Visual only: none of these parts have colliders, so they never affect gameplay.
        public static Transform Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 size, Material mat, Vector3 euler = default(Vector3))
        {
            return MeshPart(parent, type.ToString(), Primitive(type), pos, size, euler, mat);
        }

        public static Transform GlowPart(Transform parent, PrimitiveType type, Vector3 pos, Vector3 size, Color color, int shape, Vector3 euler = default(Vector3))
        {
            Transform t = Part(parent, type, pos, size, Glow(color, shape), euler);
            var r = t.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return t;
        }

        public static Transform ClothPart(Transform parent, Vector3 pos, Quaternion rot, float length, float height, Color color)
        {
            Transform t = MeshPart(parent, "Waving cloth", ClothMesh(), pos, new Vector3(1f, height, length), Vector3.zero, Cloth(color));
            t.localRotation = rot;
            return t;
        }

        // ---------------------------------------------------------------- weapons

        /// Builds a weapon pointing along +Z, about 0.8 m long, grip near the origin.
        public static Transform Weapon(Transform parent, int gun)
        {
            gun = Mathf.Clamp(gun, 1, 4);
            Transform w = Group(parent, GunNames[gun], Vector3.zero);
            w.gameObject.layer = parent.gameObject.layer;
            Color accent = GunColors[gun];
            Material body = Solid(Steel, 0.55f, 0.007f);
            Material dark = Solid(Ink, 0.45f, 0.006f);
            Material pale = Solid(new Color(0.62f, 0.65f, 0.68f), 0.5f, 0.007f);
            Material lit = Solid(accent, 0.3f, 0f, 0.9f);
            const PrimitiveType Box = PrimitiveType.Cube, Tube = PrimitiveType.Cylinder;
            Vector3 along = new Vector3(90f, 0f, 0f);

            Part(w, Box, new Vector3(0f, -0.10f, -0.06f), new Vector3(0.050f, 0.17f, 0.075f), dark, new Vector3(16f, 0f, 0f));

            switch (gun)
            {
                case 1: // Power Blaster: compact, with glowing coils
                    Part(w, Box, new Vector3(0f, 0.02f, 0.08f), new Vector3(0.095f, 0.115f, 0.36f), pale);
                    Part(w, Box, new Vector3(0f, 0.00f, 0.02f), new Vector3(0.105f, 0.060f, 0.30f), body);
                    Part(w, Tube, new Vector3(0f, 0.03f, 0.36f), new Vector3(0.062f, 0.12f, 0.062f), dark, along);
                    for (int i = 0; i < 3; i++)
                        Part(w, Tube, new Vector3(0f, 0.03f, 0.29f + i * 0.055f), new Vector3(0.086f, 0.009f, 0.086f), lit, along);
                    Part(w, Box, new Vector3(0f, 0.092f, 0.05f), new Vector3(0.030f, 0.030f, 0.16f), dark);
                    Part(w, Box, new Vector3(0f, 0.110f, 0.12f), new Vector3(0.012f, 0.012f, 0.012f), lit);
                    break;
                case 2: // Shotgun: twin barrels, pump and stock
                    Material wood = Solid(new Color(0.52f, 0.31f, 0.17f), 0.35f, 0.012f);
                    Part(w, Box, new Vector3(0f, 0.01f, 0.03f), new Vector3(0.080f, 0.110f, 0.26f), body);
                    Part(w, Box, new Vector3(0f, -0.035f, -0.20f), new Vector3(0.058f, 0.105f, 0.24f), wood, new Vector3(-9f, 0f, 0f));
                    Part(w, Tube, new Vector3(-0.022f, 0.035f, 0.38f), new Vector3(0.042f, 0.24f, 0.042f), dark, along);
                    Part(w, Tube, new Vector3(0.022f, 0.035f, 0.38f), new Vector3(0.042f, 0.24f, 0.042f), dark, along);
                    Part(w, Box, new Vector3(0f, -0.015f, 0.32f), new Vector3(0.072f, 0.062f, 0.17f), wood);
                    Part(w, Box, new Vector3(0f, 0.035f, 0.60f), new Vector3(0.095f, 0.050f, 0.030f), lit);
                    Part(w, Box, new Vector3(0.042f, 0.025f, 0.02f), new Vector3(0.006f, 0.025f, 0.12f), lit);
                    break;
                case 3: // Railgun: long split rails with energy between them
                    Part(w, Box, new Vector3(0f, 0.01f, 0.00f), new Vector3(0.085f, 0.130f, 0.30f), pale);
                    Part(w, Box, new Vector3(0f, -0.02f, -0.21f), new Vector3(0.055f, 0.095f, 0.16f), body);
                    Part(w, Box, new Vector3(-0.030f, 0.03f, 0.44f), new Vector3(0.022f, 0.070f, 0.62f), body);
                    Part(w, Box, new Vector3(0.030f, 0.03f, 0.44f), new Vector3(0.022f, 0.070f, 0.62f), body);
                    Part(w, Box, new Vector3(0f, 0.03f, 0.42f), new Vector3(0.016f, 0.026f, 0.60f), lit);
                    for (int i = 0; i < 3; i++)
                        Part(w, Box, new Vector3(0f, 0.03f, 0.24f + i * 0.19f), new Vector3(0.095f, 0.092f, 0.030f), dark);
                    Part(w, Tube, new Vector3(0f, 0.125f, 0.02f), new Vector3(0.050f, 0.10f, 0.050f), dark, along);
                    Part(w, Tube, new Vector3(0f, 0.125f, 0.122f), new Vector3(0.040f, 0.004f, 0.040f), lit, along);
                    break;
                default: // Rocket launcher: fat tube
                    Material olive = Solid(new Color(0.40f, 0.46f, 0.28f), 0.3f, 0f);
                    Part(w, Tube, new Vector3(0f, 0.06f, 0.10f), new Vector3(0.150f, 0.42f, 0.150f), olive, along);
                    Part(w, Tube, new Vector3(0f, 0.06f, 0.53f), new Vector3(0.185f, 0.035f, 0.185f), dark, along);
                    Part(w, Tube, new Vector3(0f, 0.06f, -0.33f), new Vector3(0.185f, 0.040f, 0.185f), dark, along);
                    Part(w, Tube, new Vector3(0f, 0.06f, 0.568f), new Vector3(0.120f, 0.004f, 0.120f), lit, along);
                    Part(w, Tube, new Vector3(0f, 0.06f, 0.26f), new Vector3(0.158f, 0.014f, 0.158f), lit, along);
                    Part(w, Box, new Vector3(-0.075f, 0.155f, 0.10f), new Vector3(0.030f, 0.055f, 0.11f), dark);
                    Part(w, Box, new Vector3(0f, -0.055f, 0.20f), new Vector3(0.045f, 0.120f, 0.055f), dark);
                    break;
            }
            return w;
        }

        public static float MuzzleZ(int gun)
        {
            switch (gun) { case 1: return 0.50f; case 2: return 0.64f; case 3: return 0.78f; default: return 0.60f; }
        }
    }

    /// Slow turn and bob for things that can be picked up.
    public class Hover : MonoBehaviour
    {
        Vector3 home;
        float offset;

        void Awake()
        {
            home = transform.localPosition;
            offset = Random.value * 6f;
        }

        void Update()
        {
            transform.localPosition = home + Vector3.up * (0.12f * Mathf.Sin(Time.time * 1.8f + offset));
            transform.Rotate(0f, 55f * Time.deltaTime, 0f, Space.World);
        }
    }
}
