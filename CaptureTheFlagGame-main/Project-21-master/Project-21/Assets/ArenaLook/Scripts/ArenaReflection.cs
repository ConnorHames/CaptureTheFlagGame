using UnityEngine;

namespace ArenaLook
{
    /// Draws the arena upside down into a small texture, so wet ground can mirror it.
    /// Works for one flat floor; Ground is set by ArenaDirector when a level has one.
    [RequireComponent(typeof(Camera))]
    public class ArenaReflection : MonoBehaviour
    {
        public const int HiddenLayer = 1;     // TransparentFX: your own weapon, never mirrored
        public static Renderer Ground;

        static readonly int TexId = Shader.PropertyToID("_ArenaReflection");
        static readonly int OnId = Shader.PropertyToID("_ArenaReflectionOn");

        Camera cam, mirror;
        RenderTexture target;

        void OnEnable() { cam = GetComponent<Camera>(); }

        void OnDisable()
        {
            Shader.SetGlobalFloat(OnId, 0f);
            if (target != null) { target.Release(); Destroy(target); target = null; }
            if (mirror != null) { Destroy(mirror.gameObject); mirror = null; }
        }

        void OnPreCull()
        {
            Shader.SetGlobalFloat(OnId, 0f);
            if (Ground == null || !Ground.enabled) return;
            float y = Ground.bounds.max.y;
            if (cam.transform.position.y <= y + 0.05f) return;

            Prepare();
            mirror.CopyFrom(cam);
            mirror.enabled = false;
            mirror.targetTexture = target;
            mirror.rect = new Rect(0f, 0f, 1f, 1f);
            mirror.allowMSAA = false;
            mirror.depthTextureMode = DepthTextureMode.None;
            mirror.cullingMask = cam.cullingMask & ~(1 << HiddenLayer);

            // Flip the world about the floor
            Matrix4x4 flip = Matrix4x4.identity;
            flip.m11 = -1f;
            flip.m13 = 2f * y;
            mirror.worldToCameraMatrix = cam.worldToCameraMatrix * flip;
            Vector3 p = cam.transform.position;
            mirror.transform.position = new Vector3(p.x, 2f * y - p.y, p.z);

            // Cut away everything below the floor
            Matrix4x4 m = mirror.worldToCameraMatrix;
            Vector3 point = m.MultiplyPoint(new Vector3(0f, y + 0.02f, 0f));
            Vector3 normal = m.MultiplyVector(Vector3.up).normalized;
            mirror.projectionMatrix = cam.CalculateObliqueMatrix(new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(point, normal)));

            bool old = GL.invertCulling;
            GL.invertCulling = !old;
            try { mirror.Render(); }
            finally { GL.invertCulling = old; }

            Shader.SetGlobalTexture(TexId, target);
            Shader.SetGlobalFloat(OnId, 1f);
        }

        void OnPostRender() { Shader.SetGlobalFloat(OnId, 0f); }

        void Prepare()
        {
            int w = Mathf.Max(64, cam.pixelWidth / 2), h = Mathf.Max(64, cam.pixelHeight / 2);
            if (target != null && (target.width != w || target.height != h))
            {
                target.Release();
                Destroy(target);
                target = null;
            }
            if (target == null)
                target = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR)
                {
                    name = "Arena reflection",
                    useMipMap = true,          // the blur for rougher ground
                    autoGenerateMips = true,
                    filterMode = FilterMode.Trilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave
                };
            if (mirror == null)
            {
                var go = new GameObject("Mirror camera") { hideFlags = HideFlags.HideAndDontSave };
                mirror = go.AddComponent<Camera>();
                mirror.enabled = false;
            }
        }
    }
}
