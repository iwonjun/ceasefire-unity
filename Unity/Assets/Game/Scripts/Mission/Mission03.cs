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
        public static readonly Vector3 Hinge = new Vector3(35, 12, 0), Down = new Vector3(30.4f, 12, 0.4f), Under = new Vector3(27.4f, 12, 0), Foot = new Vector3(0, 12, 1.5f); public const float Lean = 55;
        enum Stage { Climb, Tower, Hold, Lift, Rival, End }
        Stage now; Rack tower; readonly List<EnemyPilot> foes = new List<EnemyPilot>(); EnemyPilot rival; GameObject wreck; float aimed = -1; bool saved;
        public override string StageName => now.ToString(); protected override bool Fighting => now == Stage.Climb || now == Stage.Hold || now == Stage.Rival; protected override string MechTip => now == Stage.Climb ? "붉은 선이 흔들리다가 멎으면 한 박자 뒤에 옆으로 대시하십시오. 바위 뒤로는 총알이 오지 않습니다." : "탑 옆의 모래주머니 뒤에서 하나씩 상대하십시오.";
        public override Vector3? Errand => now == Stage.Lift ? Under : Foot; public override GameInput.State Extra => now == Stage.Lift && !Player.Control ? new GameInput.State { Move = Vector2.up } : default;

        IEnumerator Start()
        {
            marks = MapMarkers.I; string from = Game.Checkpoint; bool fresh = from != "relay" && from != "rival"; Nav.Build(new Bounds(new Vector3(0, 12, 0), new Vector3(290, 70, 200))); var start = marks.One("start"); var row = LampRow.I; if (row) foreach (var g in new[] { "beacon", "base", "tunnel" }) row.All(g, !fresh);
            Enter(fresh ? start.At + Vector3.up * 0.1f : Foot + new Vector3(4, 0.1f, 0), Quaternion.Euler(0, 90, 0), fresh); var b1 = Instantiate(GameAssets.Prefab("B1_S"), fresh ? start.At + new Vector3(-8, 0.1f, -8) : new Vector3(-3, 12.1f, -4), Quaternion.Euler(0, 90, 0)); b1.name = "B1_Sea"; ally = b1.AddComponent<AllyPilot>(); ally.Mech.TakenScale = 0; ally.Follow = () => now == Stage.Climb ? me.transform.position - new Vector3(9, 0, 5) : new Vector3(-3.5f, 12, -4); ally.Active = true;
            View(90); Sound.Ambience("wind_loop", 0.45f); while (Game.Busy) yield return null; began = Time.time; Scaffold.localRotation = Quaternion.Euler(0, 0, 0);
            if (fresh) { yield return Climb(); if (!Alive) yield break; yield return Lamps(); if (!Alive) yield break; } if (from != "rival") { yield return Hold(); if (!Alive) yield break; yield return Lift(); if (!Alive) yield break; } yield return Duel_();
        }
        protected override void Update() { base.Update(); if (now == Stage.Rival && me && me.HP < me.MaxHP * 0.32f) me.TakenScale = 0; if (now == Stage.Climb && aimed > 0 && Time.time > aimed) { aimed = -1; if (Time.time - me.LastHurt > 2) Radio.Say("dodge", 2, 3); } }
        protected override void OnAimed(EnemyPilot e)
        {
            if (e.Spec.Kind != "Sniper") { base.OnAimed(e); return; } if (e.Prey != null) return; Radio.Say("sniper", 4, 2, false, Fill("side", Side(e.transform.position))); aimed = Time.time + e.Spec["BeamTell"] + 0.35f; hud.Hint("붉은 선이 멎으면 한 박자 — 그때 옆으로 대시", 2.5f);
        }

        IEnumerator Climb()
        {
            now = Stage.Climb; hud.Big("03  능선의 불빛", Story.Now.Place, 3.6f); hud.Goal("중계탑까지 올라간다", "길은 셋이다. 바위 뒤로 간다"); hud.Point(Foot + Vector3.up * 5, "중계탑"); Radio.Say("prep", 1, 20); var at = marks.All("enemy"); yield return Send(foes, new Foe("R21", at[0], at[0].At, true), new Foe("R23", at[2], at[2].At, false, true), new Foe("R21", at[4], new Vector3(-24, 12, 0)), new Foe("R23", at[3], at[3].At, false, true));
            foreach (var e in foes.Where(e => e.Spec.Id == "R23")) e.Mech.OnStop += _ => Radio.Say("sniperDown", 2, 8); Sound.Music("music_tension", 0.6f);
            while (Alive) { var left = Left(foes); if (left.Any(e => Vector3.Distance(e.transform.position, me.transform.position) < 80)) enemySeen = true; bool near = Flat(me.transform.position - Foot) < 13 && me.transform.position.y > 10; hud.GoalSub(left.Count > 0 ? $"남은 적 {left.Count}" : "탑 아래로 간다"); if (near && left.Count == 0) break; yield return null; }
        }
        IEnumerator Lamps()
        {
            now = Stage.Tower; Sound.Music("music_tension", 0.35f); hud.Point(null, ""); hud.Goal("탑 아래에서 기다린다", "세아가 스위치를 올린다"); Radio.Say("tower", 3, 30); yield return null; while (Radio.Busy) yield return null; float until = Time.time + 9; while (Time.time < until && Flat(ally.transform.position - new Vector3(-3.5f, 0, -4)) > 5) yield return null;
            Sound.At("plug", Foot, 1); yield return new WaitForSeconds(0.5f); var row = LampRow.I; row.Run("beacon", true, 0.5f, i => Sound.At("relay", Foot + Vector3.up * 8, 0.6f)); yield return new WaitForSeconds(1.2f); row.Run("base", true, 0.45f); row.Run("tunnel", true, 0.45f); hud.Big("중계소 R-4", "다섯 달 만에 불이 켜졌다", 3); Radio.Say("relay", 3, 30); yield return new WaitForSeconds(3); while (Radio.Busy) yield return null; KeepAt("relay");
        }
        IEnumerator Hold()
        {
            now = Stage.Hold; tower = Rack.At("중계탑", new Bounds(new Vector3(0, 14.6f, 7.4f), new Vector3(3.4f, 5.2f, 3)), Balance.EarlyOf("Tower")); tower.Scale = Settings.Difficulty.Generator; tower.OnDestroyed += () => StartCoroutine(Lose("failTower", "탑이 꺼졌다", "탑에 가까운 적부터 상대하십시오. 멀리 있는 중화기형은 세아에게 맡기십시오.")); hud.Wards.Add(tower); enemySeen = true; foes.Clear(); Sound.Music("music_battle", 0.6f); hud.Big("북동쪽에서 온다", "수비대가 올 때까지 탑을 지킨다", 3); Radio.Say("wave2", 3, 20); var a = marks.All("wave1"); var b = marks.All("wave2"); var post = marks.All("hold");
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
            now = Stage.Lift; Player.CanFire = Player.Control = false; Sound.Music(null, 0); hud.Goal("", ""); Sound.At("cannon_fire", new Vector3(110, 6, 0), 0.8f); yield return new WaitForSeconds(0.7f); hud.Quiet = true; Waiting(); float lean = Lean;
            yield return Show(new HangarStage.Shot(new Vector3(21.5f, 13.3f, 10.5f), new Vector3(30.5f, 15.6f, 0), 58, new Vector3(1.6f, 0, -1.8f)), Catch(), 1.2f); Player.CanFire = Player.Control = false; me.Heal(me.MaxHP * 0.3f, 0);
            Radio.Say("event", 5, 30); hud.Goal("조종사가 빠져나올 때까지 받친다"); var strain = Sound.Loop("servo_loop", me.transform, 0.8f, true); strain.pitch = 0.55f; float got = 0, sag = 0, spark = 0; var stand = me.transform.position; var from = Down + new Vector3(-0.6f, 0.05f, 2.2f); var to = new Vector3(24.6f, 12.05f, 7.4f); Crawler.position = from;
            while (got < 1)
            {
                float dt = Time.deltaTime; bool on = GameInput.Now.Move.y > 0.3f; sag = Mathf.Clamp(sag + dt * (on ? -0.8f : 0.34f), 0, 1); if (on && sag < 0.5f) got += dt / 12; if (sag >= 1) { sag = 0.45f; me.Hurt(Zone.Core, new Damage { Amount = 30, Point = me.Center + Vector3.up, Dir = Vector3.left, Heavy = true }); Sound.At("part_break", me.Center, 0.8f); }
                float shake = Mathf.Sin(Time.time * 29) * 0.3f + Mathf.Sin(Time.time * 11) * 0.4f; Scaffold.localRotation = Tilt(lean + sag * 5 + shake * (on ? 0.7f : 1.2f)); me.Warp(stand + Vector3.right * (shake * 0.02f - sag * 0.25f), Quaternion.Euler(0, 90, 0)); me.AimPoint = Hinge + Vector3.up * 5; strain.volume = (on ? 0.9f : 0.4f) * Settings.Effects; strain.pitch = 0.55f + 0.3f * sag; CameraRig.Shake(me.transform.position, 0.03f, 30); if (me.Pose.Playing != "Brace") me.Pose.Play("Brace", 1, null, 1, 0.5f); me.Pose.Bear(Mathf.Lerp(0.6f, 1.2f, sag * 1.4f));
                if (got > 0.16f) { if (!Crawler.gameObject.activeSelf) Crawler.gameObject.SetActive(true); float k = Mathf.InverseLerp(0.16f, 1, got); Crawler.position = Vector3.Lerp(from, to, k); Crawler.rotation = Quaternion.LookRotation(to - from) * Quaternion.Euler(0, k < 0.93f ? Mathf.Sin(got * 70) * 16 : 0, 0); hud.Point(Crawler.position + Vector3.up * 0.8f, "조종사"); }
                if ((spark -= dt) < 0) { spark = on ? 0.12f : 0.3f; Fx.Impact(me.Center + new Vector3(0.9f, 1.3f, Random.Range(-1f, 1f)), Vector3.left, Fx.Style.Bullet); Fx.Dust(Hinge + new Vector3(-4, 5, Random.Range(-2f, 2f)), 1); } if (!on || got < 0.12f) hud.Hint($"{GameInput.Key("move")} — 앞으로 계속 민다", 0.3f); yield return null; // 얼마나 남았는지는 손전등이 보여 준다
            }
            hud.Hint(""); hud.Goal("", ""); hud.Point(null, ""); me.Pose.Play("SetDown"); for (float t = 0; t < 1; t += Time.deltaTime / 3.4f) { Scaffold.localRotation = Tilt(Mathf.Lerp(lean, 79, t * t * (3 - 2 * t))); me.Warp(stand + Vector3.left * 5.5f * t, Quaternion.Euler(0, 90, 0)); strain.volume = 0.8f * (1 - t) * Settings.Effects; if (t > 0.86f && laid) { laid.Pick(); laid = null; } yield return null; } // 소리 나지 않게 내려놓는다
            Destroy(strain.gameObject); Sound.At("step_2", Hinge, 0.5f, 0.7f); foreach (var c in Scaffold.GetComponentsInChildren<Collider>()) c.enabled = true; saved = true; Player.Refill(); cam.Close = 0; Radio.Say("behind", 5, 20); hud.Behind(rival.transform.position + Vector3.up * 3, "뒤에 누가 서 있다"); yield return null; float seen = 0; while (Radio.Busy) { if (cam.Looking) seen += Time.deltaTime; yield return null; } for (float t = 0; t < 3 && seen < 1.2f; t += Time.deltaTime) { if (cam.Looking) seen += Time.deltaTime; yield return null; } KeepAt("rival");
        }
        /// <summary>빌마는 철골이 넘어질 때부터 뒤쪽 능선에 서 있다. 받치는 동안에는 쏘지 않는다</summary>
        void Waiting() { if (rival) return; rival = EnemyPilot.Spawn("R9", new Vector3(-24, 12.2f, 0), Quaternion.Euler(0, 90, 0), new Vector3(-10, 12, 0), true); rival.Active = false; Watch(rival); }
        /// <summary>포탄이 철골을 부러뜨리고, 넘어오는 것을 카야가 뛰어들어 받는다. 까만 화면으로 가리지 않는다</summary>
        IEnumerator Catch()
        {
            var shell = new Vector3(37, 16, 3); var east = Quaternion.Euler(0, 90, 0); var to = Under + Vector3.up * 0.05f; var from = new Vector3(12.5f, 12.05f, -0.4f); var way = (to - from).normalized; wreck = Wreck(); foreach (var c in Scaffold.GetComponentsInChildren<Collider>()) c.enabled = false; Crawler.gameObject.SetActive(false); Scaffold.localRotation = Tilt(0); me.Warp(from, east); me.AimPoint = Hinge + Vector3.up * 5; me.Poised();
            yield return new WaitForSeconds(0.6f); Fx.Explosion(shell, 2); Sound.At("explosion", shell, 1); Sound.At("part_break", shell, 1, 0.6f); jolt = 0.75f; const float time = 1.75f; bool gone = false, held = false; laid = null;
            for (float t = 0; t < time; t += Time.deltaTime)
            {
                Scaffold.localRotation = Tilt(Lean * Mathf.Pow(t / time, 2.4f)); if (Random.value < Time.deltaTime * 14) Fx.Dust(Hinge + new Vector3(-3 * t, 3 + 4 * Random.value, Random.Range(-2f, 2f)), 1); float k = Mathf.InverseLerp(0.4f, time - 0.08f, t);
                if (k > 0 && !gone) { gone = true; Sound.At("dash", from, 1, 0.9f); Fx.Slam(from, 0.8f); } if (t > time - 0.24f && !held) { held = true; me.Pose.Play("Brace"); } if (!laid && k > 0.3f) laid = LaidGun.Drop(me, to + new Vector3(-5, 0, -2), new Vector3(1, 0, -0.35f)); // 두 손을 쓰려고 총을 놓는다
                me.Drive(Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, k)), east, way * (6 * k * (1 - k) * Vector3.Distance(from, to) / (time - 0.48f)), k > 0.02f && k < 0.82f); yield return null;
            }
            me.Drive(to, east, null); Scaffold.localRotation = Tilt(Lean); HitStop.Do(0.13f); jolt = 1; Sound.At("fall", Hinge, 1, 0.55f); Sound.At("ram_hit", to, 0.9f, 0.6f); Fx.Slam(to, 1.5f); var hand = me.Center + new Vector3(0.9f, 2.2f, 0.5f); for (int i = 0; i < 5; i++) Fx.Impact(hand + Vector3.forward * (i * 0.4f - 0.8f), Vector3.left, Fx.Style.Bullet); // 왼손이 먼저 닿고 무게가 실린다
            for (float t = 0; t < 1.3f; t += Time.deltaTime) { Scaffold.localRotation = Tilt(Lean + 5 * Mathf.Exp(-4.5f * t) * Mathf.Cos(15 * t)); me.Warp(to + Vector3.left * (0.4f * (1 - Mathf.Exp(-7 * t))), east); yield return null; } cam.Yaw = 90; cam.Pitch = -4; cam.Close = 1;
        }

        // ------------------------------------------------------------ 정해진 패배
        IEnumerator Duel_()
        {
            if (!saved) { wreck = Wreck(); Scaffold.localRotation = Tilt(79); Crawler.gameObject.SetActive(true); Crawler.SetPositionAndRotation(new Vector3(24.6f, 12.05f, 7.4f), Quaternion.Euler(0, 200, 0)); Hold(Under + Vector3.left * 5.5f, Quaternion.Euler(0, 270, 0)); cam.Snap(); }
            now = Stage.Rival; hud.Quiet = false; cam.Close = 0; ally.Active = false; ally.Follow = () => new Vector3(-3.5f, 12, -4); Radio.Mute("legLost"); Radio.Mute("lowHP"); Waiting(); hud.Big("R-9", "추격중대장 빌마 라단", 3.4f); hud.Goal("버틴다", "이길 수 있는 상대가 아니다"); Radio.Say("rival", 4, 20); Player.Control = Player.CanFire = true; Sound.Music("music_duel", 0.7f); yield return new WaitForSeconds(4); hud.Behind(null); rival.Active = true; float t0 = Time.time;
            while (Alive && Time.time < t0 + 80 && me.HP > me.MaxHP * 0.32f && !me.Kneeling && rival.Mech.HP > rival.Mech.MaxHP * 0.6f) { hud.GoalSub("붉은 선이 뻗으면 옆으로 비킨다"); if (Time.time > t0 + 22) Radio.Say("rivalLong", 3, 6); yield return null; } if (!Alive) yield break; now = Stage.End; Radio.Clear();
            var at = me.transform.position; if (at.y < 10) at = new Vector3(14, 12.05f, 0); var way = rival.transform.position - at; way.y = 0; way = way.sqrMagnitude > 1 ? way.normalized : Vector3.left; var side = Vector3.Cross(Vector3.up, way); rival.Yield(); yield return Show(Clear(from f in new[] { 2f, 4.5f, -1 } from s in new[] { 9f, -9, 7, -7 } select new HangarStage.Shot(at + side * s + way * f + Vector3.up * 2.2f, at + way * 2.2f + Vector3.up * 2.4f, 52, side * (-0.08f * s)), at + Vector3.up * 2.6f, at + way * 4.5f + Vector3.up * 2.6f, at + way * 2 + Vector3.up), Cut_(at, way));
            Player.Control = Player.CanFire = false; cam.Yaw = Quaternion.LookRotation(way).eulerAngles.y; Radio.Say("rivalEnd", 5, 40); yield return null; while (Radio.Busy) yield return null; yield return Finish(null, "중계소 탈환", "다리 하나를 두고 왔다");
        }
        /// <summary>칼날이 왼쪽 다리를 자르고, 칼끝이 조종석 앞에서 멈춘다</summary>
        IEnumerator Cut_(Vector3 at, Vector3 way)
        {
            me.Warp(at + Vector3.up * 0.05f, Quaternion.LookRotation(way)); var from = at + way * 13; var end = at + way * 4.4f; rival.Mech.Warp(from, Quaternion.LookRotation(-way)); rival.Mech.AimPoint = me.Center; yield return new WaitForSeconds(0.9f); Sound.At("dash", from, 1, 0.8f); rival.Mech.Pose.Slash(); Sound.At("saber_swing", from, 1, 0.75f);
            for (float k = 0; k < 1; k += Time.deltaTime / 0.3f) { rival.Mech.Warp(Vector3.Lerp(from, end, k) + Vector3.up * 0.05f, Quaternion.LookRotation(-way)); yield return null; }
            me.TakenScale = 1; me.Hurt(Zone.Legs, new Damage { Amount = 1, PartScale = 99999, From = rival.Mech, Point = at + Vector3.up * 1.6f, Dir = -way, Melee = true }); me.TakenScale = 0; Sound.At("saber_hit", at, 1); Fx.Impact(at + Vector3.up * 1.5f, way, Fx.Style.Saber); yield return new WaitForSeconds(0.6f); Sound.At("fall", at, 1); Fx.Slam(at, 1.6f); rival.Mech.AimPoint = me.Center; yield return new WaitForSeconds(2.4f);
        }
    }
}
