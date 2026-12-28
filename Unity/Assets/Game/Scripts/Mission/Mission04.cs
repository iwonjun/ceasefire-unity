using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 4번 미션 「검은 화물」: 비 오는 밤, 능선에 숨어 수송대를 기다린다 → 세아가 선두 차를 세우면 호위 둘을 멈춘다 → 화물이 일어난다 → 빔을 쏜 뒤 방열판이 열린 때를 노려 오른팔을 떼고, 달아나는 다리를 쏘아 앉힌다.
    /// 화물을 부수거나 놓치면 실패한다.
    /// </summary>
    public sealed class Mission04 : Mission
    {
        enum Stage { Wait, Guard, Rise, Boss, Flee, Sit }
        /// <summary>선두 차가 서는 자리와 화물이 달아나는 계곡</summary>
        public static readonly Vector3 Halt = new Vector3(-14, 0, -48.4f), Canyon = new Vector3(0, 0, 70), KayaAt = new Vector3(2, 0, -41), CargoAt = new Vector3(2, 0, -33.6f);
        Stage now; readonly Truck[] trucks = new Truck[4]; readonly List<EnemyPilot> foes = new List<EnemyPilot>(); EnemyPilot boss; Tarp tarp; bool sprung, cut; float whole;
        public override string StageName => now.ToString(); protected override bool Fighting => now == Stage.Guard || now == Stage.Boss || now == Stage.Flee; protected override string MechTip => now == Stage.Guard ? "호위는 세아와 하나씩 나눠 맡으십시오." : "빔을 피하고, 등에서 김이 나는 동안 오른팔을 쏘십시오.";
        public override Vector3? Errand => now == Stage.Wait ? new Vector3(-20, 12, -5) : now == Stage.Flee && boss ? boss.transform.position : (Vector3?)null; public override bool Cease => now == Stage.Wait;
        public override Vector3? BotLook => now == Stage.Flee && boss && !Physics.Linecast(me.Center + Vector3.up * 0.7f, Leg, Layers.WorldMask) ? Leg : (Vector3?)null;
        Vector3 Leg => boss.transform.position + Vector3.up * 1.4f + new Vector3(boss.Mech.Velocity.x, 0, boss.Mech.Velocity.z) * 0.03f; public override Vector3? Weak(EnemyPilot e) => e == boss ? Area(e, Zone.ArmR) : (Vector3?)null;
        static Vector3 Area(EnemyPilot e, Zone z) { foreach (var a in e.Mech.Rig.Areas) if (a.Zone == z) return a.Box.bounds.center; return e.Mech.Center; }

        IEnumerator Start()
        {
            marks = MapMarkers.I; bool fresh = Game.Checkpoint != "boss"; var movers = GameObject.Find("Map").transform.Find("Movers"); var bodies = Enumerable.Range(1, 4).Select(i => movers.Find("truck" + i)).ToArray(); var boxes = bodies.SelectMany(b => b.GetComponentsInChildren<Collider>()).ToArray(); foreach (var c in boxes) c.enabled = false; Physics.SyncTransforms(); Nav.Build(new Bounds(new Vector3(0, 12, 0), new Vector3(290, 70, 200))); foreach (var c in boxes) c.enabled = true;
            if (LampRow.I) { LampRow.I.All("tunnel", false); foreach (var g in new[] { "road", "base", "beacon" }) LampRow.I.All(g, true); } var start = marks.One("start"); Enter(fresh ? start.At + Vector3.up * 0.1f : new Vector3(-6, 0.1f, -40), Quaternion.Euler(0, fresh ? 180 : 250, 0), fresh); var b1 = Instantiate(GameAssets.Prefab("B1_S"), new Vector3(17, 12.1f, -8), Quaternion.Euler(0, 215, 0)); b1.name = "B1_Sea"; ally = b1.AddComponent<AllyPilot>(); ally.Mech.TakenScale = 0;
            var road = new List<Vector3> { new Vector3(-150, 0, -59.5f), new Vector3(-135.5f, 0, -59.2f), new Vector3(-122.7f, 0, -57.4f), new Vector3(-109.8f, 0, -56.9f), new Vector3(-96.9f, 0, -58.6f) }; road.AddRange(marks.All("route").Select(s => s.At)); for (int i = 0; i < 4; i++) { var t = bodies[i].gameObject.AddComponent<Truck>(); t.Setup(99999); t.Route("수송차", road.ToArray()); t.Place((fresh ? t.Near(marks.All("convoy")[i].At) + Truck.Axle : t.Near(Halt) - i * 15.5f)); t.Block(); trucks[i] = t; } tarp = Tarp.Cover(trucks[3].transform);
            hud.Wards.Clear(); View(fresh ? 215 : 250); Rain.Begin(cam.transform); Sound.Ambience("rain_loop", 0.45f); while (Game.Busy) yield return null; began = Time.time;
            if (fresh) { yield return Ambush(); if (!Alive) yield break; yield return Guards(); if (!Alive) yield break; } else Park(); yield return Rise(fresh); if (!Alive) yield break; yield return Boss(); if (!Alive) yield break; yield return Flee(); if (!Alive) yield break; yield return Sit();
        }
        void Park() { foreach (var t in trucks) { t.Go = false; t.enabled = false; } }

        IEnumerator Ambush()
        {
            now = Stage.Wait; ally.Active = false; hud.Big("04  검은 화물", Story.Now.Place, 3.6f); hud.Goal("능선에서 기다린다", "쏘지 않는다"); Radio.Say("prep", 2, 20); yield return new WaitForSeconds(1.5f); if (LampRow.I) LampRow.I.Run("tunnel", true, 0.4f); Player.OnShot += (p, k) => sprung = true;
            foreach (var t in trucks) { t.Go = true; t.Cruise = 5; } for (int i = 0; i < 2; i++) { var t = trucks[1 + i]; var e = EnemyPilot.Spawn("R21E", t.transform.position + t.transform.right * (i == 0 ? -5.5f : 5.5f) + Vector3.up * 0.2f, t.transform.rotation, KayaAt, i == 0); Watch(e); foes.Add(e); }
            float stop = trucks[0].Near(Halt); while (Alive && !sprung && trucks[0].At < stop - 2)
            {
                for (int i = 0; i < 4; i++) trucks[i].Stop = i == 0 ? stop : Mathf.Max(trucks[i].At, trucks[i - 1].At - 15); for (int i = 0; i < 2; i++) { var t = trucks[1 + i]; foes[i].Leave = t.transform.position + t.transform.forward * 8 + t.transform.right * (i == 0 ? -5.5f : 5.5f); } hud.GoalSub($"선두 차가 세아의 앞까지 {Mathf.Max(0, Mathf.CeilToInt(stop - trucks[0].At))}m"); yield return null;
            }
            if (!Alive) yield break; var lead = trucks[0]; var from = ally.Mech.Rig.Muzzle.position; var hit = lead.Nose + Vector3.up * 1.2f; ally.Mech.AimPoint = hit; Fx.Beam(from, hit, Fx.Style.Ally); Fx.Muzzle(from, (hit - from).normalized, Fx.Style.Bullet); Sound.At("gun_fire", from, 1, 0.62f); Fx.Explosion(hit, 0.7f); Sound.At("part_break", hit, 1); for (int i = 0; i < 12; i++) Fx.Fume(hit, 1); foreach (var t in trucks) { t.Go = false; t.Stop = t.At; }
            hud.Big("선두 차 정지", "", 2); Radio.Say("ambush", 4, 20); yield return new WaitForSeconds(1.6f);
        }
        IEnumerator Guards()
        {
            now = Stage.Guard; foreach (var e in foes) e.Leave = null; ally.Active = true; enemySeen = true; Sound.Music("music_battle", 0.55f); Radio.Say("wave1", 3, 20); hud.Hint("오른쪽은 세아가 맡는다. 능선 아래로 내려가도 된다", 6); while (Alive) { int n = Left(foes).Count; hud.Goal("호위를 멈춘다", $"R-21 {n}"); if (n == 0) break; yield return null; } if (!Alive) yield break; Park(); Sound.Music("music_tension", 0.35f); Radio.Say("clear1", 3, 20); yield return new WaitForSeconds(1.5f); while (Radio.Busy) yield return null; KeepAt("boss");
        }
        /// <summary>넷째 차의 덮개가 찢어지고 검은 기체가 일어선다</summary>
        IEnumerator Rise(bool fresh)
        {
            now = Stage.Rise; var t = trucks[3]; var bed = t.transform.position - t.transform.forward * 1.5f; var side = t.transform.right * (Vector3.Dot(t.transform.right, KayaAt - bed) > 0 ? 1 : -1); var feet = bed + side * 5.5f; if (Physics.Raycast(feet + Vector3.up * 6, Vector3.down, out var floor, 12, Layers.WorldMask)) feet = floor.point; boss = EnemyPilot.Spawn("RX02E", bed + Vector3.up * 1.1f, Quaternion.LookRotation(side), KayaAt, true); boss.Active = false; boss.Mech.Tough = Zone.Legs; whole = boss.Mech.MaxHP; Watch(boss); Careful(boss, "화물의 코어가 깨졌다", "코어는 쏘지 않는다 — 오른팔을 노린다", "failCore"); boss.Mech.OnStop += d => { if (now != Stage.Sit && !boss.Mech.Kneeling) StartCoroutine(Lose("failCore", "화물의 코어가 깨졌다", "몸통은 쏘지 말고 빔을 든 오른팔을 노리십시오.")); };
            boss.Mech.Bow = true; if (fresh) Radio.Say("event", 4, 12); // 가로등 기둥이나 바위가 가운데를 가리지 않는 자리를 고른다
            var ahead = t.transform.forward; var shot = Clear(from f in new[] { 5f, -5, 7.5f, -7.5f, 2.5f, -2.5f } select new HangarStage.Shot(bed + side * 13 + ahead * f + Vector3.up * 1.8f, bed + Vector3.up * 2.6f, 48, side * -1.2f), bed + side * 3 + ahead * 3 + Vector3.up * 3, bed + side * 3 + Vector3.up * 3, bed + side * 3 - ahead * 3 + Vector3.up * 3);
            yield return Show(shot, Stand(t.transform, bed, feet, side));
        }
        IEnumerator Stand(Transform truck, Vector3 bed, Vector3 feet, Vector3 side)
        {
            // 수송차의 충돌은 지붕 높이까지 막혀 있다. 켜 두면 기체가 화물칸이 아니라 그 위에 얹힌다
            const float floor = 1.65f; var look = Quaternion.LookRotation(side); var walls = truck.GetComponentsInChildren<Collider>(); foreach (var c in walls) c.enabled = false; var skin = boss.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray(); foreach (var r in skin) r.enabled = false; boss.Mech.Bow = true; boss.Mech.Warp(bed + Vector3.up * (floor - 1), look); boss.Mech.Poised(); int hits = 0;
            for (float k = 0; k < 2.3f; k += Time.deltaTime) // 안에서 두 번 민다. 두 번째가 더 세다
            {
                float a = Beat(k, 0.45f), b = Beat(k, 1.45f); tarp.Push = 0.45f * a + b; if (hits == 0 && k > 0.45f || hits == 1 && k > 1.45f) { Sound.At("fall", bed, 0.55f + 0.3f * hits, 0.55f); jolt = 0.25f + 0.3f * hits; for (int i = 0; i < 5; i++) Fx.Splash(bed + Vector3.up * 5 + truck.forward * Random.Range(-3f, 2f), 5); hits++; } boss.Mech.Warp(bed + Vector3.up * (floor - 1), look); yield return null;
            }
            tarp.Tear(); bool shown = false; jolt = 0.8f; Sound.At("part_break", bed, 0.9f, 0.7f); Sound.At("vent_open", bed, 0.8f, 0.7f); for (int i = 0; i < 6; i++) Fx.Steam(bed + Vector3.up * 3.4f + truck.forward * (i - 2.5f), Vector3.up + side * 0.3f, 2);
            for (float k = 0; k < 1.25f; k += Time.deltaTime) { if (!shown && k > 0.2f) { shown = true; foreach (var r in skin) if (r) r.enabled = true; } boss.Mech.Warp(bed + Vector3.up * Mathf.Lerp(floor - 1, floor, Mathf.SmoothStep(0, 1, k / 0.7f)), look); if (Random.value < Time.deltaTime * 14) Fx.Steam(boss.Mech.Center + Random.insideUnitSphere * 1.4f, Vector3.up, 1); yield return null; }
            for (float k = 0; k < 1; k += Time.deltaTime / 1.1f) { boss.Mech.Warp(Vector3.Lerp(bed + Vector3.up * floor, feet + Vector3.up * 0.05f, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.2f, look); boss.Mech.Bow = k < 0.35f; yield return null; } Sound.At("land", feet, 1); Fx.Slam(feet, 1.8f); jolt = 0.7f; boss.Mech.Bow = false; foreach (var c in walls) c.enabled = true;
            for (float k = 0; k < 1.5f; k += Time.deltaTime) { if (Random.value < Time.deltaTime * 14) Fx.Steam(boss.Mech.Center + Random.insideUnitSphere * 1.6f + Vector3.up, Vector3.up, 1); yield return null; } // 빗물이 달아오른 장갑에서 김으로 오른다
        }
        static float Beat(float t, float at) => t < at - 0.14f ? 0 : t < at ? (t - at + 0.14f) / 0.14f : Mathf.Exp(-4 * (t - at));
        IEnumerator Boss()
        {
            now = Stage.Boss; ally.Active = true; boss.Active = true; Sound.Music("music_duel", 0.7f); hud.Big("RX-02", "부수지 말고 세운다", 3.2f); Radio.Say("boss", 4, 20); hud.Hint("빔을 쏘고 나면 등에서 김이 난다. 그때 오른팔을 쏜다", 8); float t0 = Time.time;
            while (Alive && !boss.Mech.Broken(Zone.ArmR))
            {
                hud.Goal("빔을 든 오른팔을 떼어 낸다", boss.Open ? "방열판이 열렸다 — 지금" : "다음 빔을 피한다"); if (boss.Open) hud.Aim(Hud.Part.Arm, Area(boss, Zone.ArmR), $"오른팔 {Mathf.CeilToInt(boss.Mech.PartRatio(Zone.ArmR) * 100)}%"); Spare(); // ‘지금’은 방열판이 열린 동안에만 말한다
                if (!cut && Time.time > t0 + 16 && (Time.time > t0 + 42 || boss.Mech.PartRatio(Zone.ArmR) < 0.55f) && !Radio.Busy) yield return Snip(); yield return null;
            }
        }
        /// <summary>몸통을 겨누고 있으면 쏘면 안 된다는 표시를 띄운다</summary>
        void Spare() { var a = cam.AimAt; if (a && a.Owner == boss.Mech && a.Zone == Zone.Core) hud.Aim(Hud.Part.Never, a.GetComponent<Collider>().bounds.center, "코어 — 쏘지 않는다"); }
        /// <summary>빗속을 가로질러 2번기의 긴 총만 자르고 물러난다</summary>
        IEnumerator Snip()
        {
            cut = true; var sea = ally.transform; var way = me.transform.position - sea.position; way.y = 0; way = Mathf.Abs(way.x) > Mathf.Abs(way.z) ? new Vector3(Mathf.Sign(way.x), 0, 0) : new Vector3(way.x, 0, 0).sqrMagnitude > 1 ? new Vector3(Mathf.Sign(way.x), 0, 0) : Vector3.left; var side = Vector3.Cross(Vector3.up, way); if (side.z > 0) side = -side; var back = (boss.transform.position, boss.transform.rotation); ally.enabled = false; boss.Active = false; ally.Mech.Wish = Vector3.zero;
            yield return Show(Clear(from f in new[] { 2f, 4, 0 } from s in new[] { 7.5f, -7.5f, 9.5f, -9.5f } select new HangarStage.Shot(sea.position + side * s + way * f + Vector3.up * 3, sea.position + way * 2 + Vector3.up * 2.6f, 54, side * (-0.07f * s)), sea.position + Vector3.up * 2.6f, sea.position + way * 4 + Vector3.up * 2.6f), Sever(sea, way)); boss.Mech.Warp(back.position, back.rotation); boss.Active = true; ally = null; Radio.Say("sniperCut", 4, 12); hud.Hint("세아의 총이 잘렸다. 이제 혼자 세운다", 5);
        }
        IEnumerator Sever(Transform sea, Vector3 way)
        {
            var face = Quaternion.LookRotation(way); var m = sea.GetComponent<Mech>(); m.Facing = way; m.AimPoint = m.Center + way * 20; m.Warp(sea.position, face); var from = sea.position + way * 15; var end = sea.position + way * 4.8f; Vector3 G(Vector3 p) => Physics.Raycast(p + Vector3.up * 8, Vector3.down, out var h, 30, Layers.WorldMask) ? h.point + Vector3.up * 0.05f : p;
            Sound.At("boost_start", from, 1, 0.8f); for (float k = 0; k < 1; k += Time.deltaTime / 0.45f) { boss.Mech.Warp(G(Vector3.Lerp(from, end, k)), Quaternion.LookRotation(-way)); boss.Mech.AimPoint = m.Center; yield return null; } boss.Mech.Pose.Slash(); Sound.At("saber_swing", end, 1, 0.8f); yield return new WaitForSeconds(0.25f);
            var gun = m.Rig.Muzzle.position; Fx.Impact(gun, way, Fx.Style.Saber); Sound.At("saber_hit", gun, 1); m.Rig.Break(Zone.ArmR, World.Debris); Fx.PartBreak(gun); yield return new WaitForSeconds(1.7f); for (float k = 0; k < 1; k += Time.deltaTime / 0.4f) { boss.Mech.Warp(G(Vector3.Lerp(end, from, k)), Quaternion.LookRotation(-way)); yield return null; }
        }
        IEnumerator Flee()
        {
            now = Stage.Flee; Radio.Say("arm", 4, 10); yield return new WaitForSeconds(0.8f); boss.Mech.Tough = (Zone)(-1); boss.Leave = Canyon; Radio.Say("knee", 3, 14); hud.Big("북쪽 계곡으로 달아난다", "다리를 쏘아 앉힌다", 2.6f); float far = Flat(Canyon - boss.transform.position);
            while (Alive && !boss.Mech.Kneeling) { float left = Flat(Canyon - boss.transform.position); hud.Goal("다리를 쏘아 앉힌다", $"계곡까지 {Mathf.CeilToInt(left)}m"); hud.Point(boss.transform.position + Vector3.up * 3.4f, "화물"); hud.Aim(Hud.Part.Legs, boss.transform.position + Vector3.up * 1.4f, "다리"); Spare(); if (left < 7) { boss.Active = false; yield return Lose("failEscape", "화물을 놓쳤다", "다리는 판이 얇습니다. 뒤에서 무릎 아래를 노리십시오."); yield break; } yield return null; } hud.Point(null, "");
        }
        IEnumerator Sit()
        {
            now = Stage.Sit; boss.Leave = null; boss.Active = false; boss.Mech.TakenScale = 0; Sound.Music(null, 0); Player.CanFire = false; Radio.Clear(); Radio.Mute("legLost"); me.TakenScale = 1; if (!me.Kneeling) me.Hurt(Zone.Legs, new Damage { Amount = 1, PartScale = 99999, Point = me.transform.position + Vector3.up * 1.5f }); Sound.At("fall", me.transform.position, 1); Fx.Slam(me.transform.position, 1.3f); hud.Goal("", ""); hud.Big("멈췄다", "", 3); Radio.Say("sit", 5, 10); yield return new WaitForSeconds(3.4f); Won = true; Record();
            yield return Talk("rain", () => { me.Warp(KayaAt + Vector3.up * 0.05f, Quaternion.LookRotation(CargoAt - KayaAt)); boss.Mech.Warp(CargoAt + Vector3.up * 0.05f, Quaternion.LookRotation(KayaAt - CargoAt)); Physics.SyncTransforms(); Lamps04(); return Shots04(boss.transform, me.transform, trucks[3].transform); }, null, true); Game.Hangar(Game.HangarPart.After, Story.Now.Back);
        }
        /// <summary>멈춘 수송차의 작업등. 빗속에서 두 기체의 얼굴이 보이게 한다</summary>
        public static void Lamps04()
        {
            foreach (var (from, to, power) in new[] { (new Vector3(11, 6.5f, -40), CargoAt + Vector3.up * 2.4f, 230f), (new Vector3(-7, 6, -34.5f), KayaAt + Vector3.up * 2.4f, 230f) }) { var l = new GameObject("RainLamp").AddComponent<Light>(); l.type = LightType.Spot; l.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from)); l.spotAngle = 58; l.innerSpotAngle = 24; l.range = 26; l.intensity = power; l.color = new Color(1, 0.88f, 0.7f); l.shadows = LightShadows.Soft; }
        }
        public static Dictionary<string, HangarStage.Shot> Shots04(Transform cargo, Transform me, Transform truck) => new Dictionary<string, HangarStage.Shot>
        {
            ["both"] = Cut(me, new Vector3(9, 2.6f, 3.6f), new Vector3(0, 2, 3.6f), 52, new Vector3(-0.8f, 0, 0)), ["cargo"] = Cut(cargo, new Vector3(2.6f, 1.5f, 5.4f), new Vector3(0, 2.5f, 0), 46, new Vector3(-0.5f, 0.1f, 0)), ["kaya"] = Cut(me, new Vector3(-2.8f, 1.6f, 5.4f), new Vector3(0, 2.4f, 0), 46, new Vector3(0.5f, 0.1f, 0)), ["truck"] = Cut(truck, new Vector3(6, 2.2f, -7.5f), new Vector3(0, 1.8f, -1), 50, new Vector3(-0.4f, 0, 0.3f)), ["over"] = Cut(me, new Vector3(5, 8.5f, -5), new Vector3(0, 1.2f, 4), 56, new Vector3(0, -0.4f, 0.4f)),
        };
    }
}
