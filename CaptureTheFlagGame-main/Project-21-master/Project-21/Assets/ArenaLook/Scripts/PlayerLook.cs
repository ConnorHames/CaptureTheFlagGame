using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ArenaLook
{
    /// Dresses a player: a proper character instead of the capsule, a weapon in hand,
    /// and the effects when you shoot. It only reads from Player and PlayerShoot.
    public class PlayerLook : MonoBehaviour
    {
        Player player;
        PlayerShoot shoot;
        Camera cam;
        bool local;
        int shownTeam = -1;

        Transform body, hips, legL, legR, armR, armL;
        Vector3 lastPos;
        float stride, moveBlend;

        Transform hand, gunModel;
        int shownGun = -1;
        float lastAmmo, kick, bob, draw;
        Vector2 sway;
        int lastHealth;

        public static float ShotTime = -10f;   // read by the HUD to widen the crosshair

        void Start()
        {
            player = GetComponent<Player>();
            shoot = GetComponent<PlayerShoot>();
            local = player.isLocalPlayer;
            cam = GetComponentInChildren<Camera>(true);
            lastPos = transform.position;
            lastAmmo = player.ammo;
            lastHealth = player.health;

            // The new HUD replaces these. The objects stay, because the game scripts use them.
            foreach (var g in GetComponentsInChildren<Graphic>(true)) g.enabled = false;

            GetComponent<MeshRenderer>().enabled = false;

            if (cam != null)
            {
                Transform block = cam.transform.Find("Cube");
                if (block != null) block.GetComponent<MeshRenderer>().enabled = false;
                if (local)
                {
                    cam.nearClipPlane = 0.05f;
                    cam.fieldOfView = 70f;
                    if (cam.GetComponent<ArenaCamera>() == null) cam.gameObject.AddComponent<ArenaCamera>();
                    hand = ArenaKit.Group(cam.transform, "Weapon view", Vector3.zero);
                    hand.gameObject.layer = ArenaReflection.HiddenLayer;
                }
            }
        }

        // ---------------------------------------------------------------- character

        void BuildBody()
        {
            if (body != null) Destroy(body.gameObject);
            shownTeam = player.team;
            Color team = ArenaKit.TeamColor(shownTeam);
            Material suit = ArenaKit.Solid(team, 0.30f);
            Material suitBox = ArenaKit.Solid(team, 0.35f, 0.02f);
            Material cloth = ArenaKit.Solid(new Color(0.20f, 0.22f, 0.27f), 0.15f);
            Material plate = ArenaKit.Solid(ArenaKit.Cream, 0.4f, 0.015f);
            Material dark = ArenaKit.Solid(ArenaKit.Ink, 0.5f, 0.01f);
            Material visor = ArenaKit.Solid(Color.Lerp(team, Color.white, 0.55f), 0.8f, 0f, 0.55f);
            const PrimitiveType Box = PrimitiveType.Cube, Ball = PrimitiveType.Sphere, Pill = PrimitiveType.Capsule;

            body = ArenaKit.Group(transform, "Character", Vector3.zero);
            hips = ArenaKit.Group(body, "Hips", new Vector3(0f, -0.16f, 0f));

            // Torso
            ArenaKit.Part(hips, Pill, new Vector3(0f, 0.34f, 0f), new Vector3(0.50f, 0.36f, 0.34f), suit);
            ArenaKit.Part(hips, Box, new Vector3(0f, 0.42f, 0.13f), new Vector3(0.36f, 0.26f, 0.12f), plate);
            ArenaKit.Part(hips, Box, new Vector3(0f, 0.42f, 0.195f), new Vector3(0.10f, 0.04f, 0.01f), visor);
            ArenaKit.Part(hips, Box, new Vector3(0f, 0.06f, 0f), new Vector3(0.40f, 0.09f, 0.30f), dark);
            ArenaKit.Part(hips, Box, new Vector3(0f, 0.38f, -0.21f), new Vector3(0.32f, 0.36f, 0.14f), dark);
            ArenaKit.Part(hips, Box, new Vector3(0f, 0.46f, -0.285f), new Vector3(0.20f, 0.05f, 0.01f), visor);

            // Head
            Transform head = ArenaKit.Group(hips, "Head", new Vector3(0f, 0.86f, 0.02f));
            ArenaKit.Part(head, Ball, Vector3.zero, new Vector3(0.36f, 0.36f, 0.38f), suit);
            ArenaKit.Part(head, Box, new Vector3(0f, 0.01f, 0.15f), new Vector3(0.29f, 0.11f, 0.10f), dark);
            ArenaKit.Part(head, Box, new Vector3(0f, 0.012f, 0.203f), new Vector3(0.24f, 0.050f, 0.01f), visor);
            ArenaKit.Part(head, Box, new Vector3(0f, 0.17f, -0.02f), new Vector3(0.06f, 0.06f, 0.26f), plate);

            // Shoulders and arms, right hand holding the weapon
            armR = ArenaKit.Group(hips, "Arm R", new Vector3(0.31f, 0.56f, 0f));
            armL = ArenaKit.Group(hips, "Arm L", new Vector3(-0.31f, 0.56f, 0f));
            foreach (Transform arm in new[] { armR, armL })
            {
                float side = arm == armR ? 1f : -1f;
                ArenaKit.Part(arm, Box, new Vector3(0.02f * side, 0.04f, 0f), new Vector3(0.18f, 0.15f, 0.22f), suitBox, new Vector3(0f, 0f, -14f * side));
                ArenaKit.Part(arm, Pill, new Vector3(0.01f * side, -0.13f, 0.03f), new Vector3(0.13f, 0.16f, 0.13f), cloth, new Vector3(-14f, 0f, 0f));
                ArenaKit.Part(arm, Pill, new Vector3(-0.05f * side, -0.25f, 0.20f), new Vector3(0.115f, 0.17f, 0.115f), suit, new Vector3(76f, -14f * side, 0f));
                ArenaKit.Part(arm, Ball, new Vector3(-0.10f * side, -0.23f, 0.37f), Vector3.one * 0.125f, dark);
            }
            Transform held = ArenaKit.Weapon(hips, 1);
            held.localPosition = new Vector3(0.18f, 0.38f, 0.40f);

            // Legs
            legR = ArenaKit.Group(hips, "Leg R", new Vector3(0.13f, 0.02f, 0f));
            legL = ArenaKit.Group(hips, "Leg L", new Vector3(-0.13f, 0.02f, 0f));
            foreach (Transform leg in new[] { legR, legL })
            {
                ArenaKit.Part(leg, Pill, new Vector3(0f, -0.20f, 0f), new Vector3(0.19f, 0.24f, 0.20f), cloth);
                ArenaKit.Part(leg, Pill, new Vector3(0f, -0.52f, 0f), new Vector3(0.16f, 0.22f, 0.17f), suit);
                ArenaKit.Part(leg, Box, new Vector3(0f, -0.38f, 0.09f), new Vector3(0.12f, 0.12f, 0.05f), plate);
                ArenaKit.Part(leg, Box, new Vector3(0f, -0.79f, 0.04f), new Vector3(0.17f, 0.11f, 0.30f), dark);
            }

            // You only see your own shadow
            if (local)
                foreach (var r in body.GetComponentsInChildren<MeshRenderer>())
                    r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        void AnimateBody()
        {
            Vector3 delta = transform.position - lastPos;
            lastPos = transform.position;
            if (Time.deltaTime <= 0f || delta.magnitude > 5f) return;
            Vector3 flat = new Vector3(delta.x, 0f, delta.z);
            float speed = flat.magnitude / Time.deltaTime;
            moveBlend = Mathf.MoveTowards(moveBlend, Mathf.Clamp01(speed / 7f), Time.deltaTime * 6f);
            float ahead = Vector3.Dot(flat, transform.forward) < -0.001f ? -1f : 1f;
            stride += Mathf.Min(speed, 12f) * Time.deltaTime * 1.35f * ahead;

            float s = Mathf.Sin(stride) * 42f * moveBlend;
            legR.localEulerAngles = new Vector3(s, 0f, 0f);
            legL.localEulerAngles = new Vector3(-s, 0f, 0f);
            armL.localEulerAngles = new Vector3(s * 0.12f, 0f, 0f);
            hips.localPosition = new Vector3(0f, -0.16f + Mathf.Abs(Mathf.Cos(stride)) * 0.05f * moveBlend, 0f);
            hips.localEulerAngles = new Vector3(5f * moveBlend * ahead, 0f, 0f);
        }

        // ---------------------------------------------------------------- your own weapon

        void ShowGun()
        {
            if (shownGun == shoot.activeGun) return;
            shownGun = shoot.activeGun;
            if (gunModel != null) Destroy(gunModel.gameObject);
            gunModel = ArenaKit.Weapon(hand, shownGun);
            gunModel.localScale = Vector3.one * GunScale(shownGun);
            foreach (var r in gunModel.GetComponentsInChildren<MeshRenderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.gameObject.layer = ArenaReflection.HiddenLayer;
            }
            draw = 1f;
        }

        // The rocket launcher is bulky, so it is drawn smaller to keep the view clear
        static float GunScale(int gun) { return gun == 4 ? 0.58f : gun == 3 ? 0.72f : 0.82f; }

        void MoveGun()
        {
            float dt = Time.deltaTime;
            kick = Mathf.Lerp(kick, 0f, dt * 11f);
            draw = Mathf.MoveTowards(draw, 0f, dt * 3.5f);
            float lower = shoot.isReloading ? 1f : 0f;
            reloadDip = Mathf.MoveTowards(reloadDip, lower, dt * 5f);
            bob += moveBlend * dt * 11f;

            var look = Cursor.lockState == CursorLockMode.Locked
                ? new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) : Vector2.zero;
            sway = Vector2.Lerp(sway, Vector2.ClampMagnitude(look, 4f), dt * 9f);

            Vector3 rest = new Vector3(0.25f, -0.22f, 0.50f);
            rest.x += Mathf.Sin(bob) * 0.010f * moveBlend - sway.x * 0.006f;
            rest.y += -Mathf.Abs(Mathf.Cos(bob)) * 0.012f * moveBlend - sway.y * 0.006f - draw * draw * 0.30f - reloadDip * 0.10f;
            rest.z -= kick * 0.10f;
            hand.localPosition = rest;
            hand.localEulerAngles = new Vector3(-kick * 9f + draw * 35f + reloadDip * 24f + sway.y, -2f - sway.x * 1.2f, -sway.x * 1.5f + reloadDip * 14f);
        }
        float reloadDip;

        void Shot()
        {
            int gun = Mathf.Clamp(shoot.activeGun, 1, 4);
            Color c = ArenaKit.GunColors[gun];
            ShotTime = Time.time;
            kick = gun == 2 || gun == 4 ? 1.5f : 1f;
            Vector3 muzzle = new Vector3(0f, 0.035f, ArenaKit.MuzzleZ(gun)) * GunScale(gun);
            ArenaEffects.Flash(hand, muzzle, c, gun == 2 ? 0.55f : 0.38f);

            if (gun == 4)
            {
                foreach (var b in FindObjectsOfType<DestroyBullet>()) ArenaDirector.DressRocket(b);
                return;
            }

            Vector3 from = hand.TransformPoint(muzzle);
            float range = gun == 1 ? shoot.powerBlaster.range : gun == 2 ? shoot.shotgun.range : shoot.railgun.range;
            int count = gun == 2 ? 7 : 1;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = cam.transform.forward;
                if (i > 0) dir = Quaternion.Euler(Random.insideUnitSphere * 2.2f) * dir;
                RaycastHit hit;
                Vector3 end = cam.transform.position + dir * range;
                if (Physics.Raycast(cam.transform.position, dir, out hit, range, ~0, QueryTriggerInteraction.Ignore))
                {
                    end = hit.point;
                    if (i % 2 == 0) ArenaEffects.Sparks(hit.point, hit.normal, c, gun == 3 ? 16 : 8, 5f, 0.09f);
                }
                ArenaEffects.Tracer(from, end, c, gun == 3 ? 0.11f : 0.05f, gun == 3 ? 0.30f : 0.09f);
            }
        }

        // ---------------------------------------------------------------- every frame

        void LateUpdate()
        {
            if (body == null || shownTeam != player.team) BuildBody();
            AnimateBody();
            if (!local || cam == null) return;

            ShowGun();
            if (player.ammo < lastAmmo && Input.GetButton("Fire1")) Shot();
            lastAmmo = player.ammo;
            MoveGun();

            if (player.health < lastHealth) ArenaCamera.hurt = Mathf.Clamp01(ArenaCamera.hurt + 0.55f);
            lastHealth = player.health;
            float floor = player.health < player.maxHealth * 0.3f ? 0.25f + 0.10f * Mathf.Sin(Time.time * 5f) : 0f;
            ArenaCamera.hurt = Mathf.MoveTowards(ArenaCamera.hurt, floor, Time.deltaTime * 0.9f);
        }
    }
}
