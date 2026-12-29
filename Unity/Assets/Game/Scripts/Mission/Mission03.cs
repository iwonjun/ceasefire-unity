using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 3번 미션 「능선의 불빛」: 저격기의 붉은 선을 피하며 능선에 오른다 → 세아가 탑의 불을 켠다 → 탑을 지킨다 → 무너지는 철골을 받쳐 볼렌 조종사를 살린다 → 빌마의 R-9에게 다리를 잃는다.
    /// 마지막 싸움은 이길 수 없다. 버틴 만큼 듣는 말이 늘 뿐이다.
    /// </summary>
    public sealed class Mission03 : Mission
    {
        public Transform Scaffold, Crawler; // 철골(밑동이 축)과 기어 나오는 조종사의 손전등
        /// <summary>철골의 밑동, 그 아래에 누운 R-21, 카야가 받치는 자리</summary>
        public static readonly Vector3 Hinge = new Vector3(35, 12, 0), Down = new Vector3(30.4f, 12, 0.4f), Under = new Vector3(27.4f, 12, 0), Safe = new Vector3(23.8f, 12.05f, 5.4f), Foot = new Vector3(0, 12, 1.5f); public const float Lean = 55;
        enum Stage { Climb, Tower, Hold, Lift, Rival, End }
        Stage now; Broadcast horns; Rack tower; readonly List<EnemyPilot> foes = new List<EnemyPilot>(); EnemyPilot rival; GameObject wreck; float aimed = -1; bool saved;
        public override string StageName => now.ToString(); protected override bool Fighting => now == Stage.Climb || now == Stage.Hold || now == Stage.Rival; protected override string MechTip => now == Stage.Climb ? "붉은 선이 흔들리다가 멎으면 한 박자 뒤에 옆으로 대시하십시오. 바위 뒤로는 총알이 오지 않습니다." : "탑 옆의 모래주머니 뒤에서 하나씩 상대하십시오.";
        public override Vector3? Errand => now == Stage.Lift ? Under : Foot; public override GameInput.State Extra => now == Stage.Lift && !Player.Control ? new GameInput.State { Move = Vector2.up } : default;

        IEnumerator Start()
        {
            marks = MapMarkers.I; string from = Game.Checkpoint; bool fresh = from != "relay" && from != "rival"; Nav.Build(new Bounds(new Vector3(0, 12, 0), new Vector3(290, 70, 200))); var start = marks.One("start"); var row = LampRow.I; if (row) foreach (var g in new[] { "beacon", "base", "tunnel" }) row.All(g, !fresh);
            Enter(fresh ? start.At + Vector3.up * 0.1f : Foot + new Vector3(4, 0.1f, 0), Quaternion.Euler(0, 90, 0), fresh); var b1 = Instantiate(GameAssets.Prefab("B1_S"), fresh ? start.At + new Vector3(-8, 0.1f, -8) : new Vector3(-3, 12.1f, -4), Quaternion.Euler(0, 90, 0)); b1.name = "B1_Sea"; ally = b1.AddComponent<AllyPilot>(); ally.Mech.TakenScale = 0; ally.Follow = () => now == Stage.Climb ? me.transform.position - new Vector3(9, 0, 5) : new Vector3(-3.5f, 12, -4); ally.Active = true;
            horns = Broadcast.Tower(transform); if (!fresh) horns.Set(0.3f); View(90); Sound.Ambience("wind_loop", 0.45f); while (Game.Busy) yield return null; began = Time.time; Scaffold.localRotation = Quaternion.Euler(0, 0, 0);
            if (fresh) { yield return Climb(); if (!Alive) yield break; yield return Lamps(); if (!Alive) yield break; } if (from != "rival") { yield return Hold(); if (!Alive) yield break; yield return Lift(); if (!Alive) yield break; } yield return Duel_();
        }
        protected override void Update() { base.Update(); if (now == Stage.Rival && me && me.HP < me.MaxHP * 0.32f) me.TakenScale = 0; if (now == Stage.Climb && aimed > 0 && Time.time > aimed) { aimed = -1; if (Time.time - me.LastHurt > 2) Radio.Say("dodge", 2, 3); } }
        protected override void OnAimed(EnemyPilot e)
        {
            if (e.Spec.Kind != "Sniper") { base.OnAimed(e); return; } if (e.Prey != null) return; Radio.Say("sniper", 4, 2, false, Fill("side", Side(e.transform.position))); aimed = Time.time + e.Spec["BeamTell"] + 0.35f; hud.Hint("붉은 선이 멎으면 한 박자 — 그때 옆으로 대시", 2.5f);
        }

        IEnumerator Climb()
        {
            now = Stage.Climb; var at = marks.All("enemy"); StartCoroutine(Send(foes, new Foe("R21", at[0], at[0].At, true), new Foe("R23", at[2], at[2].At, false, true), new Foe("R21", at[4], new Vector3(-24, 12, 0)), new Foe("R23", at[3], at[3].At, false, true)));
            var home = Floor(marks.One("start").At); yield return Show(new HangarStage.Shot(home + new Vector3(-5.5f, 2, -4.9f), home + new Vector3(14.5f, 6, 5.6f), 46, new Vector3(1.4f, 0.2f, -0.8f)), Dusk()); if (!Alive) yield break;
            foreach (var e in foes.Where(e => e.Spec.Id == "R23")) e.Mech.OnStop += _ => Radio.Say("sniperDown", 2, 8); Sound.Music("music_tension", 0.6f); hud.Big("03  능선의 불빛", Story.Now.Place, 3.6f); hud.Goal("중계탑까지 올라간다", "길은 셋이다. 바위 뒤로 간다"); hud.Point(Foot + Vector3.up * 5, "중계탑"); Radio.Say("prep", 1, 20);
            while (Alive) { var left = Left(foes); if (left.Any(e => Vector3.Distance(e.transform.position, me.transform.position) < 80)) enemySeen = true; bool near = Flat(me.transform.position - Foot) < 13 && me.transform.position.y > 10; hud.GoalSub(left.Count > 0 ? $"남은 적 {left.Count}" : "탑 아래로 간다"); if (near && left.Count == 0) break; yield return null; }
        }
        static HangarStage.Shot S(float x, float y, float z, float tx, float ty, float tz, float fov, float dx = 0, float dy = 0, float dz = 0) => new HangarStage.Shot(new Vector3(x, y, z), new Vector3(tx, ty, tz), fov, new Vector3(dx, dy, dz));
        /// <summary>컷에서 보이는 붉은 조준선. 싸울 때의 선은 해를 등지면 하얗게 묻혀, 더 붉고 굵게 긋는다</summary>
        void Red(Vector3 from, Vector3 to, float k = 0.5f) { core.Ink(from, to, new Color(1, 0.05f, 0.03f, 0.95f), 0.05f + 0.05f * k); halo.Ink(from, to, new Color(1, 0.03f, 0.02f, 0.4f), 0.18f + 0.14f * k); }
        void NoRed() { core.HideLine(); halo.HideLine(); } readonly Telegraph core = new Telegraph(), halo = new Telegraph();
        static Vector3 Floor(Vector3 p) => Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 14, Layers.WorldMask) ? h.point + Vector3.up * 0.05f : p;
        /// <summary>첫 장면. 능선 아래의 두 기, 다섯 달째 꺼진 탑, 그 옆에서 능선을 훑는 저격기의 붉은 선</summary>
        IEnumerator Dusk()
        {
            ally.enabled = false; var b = ally.Mech; b.Wish = Vector3.zero; var home = Floor(marks.One("start").At); var back = home + new Vector3(-8, 0, -8); var east = Quaternion.Euler(0, 90, 0); me.AimPoint = home + new Vector3(30, 1, -4); me.Warp(home, east); b.Warp(Floor(home + new Vector3(17, 0, 5)), east); b.AimPoint = Foot + Vector3.up * 8; b.Poised(); me.Poised();
            for (float t = 0; t < 2.9f || foes.Count < 4; t += Time.deltaTime) { foreach (var e in foes) e.Active = false; if (t > 0.9f && me.AimPoint.y < home.y + 5) { Sound.At("step_1", home, 0.6f, 0.8f); me.AimPoint = Foot + Vector3.up * 10; } yield return null; } foes[2].Mech.Warp(new Vector3(-24, 12.05f, 0), Quaternion.Euler(0, 270, 0)); // 적은 그동안 한 기씩 자리에 선다
            CutTo(S(-15, 13.1f, -6.5f, 0, 27, 8, 56, 5, 0, 2)); yield return new WaitForSeconds(2.2f); b.Warp(back, east);
            var gun = foes.First(e => e.Spec.Id == "R23").Mech; var foot = gun.transform.position; gun.Warp(foot, Quaternion.Euler(0, 268, 0)); gun.AimPoint = new Vector3(-34, 12.2f, 9); gun.Poised(); CutTo(new HangarStage.Shot(foot + new Vector3(3, 4.4f, 3.2f), foot + new Vector3(-20, 1.4f, -1), 50, new Vector3(-1.2f, 0, 0))); Sound.At("lock", foot, 0.7f, 0.8f);
            for (float t = 0; t < 1.9f; t += Time.deltaTime) { var spot = new Vector3(-34, 12.2f, Mathf.Lerp(9, -5, Mathf.SmoothStep(0, 1, t / 2.2f))); gun.AimPoint = spot; Red(gun.Rig.Muzzle.position, spot); yield return null; }
            // 붉은 선이 훑는 쪽에서 본다. 선이 화면을 지나간다
            CutTo(S(-1, 12.7f, 0.2f, 13, 16, 2, 36, 0, 0.15f, 0)); for (float t = 0; t < 1.7f; t += Time.deltaTime) { var spot = new Vector3(-4, 12.4f, Mathf.Lerp(5.5f, -0.3f, Mathf.SmoothStep(0, 1, t / 1.75f))); gun.AimPoint = spot; Red(gun.Rig.Muzzle.position, spot); yield return null; } NoRed();
            foreach (var e in foes) e.Active = true; ally.enabled = true;
        }
        /// <summary>세아의 왼손이 스위치를 내리고, 불이 탑 꼭대기에서 고개 아래까지 번진다</summary>
        IEnumerator Lit()
        {
            var b = ally.Mech; ally.enabled = false; b.Wish = Vector3.zero; Hold(new Vector3(6.5f, 12.05f, -4.5f), Quaternion.Euler(0, 330, 0)); me.Poised(); b.Warp(new Vector3(-1.6f, 12.05f, 2.4f), Quaternion.identity); b.AimPoint = new Vector3(-1, 17, 9); b.Poised(); CutTo(S(-6.4f, 14.2f, 5.6f, -1.2f, 15.2f, 3.4f, 44, 1.2f, 0, -0.6f)); b.Pose.Play("Reach"); yield return new WaitForSeconds(1.02f); var row = LampRow.I; Sound.At("plug", b.Center, 1); jolt = 0.2f; yield return new WaitForSeconds(0.75f);
            CutTo(S(7.5f, 32.6f, -4.5f, 0, 35.6f, 8, 40, -3, 1.5f, 0)); yield return new WaitForSeconds(0.45f); row.Step("beacon", 1, true); Sound.At("relay", Foot + Vector3.up * 8, 0.9f); jolt = 0.12f; yield return new WaitForSeconds(1.5f); row.Step("beacon", 2, true);
            CutTo(S(-49.5f, 3.4f, -31, -49.5f, 4.6f, 0, 50, 0, 0, 9)); yield return new WaitForSeconds(0.4f); row.Run("tunnel", true, 0.45f); Sound.At("relay", Foot, 0.8f, 0.8f); yield return new WaitForSeconds(1.2f);
            CutTo(S(-84, 2.6f, -10, -110, 8.4f, -25, 48, -5, 0, 0)); yield return new WaitForSeconds(0.35f); row.Run("base", true, 0.45f); Sound.At("relay", Foot, 0.9f, 0.7f); yield return new WaitForSeconds(1.5f);
            // 살아난 것은 불만이 아니다. 난간에 걸린 두 나라의 확성기가 울다가 한꺼번에 떠들기 시작한다
            CutTo(S(1.4f, 16.6f, -2.2f, 0, 20, 5.4f, 40, -0.5f, 0.4f, 0.6f)); yield return new WaitForSeconds(0.35f); Sound.At("pa_on", Broadcast.TowerHorns, 0.9f); yield return new WaitForSeconds(1.1f); horns.Set(1, 2); jolt = 0.12f; yield return new WaitForSeconds(1.9f); ally.enabled = true;
        }
        IEnumerator Lamps()
        {
            now = Stage.Tower; Sound.Music("music_tension", 0.35f); hud.Point(null, ""); hud.Goal("탑 아래에서 기다린다", "세아가 스위치를 올린다"); Radio.Say("tower", 3, 30); yield return null; while (Radio.Busy) yield return null; float until = Time.time + 9; while (Time.time < until && Flat(ally.transform.position - new Vector3(-3.5f, 0, -4)) > 5) yield return null;
            if (!Alive) yield break; yield return Show(S(-6.4f, 14.2f, 5.6f, -1.2f, 15.2f, 3.4f, 44), Lit()); hud.Big("중계소 R-4", "다섯 달 만에 불이 켜졌다", 3); Radio.Say("relay", 3, 30); yield return new WaitForSeconds(3); while (Radio.Busy) yield return null; KeepAt("relay");
        }
        IEnumerator Hold()
        {
            now = Stage.Hold; horns.Set(0.3f, 0.3f); tower = Rack.At("중계탑", new Bounds(new Vector3(0, 14.6f, 7.4f), new Vector3(3.4f, 5.2f, 3)), Balance.EarlyOf("Tower")); tower.Scale = Settings.Difficulty.Generator; tower.OnDestroyed += () => StartCoroutine(Lose("failTower", "탑이 꺼졌다", "탑에 가까운 적부터 상대하십시오. 멀리 있는 중화기형은 세아에게 맡기십시오.")); hud.Wards.Add(tower); enemySeen = true; foes.Clear(); Sound.Music("music_battle", 0.6f); hud.Big("북동쪽에서 온다", "수비대가 올 때까지 탑을 지킨다", 3); Radio.Say("wave2", 3, 20); var a = marks.All("wave1"); var b = marks.All("wave2"); var post = marks.All("hold");
            yield return Send(foes, new Foe("R21", b[0], post[1].At, true), new Foe("R21", a[2], post[0].At), new Foe("R22", b[1], new Vector3(38, 12, -7))); Horde(foes, 2, b[0], a[2]); float t0 = Time.time; while (Alive && Left(foes).Count > 1 && Time.time < t0 + 60) { hud.Goal("탑을 지킨다", $"남은 적 {Left(foes).Count + 3}"); yield return null; } if (!Alive) yield break;
            float lund = -1; yield return Send(foes, new Foe("R21", a[3], post[2].At, true), new Foe("R21", b[0], post[3].At), new Foe("R22", a[0], new Vector3(-38, 12, 3))); Horde(foes, 2, a[3], b[0]); while (Alive) { int n = Left(foes).Count; hud.Goal("탑을 지킨다", $"남은 적 {n}"); if (n <= 1 && lund < 0) { lund = Time.time; Radio.Say("lund", 2, 20); } if (n == 0) break; if (lund > 0 && Time.time > lund + 18) { yield return Guard(Left(foes)[0]); break; } yield return null; } if (!Alive) yield break;
            Radio.Say("lund", 2, 20); yield return new WaitForSeconds(1); while (Radio.Busy) yield return null; tower.enabled = false; hud.Wards.Clear(); yield return new WaitForSeconds(0.8f);
        }

        /// <summary>마지막 하나는 올라온 수비대가 세운다</summary>
        IEnumerator Guard(EnemyPilot last)
        {
            hud.Big("고개 수비대 도착", "", 2.4f); for (int i = 0; i < 4 && last && !last.Mech.Stopped; i++) { var from = new Vector3(-3 + i * 2, 14, 11); var at = last.Mech.Center + Vector3.down * 1.3f; Fx.Beam(from, at, Fx.Style.Ally); Sound.At("shot_far", from, 1); last.Mech.Hurt(Zone.Legs, new Damage { Amount = i == 3 ? 99999 : 60, Point = at, Dir = (at - from).normalized }); yield return new WaitForSeconds(0.45f); }
        }

        // ------------------------------------------------------------ 철골
        public static Quaternion Tilt(float degrees) => Quaternion.Euler(0, 0, degrees);
        /// <summary>철골 아래에 누운 R-21. 다리가 부서지고 조종석이 열려 있다</summary>
        GameObject Wreck()
        {
            var g = Instantiate(GameAssets.Prefab("R21"), Down, Quaternion.Euler(0, 200, 0)); g.name = "R21_Down"; var m = g.AddComponent<Mech>(); m.Setup("R-21", true, 1, new Dictionary<string, float>()); m.Stop(default); m.Poised(); return g;
        }
        LaidGun laid;
        IEnumerator Lift()
        {
            now = Stage.Lift; horns.Set(0.1f, 0.4f); Player.CanFire = Player.Control = false; Sound.Music(null, 0); hud.Goal("", ""); yield return new WaitForSeconds(0.4f); hud.Quiet = true; Waiting(); float lean = Lean; int slips = 0;
            yield return Show(S(25.8f, 12.75f, 6.4f, 31.5f, 14.4f, 0, 50, 1.4f, 0, -1), Catch(), 1.2f); Player.CanFire = Player.Control = false; me.Heal(me.MaxHP * 0.3f, 0);
            Radio.Say("event", 5, 30); hud.Goal("조종사가 빠져나올 때까지 받친다"); var strain = Sound.Loop("servo_loop", me.transform, 0.8f, true); strain.pitch = 0.55f; float got = 0, sag = 0, spark = 0; var stand = me.transform.position; var from = Down + new Vector3(-0.6f, 0.05f, 2.2f); var to = Safe; Crawler.position = from;
            while (got < 1)
            {
                float dt = Time.deltaTime; bool on = GameInput.Now.Move.y > 0.3f; sag = Mathf.Clamp(sag + dt * (on ? -0.8f : 0.34f), 0, 1); if (on && sag < 0.5f) got += dt / 12; if (sag >= 1) { sag = 0.45f; me.Hurt(Zone.Core, new Damage { Amount = 30, Point = me.Center + Vector3.up, Dir = Vector3.left, Heavy = true }); Sound.At("part_break", me.Center, 0.8f); }
                if (slips < 2 && got > (slips == 0 ? 0.42f : 0.76f)) { slips++; lean += 1.6f; sag = Mathf.Min(0.42f, sag + 0.3f); CameraRig.Shake(me.transform.position, 0.7f, 30); Sound.At("part_break", Hinge + Vector3.up * 5, 0.8f, 0.7f); Sound.At("ram_hit", me.Center, 0.6f, 0.6f); Fx.Slam(me.transform.position, 0.7f); for (int i = 0; i < 6; i++) Fx.Impact(Hinge + new Vector3(-3 - i * 0.5f, 4 + i * 0.4f, Random.Range(-1.6f, 1.6f)), Vector3.down, Fx.Style.Bullet); } // 볼트가 튀고 한 번 더 내려앉는다
                float shake = Mathf.Sin(Time.time * 29) * 0.3f + Mathf.Sin(Time.time * 11) * 0.4f; Scaffold.localRotation = Tilt(lean + sag * 5 + shake * (on ? 0.7f : 1.2f)); me.Warp(stand + Vector3.right * (shake * 0.02f - sag * 0.25f), Quaternion.Euler(0, 90, 0)); me.AimPoint = Hinge + Vector3.up * 5; strain.volume = (on ? 0.9f : 0.4f) * Settings.Effects; strain.pitch = 0.55f + 0.3f * sag; CameraRig.Shake(me.transform.position, 0.03f, 30); if (me.Pose.Playing != "Brace") me.Pose.Play("Brace", 1, null, 1, 0.5f); me.Pose.Bear(Mathf.Lerp(0.6f, 1.2f, sag * 1.4f));
                if (got > 0.16f) { if (!Crawler.gameObject.activeSelf) Crawler.gameObject.SetActive(true); float k = Mathf.InverseLerp(0.16f, 1, got); Crawler.position = Vector3.Lerp(from, to, k); Crawler.rotation = Quaternion.LookRotation(to - from) * Quaternion.Euler(0, k < 0.93f ? Mathf.Sin(got * 70) * 16 : 0, 0); hud.Point(Crawler.position + Vector3.up * 0.8f, "조종사"); }
                if ((spark -= dt) < 0) { spark = on ? 0.12f : 0.3f; Fx.Impact(me.Center + new Vector3(0.9f, 1.3f, Random.Range(-1f, 1f)), Vector3.left, Fx.Style.Bullet); Fx.Dust(Hinge + new Vector3(-4, 5, Random.Range(-2f, 2f)), 1); } if (!on || got < 0.12f) hud.Hint($"{GameInput.Key("move")} — 앞으로 계속 민다", 0.3f); yield return null; // 얼마나 남았는지는 손전등이 보여 준다
            }
            hud.Hint(""); hud.Goal("", ""); hud.Point(null, ""); yield return Show(S(21.6f, 13.7f, 10.6f, 25.2f, 14.1f, 0.6f, 50, 1.5f, 0, -1.5f), Lower(lean, stand, strain, to), 1.1f); Player.CanFire = Player.Control = false; foreach (var c in Scaffold.GetComponentsInChildren<Collider>()) c.enabled = true; saved = true; Player.Refill(); cam.Close = 0; Radio.Say("behind", 5, 20); hud.Behind(rival.transform.position + Vector3.up * 3, "뒤에 누가 서 있다"); yield return null; float seen = 0; while (Radio.Busy) { if (cam.Looking) seen += Time.deltaTime; yield return null; } for (float t = 0; t < 3 && seen < 1.2f; t += Time.deltaTime) { if (cam.Looking) seen += Time.deltaTime; yield return null; } KeepAt("rival");
        }
        /// <summary>빌마는 철골이 넘어질 때부터 뒤쪽 능선에 서 있다. 받치는 동안에는 쏘지 않는다</summary>
        void Waiting() { if (rival) return; rival = EnemyPilot.Spawn("R9", new Vector3(-24, 12.2f, 0), Quaternion.Euler(0, 90, 0), new Vector3(-10, 12, 0), true); rival.Active = false; Watch(rival); }
        /// <summary>포탄이 철골을 부러뜨리고, 넘어오는 것을 카야가 뛰어들어 받는다. 까만 화면으로 가리지 않는다</summary>
        IEnumerator Catch()
        {
            var shell = new Vector3(37, 16, 3); var east = Quaternion.Euler(0, 90, 0); var to = Under + Vector3.up * 0.05f; var from = new Vector3(12.5f, 12.05f, -0.4f); var way = (to - from).normalized; var torch = Down + new Vector3(-0.6f, 0.05f, 2.2f); Sweep(); wreck = Wreck(); foreach (var c in Scaffold.GetComponentsInChildren<Collider>()) c.enabled = false; Crawler.gameObject.SetActive(false); Crawler.SetPositionAndRotation(torch, Quaternion.Euler(0, 300, 0)); Scaffold.localRotation = Tilt(0); me.Warp(from, east); me.AimPoint = new Vector3(60, 15, 0); me.Poised();
            // 부서진 R-21의 조종석에서 손전등이 켜진다. 아직 사람이 있다
            yield return new WaitForSeconds(0.5f); foreach (float s in new[] { 0.08f, 0.14f, 0.05f, 0.22f }) { Crawler.gameObject.SetActive(!Crawler.gameObject.activeSelf); if (Crawler.gameObject.activeSelf) Sound.At("relay", torch, 0.35f, 1.5f); yield return new WaitForSeconds(s); } Crawler.gameObject.SetActive(true); Sound.At("cannon_fire", new Vector3(110, 6, 0), 0.8f); yield return new WaitForSeconds(0.75f);
            // 포탄이 철골의 허리를 부러뜨린다
            CutTo(S(24.5f, 13.4f, 8.5f, 33.6f, 16.2f, 0.6f, 60, 1, 0, -1)); yield return new WaitForSeconds(0.18f); Fx.Explosion(shell, 2.2f); Fx.Light(shell, new Color(1, 0.6f, 0.3f), 1200, 40, 0.3f); Sound.At("explosion", shell, 1); Sound.At("part_break", shell, 1, 0.6f); jolt = 0.9f; for (int i = 0; i < 8; i++) Fx.Impact(shell + Random.insideUnitSphere * 1.6f, Vector3.left, Fx.Style.Bullet);
            for (float t = 0; t < 1.05f; t += Time.deltaTime) { Scaffold.localRotation = Tilt(9 * Mathf.Pow(t / 1.05f, 1.8f)); yield return null; }
            // 카야가 고개를 든다. 몸이 먼저 나간다
            CutTo(S(19.6f, 13.1f, 3.4f, 12.5f, 15.7f, -0.4f, 42, 0.6f, 0, 0), () => me.Center + Vector3.up * 0.9f); me.AimPoint = Hinge + Vector3.up * 7; Sound.At("part_break", Hinge, 0.7f, 0.5f); yield return new WaitForSeconds(0.55f); laid = null; const float run = 1.5f; bool wide = false, held = false; Sound.At("dash", from, 1, 0.9f); Fx.Slam(from, 0.8f);
            for (float t = 0; t < run; t += Time.deltaTime)
            {
                Scaffold.localRotation = Tilt(Mathf.Lerp(11, Lean, Mathf.Pow(t / run, 2.2f))); if (Random.value < Time.deltaTime * 14) Fx.Dust(Hinge + new Vector3(-3 * t, 3 + 4 * Random.value, Random.Range(-2f, 2f)), 1); float k = Mathf.Clamp01(t / (run - 0.08f));
                if (!wide && t > 0.52f) { wide = true; CutTo(S(21.5f, 13.3f, 10.5f, 30.5f, 15.6f, 0, 58, 1.6f, 0, -1.8f)); } if (t > run - 0.24f && !held) { held = true; me.Pose.Play("Brace"); } if (!laid && k > 0.45f) laid = LaidGun.Drop(me, to + new Vector3(-5, 0, -2), new Vector3(1, 0, -0.35f)); // 두 손을 쓰려고 총을 놓는다
                me.Drive(Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, k)), east, way * (6 * k * (1 - k) * Vector3.Distance(from, to) / run), k > 0.02f && k < 0.82f); yield return null;
            }
            // 받는 순간은 손 가까이에서 본다
            me.Drive(to, east, null); Scaffold.localRotation = Tilt(Lean); var hand = me.Center + new Vector3(0.9f, 2.2f, 0.5f); CutTo(new HangarStage.Shot(to + new Vector3(-2.6f, 1.9f, 5.2f), to + new Vector3(0.7f, 4, 0.2f), 44, new Vector3(1.2f, -0.8f, 0))); HitStop.Do(0.15f); jolt = 1.1f; Sound.At("fall", Hinge, 1, 0.55f); Sound.At("ram_hit", to, 0.9f, 0.6f); Fx.Slam(to, 1.5f); for (int i = 0; i < 7; i++) Fx.Impact(hand + Vector3.forward * (i * 0.4f - 1.2f), Vector3.left, Fx.Style.Bullet); // 왼손이 먼저 닿고 무게가 실린다
            for (float t = 0; t < 1.45f; t += Time.deltaTime) { Scaffold.localRotation = Tilt(Lean + 5 * Mathf.Exp(-4.5f * t) * Mathf.Cos(15 * t)); me.Warp(to + Vector3.left * (0.4f * (1 - Mathf.Exp(-7 * t))), east); if (Random.value < Time.deltaTime * 10) Fx.Impact(hand + Vector3.forward * Random.Range(-1.2f, 1.2f), Vector3.left, Fx.Style.Bullet); yield return null; }
            // 그 아래의 손전등. 올려다본다
            CutTo(S(33.2f, 12.6f, 6.6f, 28.6f, 14.9f, 0.6f, 52, -1, 0, 0)); var up = Quaternion.LookRotation(me.Center + Vector3.up - torch); for (float t = 0; t < 1.6f; t += Time.deltaTime) { Crawler.rotation = Quaternion.Slerp(Quaternion.Euler(0, 300, 0), up, Mathf.SmoothStep(0, 1, t / 0.7f)); Scaffold.localRotation = Tilt(Lean + Mathf.Sin(Time.time * 29) * 0.3f); if (Random.value < Time.deltaTime * 8) Fx.Dust(torch + new Vector3(Random.Range(-1f, 1f), 3.5f, Random.Range(-1f, 0.5f)), 1); yield return null; }
            cam.Yaw = 90; cam.Pitch = -4; cam.Close = 1;
        }
        /// <summary>빠져나온 손전등이 멈춰 서서 카야를 비춘다. 철골은 소리 나지 않게 내려앉고, 그 모습을 능선 위에서 누가 보고 있다</summary>
        IEnumerator Lower(float lean, Vector3 stand, AudioSource strain, Vector3 torch)
        {
            ally.Active = false; ally.Mech.Wish = Vector3.zero; var east = Quaternion.Euler(0, 90, 0); var look = Crawler.rotation; Crawler.position = torch; me.Pose.Play("SetDown"); bool low = false;
            for (float t = 0; t < 1; t += Time.deltaTime / 3.6f)
            {
                Scaffold.localRotation = Tilt(Mathf.Lerp(lean, 79, t * t * (3 - 2 * t))); me.Warp(stand + Vector3.left * 5.5f * t, east); strain.volume = 0.8f * (1 - t) * Settings.Effects; Crawler.rotation = Quaternion.Slerp(look, Quaternion.LookRotation(me.Center + Vector3.up * 0.6f - torch), Mathf.SmoothStep(0, 1, (t - 0.12f) / 0.22f));
                if (!low && t > 0.58f) { low = true; CutTo(S(19.4f, 12.8f, 5.6f, 26.4f, 13.7f, 0.2f, 50, 0, 0, -1.4f)); } if (t > 0.86f && laid) { laid.Pick(); laid = null; } yield return null;
            }
            Scaffold.localRotation = Tilt(79); Destroy(strain.gameObject); Sound.At("step_2", Hinge, 0.6f, 0.7f); Fx.Dust(Hinge + Vector3.left * 5, 3); jolt = 0.2f; yield return new WaitForSeconds(1);
            var at = rival.transform.position; rival.Mech.AimPoint = me.Center; rival.Mech.Poised(); CutTo((from z in new[] { 2.6f, -2.6f, 4.4f, -4.4f, 1 } from x in new[] { -9.4f, -8 } select new HangarStage.Shot(at + new Vector3(x, 1.6f, z), at + new Vector3(16, 3.4f, z * -0.6f), 44, new Vector3(0, 4, 0))).OrderBy(s => Mathf.Min(0, Wrecks(s.From) - 5) * -1).First()); Sound.At("step_3", at, 0.7f, 0.7f); yield return new WaitForSeconds(2.4f);
        }
        /// <summary>싸우기 전. R-9가 겹판을 펴고 칼을 켠다. 카야가 돌아선다</summary>
        IEnumerator Meet(Vector3 post)
        {
            var r = rival.Mech; var here = me.transform.position; ally.enabled = false; ally.Mech.Wish = Vector3.zero; ally.Mech.Warp(here + new Vector3(15, 0.05f, -5), Quaternion.Euler(0, 270, 0)); // 둘 사이에 세아가 서 있지 않게 한다
            r.Warp(post, Quaternion.Euler(0, 90, 0)); r.AimPoint = me.Center; var wings = WingPlates.On(r.Rig); Sound.At("vent_open", post, 0.9f, 0.8f); for (float t = 0; t < 1.5f; t += Time.deltaTime) { wings.Spread = Mathf.SmoothStep(0, 0.8f, (t - 0.3f) / 0.8f); yield return null; }
            CutTo(new HangarStage.Shot(here + new Vector3(5.6f, 4.3f, 2.4f), here + new Vector3(-20, 1.6f, 0), 40, new Vector3(-3, 0, 0))); float yaw = me.transform.eulerAngles.y, last = -1; me.AimPoint = r.Center; for (float t = 0; t < 1.7f; t += Time.deltaTime) { me.Warp(here, Quaternion.Euler(0, Mathf.LerpAngle(yaw, 269.9f, Mathf.SmoothStep(0, 1, t / 1.3f)), 0)); if (t - last > 0.45f && t < 1.35f && Mathf.Abs(Mathf.DeltaAngle(yaw, 270)) > 20) { last = t; Sound.At("step_1", here, 0.8f, 0.8f); Fx.Dust(here, 1); } yield return null; }
            CutTo(new HangarStage.Shot(post + new Vector3(4.6f, 2.5f, -3.4f), post + new Vector3(0, 3.4f, 0), 36, new Vector3(-1.5f, 0, 0))); r.Pose.Slash(); Sound.At("saber_swing", post, 0.8f, 0.8f); for (float t = 0; t < 1.1f; t += Time.deltaTime) { wings.Spread = 0.8f * (1 - Mathf.SmoothStep(0, 1, t / 0.9f)); yield return null; } wings.Spread = 0; yield return null; Destroy(wings); ally.Mech.Warp(new Vector3(-3.5f, 12.05f, -4), Quaternion.Euler(0, 90, 0)); ally.enabled = true;
        }

        // ------------------------------------------------------------ 정해진 패배
        IEnumerator Duel_()
        {
            if (!saved) { wreck = Wreck(); Scaffold.localRotation = Tilt(79); Crawler.gameObject.SetActive(true); Crawler.SetPositionAndRotation(Safe, Quaternion.Euler(0, 200, 0)); Hold(Under + Vector3.left * 5.5f, Quaternion.Euler(0, 270, 0)); cam.Snap(); }
            cam.Close = 0; ally.Active = false; ally.Follow = () => new Vector3(-3.5f, 12, -4); Radio.Mute("legLost"); Radio.Mute("lowHP"); Waiting(); hud.Behind(null); var post = rival.transform.position; yield return Show(new HangarStage.Shot(post + new Vector3(6.4f, 0.7f, 2.6f), post + new Vector3(0, 3.3f, 0), 42, new Vector3(-3, 0.3f, 0)), Meet(post), 1.2f); cam.Yaw = 270; cam.Pitch = -4;
            now = Stage.Rival; hud.Quiet = false; hud.Big("R-9", "추격중대장 빌마 라단", 3.4f); hud.Goal("버틴다", "이길 수 있는 상대가 아니다"); Radio.Say("rival", 4, 20); Player.Control = Player.CanFire = true; Sound.Music("music_duel", 0.7f); yield return new WaitForSeconds(4); hud.Behind(null); rival.Active = true; float t0 = Time.time;
            while (Alive && Time.time < t0 + 80 && me.HP > me.MaxHP * 0.32f && !me.Kneeling && rival.Mech.HP > rival.Mech.MaxHP * 0.6f) { Away(Time.time - t0); if (Time.time > t0 + 22) Radio.Say("rivalLong", 3, 6); yield return null; } if (!Alive) yield break; now = Stage.End; Radio.Clear();
            var way = Vector3.right; var at = Room(me.transform.position, way); /* 해가 등 뒤에 있고, 빌마는 자기 진영 쪽으로 돌아간다 */ var side = Vector3.Cross(Vector3.up, way); rival.Yield(); rival.Mech.StandStill(); var eye = Clear(from f in new[] { 2f, 4.5f, -1 } from s in new[] { 9f, -9, 7, -7 } select new HangarStage.Shot(at + side * s + way * f + Vector3.up * 2.2f, at + way * 2.2f + Vector3.up * 2.4f, 52, side * (-0.08f * s)), at + Vector3.up * 2.6f, at + way * 4.5f + Vector3.up * 2.6f, at + way * 2 + Vector3.up); if (Vector3.Dot(eye.From - at, side) < 0) side = -side; // 끝까지 한쪽에서만 본다
            hud.Goal("", ""); hud.Point(null, ""); hud.Hint(""); Sound.Music(null, 0); cam.Yaw = Quaternion.LookRotation(way).eulerAngles.y; cam.Pitch = -4; yield return Show(eye, Cut_(at, way, side, eye), 0, true); Player.Control = Player.CanFire = false; yield return Finish(null, "중계소 탈환", "다리 하나를 두고 왔다");
        }
        /// <summary>구한 조종사의 손전등이 고개 아래로 내려간다. 버티는 까닭이 목표에 함께 보인다</summary>
        void Away(float t)
        {
            const float time = 24; float k = Mathf.Clamp01(t / time); if (Crawler.gameObject.activeSelf) { var way = new Vector3(1, 0, 0.35f).normalized; Crawler.position = Floor(Safe + way * (46 * k) + Vector3.up * 2); Crawler.rotation = Quaternion.LookRotation(way) * Quaternion.Euler(4, Mathf.Sin(t * 6) * 12, 0); if (k >= 1) { Crawler.gameObject.SetActive(false); hud.Check(Crawler.position + Vector3.up, "조종사 — 빠져나갔다"); } }
            hud.GoalSub(k < 1 ? "구한 조종사가 고개를 내려가는 중 · 붉은 선이 뻗으면 옆으로 비킨다" : "구한 조종사는 빠져나갔다 · 붉은 선이 뻗으면 옆으로 비킨다");
        }
        /// <summary>멈춘 적 가운데 가장 가까운 것까지의 거리</summary>
        /// <summary>철골 장면은 자리가 정해져 있다. 싸우다 그 자리에 쓰러진 기체가 있으면 카메라와 카야의 길을 막으므로, 컷이 바뀌는 순간에 치운다</summary>
        static void Sweep() { foreach (var e in EnemyPilot.All.ToArray()) if (e && e.Mech.Stopped) { var p = e.transform.position; if (p.x > 9 && p.x < 41 && p.z > -8 && p.z < 13) e.gameObject.SetActive(false); } }
        static float Wrecks(Vector3 at) { float d = 99; foreach (var e in EnemyPilot.All) if (e && e.Mech.Stopped) d = Mathf.Min(d, Vector3.Distance(e.transform.position, at)); return d; }
        /// <summary>마지막 컷을 놓을 트인 자리. 탑의 등불과 건물에서 떨어진 서쪽 능선에서, 싸우던 곳에 가장 가까운 곳을 고른다. 컷으로 바로 넘어간다</summary>
        static Vector3 Room(Vector3 near, Vector3 way)
        {
            var best = new Vector3(-50, 12.05f, 0); float least = 1e9f; for (float x = -54; x <= -40; x += 2) for (float z = -5; z <= 5; z += 2.5f) { var p = new Vector3(x, 12.05f, z); float cost = Vector2.Distance(new Vector2(x, z), new Vector2(near.x, near.z)) + 60 * Physics.OverlapBox(p + way * 4 + Vector3.up * 3, new Vector3(9.5f, 2, 5.5f), Quaternion.identity, Layers.WorldMask).Length + 60 * Physics.OverlapBox(p + way * 15 + Vector3.up * 3, new Vector3(5, 2, 1.6f), Quaternion.identity, Layers.WorldMask).Length + 12 * Mathf.Max(0, 9 - Wrecks(p + way * 3)); if (cost < least) { least = cost; best = p; } } return best;
        }
        /// <summary>붉은 선이 무릎에 멎고, 칼날이 왼쪽 다리를 자르고, 칼끝이 조종석 앞에서 멈춘다. 빌마는 묻고, 듣고, 돌아서서 간다</summary>
        IEnumerator Cut_(Vector3 at, Vector3 way, Vector3 side, HangarStage.Shot far)
        {
            Vector3 G(Vector3 p) => Floor(p + Vector3.up * 2.5f); var r = rival.Mech; var back = Quaternion.LookRotation(-way); me.Warp(G(at), Quaternion.LookRotation(way)); at = me.transform.position; var from = G(at + way * 13); var end = G(at + way * 4.4f); r.Warp(from, back); r.AimPoint = me.Center; me.AimPoint = r.Center; me.Poised(); r.Poised(); var knee = at + Vector3.up * 1.5f + way * 0.3f;
            // 어깨 너머. 자세를 낮춘다
            CutTo(new HangarStage.Shot(at - way * 4.6f + side * 4 + Vector3.up * 4.4f, from - way * 2 + Vector3.up * 2.4f, 44, way * 3)); r.Pose.Impulse("Land", 0.9f); Sound.At("lock", from, 0.8f, 0.7f); for (float t = 0; t < 1.05f; t += Time.deltaTime) { Red(r.Rig.HandL.position, knee, t); yield return null; } NoRed();
            // 무릎 높이. 칼날이 지나간다
            CutTo(new HangarStage.Shot(at + side * 5.6f - way * 1.2f + Vector3.up * 1.2f, at + way * 1.6f + Vector3.up * 1.9f, 54, way * -1)); Sound.At("dash", from, 1, 0.8f); r.Pose.Slash(); Sound.At("saber_swing", from, 1, 0.75f); for (float k = 0; k < 1; k += Time.deltaTime / 0.3f) { r.Drive(Vector3.Lerp(from, end, k), back, -way * 28, true); yield return null; } r.Drive(end, back, null);
            me.TakenScale = 1; me.Hurt(Zone.Legs, new Damage { Amount = 1, PartScale = 99999, From = r, Point = at + Vector3.up * 1.6f, Dir = -way, Melee = true }); me.TakenScale = 0; Radio.Clear(); HitStop.Do(0.2f); HitStop.Drag(0.35f, 0.5f); jolt = 0.8f; Sound.At("saber_hit", at, 1); Fx.Impact(at + Vector3.up * 1.5f, way, Fx.Style.Saber); yield return new WaitForSeconds(0.38f);
            // 주저앉는다
            CutTo(far); yield return new WaitForSeconds(0.25f); Sound.At("fall", at, 1); Fx.Slam(at, 1.6f); jolt = 0.7f; r.AimPoint = me.Center; LaidGun.Drop(me, at + way * 1.6f - side * 3.4f, way - side * 0.5f); yield return new WaitForSeconds(0.9f); r.Pose.Play("Halt"); Sound.At("saber_swing", end, 0.7f, 0.6f); yield return new WaitForSeconds(1.15f); var gap = Vector3.ProjectOnPlane(me.Center + way * 1.5f - Tip(r), Vector3.up); end = G(end + gap); r.Drive(end, back, null); // 칼끝이 조종석 바로 앞에 오게 선다. 컷이 바뀌는 때라 보이지 않는다
            // 칼끝이 조종석 앞에서 멈춘다. 말은 이 거리에서 한다
            CutTo(new HangarStage.Shot(at + side * 5.2f + way * 2.4f + Vector3.up * 2.4f, at + way * 1.7f + Vector3.up * 2.9f, 46, side * -1.6f)); yield return new WaitForSeconds(1.5f); Radio.Say("rivalEnd", 5, 40); yield return null; Line now_ = null; int n = -1; float gone = -1; var turned = Quaternion.LookRotation(way);
            for (float t = 0; Radio.Busy && t < 60; t += Time.deltaTime)
            {
                if (Radio.Current != null && Radio.Current != now_)
                {
                    now_ = Radio.Current; n++; if (n == 1) CutTo(new HangarStage.Shot(at + way * 3.4f + side * 1.9f + Vector3.up * 1.7f, me.Center + Vector3.up * 1.2f, 40, way * -1.5f)); // 올려다보는 1번기
                    else if (n == 2) { CutTo(new HangarStage.Shot(at + way * 0.8f - side * 1.5f + Vector3.up * 2.2f, r.Center + Vector3.up * 1.4f, 40, side)); } // 내려다보는 R-9
                    else if (n == 3) { gone = 0; CutTo(new HangarStage.Shot(at - way * 5.6f + side * 7 + Vector3.up * 2.4f, at + way * 5.5f - side * 0.4f + Vector3.up * 2.7f, 46, -way * 1.6f)); } // 돌아서서 간다
                    else if (n == 4) CutTo(new HangarStage.Shot(at + way * 5.2f + side * 4.2f + Vector3.up * 0.9f, at + Vector3.up * 2.1f, 44, way * 3 + Vector3.up * 1.5f)); // 남은 다리 하나
                }
                if (n == 2 && r.Pose.Playing == "Halt" && Radio.Shown > 2.2f) r.Pose.Cut(0.5f);
                if (gone >= 0) { gone += Time.deltaTime; float k = Mathf.SmoothStep(0, 1, gone / 1.5f); r.AimPoint = end + way * 40 + Vector3.up * 3; r.Drive(G(end + way * (3.1f * Mathf.Max(0, gone - 1.2f))), Quaternion.Slerp(back, turned * Quaternion.Euler(0, 1, 0), k), gone > 1.2f ? way * 3.1f : Vector3.zero); } yield return null;
            }
            yield return new WaitForSeconds(1.2f); r.Drive(r.transform.position, r.transform.rotation, null);
        }
        /// <summary>왼손에 든 칼의 끝. 손에서 가장 먼 모서리다</summary>
        static Vector3 Tip(Mech m)
        {
            var hand = m.Rig.HandL.position; var best = hand; float far = 0; var wrist = m.Rig["WristL"]; if (!wrist) return m.Center; foreach (var f in wrist.GetComponentsInChildren<MeshFilter>()) { var b = f.sharedMesh.bounds; var e = b.extents; var axis = e.x > e.y && e.x > e.z ? Vector3.right * e.x : e.y > e.z ? Vector3.up * e.y : Vector3.forward * e.z; foreach (int s in new[] { 1, -1 }) { var p = f.transform.TransformPoint(b.center + axis * s); if (Vector3.Distance(p, hand) > far) { far = Vector3.Distance(p, hand); best = p; } } } return best;
        }
    }
}
