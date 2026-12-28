using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 요새기 R-7 모노리스. 키 16m, 무한궤도 발로 천천히 움직인다. 공격을 시작하면 가슴의 덧문이 열려 코어가 드러난다. 오른쪽 코어가 멎은 뒤에야 왼쪽이 열린다.
    /// 공격은 네 가지다: 총열(기둥 뒤로), 망치(뛴다), 미사일(원 밖으로), 광선(호를 벗어난다). 머리 위 조종실에는 도른이 있다.
    /// </summary>
    public sealed class Fortress : MonoBehaviour
    {
        public static Fortress I { get; private set; } const float Body = 100000; // 장갑은 깎이지 않는다
        // 편집기가 채운다. 배열은 0이 오른쪽, 1이 왼쪽
        public Transform Hips, Torso, Rack, Barrels, Muzzle, Eye; public Transform[] Leg, Knee, Foot, Arm, Fore, Core, Up, Down; public Collider[] Heart; public GameObject[] Glow;
        public Mech Mech { get; private set; } /// <summary>싸운다. 꺼져 있으면 걷기만 한다</summary>
        public bool Active; /// <summary>공격 사이의 쉬는 시간 배율</summary>
        public float Calm = 1; public int Now { get; private set; } /// <summary>지금 드러난 코어가 있다</summary>
        public bool Open => Now < 2 && wide[Now] > 0.6f; public string Doing { get; private set; } = ""; public Vector3 Heart_ => Heart[Mathf.Min(Now, 1)].bounds.center; public float Left => Now > 1 ? 0 : Mech.PartRatio(Now == 0 ? Zone.ArmR : Zone.ArmL);
        public event Action<string> OnTell; public event Action<int, Damage> OnCore; public event Action<float> OnBridge; public event Action OnArmour;
        Vector3[] path; int step; bool busy, down; float openUntil, spin, spinSpeed, raise, raiseTo, dip, dipTo, kneel, twist, sway, dustAt; Vector3? aim; readonly float[] wide = new float[2]; Vector3 hips0; readonly Vector3[] up0 = new Vector3[2], down0 = new Vector3[2]; readonly List<string> seen = new List<string>(); string last = ""; AudioSource engine;
        static float V(string key) => Balance.R7Of(key); static float Slow => Settings.Difficulty.EnemyRest;

        public static Fortress Begin(Vector3 at, Quaternion look, Vector3[] path, int core = 0)
        {
            var g = Instantiate(GameAssets.Prefab("R7"), at, look); g.name = "R7"; var f = g.GetComponent<Fortress>(); f.path = path; f.Mech = g.AddComponent<Mech>(); var m = f.Mech; m.Fixed = true; float hp = (float)Balance.R7["Core"][Settings.DifficultyIndex] / Body;
            m.Setup("R-7", true, Body, new Dictionary<string, float> { ["ArmR"] = hp, ["ArmL"] = hp }); m.OnHurt += (d, z, a) => { if (z == Zone.Head) f.OnBridge?.Invoke(a); else if (z == Zone.Core || z == Zone.Legs) f.OnArmour?.Invoke(); }; m.OnBreak += (z, d) => f.Stopped(z == Zone.ArmR ? 0 : 1, d); f.engine = Sound.Loop("generator_loop", g.transform, 0.5f); f.engine.pitch = 0.6f;
            if (core > 0) { f.Glow[0].SetActive(false); f.Now = 1; m.Hurt(Zone.ArmR, new Damage { Amount = 1e6f * hp, PartScale = 1 }); } m.Middle = f.Core[f.Now]; f.StartCoroutine(f.Fight()); return f;
        }
        void Awake() { I = this; Rest(); }
        /// <summary>처음 자세를 외워 둔다</summary>
        public void Rest() { hips0 = Hips.localPosition; for (int i = 0; i < 2; i++) { up0[i] = Up[i].localPosition; down0[i] = Down[i].localPosition; } }
        void OnDestroy() { if (I == this) I = null; }
        void Stopped(int i, Damage d)
        {
            Glow[i].SetActive(false); Now = i + 1; Mech.Middle = Core[Mathf.Min(Now, 1)]; var at = Core[i].position; Fx.Explosion(at, 2); Sound.At("explosion", at, 1); CameraRig.Shake(at, 0.6f, 90); openUntil = 0; if (Now == 2) down = true; OnCore?.Invoke(i, d);
        }
        /// <summary>무릎을 꿇는다</summary>
        public void Kneel(bool now = false) { down = true; Active = false; aim = null; raiseTo = 0; if (now) kneel = 1; }
        /// <summary>떨어져 나간 오른팔을 받아 간다. 총열이 위로 선 채 팔꿈치로 버티고 있다</summary>
        public Transform Shed(Vector3 at)
        {
            var p = new GameObject("FallingArm").transform; p.position = at; Fore[0].localRotation = Quaternion.identity; Arm[0].SetParent(p, false); Arm[0].localRotation = Quaternion.Euler(-90, 0, 0); Arm[0].localPosition = Vector3.up * 1.05f - Arm[0].localRotation * Fore[0].localPosition; foreach (var c in Arm[0].GetComponentsInChildren<Collider>()) c.enabled = false; return p;
        }

        // ------------------------------------------------------------ 몸
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; var player = PlayerPilot.I; bool moving = false;
            if (!down && Mech && !Mech.Stopped && path != null)
            {
                var to = path[step] - transform.position; to.y = 0; if (to.magnitude < 0.6f) step = step + 1 < path.Length ? step + 1 : 3; else if (!busy) { transform.position += to.normalized * (V("Walk") * dt); moving = true; }
                if (player) { var see = player.transform.position - transform.position; float want = Quaternion.LookRotation(new Vector3(see.x, 0, see.z)).eulerAngles.y, yaw = transform.eulerAngles.y; if (!busy) yaw = Mathf.MoveTowardsAngle(yaw, want, V("Turn") * dt); transform.rotation = Quaternion.Euler(0, yaw, 0); twist = Mathf.MoveTowards(twist, Mathf.Clamp(Mathf.DeltaAngle(yaw, want), -40, 40), 34 * dt); }
            }
            if (engine) engine.volume = Mathf.MoveTowards(engine.volume, (down ? 0 : moving ? 0.75f : 0.45f) * Settings.Effects, dt * 0.5f); if (moving && Time.time > dustAt) { dustAt = Time.time + 0.16f; foreach (var f in Foot) Fx.Dust(f.position + Vector3.down * 1.1f, 1.6f); } if (moving) CameraRig.Shake(transform.position, 0.012f, 60);
            sway = moving ? sway + dt * 2.1f : sway; Pose(dt);
        }
        /// <summary>관절을 자세에 맞춘다. 편집기에서 사진을 찍을 때도 쓴다</summary>
        public void Pose(float dt, bool snap = false)
        {
            float Go(float a, float b, float rate) => snap ? b : Mathf.MoveTowards(a, b, rate * dt); kneel = Go(kneel, down ? 1 : 0, 0.55f); dip = Go(dip, dipTo, dipTo > dip ? 5 : 1.1f); raise = Go(raise, raiseTo, raiseTo > raise ? 130 : 620); float k = Mathf.Max(Mathf.SmoothStep(0, 1, kneel), dip * 0.5f);
            Hips.localPosition = hips0 + Vector3.down * (2.27f * k) + Vector3.up * (Mathf.Sin(sway * 2) * 0.05f); for (int i = 0; i < 2; i++) { Leg[i].localRotation = Quaternion.Euler(-60 * k, 0, 0); Knee[i].localRotation = Quaternion.Euler(105 * k, 0, 0); Foot[i].localRotation = Quaternion.Euler(-45 * k, 0, 0); }
            Torso.localRotation = Quaternion.Euler(12 * kneel + 20 * dip, twist * (1 - kneel), Mathf.Sin(sway) * 0.8f); Arm[1].localRotation = Quaternion.Euler(-raise, 0, 0); Fore[1].localRotation = Quaternion.Euler(-12 - 18 * kneel, 0, 0);
            if (Fore[0].IsChildOf(transform)) { var want = aim is Vector3 a0 ? Quaternion.LookRotation(a0 - Fore[0].position) : Torso.rotation * Quaternion.Euler(kneel > 0.1f ? 38 * kneel : 6, 0, 0); Fore[0].rotation = snap ? want : Quaternion.RotateTowards(Fore[0].rotation, want, 70 * dt); }
            spinSpeed = Mathf.MoveTowards(spinSpeed, Doing == "gatling" ? 1500 : 0, 800 * dt); spin = Mathf.Repeat(spin + spinSpeed * dt, 360); Barrels.localRotation = Quaternion.Euler(0, 0, spin);
            for (int i = 0; i < 2; i++) { bool gone = Now > i; wide[i] = Go(wide[i], gone ? 0.75f : i == Now && Time.time < openUntil ? 1 : 0, 1.9f); float o = Mathf.SmoothStep(0, 1, wide[i]) * 0.78f; Up[i].localPosition = up0[i] + Vector3.up * o; Down[i].localPosition = down0[i] + Vector3.down * o; Heart[i].enabled = !gone && wide[i] > 0.55f; if (gone && UnityEngine.Random.value < dt * 5) Fx.Fume(Core[i].position + transform.forward, 0.8f); }
        }

        // ------------------------------------------------------------ 공격
        IEnumerator Fight()
        {
            yield return null; while (!down)
            {
                Doing = ""; busy = false; float wait = V("Rest") * Slow * Calm; for (float t = 0; t < wait || !Active; t += Time.deltaTime) { if (down) yield break; yield return null; } var p = PlayerPilot.I; if (!p || p.Mech.Stopped) { yield return null; continue; }
                busy = true; string what = Choose(Vector3.Distance(p.transform.position, transform.position)); last = Doing = what; if (!seen.Contains(what)) seen.Add(what); openUntil = Time.time + 60; Unlatch(); OnTell?.Invoke(what);
                yield return what == "gatling" ? Gatling(p) : what == "hammer" ? Hammer(p) : what == "missile" ? Missile(p) : Beam(p); Doing = "rest"; if (down) yield break; openUntil = Time.time + V("Open") * Slow; yield return new WaitForSeconds(V("Open") * Slow);
            }
        }
        /// <summary>덧문의 빗장이 풀린다. 큰 쇳소리와 김, 안쪽 불빛으로 어느 쪽이 열리는지 멀리서도 알 수 있다</summary>
        void Unlatch()
        {
            var at = Core[Now].position; Sound.At("vent_open", at, 1, 0.6f); Sound.At("plug", at, 1, 0.5f); Fx.Light(at + transform.forward * 1.6f, new Color(1, 0.55f, 0.25f), 420, 22, 0.7f); for (int i = 0; i < 10; i++) Fx.Steam(at + transform.forward * 0.8f + transform.up * ((i % 2 * 2 - 1) * 0.9f), transform.up * (i % 2 * 2 - 1) + transform.forward * 0.6f, 2);
        }
        string Choose(float far)
        {
            if (far < 17 && last != "hammer") return "hammer"; foreach (var w in new[] { "gatling", "missile", "laser" }) if (!seen.Contains(w)) return w;
            var list = new List<string> { "gatling", "missile", "laser" }; if (far < 24) list.Add("hammer"); list.Remove(last); return list[UnityEngine.Random.Range(0, list.Count)];
        }
        // 총열이 도는 동안 겨누고, 쏘기 시작하면 천천히 따라온다. 벽은 뚫지 못한다
        IEnumerator Gatling(PlayerPilot p)
        {
            var tell = new Telegraph(); var at = p.Mech.Center; float ready = V("GatlingTell") * Slow; Sound.At("boost_start", Barrels.position, 1, 0.5f); for (float t = 0; t < ready && !down; t += Time.deltaTime) { at = Vector3.MoveTowards(at, p.Mech.Center, 22 * Time.deltaTime); aim = at; tell.Aim(Muzzle.position, Physics.Linecast(Muzzle.position, at, out var h, Layers.WorldMask) ? h.point : at, t / ready); p.Warn(Muzzle.position, t / ready); yield return null; } tell.Clear();
            float next = 0; int n = 0; for (float t = 0; t < V("GatlingTime") && !down; t += Time.deltaTime)
            {
                at = Vector3.MoveTowards(at, p.Mech.Center, V("Track") * Time.deltaTime); aim = at; if (t < next) { yield return null; continue; } next += 0.09f; var from = Muzzle.position; var dir = Shots.Scatter((at - from).normalized, 0.8f); bool any = Shots.Ray(from, dir, 170, Mech, out var hit, out var area); var end = any ? hit.point : from + dir * 170;
                Fx.Trace(from, end, new Color(3, 1.9f, 0.8f), 0.12f, 0.07f); if (any) Fx.Impact(end, hit.normal, Fx.Style.Bullet); if (area) area.Owner.Hurt(area.Zone, new Damage { Amount = V("Bullet"), From = Mech, Point = end, Dir = dir }); if (n++ % 2 == 0) { Fx.Muzzle(from, dir, Fx.Style.Enemy); Sound.At("gun_fire", from, 0.8f, 0.8f); CameraRig.Shake(from, 0.06f, 80); } yield return null;
            }
            aim = null;
        }
        // 왼팔을 치켜들었다가 땅을 친다. 땅이 튀므로 발이 떠 있으면 맞지 않는다
        IEnumerator Hammer(PlayerPilot p)
        {
            var tell = new Telegraph(); var to = p.transform.position - transform.position; to.y = 0; var at = transform.position + to.normalized * 8; float r = V("HammerRadius"), ready = V("HammerTell") * Slow; raiseTo = 155; for (float t = 0; t < ready && !down; t += Time.deltaTime) { tell.Ring(at, r, t / ready); if (t / ready > 0.45f && Flat(p.transform.position - at) < r) p.Warn(at + Vector3.up * 8, t / ready); yield return null; } tell.Clear(); if (down) { raiseTo = 0; yield break; }
            raiseTo = 18; dipTo = 1; Sound.At("saber_swing", Fore[1].position, 1, 0.5f); yield return new WaitForSeconds(0.2f); Fx.Slam(at, 3); Fx.Explosion(at, 1.8f); for (int i = 0; i < 16; i++) Fx.Dust(at + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * (r * 0.7f), 3); Sound.At("fall", at, 1, 0.6f); Sound.At("explosion", at, 1, 0.55f); CameraRig.Shake(at, 1, 70); CameraRig.Thump(at, 0.7f, 60);
            var away = p.transform.position - at; if (Flat(away) < r && p.Mech.Grounded) { away.y = 0; p.Mech.Hurt(Zone.Legs, new Damage { Amount = V("HammerDamage"), From = Mech, Point = p.transform.position, Dir = away.normalized, Heavy = true, PartScale = 0.5f }); p.Mech.Shove(away.normalized * 13); } yield return new WaitForSeconds(0.8f); dipTo = 0; raiseTo = 0;
        }
        // 등에서 솟아올라 바닥의 원으로 떨어진다
        IEnumerator Missile(PlayerPilot p)
        {
            int n = Mathf.RoundToInt(V("Missiles")), left = n; for (int i = 0; i < n && !down; i++) { var spread = UnityEngine.Random.insideUnitCircle * (i % 3 == 0 ? 1.5f : 10); var at = (p.Masked ? p.Lure : p.transform.position) + new Vector3(p.Mech.Velocity.x, 0, p.Mech.Velocity.z) * (p.Masked ? 0 : i % 3 == 0 ? 0.9f : 0.3f) + new Vector3(spread.x, 0, spread.y); at.y = Physics.Raycast(at + Vector3.up * 30, Vector3.down, out var h, 60, Layers.WorldMask) ? h.point.y : 0; StartCoroutine(Fall(p, Rack.position + transform.right * ((i % 2 * 2 - 1) * 1.8f) + Vector3.up, at, () => left--)); yield return new WaitForSeconds(0.26f); } while (left > 0) yield return null;
        }
        IEnumerator Fall(PlayerPilot p, Vector3 from, Vector3 at, Action done)
        {
            var tell = new Telegraph(); var go = Instantiate(GameAssets.Prefab("Rocket"), from, Quaternion.LookRotation(Vector3.up)); go.SetActive(true); go.transform.localScale *= 1.8f; Sound.At("missile_fire", from, 0.8f); float time = V("MissileTime") * Slow, r = V("MissileRadius"), smoke = 0; Vector3 a = from + Vector3.up * 34, b = at + Vector3.up * 40;
            for (float t = 0; t < time; t += Time.deltaTime)
            {
                float k = t / time, j = 1 - k; var was = go.transform.position; var now = j * j * j * from + 3 * j * j * k * a + 3 * j * k * k * b + k * k * k * at; go.transform.position = now; if ((now - was).sqrMagnitude > 1e-6f) go.transform.rotation = Quaternion.LookRotation(now - was); if (t > smoke) { smoke = t + 0.04f; Fx.Fume(now, 0.4f); } tell.Ring(at, r, k); if (k > 0.35f && Flat(p.transform.position - at) < r + 2) p.Warn(now, k, true); yield return null;
            }
            tell.Clear(); foreach (var t in go.GetComponentsInChildren<TrailRenderer>()) { t.transform.SetParent(null, true); t.autodestruct = true; } Destroy(go); Fx.Explosion(at, 1.5f); Sound.At("explosion", at, 0.9f); CameraRig.Shake(at, 0.3f, 40); Shots.Blast(at + Vector3.up * 0.3f, r, V("MissileDamage"), Mech, true); done();
        }
        // 카야가 선 자리를 지나는 호를 그린다. 호에서 벗어나거나 벽 뒤에 있으면 맞지 않는다
        IEnumerator Beam(PlayerPilot p)
        {
            var to = p.transform.position - transform.position; float r = Mathf.Max(11, Flat(to)), mid = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, turn = UnityEngine.Random.value < 0.5f ? 1 : -1, ready = V("LaserTell") * Slow, time = V("LaserTime") * Slow; var centre = transform.position;
            Vector3 Point(float k) { float a = (mid + Mathf.Lerp(-42, 42, k) * turn) * Mathf.Deg2Rad; var q = centre + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r; return Physics.Linecast(Eye.position, q + Vector3.down * 0.2f, out var h, Layers.WorldMask) ? h.point + Vector3.up * 0.15f : q + Vector3.up * 0.15f; }
            LineRenderer Line(string n, float w, int count) { var l = new GameObject(n).AddComponent<LineRenderer>(); l.sharedMaterial = GameAssets.Mat("FxBeam"); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.widthMultiplier = w; l.positionCount = count; return l; }
            var arc = Line("LaserArc", 0.35f, 40); for (int i = 0; i < 40; i++) arc.SetPosition(i, Point(i / 39f)); for (float t = 0; t < ready && !down; t += Time.deltaTime) { float blink = t / ready > 0.7f ? Mathf.Repeat(t * 14, 1) < 0.5f ? 1 : 0.25f : 0.65f; var c = Settings.Enemy * (1.6f * blink); c.a = blink; arc.startColor = arc.endColor = c; p.Warn(Eye.position, t / ready); yield return null; }
            var beam = Line("LaserBeam", 0.42f, 2); beam.startColor = beam.endColor = new Color(4, 1.1f, 0.5f, 1); Sound.At("beam_fire", Eye.position, 1, 0.5f); var hum = Sound.Loop("hum_loop", transform, 0.9f); hum.pitch = 1.7f; bool hit = false; float spark = 0; for (float t = 0; t < time && !down; t += Time.deltaTime)
            {
                var at = Point(t / time); beam.SetPosition(0, Eye.position); beam.SetPosition(1, at); if (t > spark) { spark = t + 0.05f; Fx.Impact(at, Vector3.up, Fx.Style.Enemy); Fx.Light(at + Vector3.up, new Color(1, 0.4f, 0.2f), 260, 14, 0.12f); Fx.Steam(at, Vector3.up, 1); } if (!hit && Flat(at - p.transform.position) < 2.1f && Mathf.Abs(at.y - p.transform.position.y) < 1.7f) { hit = true; p.Mech.Hurt(Zone.Core, new Damage { Amount = V("LaserDamage"), From = Mech, Point = p.Mech.Center, Dir = (p.Mech.Center - Eye.position).normalized, Heavy = true }); } yield return null;
            }
            Destroy(hum.gameObject); Destroy(arc.gameObject); Destroy(beam.gameObject);
        }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
