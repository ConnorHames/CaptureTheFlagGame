using UnityEngine;

namespace ArenaLook
{
    /// Short-lived effects: tracers, muzzle flashes, sparks, explosions.
    public static class ArenaEffects
    {
        public static void Tracer(Vector3 from, Vector3 to, Color color, float width, float life)
        {
            var go = new GameObject("Tracer");
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = ArenaKit.Glow(Color.white, 0);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            go.AddComponent<FadeLine>().Setup(line, color, width, life);
        }

        public static void Flash(Transform parent, Vector3 localPos, Color color, float size)
        {
            Transform t = ArenaKit.GlowPart(parent, PrimitiveType.Quad, localPos, Vector3.one * size,
                Color.Lerp(color, Color.white, 0.35f), 1, new Vector3(0f, 0f, Random.Range(0f, 360f)));
            var l = t.gameObject.AddComponent<Light>();
            l.color = color;
            l.range = 7f;
            l.intensity = 2.2f;
            Object.Destroy(t.gameObject, 0.05f);
        }

        public static void Sparks(Vector3 at, Vector3 normal, Color color, int count, float speed, float size, float life = 0.45f)
        {
            var go = new GameObject("Sparks");
            go.transform.position = at + normal * 0.03f;
            go.transform.rotation = Quaternion.LookRotation(normal);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.1f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.4f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.6f));
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 55f;
            shape.radius = 0.02f;

            var fade = ps.sizeOverLifetime;
            fade.enabled = true;
            fade.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = ArenaKit.Glow(Color.white, 1);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        public static void Explosion(Vector3 at)
        {
            Sparks(at, Vector3.up, new Color(1f, 0.55f, 0.15f), 40, 11f, 0.30f, 0.7f);
            Sparks(at, Vector3.up, new Color(1f, 0.85f, 0.5f), 14, 3f, 1.5f, 0.3f);
            var go = new GameObject("Blast light");
            go.transform.position = at + Vector3.up * 0.4f;
            var l = go.AddComponent<Light>();
            l.color = new Color(1f, 0.6f, 0.25f);
            l.range = 12f;
            l.intensity = 4f;
            go.AddComponent<FadeLight>();
        }
    }

    public class FadeLine : MonoBehaviour
    {
        LineRenderer line;
        Color color;
        float width, life, age;

        public void Setup(LineRenderer l, Color c, float w, float t)
        {
            line = l; color = c; width = w; life = t;
            Update();
        }

        void Update()
        {
            float k = 1f - age / life;
            if (k <= 0f) { Destroy(gameObject); return; }
            line.startWidth = line.endWidth = width * (0.35f + 0.65f * k);
            Color c = color;
            c.a = k;
            line.endColor = c;
            c.a = k * 0.35f;
            line.startColor = c;
            age += Time.deltaTime;
        }
    }

    public class FadeLight : MonoBehaviour
    {
        Light l;
        void Awake() { l = GetComponent<Light>(); }
        void Update()
        {
            l.intensity -= Time.deltaTime * 12f;
            if (l.intensity <= 0f) Destroy(gameObject);
        }
    }

    /// Added to rockets in flight: glow, trail, and a blast where they end.
    public class RocketLook : MonoBehaviour
    {
        static bool quitting;

        void Start()
        {
            Color fire = new Color(1f, 0.6f, 0.2f);
            Vector3 s = transform.lossyScale;
            float k = 1f / Mathf.Max(0.001f, s.x);
            ArenaKit.Part(transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * (0.16f * k), ArenaKit.Solid(fire, 0.2f, 0f, 1.2f));

            var trail = gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = ArenaKit.Glow(Color.white, 0);
            trail.time = 0.35f;
            trail.startWidth = 0.32f;
            trail.endWidth = 0.02f;
            trail.startColor = fire;
            trail.endColor = new Color(1f, 0.3f, 0.1f, 0f);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void OnApplicationQuit() { quitting = true; }

        void OnDestroy()
        {
            if (!quitting && gameObject.scene.isLoaded) ArenaEffects.Explosion(transform.position);
        }
    }
}
