using System.Collections.Generic;
using Mirror;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ArenaLook
{
    /// Starts by itself when the game starts. Lights and dresses whichever level is loaded,
    /// and gives every player, rocket and pickup its new look.
    /// To switch the whole visual upgrade off, set Enabled to false.
    [DefaultExecutionOrder(1000)]   // after the menu's clicks, so cameras swap within the same frame
    public class ArenaDirector : MonoBehaviour
    {
        public const bool Enabled = true;

        public static ArenaDirector Instance { get; private set; }
        public static Player LocalPlayer { get; private set; }
        /// True while there is no living local player to look through (menu, or waiting to respawn)
        public static bool Watching { get; private set; }

        static readonly Vector3 SunDir = new Vector3(0.3214f, 0.7660f, -0.5567f);

        Camera watchCam;
        float nextScan, orbit = 0.6f;
        Vector3 lastSeen;
        bool hadPlayer;

        float oldShadowDistance;
        int oldAntiAliasing, oldCascades, oldPixelLights;
        ShadowResolution oldShadowRes;
        AnisotropicFiltering oldAniso;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Enabled || Instance != null || Application.isBatchMode) return;
            var go = new GameObject("Arena Look");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ArenaDirector>();
            go.AddComponent<ArenaHud>();
        }

        void Awake()
        {
            oldShadowDistance = QualitySettings.shadowDistance;
            oldAntiAliasing = QualitySettings.antiAliasing;
            oldCascades = QualitySettings.shadowCascades;
            oldPixelLights = QualitySettings.pixelLightCount;
            oldShadowRes = QualitySettings.shadowResolution;
            oldAniso = QualitySettings.anisotropicFiltering;
            QualitySettings.shadowDistance = 120f;
            QualitySettings.shadowCascades = 4;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.antiAliasing = 4;
            QualitySettings.pixelLightCount = Mathf.Max(4, oldPixelLights);
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;

            var cam = new GameObject("Overview camera");
            cam.transform.SetParent(transform, false);
            watchCam = cam.AddComponent<Camera>();
            watchCam.fieldOfView = 55f;
            watchCam.nearClipPlane = 0.3f;
            cam.AddComponent<AudioListener>();
            cam.AddComponent<ArenaCamera>();

            SceneManager.sceneLoaded += OnScene;
            DressLevel();
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnScene;
            QualitySettings.shadowDistance = oldShadowDistance;
            QualitySettings.antiAliasing = oldAntiAliasing;
            QualitySettings.shadowCascades = oldCascades;
            QualitySettings.pixelLightCount = oldPixelLights;
            QualitySettings.shadowResolution = oldShadowRes;
            QualitySettings.anisotropicFiltering = oldAniso;
        }

        void OnScene(Scene scene, LoadSceneMode mode) { DressLevel(); }

        // ---------------------------------------------------------------- the level

        void DressLevel()
        {
            foreach (var hud in FindObjectsOfType<NetworkManagerHUD>()) hud.enabled = false;
            Light();

            ArenaReflection.Ground = null;
            Material asphalt = Resources.Load<Material>("WetAsphalt");

            var root = new GameObject("Arena dressing").transform;
            Material panel = null;
            var all = FindObjectsOfType<MeshRenderer>();
            foreach (var r in all)
                if (r.sharedMaterial != null && r.sharedMaterial.name == "wood2") panel = r.sharedMaterial;

            foreach (var r in all)
            {
                string path = PathOf(r.transform);
                if (r.name.ToLower().StartsWith("flagbase"))
                {
                    bool red = r.transform.position.x > 0f;
                    r.sharedMaterial = ArenaKit.Solid(red ? ArenaKit.Red : ArenaKit.Blue, 0.45f);
                }
                else if (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("Default-") && path.Contains("Stairs") && panel != null)
                    r.sharedMaterial = panel;
                else if (path.Contains("Health/Cube"))
                    r.sharedMaterial = ArenaKit.Solid(new Color(0.95f, 0.22f, 0.20f), 0.5f, 0.05f, 0.25f);
                else if (path.Contains("/Ammo/"))
                    r.sharedMaterial = r.name == "Sphere"
                        ? ArenaKit.Solid(new Color(0.82f, 0.42f, 0.24f), 0.75f, 0f, 0.10f)
                        : ArenaKit.Solid(new Color(0.98f, 0.76f, 0.30f), 0.75f, 0f, 0.12f);
                else if (r.name == "Platform") DressPad(r.transform, path);
                else if (path == "Map/BaseFloor" && asphalt != null)
                {
                    r.sharedMaterial = asphalt;      // delete WetAsphalt.mat to go back to the wooden floor
                    ArenaReflection.Ground = r;
                }
                else if (path.Contains("Map/Walls/")) DressWall(root, r);
                else if (path == "MidPlatform/Cylinder") Rings(root, r.bounds, new[] { 0.03f, 0.27f, 0.52f, 0.77f, 0.985f });
                else if (path == "Center/Tower") Rings(root, r.bounds, new[] { 0.45f, 0.93f });
            }

            foreach (var p in FindObjectsOfType<PowerBlasterPickup>()) DressPickup(p.transform, 1);
            foreach (var p in FindObjectsOfType<ShotgunPickup>()) DressPickup(p.transform, 2);
            foreach (var p in FindObjectsOfType<RailgunPickup>()) DressPickup(p.transform, 3);
            foreach (var p in FindObjectsOfType<RocketPickup>()) DressPickup(p.transform, 4);
            foreach (var f in FindObjectsOfType<Flag>(true))
            {
                if (f.flag == null) continue;
                bool red = PathOf(f.transform).Contains("Red Flag");
                Color c = red ? ArenaKit.Red : ArenaKit.Blue;
                DressFlag(f.flag, c);
                f.gameObject.AddComponent<FlagBeacon>().Setup(f, c);
            }
        }

        static string PathOf(Transform t)
        {
            string s = t.name;
            while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }

        void Light()
        {
            foreach (var l in FindObjectsOfType<Light>())
                if (l.type == LightType.Directional) l.enabled = false;

            var sun = new GameObject("Arena sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.LookRotation(-SunDir);
            sun.color = new Color(1f, 0.89f, 0.71f);
            sun.intensity = 1.18f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.92f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.35f;

            RenderSettings.sun = sun;
            RenderSettings.skybox = ArenaKit.Sky(SunDir);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.66f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.53f, 0.53f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.33f, 0.30f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0042f;
            RenderSettings.fogColor = new Color(0.72f, 0.84f, 0.92f);
        }

        /// Coping along the top, buttresses, and team banners on the long outer walls
        void DressWall(Transform root, MeshRenderer wall)
        {
            Bounds b = wall.bounds;
            bool alongX = b.size.x > b.size.z;
            float length = alongX ? b.size.x : b.size.z;
            Vector3 along = alongX ? Vector3.right : Vector3.forward;
            Vector3 inward = alongX ? Vector3.forward * -Mathf.Sign(b.center.z) : Vector3.right * -Mathf.Sign(b.center.x);
            var stone = new Material(wall.sharedMaterial);
            stone.color = wall.sharedMaterial.color * 0.80f;
            Material cap = ArenaKit.Solid(new Color(0.40f, 0.41f, 0.43f), 0.2f, 0.10f);

            ArenaKit.Part(root, PrimitiveType.Cube, new Vector3(b.center.x, b.max.y + 0.2f, b.center.z),
                alongX ? new Vector3(length + 1f, 0.45f, 1.9f) : new Vector3(1.9f, 0.45f, length + 1f), cap);

            int n = Mathf.RoundToInt(length / 13f);
            Quaternion hang = Quaternion.LookRotation(Vector3.down, along);
            for (int i = 0; i <= n; i++)
            {
                Vector3 p = b.center + along * (-length * 0.5f + length * i / n) + inward * 0.55f;
                ArenaKit.Part(root, PrimitiveType.Cube, p, new Vector3(1.4f, b.size.y, 1.4f) - Abs(inward) * 0.7f, stone);

                if (i == n || i % 2 == 1) continue;
                Vector3 q = p + along * (length / n * 0.5f);
                if (Mathf.Abs(q.x) < 38f) continue;
                Vector3 top = new Vector3(q.x, b.max.y - 1.6f, q.z) - inward * 0.55f + inward * 1.05f;
                ArenaKit.ClothPart(root, top, hang, 7.5f, 2.6f, q.x > 0f ? ArenaKit.Red : ArenaKit.Blue);
                ArenaKit.Part(root, PrimitiveType.Cube, top + Vector3.up * 0.05f - inward * 0.2f,
                    along * 3.1f + Vector3.up * 0.16f + Abs(inward) * 0.6f, cap);
            }
        }

        static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

        void Rings(Transform root, Bounds b, float[] heights)
        {
            Material metal = ArenaKit.Solid(ArenaKit.Steel, 0.5f);
            Material lit = ArenaKit.Solid(new Color(1f, 0.86f, 0.55f), 0.2f, 0f, 0.7f);
            foreach (float h in heights)
            {
                Vector3 p = new Vector3(b.center.x, Mathf.Lerp(b.min.y, b.max.y, h), b.center.z);
                ArenaKit.Part(root, PrimitiveType.Cylinder, p, new Vector3(b.size.x + 0.7f, 0.42f, b.size.x + 0.7f), metal);
                ArenaKit.Part(root, PrimitiveType.Cylinder, p, new Vector3(b.size.x + 0.76f, 0.07f, b.size.x + 0.76f), lit);
            }
        }

        void DressPad(Transform pad, string path)
        {
            Color c = path.Contains("Health") ? ArenaKit.Health : path.Contains("Ammo") ? ArenaKit.Ammo : Color.white;
            for (int i = 1; i <= 4; i++)
            {
                string[] key = { "", "PowerBlaster", "Shotgun", "Railgun", "Rocket" };
                if (path.Contains("Weapons/" + key[i])) c = ArenaKit.GunColors[i];
            }
            ArenaKit.GlowPart(pad, PrimitiveType.Quad, new Vector3(0f, 0.62f, 0f), Vector3.one * 0.94f, c * 0.9f, 2, new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 2; i++)
            {
                Vector3 s = new Vector3(0.8f, 24f, 1f);
                ArenaKit.GlowPart(pad, PrimitiveType.Quad, new Vector3(0f, 12.6f, 0f), s, c * 0.28f, 3, new Vector3(0f, 45f + 90f * i, 0f));
            }
        }

        void DressPickup(Transform pickup, int gun)
        {
            foreach (var r in pickup.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
            Transform w = ArenaKit.Weapon(pickup, gun);
            Vector3 s = pickup.lossyScale;
            w.localScale = new Vector3(1.8f / s.x, 1.8f / s.y, 1.8f / s.z);
            w.gameObject.AddComponent<Hover>();
        }

        /// Swaps the flat cloth block for one that waves
        public static void DressFlag(Transform flag, Color color)
        {
            Transform old = flag.Find("Cloth"), pole = flag.Find("Flag Poll");
            if (old == null || pole == null) return;
            old.GetComponent<MeshRenderer>().enabled = false;
            Vector3 dir = old.position - pole.position;
            dir.y = 0f;
            Vector3 s = old.lossyScale;
            Transform c = ArenaKit.ClothPart(flag, Vector3.zero, Quaternion.identity, s.z * 1.1f, s.y * 1.1f, color);
            c.position = new Vector3(pole.position.x, old.position.y, pole.position.z);
            c.rotation = Quaternion.LookRotation(dir.normalized);
            float top = pole.position.y + pole.lossyScale.y;
            Transform ball = ArenaKit.Part(flag, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.34f, ArenaKit.Solid(ArenaKit.Ammo, 0.7f));
            ball.position = new Vector3(pole.position.x, top + 0.08f, pole.position.z);
        }

        public static void DressRocket(DestroyBullet b)
        {
            if (b.GetComponent<RocketLook>() == null) b.gameObject.AddComponent<RocketLook>();
        }

        // ---------------------------------------------------------------- every frame

        void Update()
        {
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + 0.2f;
                foreach (var p in FindObjectsOfType<Player>())
                    if (p.GetComponent<PlayerLook>() == null && p.flag != null)
                    {
                        DressFlag(p.flag, ArenaKit.TeamColor(1 - p.team));
                        p.gameObject.AddComponent<PlayerLook>();
                    }
                foreach (var b in FindObjectsOfType<DestroyBullet>()) DressRocket(b);
            }

            NetworkIdentity id = NetworkClient.localPlayer;
            LocalPlayer = id != null ? id.GetComponent<Player>() : null;
            bool alive = LocalPlayer != null && LocalPlayer.gameObject.activeInHierarchy;
            Watching = !alive;
            if (watchCam.gameObject.activeSelf == alive) watchCam.gameObject.SetActive(!alive);

            if (alive) { lastSeen = LocalPlayer.transform.position; hadPlayer = true; }
            else if (LocalPlayer == null) hadPlayer = false;
            if (alive) return;

            ArenaCamera.hurt = 0f;
            Transform t = watchCam.transform;
            orbit += Time.unscaledDeltaTime * 0.045f;
            if (hadPlayer)
            {
                // Waiting to respawn: look down on where it happened
                t.position = Vector3.Lerp(t.position, lastSeen + new Vector3(-6f, 11f, -6f), Time.unscaledDeltaTime * 3f);
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(lastSeen - t.position), Time.unscaledDeltaTime * 5f);
            }
            else
            {
                t.position = new Vector3(Mathf.Cos(orbit) * 74f, 25f + Mathf.Sin(orbit * 0.7f) * 4f, Mathf.Sin(orbit) * 50f);
                // Aim off centre, so the arena sits to the right of the menu
                Vector3 look = Quaternion.LookRotation(new Vector3(0f, 5f, 0f) - t.position).eulerAngles;
                t.rotation = Quaternion.Euler(look.x, look.y - 13f, 0f);
            }
        }
    }

    /// Light over a flag's home. Bright when the flag is there, faint when it has been taken.
    public class FlagBeacon : MonoBehaviour
    {
        Flag flag;
        GameObject beam;

        public void Setup(Flag f, Color c)
        {
            flag = f;
            Transform pole = f.flag.Find("Flag Poll");
            Vector3 at = pole != null ? pole.position : f.transform.position;
            Transform root = ArenaKit.Group(null, "Flag beacon", new Vector3(at.x, at.y + 3f, at.z));
            beam = root.gameObject;
            for (int i = 0; i < 3; i++)
                ArenaKit.GlowPart(root, PrimitiveType.Quad, new Vector3(0f, 14f, 0f), new Vector3(1.5f, 28f, 1f), c * 0.55f, 3, new Vector3(0f, 60f * i, 0f));
        }

        void Update()
        {
            bool home = flag.flag.gameObject.activeSelf;
            if (beam != null && beam.activeSelf != home) beam.SetActive(home);
        }

        void OnDestroy() { if (beam != null) Destroy(beam); }
    }
}
