using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>전투가 있는 미션의 공통 부분: 기체와 화면을 준비하고, 상황에 맞는 무전을 보내고, 기록을 세고, 지면 실패 화면을 띄운다.</summary>
    public abstract class Mission : MonoBehaviour
    {
        public static Mission I { get; private set; }
        public PlayerPilot Player { get; private set; } public Radio Radio { get; private set; } public bool Won { get; protected set; } public bool Lost { get; private set; } /// <summary>진 까닭. 자동 시험의 기록에 남긴다</summary>
        public string Why { get; private set; } = ""; public bool Over => Won || Lost;
        /// <summary>장면이 조종을 잠시 가져갔다</summary>
        public bool Talking { get; protected set; }
        public abstract string StageName { get; } protected abstract bool Fighting { get; } protected abstract string MechTip { get; }
        /// <summary>지금 가야 할 곳과, 적이 있어도 먼저 가야 하는지. 자동 시험이 쓴다</summary>
        public virtual Vector3? Errand => null; /// <summary>자동 시험이 다 왔다고 보고 멈추는 거리(m). 경유지를 넘기는 거리도 이것을 쓴다. 두 값이 다르면 그 사이에서 멈춰 선다</summary>
        public const float Arrive = 4; public virtual bool Urgent => false; public virtual bool CanUse => false;
        /// <summary>적 목록에 없는 상대를 쏠 때 겨눌 곳. 쏘면 안 되는 때는 null</summary>
        public virtual Vector3? Mark => null; /// <summary>적이 있든 없든 여기에 서 있는다. 자동 시험이 쓴다</summary>
        public virtual Vector3? Stand => null;
        /// <summary>싸움이 없는 미션에서 지금 손으로 할 일(크레인 따위). 자동 시험이 쓴다</summary>
        public virtual GameInput.State? Hands => null; /// <summary>카야가 탄 기체. 장면이 준비되기 전에는 null</summary>
        public Mech Kaya => me;
        /// <summary>지금은 쏘지 않아야 한다. 자동 시험이 쓴다</summary>
        public virtual bool Cease => false;
        /// <summary>자동 시험의 기록에 덧붙일 말</summary>
        public virtual string Note => "";
        public float Guarded => Ward.All.Count == 0 ? 1 : Ward.All.Min(w => w.Ratio);

        protected MapMarkers marks; protected Hud hud; protected AllyPilot ally; protected Mech me; protected CameraRig cam; protected float began, baseTime; protected int lastHeat, heatAtDown; protected bool enemySeen, finishedByMe; static bool toldSwap;
        int maxHeat, overheats, hotShots, shots, legs, weak, reloads; protected static float carriedTime; static Game.Report carried;
        protected bool Alive => !Lost; protected static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        protected virtual void Awake() { I = this; Balance.Load(); }
        protected virtual void OnDestroy() { if (I == this) I = null; EnemyPilot.OnAim -= Aimed; EnemyPilot.OnOpen -= Opened; EnemyPilot.OnTell -= Told; }

        /// <summary>카야의 기체, 화면, 무전을 놓는다. fresh가 아니면 체크포인트 앞의 기록을 이어 센다</summary>
        protected void Enter(Vector3 at, Quaternion look, bool fresh)
        {
            Radio = gameObject.AddComponent<Radio>(); hud = Hud.Create(); hud.Radio = Radio; foreach (var w in Ward.All) hud.Wards.Add(w);
            string ride = MissionSpec.OnB1 ? "B1" : "RX02"; var body = Instantiate(GameAssets.Prefab(ride), at, look); body.name = ride; Paints.Dress(body.GetComponent<MechRig>()); me = body.AddComponent<Mech>(); Player = body.AddComponent<PlayerPilot>(); if (MissionSpec.Of(Game.Mission).B1) me.Armor /= Balance.EarlyOf("Harm");
            if (fresh) { carriedTime = 0; carried = default; } baseTime = carriedTime; maxHeat = carried.MaxHeat; overheats = carried.Overheats; hotShots = carried.Hot; shots = carried.Shots; legs = carried.Legs; weak = carried.Weak; reloads = carried.Reloads;
        }
        /// <summary>싸움이 없는 미션: 목표와 무전만 있는 화면을 놓는다</summary>
        protected void Quiet(Mech body) { Radio = gameObject.AddComponent<Radio>(); hud = Hud.Create(true); hud.Radio = Radio; me = body; }
        protected void View(float yaw) { cam = Camera.main.gameObject.AddComponent<CameraRig>(); cam.Target = me; cam.Yaw = yaw; cam.Snap(); Hook(); Game.Mouse(false); }
        protected void Carry() { carriedTime = baseTime + Time.time - began; carried = Report(); }
        protected Game.Report Report() => new Game.Report { MaxHeat = maxHeat, Overheats = overheats, Hot = hotShots, Shots = shots, Legs = legs, Weak = weak, Reloads = reloads, B1 = Player && Player.B1, Live = Player && Player.Live, Thrown = Player && Player.Thrown };
        protected void Record() { Game.Last = Report(); Game.Last.Time = baseTime + Time.time - began; Game.Last.HP = me.HP / me.MaxHP; Game.Last.Tries = Game.Tries; Game.Last.Guarded = Ward.All.Select(w => (w.Label, $"{Mathf.RoundToInt(w.Ratio * 100)}%")).ToArray(); Settings.Save.Finish(Game.Mission, Game.Last.Time); Settings.SaveProgress(); }
        /// <summary>이기고 정비고로 돌아간다</summary>
        protected IEnumerator Finish(string radio, string title, string sub = "")
        {
            Won = true; Player.CanFire = false; Record(); hud.Goal("임무 완료", ""); hud.Point(null, ""); Sound.Music(null, 0); hud.Big(title, sub, 4); if (radio != null) Radio.Say(radio, 3, 20); yield return new WaitForSeconds(1); while (Radio.Busy) yield return null; yield return new WaitForSeconds(1.2f); Game.Hangar(Game.HangarPart.After, Story.Now.Back);
        }
        /// <summary>자동 시험이 싸움 밖에서 바라볼 곳과 더 누를 단추</summary>
        public virtual Vector3? BotLook => null; /// <summary>이 적은 여기를 쏜다</summary>
        public virtual Vector3? Weak(EnemyPilot e) => null; public virtual GameInput.State Extra => default;
        protected IEnumerator Lose(string radio, string why, string tip) => Fail(radio, why, tip);
        protected virtual IEnumerator Fail(string radio, string why, string tip)
        {
            if (Over) yield break; Lost = true; Why = why; Game.Tries++; Radio.Clear(); Radio.Say(radio, 9); Sound.Music(null, 0); Player.Control = false; Time.timeScale = 0.4f; yield return new WaitForSecondsRealtime(1.4f); Time.timeScale = 1; yield return new WaitForSeconds(2.2f); hud.Hidden = true; Menus.Failed(why, tip);
        }

        /// <summary>짧은 컷이나 직접 버티는 장면이 진행 중이다. 자동 시험이 촘촘히 찍는다</summary>
        public static bool Filming;
        /// <summary>싸움터 안의 대화. 까만 화면 없이 들어가고, 끝나면 카메라가 어깨 뒤로 돌아온다. last면 화면을 어둡게 하고 끝낸다(다음 장면을 불러온다)</summary>
        protected IEnumerator Talk(string scene, Func<Dictionary<string, HangarStage.Shot>> set, Func<string, IEnumerator> act = null, bool last = false)
        {
            float since = Time.time; Talking = true; Player.Control = Player.CanFire = false; hud.Off(); hud.Behind(null); hud.Point(null, ""); hud.Hint(""); Radio.Clear(); Sound.Music(null, 0); yield return FieldTalk.Run(scene, set, act, 55, last); if (last) { Talking = false; yield break; }
            me.Bow = false; Player.Refill(); hud.Hidden = false; Player.Control = Player.CanFire = true; Talking = false; began += Time.time - since; /* 읽는 시간은 기록에 넣지 않는다 */
        }
        /// <summary>말 없이 잠깐 다른 곳을 비춘다. 그동안 카야는 멈춰 있고 다치지 않으며, 기록에도 넣지 않는다. 화면을 어둡게 하지 않고 바로 자르며, 끝나면 어깨 뒤로 돌아온다. 넘기기 단추를 누르고 있으면 빨리 지나간다</summary>
        /// <param name="words">컷 안에서도 무전 자막을 보여 준다</param>
        protected IEnumerator Show(HangarStage.Shot shot, IEnumerator act, float home = 0.9f, bool words = false)
        {
            float since = Time.time, taken = me.TakenScale; bool fire = Player.CanFire; Talking = true; Player.Control = Player.CanFire = false; me.StandStill(); bool quiet = hud.Quiet; hud.Off(); if (words) { hud.Quiet = true; hud.Hidden = false; } me.TakenScale = 0; Filming = true; cam.enabled = false; jolt = 0; CutTo(shot); var run = StartCoroutine(Drift()); var hurry = StartCoroutine(Hurry()); yield return act; StopCoroutine(hurry); if (Time.timeScale > 2) Time.timeScale = 1; Filming = false;
            StopCoroutine(run); gaze = null; cam.Return(home); if (words) hud.Quiet = quiet; hud.Hidden = false; me.TakenScale = taken; Player.Control = true; Player.CanFire = fire; Talking = false; began += Time.time - since;
        }
        static IEnumerator Hurry() { while (true) { if (GameInput.FastForward) Time.timeScale = 8; else if (Time.timeScale > 2 && !GameInput.Bot) Time.timeScale = 1; yield return null; } }
        /// <summary>벽이나 기둥에 가리지 않는 첫 자리를 고른다. 싸우던 곳에서 바로 일어나는 컷은 자리를 미리 정해 둘 수 없다</summary>
        /// <param name="tries">좋은 자리부터</param> <param name="seen">꼭 보여야 하는 곳</param>
        protected static HangarStage.Shot Clear(IEnumerable<HangarStage.Shot> tries, params Vector3[] seen)
        {
            var best = default(HangarStage.Shot); int least = int.MaxValue; foreach (var s in tries)
            {
                int shut = Physics.CheckSphere(s.From, 0.7f, Layers.WorldMask) ? 100 : 0; foreach (var p in seen) { var way = p - s.From; if (Physics.SphereCast(s.From, 0.3f, way, out _, Mathf.Max(0.1f, way.magnitude - 1), Layers.WorldMask)) shut++; } if (shut < least) { least = shut; best = s; } if (least == 0) break;
            }
            return best;
        }
        /// <summary>컷 안에서 땅이 울린다. 조작 중의 흔들림은 CameraRig.Shake다</summary>
        protected static float jolt;
        static HangarStage.Shot view; static float viewed; static System.Func<Vector3> gaze; static Vector3 gazed;
        /// <summary>Show가 이어지는 동안 다른 자리로 바로 자른다. look을 주면 움직이는 것을 한 박자 늦게 눈으로 따라간다</summary>
        protected static void CutTo(HangarStage.Shot s, System.Func<Vector3> look = null) { view = s; viewed = 0; gaze = look; gazed = look != null ? look() : s.To; CameraRig.I.Cam.fieldOfView = s.Fov; Bright.Cut(); Film(0); }
        static void Film(float dt)
        {
            viewed += dt; jolt = Mathf.MoveTowards(jolt, 0, dt * 1.1f); if (gaze != null) gazed = Vector3.Lerp(gazed, gaze(), 1 - Mathf.Exp(-7 * dt)); float j = jolt * jolt, n = Time.time * 24; var from = view.From + view.Drift * (1 - Mathf.Exp(-viewed * 0.12f));
            CameraRig.I.Cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(gazed - from) * Quaternion.Euler((Mathf.PerlinNoise(n, 1) - 0.5f) * 7 * j * Settings.Shake, (Mathf.PerlinNoise(1, n) - 0.5f) * 5 * j * Settings.Shake, 0));
        }
        static IEnumerator Drift() { while (true) { Film(Time.deltaTime); yield return null; } }
        protected void Hold(Vector3 at, Quaternion look) { me.StandStill(); me.Warp(at, look); cam.Yaw = look.eulerAngles.y; cam.Pitch = -4; }
        protected static HangarStage.Shot Cut(Transform t, Vector3 from, Vector3 to, float fov, Vector3 drift) => new HangarStage.Shot(t.TransformPoint(from), t.TransformPoint(to), fov, t.TransformDirection(drift));
        /// <summary>소리도 말도 없이 끝난다</summary>
        protected IEnumerator Dark(string why, string tip)
        {
            if (Over) yield break; Lost = true; Why = why; Game.Tries++; Radio.Clear(); Player.Control = false; hud.Hidden = true; Sound.Music(null, 0); AudioListener.pause = true; yield return Game.Shade(1, 0.05f); yield return new WaitForSecondsRealtime(2.6f); AudioListener.pause = false; Menus.Failed(why, tip); yield return Game.Shade(0, 1.2f);
        }

        // ------------------------------------------------------------ 상황에 맞는 무전. 그 미션 대본에 없는 말은 Radio가 넘긴다
        protected static Dictionary<string, string> Fill(params string[] pairs) { var d = new Dictionary<string, string>(); for (int i = 0; i + 1 < pairs.Length; i += 2) d[pairs[i]] = pairs[i + 1]; return d; }
        protected string Side(Vector3 at) { var d = at - me.transform.position; float a = Vector3.SignedAngle(Quaternion.Euler(0, cam.Yaw, 0) * Vector3.forward, new Vector3(d.x, 0, d.z), Vector3.up); return Mathf.Abs(a) < 25 ? "정면" : Mathf.Abs(a) > 135 ? "뒤쪽" : a < 0 ? "왼쪽" : "오른쪽"; }
        protected void LastOne(EnemyPilot e)
        {
            if (Player.Live) { Radio.Say("lastGun", 2, 4, false, Fill("left", Player.Left > 0 ? $"{Player.Left}발" : "없음", "side", Side(e.transform.position), "meters", Mathf.RoundToInt(Vector3.Distance(e.transform.position, me.transform.position)).ToString())); return; } int h = me.Heat.Percent; Radio.Say("last", 2, 4, false, Fill("heat", h.ToString(), "next", Mathf.Min(100, h + Mathf.RoundToInt(Balance.Weapons["BeamRifle"].Heat / Balance.HeatMax * 100)).ToString(), "side", Side(e.transform.position), "meters", Mathf.RoundToInt(Vector3.Distance(e.transform.position, me.transform.position)).ToString()));
        }
        void Aimed(EnemyPilot e) { if (Fighting) OnAimed(e); }
        protected virtual void OnAimed(EnemyPilot e) => Radio.Say(e.Spec.Kind == "R24" ? "beam" : "cannon", 3, 3, false, Fill("side", Side(e.transform.position)));
        void Opened(EnemyPilot e) { if (Fighting) OnOpened(e); }
        protected virtual void OnOpened(EnemyPilot e) { }
        int staggers; void Told(EnemyPilot e, string id) { if (Fighting) Radio.Say(id, 3, 2.5f); }
        protected struct Foe { public string Id; public Vector3 At, Post; public Quaternion Look; public bool Hunts, Stay; public Foe(string id, MapMarkers.Spot s, Vector3? post = null, bool hunts = false, bool stay = false) { Id = id; At = s.At; Look = s.Look; Post = post ?? s.At; Hunts = hunts; Stay = stay; } }
        /// <summary>적을 조금씩 틈을 두고 내보낸다</summary>
        protected IEnumerator Send(List<EnemyPilot> into, params Foe[] who) { foreach (var w in who) { if (!Alive) yield break; var e = EnemyPilot.Spawn(w.Id, w.At + Vector3.up * 0.2f, w.Look, w.Post, w.Hunts, w.Stay); Watch(e); into.Add(e); Sent(e); yield return new WaitForSeconds(0.35f); } }
        /// <summary>먼저 온 적의 뒤를 따라 후속기가 온다. 같은 길에서 조금 뒤에 나온다</summary>
        protected void Horde(List<EnemyPilot> into, int count, params MapMarkers.Spot[] from) { count += Settings.Difficulty.Extra; if (count > 0 && from.Length > 0) StartCoroutine(Follow(into, count, from)); }
        IEnumerator Follow(List<EnemyPilot> into, int count, MapMarkers.Spot[] from)
        {
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForSeconds(i == 0 ? 0.5f : 1.1f); if (!Alive || Over) yield break; if (i == 1) hud.Hint("뒤따라오는 기체가 더 있다", 4); var s = from[i % from.Length]; var at = s.At; for (int k = 0; k < 8 && EnemyPilot.All.Any(o => Flat(o.transform.position - at) < 3.6f); k++) { var side = s.Look * Quaternion.Euler(0, k * 45, 0) * Vector3.forward * 5; if (UnityEngine.AI.NavMesh.SamplePosition(s.At + side, out var on, 2.5f, UnityEngine.AI.NavMesh.AllAreas) && Mathf.Abs(on.position.y - s.At.y) < 2) at = on.position; }
                var e = EnemyPilot.Spawn("R21S", at + Vector3.up * 0.2f, s.Look, me ? me.transform.position : s.At, i % 3 == 2); Watch(e); into?.Add(e); Sent(e);
            }
        }
        protected virtual void Sent(EnemyPilot e) { }
        protected static List<EnemyPilot> Left(List<EnemyPilot> of) => of.Where(e => e && !e.Mech.Stopped).ToList();
        /// <summary>여기까지 한 것을 저장한다. 지켜야 하는 것의 상태는 bus에 남긴다</summary>
        protected void KeepAt(string point, float ward = 1, float ward2 = 1) { var s = Settings.Save; s.mission = Game.Mission; s.checkpoint = Game.Checkpoint = point; s.bus = ward; s.bus2 = ward2; Settings.SaveProgress(); Carry(); }
        /// <summary>같은 편의 조종석을 쏘지 않게 한다. 많이 맞으면 임무 실패다</summary>
        protected void Careful(EnemyPilot e, string why, string warn = "조종석이다 — 안에 아는 사람이 있다. 팔이나 다리만 쏜다", string radio = "")
        {
            var core = e.Spec.Raw["Core"]; float left = core != null ? (float)core[Settings.DifficultyIndex] : 9999; e.Mech.OnHurt += (d, z, a) => { if (d.From != me || z != Zone.Core || Over) return; left -= a; Radio.Say("careful", 4, 3); hud.Hint(warn, 3); if (left <= 0) StartCoroutine(Lose(radio, why, "조종석은 몸통 한가운데입니다. 팔이나 다리 하나만 부서지면 멈춥니다.")); };
        }
        /// <summary>적 하나를 지켜보며 명중 표시와 기록을 맡는다</summary>
        protected void Watch(EnemyPilot e)
        {
            e.Mech.OnStop += d => { if (d.From && EnemyPilot.All.All(x => x.Mech.Stopped)) { finishedByMe = d.From == me; heatAtDown = lastHeat; } };
            e.Mech.OnHurt += (d, z, a) => { if (d.From != me) return; bool open = e.Open; hud.Hit(false, open); if (open) { weak++; Radio.Say("beamHit", 1, 2.5f); } };
            e.Mech.OnStagger += () => { if (staggers++ < 2 && !e.Mech.Stopped) hud.Hint($"무릎을 꿇었다 — 가까이에서 베면 {(e.Mech.Gentle ? "무장을 해제한다" : "바로 끝낸다")}", 4); };
            e.Mech.OnBreak += (z, d) =>
            {
                if (d.From == me) hud.Hit(true); if (z == Zone.Legs) { legs++; if (d.From == me) Radio.Say("kneel", 1, 4); } else if ((z == Zone.ArmL || z == Zone.ArmR) && d.From == me && Radio.Said("kneel")) Radio.Say("arm", 1, 3);
            };
        }
        int spent;
        void Hook()
        {
            EnemyPilot.OnAim += Aimed; EnemyPilot.OnOpen += Opened; EnemyPilot.OnTell += Told; var heat = me.Heat;
            Player.OnShot += (percent, power) =>
            {
                lastHeat = percent; if (!Player.Live) shots++; else { shots += Player.Spent - spent; spent = Player.Spent; } maxHeat = Mathf.Max(maxHeat, percent); if (power > 1) hotShots++; if (!Fighting) return;
                if (percent >= 50 && percent < 70) Radio.Say("hot", 2, 2.5f, false, Fill("heat", percent.ToString())); if (percent >= 80) Radio.Say("vent", 2, 5);
            };
            heat.OnOverheat += () => { overheats++; if (!Fighting) return; Radio.Say("vent", 2, 5); hud.Hint($"과열 — {GameInput.Key("vent")} 방열판을 열거나 {GameInput.Key("coolant")} 냉각 탱크를 쓴다", 4); };
            Player.OnThrow += () => hud.Hint($"탄을 다 썼다 — 빈 총을 버리고 칼을 든다. {GameInput.Key("saber")} 베기", 6);
            Player.OnChange += blade => { if (!blade || toldSwap || !Fighting || Player.Thrown) return; toldSwap = true; hud.Hint($"칼을 들었다 — {GameInput.Key("saber")} 베기 · 부스트 중 찌르기 · {GameInput.Key("swap")} 총으로 전환", 5); };
            Player.OnReload += () => reloads++; Player.OnEmpty += () => { if (Fighting) Radio.Say("empty", 1, 3); };
            heat.OnVentEnd += () => { if (Fighting && heat.Value < 5) Radio.Say("vented", 1, 6, false, Fill("last", lastHeat.ToString())); };
            Player.OnRoll += perfect => { if (!perfect) return; if (Player.Evades == 1) hud.Hint($"잠깐 동안 공격이 세진다 — 칼을 들고 {GameInput.Key("saber")} 되받아친다", 4); };
            Player.OnDash += () => { if (enemySeen) Radio.Say("fast", 1, 2); };
            Player.OnFocus += m => { if (!ally) return; if (m && ally.Order(m)) { Radio.Say("focus", 1, 2); Sound.Ui("radio", 0.6f); hud.Focus(); } else if (m && ally.FocusReady < 1 && !ally.FocusOn) { if (!Radio.Busy) Radio.Say("focusWait", 0, 1); Sound.Ui("ui_move"); } };
            me.OnHurt += (d, z, a) => { hud.HurtFrom(d.From ? d.From.transform.position : d.Point); if (Radio.Said("hot")) Radio.Say("graze", 1, 3); if (me.HP < me.MaxHP * 0.32f && !Lost) Radio.Say("lowHP", 2, 3); };
            me.OnBreak += (z, d) => { if (z == Zone.Legs) { Radio.Say("legLost", 3, 4, true); if (ally) ally.Order(d.From); } else if (z != Zone.Head) Radio.Say("armLost", 3, 4); };
            me.OnStop += d => StartCoroutine(Lose("failMech", $"{me.Label} 정지", MechTip));
        }
        /// <summary>조금 뒤에 안내 한 줄을 띄운다</summary>
        protected IEnumerator Later(float wait, Func<string> hint) { yield return new WaitForSeconds(wait); if (!Over && !Talking) hud.Hint(hint(), 8); }
        bool chasedOnce;
        protected virtual void Update()
        {
            if (GameInput.Pause && !Game.Busy && !Over && !Talking && me) { if (!Menus.Open) Menus.Pause(); else Menus.Resume(); }
            if (!chasedOnce && Player && !Over && Projectile.Chasing(me, out _, out _) > 0) { chasedOnce = true; hud.Hint($"유도탄이 쫓아온다 — {GameInput.Key("flare")} 채프 · 플레어로 따돌린다", 5); }
            if (!me || Lost || Talking) return; // 다리를 잃어도 끝나지 않게 그 자리에서 조금씩 고친다
            me.TakenScale = Settings.Difficulty.Taken * (me.Kneeling ? 0.6f : 1); if (me.Kneeling && !Player.InRepair) me.Heal(0, (Time.time - me.LastHurt > 2 ? 48 : 26) * Time.deltaTime);
        }
    }
}
