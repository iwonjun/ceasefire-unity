using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 9번 미션 「냉각탑」: 안개 속으로 탑까지 혼자 걷는다 → 탑 안에서 빌마의 R-9와 일대일 → R-9가 무릎까지 몰리면 방아쇠에서 손을 떼고 기다린다 → 유리가 말한다.
    /// 이 싸움은 쏴서 끝나지 않는다. 벽이 두꺼워 빔이 튕긴다.
    /// </summary>
    public sealed class Mission09 : Mission
    {
        public Transform Truck, Doors; // 장면을 만들 때 놓아 둔다. Doors는 네 문을 막는 셔터
        public static readonly Vector3 Door = new Vector3(-20, 0, 0), KayaAt = new Vector3(-9.5f, 0.1f, 0), RivalAt = new Vector3(8.5f, 0.1f, 0); public const float Quietly = 5; // 쏘지 않고 기다려야 하는 시간
        enum Stage { Walk, Meet, Duel, Halt, Voice }
        Stage now; EnemyPilot vilma; float firedAt; int after; bool bounced; // after는 둘 다 멈춰 선 뒤에 쏜 수
        public override string StageName => now.ToString(); protected override bool Fighting => now == Stage.Duel; protected override string MechTip => "R-9는 한 번 공격하면 왼 어깨의 겹판이 2초 동안 열립니다. 붉은 선은 옆으로, 바닥 원은 뒤로, 어깨가 벌어지면 상자 뒤로 피하십시오.";
        public override Vector3? Errand { get { if (now != Stage.Walk) return null; foreach (var s in marks.All("approach")) if (s.At.x > me.transform.position.x + Arrive + 0.5f) return s.At; return new Vector3(-9, 0, 0); } }
        public override bool Cease => now == Stage.Halt; public override string Note => vilma ? $"R-9 {vilma.Mech.HP / vilma.Mech.MaxHP * 100:0}% {(vilma.Open ? "열림" : "")}" : "";

        protected override void OnDestroy() { base.OnDestroy(); Shots.Ricochet = false; Shots.Bounced -= Back; }
        void Back(Mech who, bool own) { if (who == me && !bounced && !Over) { bounced = true; hud.Hint("벽이 두꺼워 빔이 튕겨 나온다 — 벽을 등진 때는 쏘지 않는다", 4); } }

        IEnumerator Start()
        {
            marks = MapMarkers.I; bool fresh = Game.Checkpoint != "duel"; Nav.Build(new Bounds(new Vector3(-20, 12, 0), new Vector3(170, 60, 130))); var start = marks.One("start"); Enter(fresh ? start.At + Vector3.up * 0.2f : new Vector3(-13.5f, 0.2f, 0), Quaternion.Euler(0, 90, 0), fresh); Player.CanFire = false;
            vilma = EnemyPilot.Spawn("R9", RivalAt, Quaternion.Euler(0, 270, 0), RivalAt, false); vilma.Active = false; vilma.Mech.Bow = true; Watch(vilma); View(90); Sound.Ambience("wind_loop", 0.3f); while (Game.Busy) yield return null; began = Time.time;
            if (fresh) { yield return Walk(); if (!Alive) yield break; } yield return Fight(); if (!Alive) yield break; yield return Halt(); if (Alive) yield return Win();
        }
        void Keep() { var s = Settings.Save; s.mission = "09"; s.checkpoint = Game.Checkpoint = "duel"; Settings.SaveProgress(); Carry(); }
        IEnumerator Walk()
        {
            now = Stage.Walk; hud.Big($"{Story.Now.Number}  {Story.Now.Title}", Story.Now.Place, 3.6f); hud.Goal("가운데 냉각탑으로 들어간다", "소리를 내지 않는다"); hud.Hint("탑 안은 벽이 두껍다. 빔이 튕겨 나온다", 7); Radio.Say("approach", 1, 20); float hum = 0; var turbine = Sound.Loop("generator_loop", transform, 0.0f, true);
            while (Alive && me.transform.position.x < -13.5f) { hum = Mathf.MoveTowards(hum, 0.22f, Time.deltaTime * 0.1f); turbine.volume = hum * Settings.Effects; float left = Flat(me.transform.position - new Vector3(-13.5f, 0, 0)); hud.Point(Door, "서쪽 문"); hud.GoalSub($"탑까지 {Mathf.CeilToInt(left)}m"); yield return null; } turbine.volume = 0.1f * Settings.Effects; hud.Point(null, "");
            if (!Alive) yield break; while (Radio.Busy) yield return null; now = Stage.Meet; Keep(); yield return Talk("inside", Inside);
        }
        /// <summary>탑 안의 첫 대화. R-9는 무릎을 꿇고 있다가 칼을 뽑는다</summary>
        Dictionary<string, HangarStage.Shot> Inside() { Hold(KayaAt, Quaternion.Euler(0, 90, 0)); vilma.Mech.Warp(RivalAt, Quaternion.Euler(0, 270, 0)); vilma.Mech.Bow = true; Truck.gameObject.SetActive(true); return Shots9(vilma.transform, me.transform, Truck); }
        public static Dictionary<string, HangarStage.Shot> Shots9(Transform rival, Transform kaya, Transform truck) => new Dictionary<string, HangarStage.Shot>
        {
            ["arena"] = new HangarStage.Shot(new Vector3(-13, 2.2f, -7.4f), new Vector3(4, 3.4f, 1), 58, new Vector3(1.2f, 0.2f, 0)), ["rival"] = Cut(rival, new Vector3(-2.4f, 1.5f, 5.4f), new Vector3(0.1f, 2.5f, 0), 42, new Vector3(0.5f, 0.05f, -0.3f)), ["kaya"] = Cut(kaya, new Vector3(2.9f, 1.7f, 5.4f), new Vector3(0, 2.8f, 0), 42, new Vector3(-0.5f, 0.05f, -0.3f)),
            ["truck"] = Cut(truck, new Vector3(5.4f, 2.1f, 7.2f), new Vector3(0, 2, 1), 46, new Vector3(-0.6f, 0.05f, -0.2f)), ["blade"] = new HangarStage.Shot((rival.position + kaya.position) / 2 + new Vector3(0.6f, 3.2f, 6.3f), (rival.position + kaya.position) / 2 + new Vector3(0, 2.8f, -0.2f), 46, new Vector3(-0.5f, 0.1f, -0.5f)),
        };
        IEnumerator Fight()
        {
            now = Stage.Duel; Truck.gameObject.SetActive(false); Shots.Ricochet = true; Shots.Bounced += Back; vilma.Mech.Bow = false; Player.CanFire = true; StartCoroutine(Shut(true)); Sound.Music("music_duel", 0.68f); hud.Big("R-9", "추격중대장 빌마 라단", 3); hud.Goal("R-9의 공격을 피하고 틈을 쏜다", "왼 어깨의 겹판이 열릴 때"); hud.Hint("붉은 선은 옆으로 · 바닥 원은 뒤로 · 어깨가 벌어지면 상자 뒤로", 8); yield return new WaitForSeconds(0.8f); vilma.Active = true; enemySeen = true; bool told = false; var foe = vilma.Mech;
            foe.OnHurt += (d, z, a) => { if (now == Stage.Duel && foe.HP <= foe.MaxHP * 0.5f) foe.TakenScale = 0; if (!told && d.From == me && foe.HP < foe.MaxHP * 0.86f) { told = true; Radio.Say("hit", 2, 10); } };
            while (Alive && foe.HP > foe.MaxHP * 0.5f) yield return null;
        }
        protected override void OnOpened(EnemyPilot e) => Radio.Say("open", 3, 2.5f);
        /// <summary>둘 다 멈춰 선다. 방아쇠에서 손을 떼고 있으면 유리가 말한다</summary>
        IEnumerator Halt()
        {
            now = Stage.Halt; vilma.Yield(); vilma.Mech.TakenScale = 0; me.TakenScale = 0; Sound.Music(null, 0); StartCoroutine(Shut(false)); vilma.Plates.Drop(); yield return new WaitForSeconds(0.5f); Radio.Clear(); Radio.Say("half", 4, 20); Sound.Ambience("wind_loop", 0.16f); firedAt = Time.time; Player.OnShot += (p, k) => Fired(); hud.Goal("방아쇠에서 손을 뗀다", "기다린다"); hud.Big("", "", 0.1f); bool asked = false; float held = 0;
            while (Alive && (Radio.Busy || !asked || held < Quietly))
            {
                me.TakenScale = 0; if (me.Heat.Percent < 81 && !me.Heat.Overheated) me.Heat.Fire((0.81f - me.Heat.Ratio) * Balance.HeatMax); held = Time.time - firedAt; vilma.Mech.Wish = Vector3.zero; vilma.Mech.AimPoint = me.Center; vilma.Mech.Facing = me.transform.position - vilma.transform.position; if (GameInput.Now.Saber || Player.Blade && GameInput.Now.PrimaryDown || GameInput.Now.Missile) firedAt = Time.time;
                if (!asked && !Radio.Busy) { asked = true; Radio.Say("halt", 4, 30); } hud.GoalSub(held < 1.5f && Time.time - firedAt < 1.5f && asked ? "쏘지 않는다" : "아무것도 하지 않는다"); yield return null;
            }
        }
        /// <summary>네 문의 셔터가 내려오거나 올라간다. 싸움은 탑 안에서만 한다</summary>
        IEnumerator Shut(bool down)
        {
            Doors.gameObject.SetActive(true); Sound.At("mech_stop", new Vector3(0, 6, 0), 0.8f, 0.7f); float from = Doors.position.y; for (float t = 0; t < 1; t += Time.deltaTime / 1.3f) { Doors.position = Vector3.up * Mathf.Lerp(from, down ? 0 : 11.2f, down ? t * t : t); yield return null; }
            Doors.position = Vector3.up * (down ? 0 : 11.2f); if (down) { Sound.At("part_break", new Vector3(0, 1, 0), 0.8f, 0.6f); CameraRig.Shake(me.transform.position, 0.35f, 40); } else Doors.gameObject.SetActive(false);
        }
        void Fired() { firedAt = Time.time; if (now != Stage.Halt || Over) return; after++; hud.Hint("쏘지 않는다. 손을 떼고 기다린다", 3); Radio.Say("shy", 5, 2); }
        protected override void Update() { base.Update(); if (now >= Stage.Halt && me) me.TakenScale = 0; }
        IEnumerator Win()
        {
            now = Stage.Voice; Won = true; Player.CanFire = false; Record(); Game.Last.Guarded = new[] { ("R-9", after == 0 ? "멈춘 뒤 쏘지 않았다" : "교전 중지") }; hud.Goal("", ""); yield return Talk("voice", Blade, Act, true); Game.Hangar(Game.HangarPart.After, Story.Now.Back);
        }
        /// <summary>칼끝이 B2의 목 앞에서 멎어 있다</summary>
        Dictionary<string, HangarStage.Shot> Blade()
        {
            Hold(new Vector3(-2.2f, 0.1f, 0), Quaternion.Euler(0, 90, 0)); me.Bow = false; vilma.Mech.Warp(new Vector3(2.4f, 0.1f, 0.5f), Quaternion.Euler(0, 270, 0)); vilma.Mech.Bow = false; vilma.Mech.Pose.Frozen = 0.24f; Truck.gameObject.SetActive(true); return Shots9(vilma.transform, me.transform, Truck);
        }
        /// <summary>대본의 do. fold는 칼을 접고, leave는 R-9가 안개 속으로 걸어 나간다. 뛰지 않는다</summary>
        IEnumerator Act(string id)
        {
            var v = vilma.Mech; if (id == "fold") { yield return new WaitForSeconds(0.5f); Sound.At("vent_close", v.Center, 0.7f); for (float t = 0.24f; t < MechPose.SwingEnd; t += Time.deltaTime * 0.5f) { v.Pose.Frozen = t; yield return null; } v.Pose.Frozen = -1; me.Bow = true; yield return new WaitForSeconds(1.1f); yield break; }
            var at = v.transform.position; for (float t = 0; t < 7; t += Time.deltaTime) { float turn = Mathf.SmoothStep(0, 1, t / 2.2f), pace = 2.6f * Mathf.Clamp01((t - 1.9f) / 0.8f); var way = Quaternion.Euler(0, 270 - 172 * turn, 0); at += way * Vector3.forward * (pace * Time.deltaTime); v.Drive(at, way, way * Vector3.forward * pace); yield return null; }
        }
    }
}
