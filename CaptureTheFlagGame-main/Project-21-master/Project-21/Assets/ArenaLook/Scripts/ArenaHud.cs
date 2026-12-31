using System;
using Mirror;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArenaLook
{
    /// A flat, slanted panel that can fade from one side to the other.
    [RequireComponent(typeof(CanvasRenderer))]
    public class Slant : MaskableGraphic
    {
        public float skew;
        public float fadeTo = 1f;      // alpha multiplier at the right-hand edge

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            Color32 a = color;
            Color end = color;
            end.a *= fadeTo;
            Color32 b = end;
            float s = skew * 0.5f;
            vh.AddVert(new Vector3(r.xMin - s, r.yMin), a, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin + s, r.yMax), a, Vector2.up);
            vh.AddVert(new Vector3(r.xMax + s, r.yMax), b, Vector2.one);
            vh.AddVert(new Vector3(r.xMax - s, r.yMin), b, Vector2.right);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }

    /// Start menu, in-game HUD and pause screen.
    public class ArenaHud : MonoBehaviour
    {
        static readonly string[] ClassNames = { "ASSAULT", "TANK", "SNIPER", "SPY" };

        Font font, bold;
        RectTransform root, menu, hud, pause, waiting;

        // Menu
        GameObject startButtons, connecting;
        Text connectingText;
        InputField address;

        // HUD
        Text redScore, blueScore, message, health, className, ammo, reserve, gunName, reloadLabel;
        Slant redMine, blueMine, redHome, blueHome, messageBar, gunBar, reloadFill, reloadBack;
        readonly Slant[] healthCells = new Slant[10];
        readonly RectTransform[] cross = new RectTransform[4];
        readonly Slant[] hits = new Slant[4];
        float hitTime = -9f, reloadStart, shownHealth;
        bool hitWasOn, wasReloading, paused, wasPlaying;
        Text score0, score1;
        Transform hitObject;
        Player hudPlayer;

        void Start()
        {
            font = Resources.Load<Font>("ArenaFont");
            bold = Resources.Load<Font>("ArenaFontBold");

            var go = new GameObject("Arena HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            root = (RectTransform)go.transform;

            BuildHud();
            BuildMenu();
            BuildPause();
        }

        // ---------------------------------------------------------------- building blocks

        static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        static RectTransform Full(Transform parent, string name)
        {
            RectTransform r = Rect(parent, name, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            r.anchorMax = Vector2.one;
            return r;
        }

        static Slant Panel(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color, float skew = 0f, float fadeTo = 1f)
        {
            var s = Rect(parent, "Panel", anchor, pivot, pos, size).gameObject.AddComponent<Slant>();
            s.color = color;
            s.skew = skew;
            s.fadeTo = fadeTo;
            s.raycastTarget = false;
            return s;
        }

        Text Label(Transform parent, string text, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize, Color color, TextAnchor align, bool heavy = true, bool shadow = true)
        {
            var t = Rect(parent, "Text", anchor, pivot, pos, size).gameObject.AddComponent<Text>();
            t.font = heavy ? bold : font;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (shadow)
            {
                var sh = t.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
                sh.effectDistance = new Vector2(0f, -2f);
            }
            return t;
        }

        Button MakeButton(Transform parent, string text, Vector2 pos, Vector2 size, Color color, int fontSize, Action click)
        {
            Vector2 tl = new Vector2(0f, 1f);
            Slant s = Panel(parent, tl, tl, pos, size, Color.white, 14f);
            s.raycastTarget = true;
            var b = s.gameObject.AddComponent<Button>();
            b.targetGraphic = s;
            ColorBlock c = b.colors;
            c.normalColor = color;
            c.highlightedColor = Color.Lerp(color, Color.white, 0.22f);
            c.selectedColor = color;
            c.pressedColor = Color.Lerp(color, Color.black, 0.25f);
            c.fadeDuration = 0.08f;
            b.colors = c;
            b.onClick.AddListener(() => click());
            Vector2 mid = new Vector2(0f, 0.5f);
            Label(s.transform, text, mid, mid, new Vector2(28f, 0f), size, fontSize, ArenaKit.Cream, TextAnchor.MiddleLeft, true, false);
            return b;
        }

        static Color Alpha(Color c, float a) { c.a = a; return c; }

        // ---------------------------------------------------------------- HUD

        void BuildHud()
        {
            hud = Full(root, "HUD");
            Vector2 top = new Vector2(0.5f, 1f), c = new Vector2(0.5f, 0.5f), bl = Vector2.zero, br = new Vector2(1f, 0f);
            Color ink = Alpha(ArenaKit.Ink, 0.78f);

            // Score
            Slant red = Panel(hud, top, top, new Vector2(-140f, -26f), new Vector2(136f, 78f), Alpha(ArenaKit.Red, 0.94f), 18f);
            Slant blue = Panel(hud, top, top, new Vector2(140f, -26f), new Vector2(136f, 78f), Alpha(ArenaKit.Blue, 0.94f), 18f);
            Slant mid = Panel(hud, top, top, new Vector2(0f, -26f), new Vector2(136f, 78f), ink, 18f);
            redScore = Label(red.transform, "0", c, c, new Vector2(0f, 1f), new Vector2(120f, 78f), 66, Color.white, TextAnchor.MiddleCenter);
            blueScore = Label(blue.transform, "0", c, c, new Vector2(0f, 1f), new Vector2(120f, 78f), 66, Color.white, TextAnchor.MiddleCenter);
            Label(mid.transform, "First to", c, c, new Vector2(0f, 19f), new Vector2(120f, 24f), 22, Alpha(ArenaKit.Cream, 0.75f), TextAnchor.MiddleCenter, false);
            Label(mid.transform, "10", c, c, new Vector2(0f, -11f), new Vector2(120f, 44f), 44, ArenaKit.Cream, TextAnchor.MiddleCenter);
            redMine = Panel(hud, top, top, new Vector2(-151f, -108f), new Vector2(136f, 6f), ArenaKit.Cream);
            blueMine = Panel(hud, top, top, new Vector2(129f, -108f), new Vector2(136f, 6f), ArenaKit.Cream);

            // Little pennants: is each flag at home?
            redHome = Panel(hud, top, new Vector2(0.5f, 0.5f), new Vector2(-240f, -64f), new Vector2(26f, 34f), ArenaKit.Red, 9f);
            blueHome = Panel(hud, top, new Vector2(0.5f, 0.5f), new Vector2(240f, -64f), new Vector2(26f, 34f), ArenaKit.Blue, 9f);

            messageBar = Panel(hud, top, top, new Vector2(0f, -134f), new Vector2(620f, 50f), ink, 14f);
            message = Label(messageBar.transform, "", c, c, new Vector2(0f, 0f), new Vector2(600f, 50f), 32, ArenaKit.Cream, TextAnchor.MiddleCenter, true, false);

            // Health
            Panel(hud, bl, bl, new Vector2(0f, 34f), new Vector2(560f, 128f), Alpha(ArenaKit.Ink, 0.72f), 0f, 0f);
            health = Label(hud, "150", bl, bl, new Vector2(44f, 50f), new Vector2(150f, 90f), 92, Color.white, TextAnchor.MiddleLeft);
            className = Label(hud, "ASSAULT", bl, bl, new Vector2(204f, 100f), new Vector2(240f, 40f), 34, ArenaKit.Cream, TextAnchor.MiddleLeft);
            Label(hud, "Z to change class", bl, bl, new Vector2(204f, 42f), new Vector2(240f, 24f), 22, Alpha(ArenaKit.Cream, 0.70f), TextAnchor.MiddleLeft, false);
            for (int i = 0; i < 10; i++)
                healthCells[i] = Panel(hud, bl, bl, new Vector2(208f + i * 28f, 76f), new Vector2(24f, 18f), ArenaKit.Health, 6f);

            // Ammo
            Slant fade = Panel(hud, br, new Vector2(0f, 0f), new Vector2(0f, 162f), new Vector2(560f, 128f), Alpha(ArenaKit.Ink, 0.72f), 0f, 0f);
            fade.rectTransform.localEulerAngles = new Vector3(0f, 0f, 180f);
            ammo = Label(hud, "30", br, br, new Vector2(-138f, 50f), new Vector2(180f, 90f), 92, Color.white, TextAnchor.MiddleRight);
            reserve = Label(hud, "200", br, br, new Vector2(-44f, 52f), new Vector2(84f, 60f), 42, Alpha(ArenaKit.Cream, 0.80f), TextAnchor.MiddleLeft);
            gunBar = Panel(hud, br, br, new Vector2(-128f, 60f), new Vector2(6f, 66f), Color.white, 0f);
            gunName = Label(hud, "", br, br, new Vector2(-44f, 166f), new Vector2(400f, 40f), 32, ArenaKit.Cream, TextAnchor.MiddleRight);

            // Crosshair
            for (int i = 0; i < 4; i++)
            {
                bool upright = i < 2;
                Slant edge = Panel(hud, c, c, Vector2.zero, upright ? new Vector2(5f, 15f) : new Vector2(15f, 5f), new Color(0f, 0f, 0f, 0.55f));
                Panel(edge.transform, c, c, Vector2.zero, upright ? new Vector2(2.4f, 12.4f) : new Vector2(12.4f, 2.4f), Color.white);
                cross[i] = edge.rectTransform;
            }
            Slant dot = Panel(hud, c, c, Vector2.zero, new Vector2(5f, 5f), new Color(0f, 0f, 0f, 0.55f));
            Panel(dot.transform, c, c, Vector2.zero, new Vector2(3f, 3f), Color.white);
            for (int i = 0; i < 4; i++)
            {
                hits[i] = Panel(hud, c, c, Vector2.zero, new Vector2(4f, 20f), Color.white);
                hits[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f + 90f * i);
            }

            // Reload
            reloadBack = Panel(hud, c, c, new Vector2(0f, -78f), new Vector2(190f, 8f), new Color(0f, 0f, 0f, 0.6f), 4f);
            reloadFill = Panel(reloadBack.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(190f, 8f), ArenaKit.Cream, 4f);
            reloadLabel = Label(reloadBack.transform, "Reloading", c, c, new Vector2(0f, -24f), new Vector2(200f, 30f), 28, ArenaKit.Cream, TextAnchor.MiddleCenter);

            // Between lives
            waiting = Rect(root, "Respawning", c, c, new Vector2(0f, 0f), new Vector2(600f, 120f));
            Panel(waiting, c, c, Vector2.zero, new Vector2(460f, 84f), Alpha(ArenaKit.Ink, 0.8f), 20f);
            Label(waiting, "Respawning", c, c, new Vector2(0f, 1f), new Vector2(460f, 84f), 52, ArenaKit.Cream, TextAnchor.MiddleCenter, true, false);
        }

        void UpdateHud(Player p)
        {
            var shoot = p.GetComponent<PlayerShoot>();
            if (p != hudPlayer)
            {
                hudPlayer = p;
                hitObject = p.transform.Find("Hitmarker");
                shownHealth = p.health;
            }

            // Scores still live in the original text objects, because Flag.cs counts with them
            if (score0 != null) redScore.text = score0.text;
            if (score1 != null) blueScore.text = score1.text;
            redMine.enabled = p.team == 0;
            blueMine.enabled = p.team == 1;

            bool redIn = p.redFlag == null || p.redFlag.gameObject.activeSelf;
            bool blueIn = p.blueFlag == null || p.blueFlag.gameObject.activeSelf;
            float blink = 0.25f + 0.25f * Mathf.Sin(Time.time * 6f);
            redHome.color = Alpha(ArenaKit.Red, redIn ? 1f : blink);
            blueHome.color = Alpha(ArenaKit.Blue, blueIn ? 1f : blink);

            bool mineIn = p.team == 0 ? redIn : blueIn, theirsIn = p.team == 0 ? blueIn : redIn;
            string say = "";
            if (p.carryFlag) say = "You have the flag. Take it to your base!";
            else if (!mineIn) say = "Your flag has been taken!";
            else if (!theirsIn) say = "Your team has their flag";
            messageBar.gameObject.SetActive(say != "");
            message.text = say;
            messageBar.color = Alpha(p.carryFlag ? ArenaKit.TeamColor(1 - p.team) : ArenaKit.Ink, 0.88f);

            // Health
            shownHealth = Mathf.MoveTowards(shownHealth, p.health, Time.deltaTime * 240f);
            float part = Mathf.Clamp01(shownHealth / Mathf.Max(1, p.maxHealth));
            health.text = Mathf.Max(0, p.health).ToString();
            Color hc = part > 0.6f ? ArenaKit.Health : part > 0.3f ? ArenaKit.Ammo : new Color(1f, 0.33f, 0.25f);
            health.color = part > 0.3f ? Color.white : hc;
            for (int i = 0; i < 10; i++)
                healthCells[i].color = Color.Lerp(new Color(1f, 1f, 1f, 0.16f), hc, Mathf.Clamp01(part * 10f - i));
            className.text = ClassNames[Mathf.Clamp(p.classIndex, 0, 3)];

            // Ammo
            int gun = Mathf.Clamp(shoot.activeGun, 1, 4);
            ammo.text = p.ammo.ToString();
            ammo.color = p.ammo <= p.clip * 0.25f ? new Color(1f, 0.45f, 0.35f) : Color.white;
            reserve.text = p.maxAmmo.ToString();
            gunName.text = ArenaKit.GunNames[gun];
            gunBar.color = ArenaKit.GunColors[gun];

            if (shoot.isReloading && !wasReloading) reloadStart = Time.time;
            wasReloading = shoot.isReloading;
            bool empty = p.ammo <= 0 && p.maxAmmo <= 0;
            reloadBack.gameObject.SetActive(shoot.isReloading || empty);
            reloadLabel.text = empty ? "No ammo" : "Reloading";
            reloadFill.rectTransform.sizeDelta = new Vector2(empty ? 0f : 190f * Mathf.Clamp01((Time.time - reloadStart) / 2.5f), 8f);

            // Crosshair opens with each shot
            float rest = gun == 2 ? 24f : gun == 3 ? 11f : 15f;
            float open = rest + 16f * Mathf.Clamp01(1f - (Time.time - PlayerLook.ShotTime) / 0.22f);
            cross[0].anchoredPosition = new Vector2(0f, open);
            cross[1].anchoredPosition = new Vector2(0f, -open);
            cross[2].anchoredPosition = new Vector2(open, 0f);
            cross[3].anchoredPosition = new Vector2(-open, 0f);

            // The game switches its own hit marker on when you hit someone; follow it
            bool on = hitObject != null && hitObject.gameObject.activeSelf;
            if (on && (!hitWasOn || Time.time - PlayerLook.ShotTime < 0.02f)) hitTime = Time.time;
            hitWasOn = on;
            float h = Mathf.Clamp01(1f - (Time.time - hitTime) / 0.35f);
            for (int i = 0; i < 4; i++)
            {
                hits[i].color = new Color(1f, 0.93f, 0.6f, h);
                float a = (45f + 90f * i) * Mathf.Deg2Rad;
                hits[i].rectTransform.anchoredPosition = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * (24f + 10f * h);
            }
        }

        static Text FindScore(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            if (go == null) return null;
            var t = go.GetComponent<Text>();
            t.enabled = false;
            return t;
        }

        // ---------------------------------------------------------------- menu

        void BuildMenu()
        {
            menu = Full(root, "Menu");
            Vector2 tl = new Vector2(0f, 1f), bl = Vector2.zero;
            Slant shade = Panel(menu, bl, bl, Vector2.zero, new Vector2(1250f, 0f), Alpha(ArenaKit.Ink, 0.90f), 0f, 0f);
            shade.rectTransform.anchorMax = new Vector2(0f, 1f);

            Label(menu, "Capture", tl, tl, new Vector2(116f, -120f), new Vector2(800f, 170f), 176, ArenaKit.Cream, TextAnchor.UpperLeft);
            Label(menu, "the Flag", tl, tl, new Vector2(116f, -266f), new Vector2(800f, 170f), 176, ArenaKit.Cream, TextAnchor.UpperLeft);
            Panel(menu, tl, tl, new Vector2(124f, -470f), new Vector2(236f, 12f), ArenaKit.Red, 8f);
            Panel(menu, tl, tl, new Vector2(368f, -470f), new Vector2(236f, 12f), ArenaKit.Blue, 8f);

            RectTransform s = Rect(menu, "Start", tl, tl, new Vector2(124f, -530f), new Vector2(600f, 330f));
            startButtons = s.gameObject;
            MakeButton(s, "Host a game", new Vector2(0f, 0f), new Vector2(480f, 78f), ArenaKit.Red, 42, () => Net(m => m.StartHost()));
            MakeButton(s, "Join a game", new Vector2(0f, -94f), new Vector2(480f, 78f), ArenaKit.Blue, 42, Join);

            Label(s, "Host's address", tl, tl, new Vector2(2f, -190f), new Vector2(180f, 44f), 28, Alpha(ArenaKit.Cream, 0.85f), TextAnchor.MiddleLeft, false);
            Slant box = Panel(s, tl, tl, new Vector2(182f, -190f), new Vector2(298f, 44f), new Color(1f, 1f, 1f, 0.16f));
            box.raycastTarget = true;
            Text typed = Label(box.transform, "", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(270f, 40f), 28, Color.white, TextAnchor.MiddleLeft, false, false);
            typed.supportRichText = false;
            typed.horizontalOverflow = HorizontalWrapMode.Wrap;
            address = box.gameObject.AddComponent<InputField>();
            address.targetGraphic = box;
            address.textComponent = typed;
            address.customCaretColor = true;
            address.caretColor = Color.white;
            address.caretWidth = 2;
            address.text = NetworkManager.singleton != null ? NetworkManager.singleton.networkAddress : "localhost";

            MakeButton(s, "Run a server only", new Vector2(0f, -252f), new Vector2(270f, 46f), new Color(0.27f, 0.31f, 0.37f), 27, () => Net(m => m.StartServer()));

            RectTransform w = Rect(menu, "Connecting", tl, tl, new Vector2(124f, -530f), new Vector2(600f, 200f));
            connecting = w.gameObject;
            connectingText = Label(w, "", tl, tl, Vector2.zero, new Vector2(700f, 60f), 42, ArenaKit.Cream, TextAnchor.MiddleLeft);
            MakeButton(w, "Cancel", new Vector2(0f, -80f), new Vector2(220f, 60f), new Color(0.27f, 0.31f, 0.37f), 32, () => Net(m => m.StopClient()));

            // Controls
            string[] keys = { "WASD", "Shift", "Space", "Mouse", "Z", "Esc" };
            string[] does = { "Move", "Sprint", "Jump", "Aim and fire", "Change class", "Pause" };
            float x = 124f;
            for (int i = 0; i < keys.Length; i++)
            {
                Text k = Label(menu, keys[i], bl, bl, new Vector2(x, 84f), new Vector2(120f, 34f), 28, ArenaKit.Cream, TextAnchor.MiddleLeft);
                Text d = Label(menu, does[i], bl, bl, new Vector2(x, 52f), new Vector2(160f, 30f), 25, Alpha(ArenaKit.Cream, 0.80f), TextAnchor.MiddleLeft, false);
                x += Mathf.Max(k.preferredWidth, d.preferredWidth) + 44f;
            }
        }

        void Join()
        {
            Net(m =>
            {
                m.networkAddress = address.text.Trim() == "" ? "localhost" : address.text.Trim();
                m.StartClient();
            });
        }

        static void Net(Action<NetworkManager> action)
        {
            NetworkManager m = NetworkManager.singleton;
            if (m != null) action(m);
        }

        void BuildPause()
        {
            pause = Full(root, "Pause");
            Slant dim = Panel(pause, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Alpha(ArenaKit.Ink, 0.66f));
            dim.rectTransform.anchorMax = Vector2.one;
            dim.raycastTarget = true;
            Vector2 c = new Vector2(0.5f, 0.5f);
            RectTransform box = Rect(pause, "Box", c, c, Vector2.zero, new Vector2(420f, 330f));
            Label(box, "Paused", new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(420f, 100f), 92, ArenaKit.Cream, TextAnchor.MiddleLeft);
            Label(box, "The match carries on while you're here", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(2f, -98f), new Vector2(420f, 32f), 27, Alpha(ArenaKit.Cream, 0.8f), TextAnchor.MiddleLeft, false);
            MakeButton(box, "Back to the game", new Vector2(6f, -156f), new Vector2(408f, 72f), ArenaKit.Blue, 38, () => SetPaused(false));
            MakeButton(box, "Leave the match", new Vector2(6f, -242f), new Vector2(408f, 72f), new Color(0.27f, 0.31f, 0.37f), 38, Leave);
        }

        void SetPaused(bool on)
        {
            paused = on;
            Player p = ArenaDirector.LocalPlayer;
            if (p != null)
            {
                p.GetComponent<PlayerController>().canMove = !on;
                p.GetComponent<PlayerShoot>().enabled = !on;
            }
            Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = on;
        }

        void Leave()
        {
            paused = false;
            Net(m =>
            {
                if (NetworkServer.active && NetworkClient.isConnected) m.StopHost();
                else if (NetworkClient.isConnected) m.StopClient();
                else if (NetworkServer.active) m.StopServer();
            });
        }

        // ---------------------------------------------------------------- every frame

        void Update()
        {
            bool online = NetworkClient.isConnected || NetworkServer.active;
            Player p = ArenaDirector.LocalPlayer;
            bool alive = p != null && !ArenaDirector.Watching;
            bool serverOnly = NetworkServer.active && !NetworkClient.active;

            if (online && !serverOnly && Input.GetKeyDown(KeyCode.Escape)) SetPaused(!paused);
            if (!online) paused = false;

            menu.gameObject.SetActive(!online);
            pause.gameObject.SetActive(paused || serverOnly);
            hud.gameObject.SetActive(alive && !paused);
            waiting.gameObject.SetActive(online && p != null && ArenaDirector.Watching && !paused);

            if (!online)
            {
                bool trying = NetworkClient.active;
                startButtons.SetActive(!trying);
                connecting.SetActive(trying);
                if (trying && NetworkManager.singleton != null)
                    connectingText.text = "Connecting to " + NetworkManager.singleton.networkAddress + "...";
                if (EventSystem.current == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }

            // The original scoreboard is replaced by ours, but Flag.cs still counts with it
            if (score0 == null) score0 = FindScore("team0Points");
            if (score1 == null) score1 = FindScore("team1Points");

            bool playing = online && !paused && !serverOnly;
            if (!playing && (wasPlaying || Cursor.lockState != CursorLockMode.None || !Cursor.visible))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            wasPlaying = playing;
        }

        void LateUpdate()
        {
            Player p = ArenaDirector.LocalPlayer;
            if (p != null && hud.gameObject.activeSelf) UpdateHud(p);
        }
    }
}
