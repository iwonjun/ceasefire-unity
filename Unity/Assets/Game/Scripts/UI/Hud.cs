using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Ceasefire
{
    /// <summary>전투 화면. 열은 조준점 둘레에 그려 눈을 떼지 않고 볼 수 있게 한다.</summary>
    public sealed class Hud : MonoBehaviour
    {
        public static Hud I { get; private set; }
        public Radio Radio; /// <summary>지켜야 하는 것들. 오른쪽 위에 하나씩 막대로 보여 준다</summary>
        public readonly List<Ward> Wards = new List<Ward>(); readonly List<(Text text, Image bar)> guard = new List<(Text, Image)>(); Canvas canvas; CanvasGroup group; RectTransform area;
        static readonly Color Bright = new Color(0.84f, 0.88f, 0.92f); // 낮의 도시처럼 밝은 맵에서도 읽히는 작은 글씨
        Image goalBack, goalBar, callBack, heat, heatLine, en, hp, dash, hurtShade, repairShade; Text heatText, hpText, enText, goal, goalSub, ammo, hint, big, bigSub, warn, call, radioName, radioText, focusText; RectTransform radioBox, warnArrow; RawImage radioFace; Text radioMark; Image radioTint; CanvasGroup radioGroup, bigGroup, hintGroup;
        readonly Dictionary<Zone, Image> parts = new Dictionary<Zone, Image>(); readonly List<(Text name, Text key, Image bar, System.Func<float> ready, System.Func<bool> lost)> weapons = new List<(Text, Text, Image, System.Func<float>, System.Func<bool>)>();
        sealed class Mark { public RectTransform Box; public Image Frame, Hp, Poise; public Text Name; public Image[] Pips; public RectTransform Arrow; public Image Tri; public Vector2 At; public float Far, Lift; } readonly List<Mark> marks = new List<Mark>(); readonly List<(Image i, float until, Vector3 from)> hits = new List<(Image, float, Vector3)>();
        Image[] ticks, shades = new Image[4]; Text sightText; float struckUntil, struckAt; int struck; Image[] hitMarks; float hitUntil; bool hitBreak; float bigUntil, hintUntil; PlayerPilot player; RectTransform cross; public bool Hidden; /// <summary>무거운 것을 받치거나 이름을 듣는 동안. 할 일 한 줄과 무전만 남긴다</summary>
        public bool Quiet { get => quiet; set { if (quiet == value) return; quiet = value; war.gameObject.SetActive(!plain && !quiet); if (wards) wards.gameObject.SetActive(!quiet); if (!quiet) return; foreach (var m in marks) { m.Box.gameObject.SetActive(false); m.Arrow.gameObject.SetActive(false); } if (cone) cone.gameObject.SetActive(false); foreach (var d in diamonds) d.box.gameObject.SetActive(false); if (cheerGroup) cheerGroup.alpha = 0; } } bool quiet;
        /// <summary>장면이 바로 바뀔 때. 서서히 사라지지 않고 곧바로 비운다</summary>
        public void Off() { Hidden = true; group.alpha = 0; }
        /// <summary>신호가 끊긴 것처럼 화면의 표시가 모두 꺼졌다가 하나로 돌아온다</summary>
        public void Blink(float dark = 0.7f) => blinkUntil = Time.time + dark; float blinkUntil;
        // ---- 등 뒤의 큰일. 화면 가장자리에 표시가 뜨고, 단추를 누르고 있으면 그쪽을 본다
        RectTransform backBox; Text backText; Image backBar; string backName;
        public void Behind(Vector3? at, string name = "") { backName = name; if (CameraRig.I) CameraRig.I.Behind = at; }
        void Backward()
        {
            var cam = CameraRig.I; if (!cam || !cam.Target) return; bool on = cam.Behind.HasValue && !cam.Looking && cam.enabled; float turn = on ? Bearing(cam.Behind.Value) : 0; on &= Mathf.Abs(turn) > 48; if (!backBox) { if (!on) return; var C = new Vector2(0.5f, 0.5f); backBox = Ui.Box(canvas.transform, "Behind", C, Vector2.zero, new Vector2(330, 74)); Ui.Image(backBox, new Color(0.02f, 0.035f, 0.05f, 0.72f)); backBar = Ui.Panel(backBox, "Bar", C, Vector2.zero, new Vector2(5, 74), Ui.Amber); backText = Ui.Label(backBox, "", 22, Ui.Text, C, Vector2.zero, new Vector2(300, 66), TextAnchor.MiddleCenter, true); }
            backBox.gameObject.SetActive(on); if (!on) return; float side = turn < 0 ? -1 : 1; backBox.anchoredPosition = new Vector2(side * (area.rect.width / 2 - 215), 60); backBar.rectTransform.anchoredPosition = new Vector2(side * 163, 0); backBar.color = Ui.Alpha(Ui.Amber, 0.55f + 0.45f * Mathf.Sin(Time.time * 4)); backText.text = $"{backName}\n<size=19><color=#D3DBE3>{GameInput.Key("back")} 누르고 있기 — 돌아보기</color></size>";
        }

        bool plain, b1, live; Text unit, gunName; RectTransform war;
        /// <param name="plain">싸움이 없는 미션. 조준점, 열, 기체 상태, 무기를 그리지 않는다</param>
        public static Hud Create(bool plain = false) { var h = new GameObject("Hud").AddComponent<Hud>(); h.plain = plain; h.b1 = MissionSpec.OnB1; h.live = MissionSpec.Live; h.Build(); h.war.gameObject.SetActive(!plain); return h; }
        void OnDestroy() { if (I == this) I = null; }
        void Build()
        {
            I = this; canvas = Ui.Canvas("HudCanvas", 5); canvas.transform.SetParent(transform); group = canvas.gameObject.AddComponent<CanvasGroup>(); area = canvas.GetComponent<RectTransform>(); Transform root = war = Ui.Fill(Ui.Box(canvas.transform, "War", Vector2.zero, Vector2.zero, Vector2.zero)); Vector2 C = new Vector2(0.5f, 0.5f);
            hurtShade = Ui.Image(Ui.Fill(Ui.Box(root, "Hurt", C, Vector2.zero, Vector2.zero)), new Color(0.7f, 0.05f, 0.03f, 0), null); repairShade = Ui.Panel(root, "Repair", new Vector2(0.5f, 0), Vector2.zero, new Vector2(4000, 170), new Color(0.2f, 0.9f, 0.7f, 0), Ui.Fade);
            // 조준점과 열
            cross = Ui.Box(root, "Cross", C, Vector2.zero, new Vector2(10, 10)); Ui.Panel(cross, "Dot", C, Vector2.zero, new Vector2(5, 5), Color.white, Ui.Dot);
            ticks = new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right }.Select(d => Ui.Panel(cross, "Tick", C, d * 21, d.x == 0 ? new Vector2(2, 11) : new Vector2(11, 2), new Color(1, 1, 1, 0.85f))).ToArray();
            for (int i = 0; i < 4; i++) { var edge = (Vector2)(Quaternion.Euler(0, 0, 90 * i) * Vector2.down) / 2 + C; shades[i] = Ui.Panel(root, "Scope", edge, Vector2.zero, new Vector2(4000, i % 2 == 0 ? 330 : 520), Color.clear, Ui.Fade); shades[i].rectTransform.pivot = new Vector2(0.5f, 0); shades[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 90 * i); shades[i].transform.SetAsFirstSibling(); } sightText = Ui.Label(root, "", 16, Bright, C, new Vector2(0, -60), new Vector2(240, 26), TextAnchor.MiddleCenter, true);
            hitMarks = new Image[4]; for (int i = 0; i < 4; i++) { hitMarks[i] = Ui.Panel(cross, "Hit", C, Quaternion.Euler(0, 0, 45 + 90 * i) * Vector2.right * 21, new Vector2(15, 3), Color.white); hitMarks[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45 + 90 * i); hitMarks[i].enabled = false; }
            var ringBox = new Vector2(190, 190); Arc(root, new Color(0, 0, 0, 0.5f), 0.32f, 58, ringBox); heat = Arc(root, Ui.Teal, 0.32f, 58, ringBox); heatLine = Arc(root, Ui.Amber, 0.006f, 58 - 0.32f * 360 * 0.7f, new Vector2(204, 204)); heatLine.enabled = !b1 && !live; // B1은 열 대신 탄창을 그린다
            heatText = Ui.Label(root, "0", 25, Ui.Text, C, new Vector2(150, -2), new Vector2(110, 34), TextAnchor.MiddleLeft, true); unit = Ui.Label(root, b1 ? "탄" : "열 %", 16, Ui.Dim, C, new Vector2(150, -26), new Vector2(110, 22), TextAnchor.MiddleLeft);
            Arc(root, new Color(0, 0, 0, 0.42f), 0.2f, 216, new Vector2(170, 170)); en = Arc(root, new Color(0.62f, 0.8f, 1f, 0.95f), 0.2f, 216, new Vector2(170, 170)); enText = Ui.Label(root, "EN", 16, Ui.Dim, C, new Vector2(-138, -2), new Vector2(60, 22), TextAnchor.MiddleRight);
            // 목표
            root = canvas.transform;
            goalBack = Ui.Panel(root, "GoalBack", new Vector2(0, 1), new Vector2(48, -48), new Vector2(300, 78), new Color(0.03f, 0.045f, 0.065f, 0.76f)); goal = Ui.Label(root, "", 28, Ui.Text, new Vector2(0, 1), new Vector2(66, -52), new Vector2(720, 40), TextAnchor.UpperLeft, true); goalSub = Ui.Label(root, "", 22, Bright, new Vector2(0, 1), new Vector2(66, -92), new Vector2(720, 32)); goalBar = Ui.Panel(root, "GoalBar", new Vector2(0, 1), new Vector2(48, -54), new Vector2(5, 66), Ui.Teal);
            // 기체 상태
            root = war;
            var st = Ui.Panel(root, "State", new Vector2(0, 0), new Vector2(48, 44), new Vector2(430, 142), Ui.Ink).transform; hpText = Ui.Label(st, "", 32, Ui.Text, new Vector2(0, 1), new Vector2(136, -16), new Vector2(280, 40), TextAnchor.MiddleLeft, true); hp = Ui.Bar(st, new Vector2(0, 1), new Vector2(136, -64), new Vector2(272, 14), Ui.Teal); dash = Ui.Bar(st, new Vector2(0, 1), new Vector2(136, -86), new Vector2(272, 7), new Color(0.62f, 0.8f, 1f)); ammo = Ui.Label(st, "", 18, Ui.Dim, new Vector2(0, 1), new Vector2(136, -100), new Vector2(290, 28), TextAnchor.MiddleLeft);
            void Body(Zone z, float x, float y, float w, float h) => parts[z] = Ui.Panel(st, z.ToString(), new Vector2(0, 0), new Vector2(x, y), new Vector2(w, h), Ui.Teal);
            Body(Zone.Head, 55, 111, 18, 16); Body(Zone.Core, 45, 67, 38, 40); Body(Zone.ArmL, 25, 56, 15, 50); Body(Zone.ArmR, 88, 56, 15, 50); Body(Zone.Legs, 43, 15, 42, 48);
            // 무기
            var wb = Ui.Panel(root, "Weapons", new Vector2(1, 0), new Vector2(-48, 44), new Vector2(390, 227), Ui.Ink).transform; int row = 0;
            void Weapon(string name, string key, System.Func<float> ready, System.Func<bool> lost) { float y = -14 - row++ * 41; var n = Ui.Label(wb, name, 21, Ui.Text, new Vector2(0, 1), new Vector2(20, y), new Vector2(220, 28), TextAnchor.MiddleLeft); var k = Ui.Label(wb, key, 18, Ui.Dim, new Vector2(1, 1), new Vector2(-20, y), new Vector2(160, 28), TextAnchor.MiddleRight); var b = Ui.Bar(wb, new Vector2(0, 1), new Vector2(20, y - 29), new Vector2(350, 6), Ui.Teal); weapons.Add((n, k, b, ready, lost)); }
            if (b1) { Weapon("마크스맨", "fire", () => player.Rounds > 0 && !player.Reloading ? 1 : 0, () => player.Mech.Broken(Zone.ArmR)); Weapon("블레이드", "saber", () => player.SaberReady, () => player.Mech.Broken(Zone.ArmL)); Weapon("탄창 갈기", "vent", () => player.Loaded, () => false); }
            else { if (live) { Weapon("기관단총", "fire", () => player.Reloading ? player.Loaded : player.Left / (float)Mathf.Max(1, player.Mag * (Balance.Weapons["SMG"].Packs + 1)), () => player.Thrown || player.Mech.Broken(Zone.ArmR)); gunName = weapons[weapons.Count - 1].name; } else Weapon("빔 라이플", "fire", () => player.RifleReady, () => player.Mech.Broken(Zone.ArmR)); Weapon("빔 세이버", "saber", () => player.SaberReady, () => player.Mech.Broken(Zone.ArmL)); Weapon("냉각 탱크", "coolant", () => player.CoolantReady, () => player.Tanks == 0); }
            Weapon("다연장 미사일", "missile", () => player.SwarmReady, () => false); Weapon("채프 · 플레어", "flare", () => player.Flares > 0 ? 1 : player.FlareFill, () => false); flareName = weapons[weapons.Count - 1].name;
            focusText = Ui.Label(root, "", 20, Ui.Dim, new Vector2(1, 0), new Vector2(-52, 281), new Vector2(420, 30), TextAnchor.MiddleRight);
            // 경고, 안내, 큰 글자
            warn = Ui.Label(root, "", 27, Ui.Red, C, new Vector2(0, -128), new Vector2(700, 40), TextAnchor.MiddleCenter, true); callBack = Ui.Panel(root, "CallBack", C, new Vector2(0, -170), new Vector2(200, 36), new Color(0.02f, 0.03f, 0.045f, 0.78f)); call = Ui.Label(root, "", 23, Ui.Amber, C, new Vector2(0, -170), new Vector2(700, 34), TextAnchor.MiddleCenter, true); warnArrow = Ui.Box(root, "WarnArrow", C, Vector2.zero, new Vector2(300, 300)); Ui.Panel(warnArrow, "A", new Vector2(0.5f, 1), Vector2.zero, new Vector2(54, 6), Ui.Red); warnArrow.gameObject.SetActive(false);
            root = canvas.transform; var hb = Ui.Panel(root, "Hint", C, new Vector2(0, -238), new Vector2(860, 52), new Color(0.02f, 0.035f, 0.05f, 0.72f)); hintGroup = hb.gameObject.AddComponent<CanvasGroup>(); hint = Ui.Label(hb.transform, "", 24, Ui.Text, C, Vector2.zero, new Vector2(840, 40), TextAnchor.MiddleCenter);
            var bb = Ui.Box(root, "Big", C, new Vector2(0, 250), new Vector2(1400, 160)); bigGroup = bb.gameObject.AddComponent<CanvasGroup>(); big = Ui.Label(bb, "", 54, Ui.Text, C, new Vector2(0, 18), new Vector2(1400, 80), TextAnchor.MiddleCenter, true); bigSub = Ui.Label(bb, "", 25, Bright, C, new Vector2(0, -34), new Vector2(1400, 40), TextAnchor.MiddleCenter);
            // 무전
            radioBox = Ui.Box(root, "Radio", new Vector2(0.5f, 0), new Vector2(0, 58), new Vector2(880, 128)); radioGroup = radioBox.gameObject.AddComponent<CanvasGroup>(); Ui.Image(radioBox, new Color(0.02f, 0.035f, 0.05f, 0.8f)); radioTint = Ui.Panel(radioBox, "Tint", new Vector2(0, 0.5f), Vector2.zero, new Vector2(4, 128), Ui.Teal);
            var mask = Ui.Panel(radioBox, "Face", new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(112, 112), new Color(0.09f, 0.12f, 0.15f, 1)); mask.gameObject.AddComponent<RectMask2D>(); radioFace = Ui.Box(mask.transform, "Art", new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(200, 250)).gameObject.AddComponent<RawImage>(); radioFace.raycastTarget = false; radioMark = Ui.Label(mask.transform, "", 52, Ui.Text, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(112, 112), TextAnchor.MiddleCenter, true);
            radioName = Ui.Label(radioBox, "", 21, Ui.Teal, new Vector2(0, 1), new Vector2(144, -12), new Vector2(700, 28), TextAnchor.MiddleLeft, true); radioText = Ui.Label(radioBox, "", 26, Ui.Text, new Vector2(0, 1), new Vector2(144, -42), new Vector2(715, 84)); radioGroup.alpha = 0; bigGroup.alpha = 0; hintGroup.alpha = 0;
        }
        /// <summary>화면 가운데를 둘러싼 부분 원. start는 위에서 시계 방향으로 잰 각도, amount는 원 전체에 대한 길이</summary>
        static Image Arc(Transform root, Color c, float amount, float start, Vector2 size)
        {
            var i = Ui.Panel(root, "Arc", new Vector2(0.5f, 0.5f), Vector2.zero, size, c, Ui.Arc); i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Radial360; i.fillOrigin = (int)Image.Origin360.Top; i.fillClockwise = true; i.fillAmount = amount; i.rectTransform.localRotation = Quaternion.Euler(0, 0, -start); return i;
        }
        public void Goal(string text, string sub = "") { goal.text = text; goalSub.text = sub; }
        public void GoalSub(string sub) => goalSub.text = sub;
        public void Focus() => Hint("세아 — 그 기체의 다리부터 노린다", 2);
        Vector3? way; string wayName; RectTransform wayBox; Text wayText;
        /// <summary>가야 할 곳 표시. null이면 지운다</summary>
        public void Point(Vector3? at, string name) { way = at; wayName = name; }
        void Way()
        {
            if (!wayBox) { wayBox = Ui.Box(canvas.transform, "Way", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 60)); var d = Ui.Panel(wayBox, "D", new Vector2(0.5f, 0), Vector2.zero, new Vector2(16, 16), Ui.Teal); d.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); wayText = Ui.Label(wayBox, "", 20, Ui.Teal, new Vector2(0.5f, 1), new Vector2(0, 4), new Vector2(240, 30), TextAnchor.MiddleCenter, true); }
            wayBox.gameObject.SetActive(way.HasValue); if (!way.HasValue) return; var p = way.Value + Vector3.up * 2.2f; var v = (CameraRig.I ? CameraRig.I.Cam : Camera.main).WorldToViewportPoint(p); if (v.z < 0) { v.x = 1 - v.x; v.y = 0; } v.x = Mathf.Clamp(v.x, 0.05f, 0.95f); v.y = Mathf.Clamp(v.y, 0.2f, 0.9f);
            wayBox.anchoredPosition = new Vector2((v.x - 0.5f) * area.rect.width, (v.y - 0.5f) * area.rect.height); wayText.text = $"{wayName} {Vector3.Distance(way.Value, player ? player.transform.position : Camera.main.transform.position):0}m";
        }
        public void Big(string text, string sub, float time = 3.2f) { big.text = text; bigSub.text = sub; bigUntil = Time.unscaledTime + time; }
        public void Hint(string text, float time = 6) { hint.text = text; hintUntil = text == "" ? 0 : Time.time + time; }
        /// <param name="weak">방열판이 열린 순간을 맞혔다</param>
        public void Hit(bool broke, bool weak = false) { hitUntil = Time.time + (broke ? 0.32f : weak ? 0.24f : 0.14f); hitBreak = broke || weak; }
        /// <summary>내가 맞혔다. 머리는 노랗게, 멈추게 한 한 발은 붉고 크게 표시한다</summary>
        public void Struck(bool down, bool head) { int k = down ? 2 : head ? 1 : 0; if (Time.time < struckUntil && struck > k) return; struck = k; struckAt = Time.time; struckUntil = Time.time + (down ? 0.5f : head ? 0.26f : 0.16f); }
        // 조준점은 지금 탄이 퍼지는 만큼 벌어진다. 정조준이면 둘레가 어두워지고 거리와 배율이 보인다
        void Sight()
        {
            float s = player.Sights, open = Mathf.Tan(player.Spread * Mathf.Deg2Rad) / Mathf.Tan(CameraRig.I.Cam.fieldOfView / 2 * Mathf.Deg2Rad) * area.rect.height / 2; open = Mathf.Clamp(open, 0, 150) + Mathf.Lerp(12, 7, s);
            for (int i = 0; i < 4; i++) { var r = ticks[i].rectTransform; var d = r.anchoredPosition.normalized; r.anchoredPosition = d * Mathf.Lerp(r.anchoredPosition.magnitude, open + 5, 1 - Mathf.Exp(-26 * Time.deltaTime)); shades[i].color = new Color(0, 0, 0, 0.6f * s); }
            sightText.text = s > 0.5f ? $"{Vector3.Distance(CameraRig.I.AimPoint, player.Mech.Center):0}m · {CameraRig.I.Zoom:0.0}×" : "";
        }
        public void HurtFrom(Vector3 from)
        {
            var b = Ui.Box(canvas.transform, "From", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(430, 430)); var i = Ui.Panel(b, "A", new Vector2(0.5f, 1), Vector2.zero, new Vector2(110, 7), Ui.Red); hits.Add((i, Time.time + 0.9f, from));
        }
        static float Bearing(Vector3 from) { var cam = CameraRig.I; var d = from - cam.Target.transform.position; return Vector3.SignedAngle(Quaternion.Euler(0, cam.Yaw, 0) * Vector3.forward, new Vector3(d.x, 0, d.z), Vector3.up); }
        static Color Health(float k, bool broken) => broken ? new Color(0.32f, 0.12f, 0.12f) : k > 0.6f ? Ui.Teal : k > 0.3f ? Ui.Amber : Ui.Red;

        void LateUpdate()
        {
            group.alpha = Time.time < blinkUntil ? 0 : Mathf.MoveTowards(group.alpha, Hidden ? 0 : 1, Time.unscaledDeltaTime * 4); player = PlayerPilot.I; if (plain || quiet) { Words(); Way(); Backward(); return; } if (!player || !CameraRig.I) return;
            var m = player.Mech; var h = m.Heat; float t = Time.time;
            // 열
            heat.fillAmount = 0.32f * h.Ratio; heat.color = h.Overheated ? (Mathf.Repeat(t * 6, 1) < 0.5f ? Ui.Red : new Color(0.5f, 0.1f, 0.1f)) : h.Ratio >= Balance.Overcharge ? Color.Lerp(Ui.Amber, Ui.Red, Mathf.InverseLerp(0.7f, 1, h.Ratio)) : Ui.Teal; heatText.text = h.Overheated ? "과열" : h.Venting ? $"{h.Percent} ▼" : h.Percent.ToString(); heatText.color = h.Overheated ? Ui.Red : h.Ratio >= Balance.Overcharge ? Ui.Amber : Ui.Text;
            if (b1) { float k = player.Reloading ? player.Loaded : player.Rounds / (float)player.Mag; heat.fillAmount = 0.32f * k; heat.color = player.Reloading ? Ui.Dim : player.Rounds <= 3 ? Ui.Amber : Ui.Teal; heatText.text = player.Reloading ? "장전" : player.Rounds.ToString(); heatText.color = player.Reloading || player.Rounds <= 3 ? Ui.Amber : Ui.Text; }
            if (live) // 총을 든 동안은 탄창을 그리고, 총을 버렸거나 뜨거우면 열을 그린다
            {
                bool gun = !player.Thrown && !h.Overheated && !h.Venting; heatLine.enabled = !gun; unit.text = gun ? "탄" : "열 %"; if (gun) { bool low = player.Rounds <= 10; heat.fillAmount = 0.32f * (player.Reloading ? player.Loaded : player.Rounds / (float)player.Mag); heat.color = player.Reloading ? Ui.Dim : low ? Ui.Amber : Ui.Teal; heatText.text = player.Reloading ? "장전" : player.Rounds.ToString(); heatText.color = player.Reloading || low ? Ui.Amber : Ui.Text; }
                gunName.text = player.Thrown ? "기관단총" : $"기관단총  {player.Rounds} / {player.Reserve}";
            }
            en.fillAmount = 0.2f * player.EN / Balance.EnMax; en.color = player.Drained ? Ui.Red : new Color(0.62f, 0.8f, 1f, 0.95f); enText.color = player.Drained ? Ui.Red : Ui.Dim; dash.fillAmount = player.EN / Balance.EnMax;
            hp.fillAmount = m.HP / m.MaxHP; hp.color = Health(m.HP / m.MaxHP, false); hpText.text = $"{m.Label}  {Mathf.CeilToInt(m.HP)}"; ammo.text = player.InRepair ? "수리 중" : m.Kneeling ? "다리 파손 · 이동 불가" : m.Broken(Zone.ArmR) ? b1 || live ? "오른팔 파손 · 총 없음" : "오른팔 파손 · 라이플 없음" : m.Broken(Zone.ArmL) ? b1 ? "왼팔 파손 · 칼 없음" : "왼팔 파손 · 세이버 없음" : h.Venting ? "방열 중 · 장갑 약화" : player.Thrown ? "탄 소진 · 총 버림" : "이상 없음"; ammo.color = player.InRepair ? Ui.Teal : m.LostLimbs > 0 ? Ui.Red : h.Venting || player.Thrown ? Ui.Amber : Ui.Dim;
            foreach (var p in parts) p.Value.color = Health(p.Key == Zone.Core ? m.HP / m.MaxHP : m.PartRatio(p.Key), m.Broken(p.Key));
            foreach (var w in weapons) { bool lost = w.lost(); float r = lost ? 0 : w.ready(); w.bar.fillAmount = r; w.bar.color = r >= 1 ? Ui.Teal : Ui.Dim; w.name.color = lost ? Ui.Red : r >= 1 && h.CanFire ? Ui.Text : Ui.Dim; string k = w.key.text; if (k == "fire" || k == "saber" || k == "pod" || k == "coolant" || k == "vent" || k == "missile" || k == "flare") w.key.gameObject.name = k; w.key.text = lost ? w.key.gameObject.name == "fire" && player.Thrown ? "버림" : k == "coolant" || w.key.gameObject.name == "coolant" ? "없음" : "파손" : GameInput.Key(w.key.gameObject.name); }
            flareName.text = $"채프 · 플레어  ×{player.Flares}"; flareName.color = player.Flares > 1 ? Ui.Text : player.Flares == 1 ? Ui.Amber : Ui.Red;
            var ally = AllyPilot.I; focusText.text = ally && ally.Active ? ally.FocusOn ? "세아 · 집중 공격 중" : ally.FocusReady >= 1 ? $"세아 · {GameInput.Key("focus")} 집중 공격" : $"세아 · 재장전 {Mathf.CeilToInt((1 - ally.FocusReady) * Balance.AllyFocusCooldown)}초" : "";
            for (int i = 0; i < Wards.Count; i++)
            {
                if (i == guard.Count) guard.Add(Guard(-42 - i * 70)); var w = Wards[i]; var g = guard[i]; bool hit = t - w.LastHurt < 0.8f; g.text.text = $"{w.Label} {Mathf.CeilToInt(w.Ratio * 100)}%"; g.text.color = hit ? Ui.Red : Ui.Text; g.bar.fillAmount = w.Ratio; g.bar.color = t - w.LastHurt < 0.4f || w.Ratio <= 0.5f ? Ui.Red : Ui.Amber;
            }
            // 명중, 경고
            Sight(); { bool hot = t < struckUntil; float grow = hot ? Mathf.Lerp(1.5f, 1, (t - struckAt) / 0.09f) * (struck == 2 ? 1.6f : struck == 1 ? 1.2f : 1) : 1; for (int i = 0; i < 4; i++) { hitMarks[i].enabled = hot || t < hitUntil; hitMarks[i].color = hot && struck == 2 ? Ui.Red : hot && struck == 1 || hitBreak && t < hitUntil ? Ui.Amber : Color.white; hitMarks[i].rectTransform.anchoredPosition = Quaternion.Euler(0, 0, 45 + 90 * i) * Vector2.right * 21 * grow; hitMarks[i].rectTransform.sizeDelta = new Vector2(15 * grow, struck == 2 && hot ? 4 : 3); } }
            bool alarm = player.LockWarning; bool chased = Projectile.Chasing(m, out _, out _) > 0; warn.text = chased ? player.Flares > 0 ? $"유도탄 — {GameInput.Key("flare")} 채프 · 플레어" : $"유도탄 — {GameInput.Key("roll")} 구르기" : alarm ? "조준당함" : h.Overheated ? $"과열 — {GameInput.Key("vent")} 방열" : ""; warnArrow.gameObject.SetActive(alarm); if (alarm) warnArrow.localRotation = Quaternion.Euler(0, 0, -Bearing(player.WarnFrom));
            var alarms = Alarms.I; call.text = alarms ? alarms.Caption : ""; call.color = alarms && alarms.Grave ? Ui.Red : Ui.Amber; callBack.enabled = call.text != ""; callBack.rectTransform.sizeDelta = new Vector2(call.preferredWidth + 36, 36); // 기체가 읽어 주는 경보를 글로도 보여 준다
            hurtShade.color = new Color(0.65f, 0.04f, 0.03f, Mathf.Clamp01(1 - (t - m.LastHurt) * 2.4f) * 0.16f + (m.HP < m.MaxHP * 0.25f ? 0.05f + 0.03f * Mathf.Sin(t * 5) : 0)); repairShade.color = new Color(0.2f, 0.9f, 0.7f, Mathf.MoveTowards(repairShade.color.a, player.InRepair ? 0.16f : 0, Time.deltaTime));
            for (int i = hits.Count - 1; i >= 0; i--) { var x = hits[i]; if (t > x.until) { Destroy(x.i.transform.parent.gameObject); hits.RemoveAt(i); continue; } x.i.transform.parent.localRotation = Quaternion.Euler(0, 0, -Bearing(x.from)); x.i.color = Ui.Alpha(Ui.Red, (x.until - t) / 0.9f); }
            Words(); Marks(); Way(); Backward(); Swarmed(); Praise();
        }
        // ---------------------------------------------------------------- 완벽 회피, 연속 베기
        Text cheer, cheerSub, combo; CanvasGroup cheerGroup; float cheerUntil, cheerAt, comboAt; int chain; float chainUntil;
        /// <summary>잘했을 때 가운데 위에 잠깐 크게 띄운다</summary>
        public void Cheer(string text, string sub = "") { Dress(); cheer.text = text; cheerSub.text = sub; cheerAt = Time.unscaledTime; cheerUntil = cheerAt + 1.2f; }
        void Dress()
        {
            if (cheer) return; var C = new Vector2(0.5f, 0.5f);
            var box = Ui.Box(canvas.transform, "Cheer", C, new Vector2(0, 118), new Vector2(700, 90)); cheerGroup = box.gameObject.AddComponent<CanvasGroup>(); cheer = Ui.Label(box, "", 44, new Color(0.7f, 0.95f, 1), C, new Vector2(0, 12), new Vector2(700, 60), TextAnchor.MiddleCenter, true); cheerSub = Ui.Label(box, "", 21, Bright, C, new Vector2(0, -26), new Vector2(700, 30), TextAnchor.MiddleCenter); cheerGroup.alpha = 0;
            combo = Ui.Label(war, "", 34, Ui.Amber, C, new Vector2(262, 62), new Vector2(200, 50), TextAnchor.MiddleLeft, true);
        }
        /// <summary>칼이 닿은 수를 이어 센다</summary>
        public void Chain() { chain = Time.time < chainUntil ? chain + 1 : 1; chainUntil = Time.time + 2; comboAt = Time.unscaledTime; }
        void Praise()
        {
            Dress();
            float left = cheerUntil - Time.unscaledTime; cheerGroup.alpha = Mathf.Clamp01(left / 0.4f); cheerGroup.transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1, (Time.unscaledTime - cheerAt) / 0.12f);
            combo.text = Time.time < chainUntil && chain > 1 ? $"{chain} 연타" : ""; combo.transform.localScale = Vector3.one * Mathf.Lerp(1.4f, 1, (Time.unscaledTime - comboAt) / 0.12f); if (player.Countering) foreach (var t in ticks) t.color = new Color(0.6f, 0.95f, 1); else foreach (var t in ticks) t.color = new Color(1, 1, 1, 0.85f);
        }
        Text flareName; RectTransform cone; readonly List<(RectTransform box, Text count)> diamonds = new List<(RectTransform, Text)>(); readonly Dictionary<Mech, float> caught = new Dictionary<Mech, float>();
        // 다연장 미사일이 적을 찾는 넓이와, 잡은 적마다 마름모와 그 적에게 갈 발수를 그린다
        void Swarmed()
        {
            if (!cone) { cone = Ui.Box(canvas.transform, "Cone", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100)); cone.SetAsFirstSibling(); for (int i = 0; i < 12; i++) { var spoke = Ui.Box(cone, "Spoke", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); Ui.Fill(spoke); spoke.localRotation = Quaternion.Euler(0, 0, 30 * i + 15); Ui.Panel(spoke, "Dash", new Vector2(0.5f, 1), Vector2.zero, new Vector2(30, 2), Ui.Alpha(Ui.Teal, 0.75f)); } }
            cone.gameObject.SetActive(player.Seeking); var cam = CameraRig.I.Cam; if (player.Seeking) cone.sizeDelta = Vector2.one * Mathf.Min(area.rect.height * 0.92f, Mathf.Tan(player.Swarm.LockAngle * Mathf.Deg2Rad) / Mathf.Tan(cam.fieldOfView / 2 * Mathf.Deg2Rad) * area.rect.height); else caught.Clear();
            int n = player.Locks.Count; for (int i = 0; i < Mathf.Max(n, diamonds.Count); i++)
            {
                if (i == diamonds.Count) { var b = Ui.Box(canvas.transform, "SwarmLock", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52, 52)); b.SetAsFirstSibling(); var turn = Ui.Fill(Ui.Box(b, "Turn", Vector2.zero, Vector2.zero, Vector2.zero)); turn.localRotation = Quaternion.Euler(0, 0, 45); foreach (var at in new[] { (new Vector2(0.5f, 0), new Vector2(52, 3)), (new Vector2(0.5f, 1), new Vector2(52, 3)), (new Vector2(0, 0.5f), new Vector2(3, 52)), (new Vector2(1, 0.5f), new Vector2(3, 52)) }) Ui.Panel(turn, "Side", at.Item1, Vector2.zero, at.Item2, Ui.Teal); diamonds.Add((b, Ui.Label(b, "", 19, Ui.Teal, new Vector2(0.5f, 0), new Vector2(0, -34), new Vector2(80, 26), TextAnchor.MiddleCenter, true))); }
                var d = diamonds[i]; if (i >= n || !player.Locks[i].Mech) { d.box.gameObject.SetActive(false); continue; } var l = player.Locks[i]; if (!caught.TryGetValue(l.Mech, out var since)) caught[l.Mech] = since = Time.time; var v = cam.WorldToViewportPoint(l.Point); d.box.gameObject.SetActive(v.z > 0);
                d.box.anchoredPosition = new Vector2((v.x - 0.5f) * area.rect.width, (v.y - 0.5f) * area.rect.height); d.box.localScale = Vector3.one * Mathf.Lerp(2.2f, 1, (Time.time - since) / 0.16f); d.count.text = $"×{player.Swarm.Count / n + (i < player.Swarm.Count % n ? 1 : 0)}";
            }
        }
        // 목표, 큰 글자, 안내, 무전. 싸움이 없는 미션에서도 쓴다
        void Words()
        {
            goalBack.enabled = goalBar.enabled = goal.text != ""; goalBack.rectTransform.sizeDelta = new Vector2(Mathf.Max(goal.preferredWidth, goalSub.preferredWidth) + 40, goalSub.text == "" ? 48 : 78);
            bigGroup.alpha = Mathf.MoveTowards(bigGroup.alpha, Time.unscaledTime < bigUntil ? 1 : 0, Time.unscaledDeltaTime * 3); hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, Time.time < hintUntil ? 1 : 0, Time.deltaTime * 4); Talk();
        }
        RectTransform wards; (Text, Image) Guard(float y)
        {
            if (!wards) { wards = Ui.Fill(Ui.Box(canvas.transform, "Wards", Vector2.zero, Vector2.zero, Vector2.zero)); wards.gameObject.SetActive(!quiet); } var root = wards; var at = new Vector2(1, 1); Ui.Panel(root, "WardBack", at, new Vector2(-40, y), new Vector2(354, 62), new Color(0.03f, 0.045f, 0.065f, 0.5f)); var text = Ui.Label(root, "", 21, Ui.Text, at, new Vector2(-52, y - 4), new Vector2(330, 30), TextAnchor.MiddleRight); var bar = Ui.Bar(root, at, new Vector2(-52, y - 40), new Vector2(330, 12), Ui.Amber); bar.fillOrigin = 1; return (text, bar);
        }
        void Talk()
        {
            var l = Radio ? Radio.Current : null; bool on = l != null && Radio.Shown >= 0; radioGroup.alpha = Mathf.MoveTowards(radioGroup.alpha, on ? 1 : 0, Time.deltaTime * 8); if (!on) return;
            var who = Story.Now.Who(l.Who); radioName.text = who.Name; radioName.color = radioTint.color = who.Color; radioText.fontSize = Mathf.RoundToInt(26 * Settings.SubtitleScale); radioText.text = Radio.CurrentText; radioMark.text = Portraits.Show(radioFace, l.Who, l.Mood, 98) ? "" : who.Name.Substring(0, 1); radioMark.color = who.Color; // 그림이 없는 사람은 이름 첫 글자
        }
        readonly List<Mark> onScreen = new List<Mark>();
        void Marks()
        {
            var cam = CameraRig.I.Cam; int n = 0; onScreen.Clear();
            foreach (var (mech, title, life) in Foes())
            {
                if (n == marks.Count) marks.Add(NewMark()); var k = marks[n++]; var v = cam.WorldToViewportPoint(mech.Center + Vector3.up * 3.2f); bool seen = v.z > 0 && v.x > 0.02f && v.x < 0.98f && v.y > 0.04f && v.y < 0.97f; k.Box.gameObject.SetActive(seen); k.Arrow.gameObject.SetActive(!seen); var c = Settings.Enemy;
                if (!seen) { float b = Bearing(mech.transform.position); k.Arrow.localRotation = Quaternion.Euler(0, 0, -b); k.Tri.color = Ui.Alpha(c, 0.8f); continue; }
                var size = area.rect.size; k.At = new Vector2((v.x - 0.5f) * size.x, (v.y - 0.5f) * size.y); float d = k.Far = Vector3.Distance(mech.transform.position, player.transform.position); onScreen.Add(k); k.Name.text = CameraRig.I.AimAt && CameraRig.I.AimAt.Owner == mech ? $"{title}  {d:0}m" : $"{d:0}m"; k.Name.color = AllyPilot.I && AllyPilot.I.FocusOn == mech ? Ui.Teal : Ui.Text; k.Hp.fillAmount = life; k.Hp.color = c; if (mech.VentWeak > 0 && mech.Heat.Venting) { k.Name.text = $"방열 중  {d:0}m"; k.Name.color = Ui.Amber; } k.Poise.transform.parent.gameObject.SetActive(mech.PoiseMax > 0); k.Poise.fillAmount = mech.Stunned ? 1 : mech.PoiseMax > 0 ? mech.Poise / mech.PoiseMax : 0; k.Poise.color = mech.Stunned && Mathf.Repeat(Time.time * 5, 1) < 0.5f ? Color.white : Ui.Amber; if (mech.Stunned || mech.Down) { k.Name.text = $"{(mech.Down ? "넘어짐" : "무방비")}  {d:0}m"; k.Name.color = Ui.Amber; } if (d < 30 && Finisher.Allowed(mech) && Finisher.Ripe(mech)) { k.Name.text = $"{(mech.Gentle ? "무장 해제" : "마무리")}  {d:0}m"; k.Name.color = Ui.Amber; if (Mathf.Repeat(Time.time * 4, 1) < 0.5f) k.Hp.color = Color.white; }
                Zone[] z = { Zone.Head, Zone.ArmL, Zone.ArmR, Zone.Legs }; for (int i = 0; i < 4; i++) k.Pips[i].color = mech.Broken(z[i]) ? new Color(0.25f, 0.25f, 0.28f, 0.9f) : Color.Lerp(Ui.Red, Color.white, mech.PartRatio(z[i]));
            }
            // 겹치면 먼 적의 표시를 위로 쌓는다
            onScreen.Sort((a, b) => a.Far.CompareTo(b.Far)); for (int i = 0; i < onScreen.Count; i++)
            {
                var k = onScreen[i]; float y = k.At.y; for (int turn = 0; turn < i; turn++) for (int j = 0; j < i; j++) { var o = onScreen[j]; float top = o.At.y + o.Lift; if (Mathf.Abs(o.At.x - k.At.x) < 128 && Mathf.Abs(top - y) < 50) y = top + 50; }
                k.Lift = Mathf.Lerp(k.Lift, y - k.At.y, 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime)); k.Box.anchoredPosition = k.At + Vector2.up * k.Lift;
            }
            for (int i = n; i < marks.Count; i++) { marks[i].Box.gameObject.SetActive(false); marks[i].Arrow.gameObject.SetActive(false); }
        }
        // 표시할 상대: 적과 파수. 파수의 막대는 조종석이 견딜 수 있는 정도다
        static IEnumerable<(Mech, string, float)> Foes()
        {
            foreach (var e in EnemyPilot.All) if (!e.Mech.Stopped && e.Active && e.Leave == null && !(e.Silent > 0 && PlayerPilot.I && Vector3.Distance(e.transform.position, PlayerPilot.I.transform.position) > e.Silent)) yield return (e.Mech, e.Spec.Name, e.Mech.HP / e.Mech.MaxHP);
            if (Fortress.I && Fortress.I.Active && Fortress.I.Now < 2) yield return (Fortress.I.Mech, $"R-7 · {(Fortress.I.Now == 0 ? "오른쪽" : "왼쪽")} 코어{(Fortress.I.Open ? "" : " 닫힘")}", Fortress.I.Left);
            foreach (var p in PasuPilot.All) if (!p.Mech.Stopped && !p.Friend) yield return (p.Mech, p.Pilot < 0.999f ? $"파수 · 조종석 {Mathf.CeilToInt(p.Pilot * 100)}%" : "파수", p.Pilot);
        }
        Mark NewMark()
        {
            var C = new Vector2(0.5f, 0.5f); var m = new Mark { Box = Ui.Box(canvas.transform, "Enemy", C, Vector2.zero, new Vector2(180, 40)) }; m.Box.SetAsFirstSibling(); m.Name = Ui.Label(m.Box, "", 17, Ui.Text, new Vector2(0.5f, 1), new Vector2(0, 8), new Vector2(260, 22), TextAnchor.MiddleCenter); m.Hp = Ui.Bar(m.Box, new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(120, 7), Ui.Red); m.Poise = Ui.Bar(m.Box, new Vector2(0.5f, 1), new Vector2(0, -25), new Vector2(120, 4), Ui.Amber);
            m.Pips = new Image[4]; string[] name = { "머리", "왼팔", "오른팔", "다리" }; for (int i = 0; i < 4; i++) m.Pips[i] = Ui.Panel(m.Box, name[i], new Vector2(0.5f, 1), new Vector2(-45 + i * 30, -32), new Vector2(26, 4), Color.white);
            m.Arrow = Ui.Box(canvas.transform, "Arrow", C, Vector2.zero, new Vector2(560, 560)); m.Tri = Ui.Panel(m.Arrow, "T", new Vector2(0.5f, 1), Vector2.zero, new Vector2(12, 22), Ui.Red); return m;
        }
    }
}
