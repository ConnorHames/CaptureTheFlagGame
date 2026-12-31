using UnityEngine;

namespace ArenaLook
{
    /// Soft glow, gentle colour grading, a vignette, and a red edge when you are hurt.
    [RequireComponent(typeof(Camera))]
    public class ArenaCamera : MonoBehaviour
    {
        public static float hurt;
        Material post;

        void OnEnable()
        {
            var cam = GetComponent<Camera>();
            cam.depthTextureMode |= DepthTextureMode.Depth;
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.Skybox;
            if (GetComponent<ArenaReflection>() == null) gameObject.AddComponent<ArenaReflection>();
            var shader = Resources.Load<Shader>("ArenaPost");
            if (shader == null || !shader.isSupported) { enabled = false; return; }
            post = new Material(shader) { hideFlags = HideFlags.DontSave };
        }

        void OnDisable() { if (post != null) Destroy(post); }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            const int Steps = 5;
            var chain = new RenderTexture[Steps];
            int w = src.width / 2, h = src.height / 2, used = 0;
            RenderTexture from = src;
            for (int i = 0; i < Steps && w > 4 && h > 4; i++, w /= 2, h /= 2)
            {
                chain[i] = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.DefaultHDR);
                chain[i].filterMode = FilterMode.Bilinear;
                Graphics.Blit(from, chain[i], post, i == 0 ? 0 : 1);
                from = chain[i];
                used++;
            }
            for (int i = used - 1; i > 0; i--) Graphics.Blit(chain[i], chain[i - 1], post, 2);

            post.SetTexture("_BloomTex", used > 0 ? (Texture)chain[0] : Texture2D.blackTexture);
            post.SetFloat("_Hurt", hurt);
            Graphics.Blit(src, dst, post, 3);
            for (int i = 0; i < used; i++) RenderTexture.ReleaseTemporary(chain[i]);
        }
    }
}
