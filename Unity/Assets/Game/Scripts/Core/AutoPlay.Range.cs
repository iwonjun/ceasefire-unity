using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 시험장. 적과 임무 연출을 끄고 빈 평지로 옮겨, 같은 조건에서 자세와 동작을 숫자로 잰다.
    /// -joints: 손목, 팔꿈치, 받친 손, 발의 미끄럼, 칼끝과 판정의 때, 착지, 급반전. -closeup: 벽을 등진 채 마무리를 되풀이하며 카메라와 기체의 사이를 잰다
    /// </summary>
    public sealed partial class AutoPlay
    {
        /// <summary>모든 자세가 끝난 뒤에 부른다</summary>
        [DefaultExecutionOrder(9000)]
        public sealed class Probe : MonoBehaviour { public Action Tick; void LateUpdate() { if (Time.deltaTime > 0) Tick?.Invoke(); } }

        Vector3 field; Quaternion lane = Quaternion.identity; float wide; Probe probe;
        /// <summary>미션을 시작한 뒤 연출과 적을 모두 끄고, 사방이 트인 평지 한가운데에 세운다</summary>
        IEnumerator Range()
        {
            EnemyPilot.All.Clear(); Game.Battle(""); while (!Mission.I || !Mission.I.Player || Game.Busy) yield return null; var m = Mission.I; for (float t = 0; m.Talking && t < 30; t += Time.deltaTime) yield return null; m.StopAllCoroutines(); m.enabled = false; m.Radio.Clear(); m.Radio.enabled = false; if (AllyPilot.I) { var a = AllyPilot.I.gameObject; a.SetActive(false); } yield return Empty();
            var p = m.Player; var me = p.Mech; field = me.transform.position; wide = 0;
            foreach (float half in new[] { 20f, 15f, 11f, 8f })
            {
                float best = 1e9f; for (int x = -20; x <= 20; x++) for (int z = -20; z <= 20; z++) { var at = me.transform.position + new Vector3(x * 6, 0, z * 6); float far = (at - me.transform.position).magnitude; if (far < best && Flat(at, half, out var on)) { best = far; field = on; wide = half; } } if (wide > 0) break;
            }
            Log($"시험장 {Game.Mission} {field:0.0}, 반폭 {wide:0}m"); if (wide <= 0) Log("시험장 없음: 빈 평지를 찾지 못했다"); Reset(me); p.CanFire = true; p.Control = true; probe = new GameObject("Probe").AddComponent<Probe>(); yield return new WaitForSeconds(0.6f);
        }
        static bool Flat(Vector3 at, float half, out Vector3 on)
        {
            on = at; if (!Physics.Raycast(at + Vector3.up * 12, Vector3.down, out var h, 40, Layers.WorldMask)) return false; on = h.point; if (Physics.CheckBox(on + Vector3.up * 5.3f, new Vector3(half, 4.9f, half), Quaternion.identity, Layers.WorldMask | 1 << Layers.Sight)) return false;
            for (int x = -3; x <= 3; x++) for (int z = -3; z <= 3; z++) if (!Physics.Raycast(on + new Vector3(x * half / 3, 5, z * half / 3), Vector3.down, out var g, 8, Layers.WorldMask) || Mathf.Abs(g.point.y - on.y) > 0.12f || g.normal.y < 0.995f) return false; return true;
        }
        IEnumerator Empty() { foreach (var e in EnemyPilot.All.ToArray()) { EnemyPilot.All.Remove(e); if (e) Destroy(e.gameObject); } yield return null; }
        void Reset(Mech me, float back = 0) { me.StandStill(); me.Warp(field - lane * Vector3.forward * back + Vector3.up * 0.05f, lane); CameraRig.I.Yaw = lane.eulerAngles.y; CameraRig.I.Pitch = -4; CameraRig.I.Snap(); Physics.SyncTransforms(); GameInput.BotState = default; }
        EnemyPilot Dummy(float far, float yaw = 180) { var at = Mission.I.Player.transform.position + lane * Vector3.forward * far; var e = EnemyPilot.Spawn("R21", at, lane * Quaternion.Euler(0, yaw, 0), at, false); e.enabled = false; EnemyPilot.All.Add(e); return e; }

        // ---------------------------------------------------------------- 관절
        static Bounds Box(Transform j) => j.GetComponent<MeshFilter>().sharedMesh.bounds;
        static IEnumerable<Vector3> Corners(Bounds b) { for (int i = 0; i < 8; i++) yield return b.center + Vector3.Scale(b.extents, new Vector3((i & 1) > 0 ? 1 : -1, (i & 2) > 0 ? 1 : -1, (i & 4) > 0 ? 1 : -1)); }
        /// <summary>손등이 팔뚝에서 꺾인 각. 팔뚝을 축으로 도는 것은 빼고 센다</summary>
        static float Bent(Transform wrist, Transform hand) { var along = hand.localPosition.sqrMagnitude > 1e-4f ? hand.localPosition.normalized : Vector3.down; return Vector3.Angle(along, wrist.localRotation * along); }
        static float Low(Transform j) => Corners(Box(j)).Min(c => j.TransformPoint(c).y);
        /// <summary>물건의 꼭짓점들이 그 관절의 상자에 얼마나 가까운지(m). 상자는 모서리가 깎인 만큼 줄여 보고, 음수면 파고든 깊이다</summary>
        static float Clear(IEnumerable<Vector3> world, Transform j)
        {
            var b = Box(j); var e = b.extents * 0.86f; float least = 9; foreach (var w in world) { var p = j.InverseTransformPoint(w) - b.center; var q = new Vector3(Mathf.Abs(p.x) - e.x, Mathf.Abs(p.y) - e.y, Mathf.Abs(p.z) - e.z); least = Mathf.Min(least, Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(0, Mathf.Max(q.x, q.y, q.z))); } return least;
        }
        static Vector3[] Points(Transform t) { var list = new List<Vector3>(); foreach (var f in t.GetComponentsInChildren<MeshFilter>()) { if (!f.sharedMesh || !f.sharedMesh.isReadable) { if (f.sharedMesh) list.AddRange(Corners(f.sharedMesh.bounds).Select(c => t.InverseTransformPoint(f.transform.TransformPoint(c)))); continue; } var v = f.sharedMesh.vertices; for (int i = 0; i < v.Length; i += Mathf.Max(1, v.Length / 400)) list.Add(t.InverseTransformPoint(f.transform.TransformPoint(v[i]))); } return list.ToArray(); }

        sealed class Joints
        {
            public string Name; public float Time, WristL, WristR, Flip, Slip, Gap = 9; public int Loose, LooseRun, Frames; public string Foot = "", Near = "", Where = "", At = ""; public float Worst; public float Skid, Straight, Stray, Chest = 9;
        }
        IEnumerator JointCheck()
        {
            yield return Range(); var p = Mission.I.Player; var me = p.Mech; var pose = me.Pose; var rig = me.Rig; var cam = CameraRig.I; Time.captureFramerate = 60; string ride = p.B1 ? "B1" : p.Live ? "B2 기관단총" : "B2"; Joints now = null;
            var gun = rig.Muzzle; while (gun.parent != rig["WristR"]) gun = gun.parent; var gunPoints = Points(gun); Vector3 poleL = default, poleR = default; var feet = new[] { rig["AnkleL"], rig["AnkleR"] }; float foot = Box(feet[0]).size.z; var down = new Vector3?[4]; var slid = new float[4]; Vector3 Spot(int n) { var b = Box(feet[n / 2]); return feet[n / 2].TransformPoint(b.center + new Vector3(0, -b.extents.y, (n % 2 == 0 ? -0.86f : 0.86f) * b.extents.z)); } /* 뒤꿈치와 앞코 */ string[] around = { "HipL", "HipR", "KneeL", "KneeR", "SkirtFL", "SkirtFR", "SkirtSL", "SkirtSR", "Torso", "Waist" };
            Vector3 Pole(string s) { Vector3 a = rig["Arm" + s].position, b = rig["Elbow" + s].position, c = rig["Wrist" + s].position; return Vector3.ProjectOnPlane(b - a, (c - a).normalized); }
            float Turned(ref Vector3 was, string s) { var v = Pole(s); var core = rig["Core"]; var mine = core.InverseTransformDirection(v); float a = was.magnitude > 0.07f && mine.magnitude > 0.07f ? Vector3.Angle(was, mine) : 0; was = mine; return a; }
            probe.Tick = () =>
            {
                if (now == null) return; var j = now; j.Frames++; j.Time += Time.deltaTime; float wl = Bent(rig["WristL"], rig.HandL), wr = Bent(rig["WristR"], rig.HandR); if (wl > j.WristL) { j.WristL = wl; j.Where = $"{j.Time:0.00}초 {pose.Playing}"; } j.WristR = Mathf.Max(j.WristR, wr); j.Flip = Mathf.Max(j.Flip, Turned(ref poleL, "L"), Turned(ref poleR, "R"));
                bool hold = pose.Support > 0.98f && !pose.Drawn && pose.Gripping > 0.98f, two = pose.Joined > 0.98f; float off = hold ? Vector3.Distance(rig.HandL.position, pose.Foregrip) : two ? Vector3.Distance(rig.HandR.position, pose.HiltEnd) : 0; j.Straight = Mathf.Max(j.Straight, off); if (off > j.Worst) { j.Worst = off; j.At = $"{j.Time:0.00}초"; } if (off > 0.02f) { j.LooseRun++; if (j.LooseRun == 3) j.Loose++; } else j.LooseRun = 0;
                if (gun.gameObject.activeInHierarchy && gun.parent == rig["WristR"]) { var pts = gunPoints.Select(gun.TransformPoint).ToArray(); foreach (var n in around) { var t = rig[n]; if (!t || !t.GetComponent<MeshFilter>()) continue; float g = Clear(pts, t); if (g < j.Gap) { j.Gap = g; j.Near = $"{n} {j.Time:0.00}초"; } } }
                j.Stray = Mathf.Max(j.Stray, pose.Strayed); if (gun.gameObject.activeInHierarchy && gun.parent == rig["WristR"]) j.Chest = Mathf.Min(j.Chest, Clear(gunPoints.Select(gun.TransformPoint), rig["Core"]));
                for (int i = 0; i < 4; i++) { var at = Spot(i); bool on = me.Grounded && at.y < me.transform.position.y + 0.05f && !pose.Airborne; if (on && down[i] is Vector3 was) { var d = at - was; d.y = 0; if (me.Skidding || me.Boosting || me.DashLeft > 0 || me.Rolling || new Vector2(me.Velocity.x, me.Velocity.z).magnitude > me.WalkSpeed * 1.25f) j.Skid += d.magnitude; else { slid[i] += d.magnitude; if (slid[i] > j.Slip) { j.Slip = slid[i]; j.Foot = $"{(i < 2 ? "왼" : "오른")} {(i % 2 == 0 ? "뒤꿈치" : "앞코")} {j.Time:0.00}초 {pose.Playing}"; } } } else slid[i] = 0; down[i] = on ? at : (Vector3?)null; }
            };
            IEnumerator Do(string name, float time, Func<float, GameInput.State> s, Action<float> each = null, bool snap = false)
            {
                now = new Joints { Name = name }; Array.Clear(slid, 0, 4); Array.Clear(down, 0, 4); for (float t = 0; t < time; t += Time.deltaTime) { GameInput.BotState = s(t); each?.Invoke(t); if (snap && Mathf.FloorToInt(t * 60) % 9 == 0) Shot(name); yield return null; } GameInput.BotState = default; var j = now; now = null;
                Log($"관절 {ride} · {name}: 손목 왼 {j.WristL:0}도({j.Where}) 오른 {j.WristR:0}도, 팔꿈치 한 프레임 {j.Flip:0}도, 받친 손 {j.Straight * 100:0.0}cm({j.At}) 놓침 {j.Loose}번, 디딘 발 밀림 {j.Slip * 100:0}cm({j.Slip / foot * 100:0}% {j.Foot}), 총과 몸 {j.Gap * 100:0}cm({j.Near}), 총과 가슴 {j.Chest * 100:0}cm, 총구 틀어짐 {j.Stray:0.0}도");
                if (j.Loose > 0) Fail($"받친 손이 3프레임 넘게 떨어졌다 {ride} {name} {j.Straight * 100:0.0}cm"); if (j.Stray > 1) Fail($"총구가 조준에서 틀어졌다 {ride} {name} {j.Stray:0.0}도"); if (name is "걷기" or "옆걸음" or "멈추기" or "모아 베기" or "칼 들고 걷기" && j.Slip / foot > 0.05f) Fail($"디딘 발이 밀렸다 {ride} {name} {j.Slip / foot * 100:0}%");
            }
            GameInput.State Still(float t) => default; IEnumerator Take(bool blade) { GameInput.BotState = new GameInput.State { Blade = blade, Gun = !blade }; yield return null; GameInput.BotState = default; yield return new WaitForSeconds(1.1f); }
            if (args.Contains("-steps")) // 공격하는 동안 한 프레임씩 발을 본다
            {
                yield return Take(true); foreach (string what in new[] { "점프", "왕복", "모아 베기", "찌르기" })
                {
                    p.Refill(); Reset(me, what == "찌르기" ? 14 : 0); yield return new WaitForSeconds(1); var old = new Vector3[4]; float t0 = Time.time; probe.Tick = () => { string r = $"발 {what} {Time.time - t0:0.000} {pose.Playing} {pose.MoveTime:0.00}"; for (int i = 0; i < 4; i++) { var at = Spot(i); var d = at - old[i]; d.y = 0; old[i] = at; if (i % 2 == 0) r += $" | {(i == 0 ? "왼" : "오른")} {(pose.Planted(i / 2) ? "묶임" : "풀림")} 동작 {pose.Sole(i / 2).low * 100:0} 듦 {pose.Sole(i / 2).lift * 100:0}"; r += $" {(i % 2 == 0 ? "뒤" : "앞")} {(at.y - me.transform.position.y) * 100:0}/{d.magnitude * 100:0.0}"; } Log(r + $" | {me.Velocity.magnitude:0.0}"); };
                    if (what == "점프") for (float t = 0; t < 1.7f; t += Time.deltaTime) { GameInput.BotState = new GameInput.State { Jump = t < 0.03f }; yield return null; } else if (what == "왕복") for (float t = 0; t < 2; t += Time.deltaTime) { GameInput.BotState = new GameInput.State { Look = new Vector2(Mathf.Sin(t * 5) * 3, 0) }; yield return null; } else if (what == "모아 베기") for (float t = 0; t < 2.6f; t += Time.deltaTime) { GameInput.BotState = new GameInput.State { Saber = t == 0, SaberHeld = t < 1.3f }; yield return null; } else for (float t = 0; t < 1.5f; t += Time.deltaTime) { GameInput.BotState = new GameInput.State { Move = Vector2.up, Boost = t < 0.4f, Saber = t > 0.15f && t < 0.18f }; yield return null; } probe.Tick = null;
                }
                Finish(0); yield break;
            }
            if (args.Contains("-slope")) // 경사로에서 발바닥이 바닥에 맞는지. 맞추기를 끄고 켜며 견준다
            {
                bool Hit(float x, float z, out RaycastHit h) => Physics.Raycast(new Vector3(x, 14, z), Vector3.down, out h, 40, Layers.WorldMask); Vector3 spot = default, up = default; float best = 0;
                for (float x = -140; x <= 140; x += 3) for (float z = -190; z <= 140; z += 3) { if (!Hit(x, z, out var h)) continue; float a = Vector3.Angle(h.normal, Vector3.up); if (a < 8 || a > 32) continue; var way = -Level2(h.normal); int same = 0; for (int s = -6; s <= 6; s++) if (Hit(x + way.x * s * 1.5f, z + way.z * s * 1.5f, out var n) && Vector3.Angle(n.normal, h.normal) < 1.5f && !Physics.CheckSphere(n.point + Vector3.up * 3, 1.6f, Layers.WorldMask) && Hit(n.point.x + way.z * 2.5f, n.point.z - way.x * 2.5f, out var l) && Vector3.Angle(l.normal, h.normal) < 1.5f && Hit(n.point.x - way.z * 2.5f, n.point.z + way.x * 2.5f, out var r) && Vector3.Angle(r.normal, h.normal) < 1.5f) same++; /* 두 발이 다 올라설 만큼 넓은 곳 */ if (same > best) { best = same; spot = h.point; up = way; } }
                Log($"경사 자리 {spot:0.0}, {(best > 0 && Hit(spot.x, spot.z, out var at) ? Vector3.Angle(at.normal, Vector3.up) : 0):0.0}도, 곧은 길이 {best * 1.5f:0}m"); if (best < 5) { Finish(7); yield break; }
                static Vector3 Level2(Vector3 v) { v.y = 0; return v.normalized; }
                var eye = new GameObject("Side").AddComponent<Camera>(); eye.CopyFrom(cam.Cam); eye.enabled = false; eye.fieldOfView = 45; var film = new RenderTexture(640, 560, 24); eye.targetTexture = film; int shot = 0;
                void Snap(string name) { var c = me.transform.position + Vector3.up * 2.1f; eye.transform.position = c - Vector3.Cross(Vector3.up, up) * 8 + Vector3.up * 0.4f; eye.transform.LookAt(c); eye.Render(); var old = RenderTexture.active; RenderTexture.active = film; var tex = new Texture2D(640, 560, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 640, 560), 0, 0); tex.Apply(); RenderTexture.active = old; System.IO.File.WriteAllBytes(System.IO.Path.Combine(shots, $"slope_{shot++:00}_{name}.png"), tex.EncodeToPNG()); Destroy(tex); }
                foreach (bool on in new[] { false, true }) foreach (var (name, from, face, move) in new[] { ("서기", 0f, 1, Vector2.zero), ("오르기", -5f, 1, Vector2.up), ("내려가기", 5f, -1, Vector2.up), ("옆으로 서기", 0f, 0, Vector2.zero) })
                {
                    MechPose.Slopes = on; var dir = face == 0 ? Vector3.Cross(Vector3.up, up) : up * face; Hit(spot.x + up.x * from, spot.z + up.z * from, out var p0); GameInput.BotState = default; me.Warp(p0.point + Vector3.up * 0.1f, Quaternion.LookRotation(dir)); cam.Yaw = Quaternion.LookRotation(dir).eulerAngles.y; cam.Pitch = -4; yield return new WaitForSeconds(0.9f); float sum = 0, worst = 0, deep = 0; int count = 0; bool taken = false;
                    for (float t = 0; t < 1.3f; t += Time.deltaTime) { GameInput.BotState = new GameInput.State { Move = move }; yield return null; for (int i = 0; i < 2; i++) { if (!pose.Planted(i)) continue; float gap = 9; for (int e = 0; e < 2; e++) { var q = Spot(i * 2 + e); if (Physics.Raycast(q + Vector3.up * 1.2f, Vector3.down, out var h, 3, Layers.WorldMask)) gap = Mathf.Min(gap, q.y - h.point.y); } /* 뒤꿈치를 들고 버티는 발은 앞코로 잰다 */ if (gap > 8) continue; sum += Mathf.Abs(gap); count++; worst = Mathf.Max(worst, gap); deep = Mathf.Min(deep, gap); } if (!taken && t > 0.7f) { taken = true; Snap($"{(on ? "맞춤" : "그대로")}_{name}"); } } GameInput.BotState = default;
                    float mean = count > 0 ? sum / count * 100 : 99; Log($"경사 {ride} · {(on ? "맞춤" : "그대로")} · {name}: 디딘 발바닥과 바닥 평균 {mean:0.0}cm, 가장 뜬 곳 {worst * 100:0}cm, 가장 묻힌 곳 {-deep * 100:0}cm, 잰 수 {count}"); if (on && mean > 8) Fail($"경사에서 발이 바닥과 {mean:0.0}cm 어긋난다 {ride} {name}");
                }
                Log($"관절 시험 끝: 실패 {failed}, 미측정 {unsure}"); Finish(failed > 0 || errors > 0 ? 6 : 0); yield break;
            }
            if (args.Contains("-side")) // 옆에서 찍는다: 디딘 발과 자세를 눈으로 볼 때
            {
                var eye = new GameObject("Side").AddComponent<Camera>(); eye.CopyFrom(cam.Cam); eye.enabled = false; eye.fieldOfView = 45; var film = new RenderTexture(640, 560, 24); eye.targetTexture = film; int n = 0;
                void Snap(string name, float side) { var c = me.transform.position + Vector3.up * 2.3f; eye.transform.position = c + me.transform.right * side * 8 + me.transform.forward * 1.5f + Vector3.up * 0.3f; eye.transform.LookAt(c + me.transform.forward * 0.8f); eye.Render(); var old = RenderTexture.active; RenderTexture.active = film; var tex = new Texture2D(640, 560, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 640, 560), 0, 0); tex.Apply(); RenderTexture.active = old; System.IO.File.WriteAllBytes(System.IO.Path.Combine(shots, $"side_{n++:00}_{name}.png"), tex.EncodeToPNG()); Destroy(tex); }
                IEnumerator Film(string what, float time, Func<float, GameInput.State> s, params (string move, float at)[] when) { int k = 0; for (float t = 0; t < time; t += Time.deltaTime) { GameInput.BotState = s(t); yield return null; if (k < when.Length && (when[k].move == "" ? t >= when[k].at : pose.Playing == when[k].move && pose.MoveTime >= when[k].at)) { Snap($"{what}_{when[k].at:0.00}", -1); k++; } } GameInput.BotState = default; }
                Reset(me); yield return new WaitForSeconds(1.2f); yield return Film("gun", 0.3f, t => default, ("", 0.1f)); yield return Film("turn", 0.8f, t => new GameInput.State { Look = new Vector2(t < 0.25f ? -10 : 0, 0) }, ("", 0.25f), ("", 0.4f)); Reset(me); yield return new WaitForSeconds(0.8f); yield return Film("jump", 1.8f, t => new GameInput.State { Jump = t < 0.03f }, ("", 0.12f), ("", 1.1f)); yield return Take(true); Reset(me); yield return new WaitForSeconds(1); yield return Film("blade", 0.3f, t => default, ("", 0.1f));
                yield return Film("charge", 2.8f, t => new GameInput.State { Saber = t == 0, SaberHeld = t < 1.3f }, ("ChargeHoldB", 0.8f), ("ChargeCutB", 0.2f), ("ChargeCutB", 0.45f), ("ChargeCutB", 0.8f)); Reset(me, 14); yield return new WaitForSeconds(1); yield return Film("thrust", 1.6f, t => new GameInput.State { Move = Vector2.up, Boost = t < 0.4f, Saber = t > 0.15f && t < 0.18f }, ("Thrust", 0.12f), ("Thrust", 0.4f)); Reset(me); yield return new WaitForSeconds(1.5f);
                float k0 = -1; yield return Film("combo", 3f, t => { bool tap = t - k0 > 0.2f; if (tap) k0 = t; return new GameInput.State { Saber = tap && t < 1.4f }; }, ("Slash1", 0.25f), ("Slash2B", 0.25f), ("Lance", 0.45f), ("Slash3B", 0.45f)); Finish(0); yield break;
            }
            if (args.Contains("-feet")) // 한 프레임씩 발을 본다
            {
                Reset(me, 10); yield return new WaitForSeconds(0.5f); var was = new Vector3[2]; float t0 = Time.time; probe.Tick = () => { string r = $"발 {Time.time - t0:0.000}"; for (int i = 0; i < 2; i++) { var at = feet[i].position; var d = at - was[i]; d.y = 0; was[i] = at; r += $" | {(pose.Planted(i) ? "묶임" : "풀림")} 높이 {(Low(feet[i]) - me.transform.position.y) * 100:0.0} 이동 {d.magnitude * 100:0.0}"; } Log(r + $" | {me.Velocity.magnitude:0.0}m/s"); };
                for (float t = 0; t < 2.2f; t += Time.deltaTime) { GameInput.BotState = new GameInput.State { Move = t < 1.6f ? Vector2.up : Vector2.zero }; yield return null; } Reset(me); yield return new WaitForSeconds(0.5f); Log("발 급회전"); for (float t = 0; t < 1; t += Time.deltaTime) { GameInput.BotState = new GameInput.State { Look = new Vector2(t < 0.25f ? -10 : 0, 0) }; yield return null; } Finish(0); yield break;
            }
            if (args.Contains("-pose")) // 들고 선 모습만 본다
            {
                Reset(me); yield return new WaitForSeconds(1.2f); Shot("p_gun"); yield return null; foreach (var n in around) { var t = rig[n]; if (!t || !t.GetComponent<MeshFilter>()) continue; float least = 9; Vector3 at = default, on = default; foreach (var q in gunPoints) { float g = Clear(new[] { gun.TransformPoint(q) }, t); if (g < least) { least = g; at = q; on = t.InverseTransformPoint(gun.TransformPoint(q)); } } if (least < 0.12f) Log($"관절 총과 {n}: {least * 100:0}cm, 총의 {at:0.00}, 그 부위의 {on:0.00}, 상자 {Box(t).center:0.00} {Box(t).extents:0.00}"); }
                GameInput.BotState = new GameInput.State { Blade = true }; yield return null; GameInput.BotState = default; yield return new WaitForSeconds(1.2f); Shot("p_blade"); yield return null; Log($"관절 칼 대기 {ride}: 자루와 오른손 {Vector3.Distance(rig.HandR.position, pose.HiltEnd) * 100:0.0}cm, 쥔 정도 {pose.Joined:0.00}, 손목 왼 {Bent(rig["WristL"], rig.HandL):0}도 오른 {Bent(rig["WristR"], rig.HandR):0}도");
                for (float t = 0; t < 0.7f; t += Time.deltaTime) { GameInput.BotState = new GameInput.State { Move = Vector2.up }; yield return null; } Shot("p_walk"); yield return null; Finish(0); yield break;
            }
            if (args.Contains("-touch")) { yield return Touch(p); Log($"관절 시험 끝: 실패 {failed}, 미측정 {unsure}"); Finish(failed > 0 || errors > 0 ? 6 : unsure > 0 ? 7 : 0); yield break; }
            if (args.Contains("-reverse")) { yield return Backs(p); Log($"관절 시험 끝: 실패 {failed}, 미측정 {unsure}"); Finish(failed > 0 || errors > 0 ? 6 : 0); yield break; }
            if (args.Contains("-falls")) { yield return Falls(p); yield return Burst(p); Finish(failed > 0 || errors > 0 ? 6 : 0); yield break; }
            // 총
            Reset(me, 10); yield return Do("총 대기", 1, Still, null, false); Shot("j_gun"); yield return null; yield return Do("걷기", 1.6f, t => new GameInput.State { Move = Vector2.up }); yield return Do("멈추기", 0.9f, Still, null, true); yield return Do("옆걸음", 1.4f, t => new GameInput.State { Move = Vector2.right }); yield return Do("왼쪽 급회전", 1, t => new GameInput.State { Look = new Vector2(t < 0.25f ? -10 : 0, 0) }); Reset(me);
            MechPose.Trace = args.Contains("-trace"); yield return Do("저각 조준", 0.9f, t => new GameInput.State { Aim = true }, t => cam.Pitch = Mathf.Lerp(-4, -40, t * 2)); Shot("j_low"); yield return null; yield return Do("고각 조준", 1.1f, t => new GameInput.State { Aim = true }, t => cam.Pitch = Mathf.Lerp(-40, 45, t * 1.6f)); Shot("j_high"); yield return null; cam.Pitch = -4; yield return Do("왕복 조준", 2, t => new GameInput.State { Aim = true, Look = new Vector2(Mathf.Sin(t * 5) * 3, 0) }, t => cam.Pitch = -4 + 38 * Mathf.Sin(t * 4)); cam.Pitch = -4;
            Reset(me); yield return Do("구르기", 1.4f, t => new GameInput.State { Move = Vector2.left, Roll = t < 0.03f }); Reset(me); yield return new WaitForSeconds(0.8f); yield return Do("점프", 1.7f, t => new GameInput.State { Jump = t < 0.03f });
            // 칼
            Reset(me); GameInput.BotState = new GameInput.State { Blade = true }; yield return null; yield return Do("칼 뽑기", 1, Still); Shot("j_blade"); yield return null; yield return Do("칼 들고 걷기", 1.6f, t => new GameInput.State { Move = Vector2.up }); Reset(me, 10); yield return Do("칼 들고 부스트", 0.8f, t => new GameInput.State { Move = Vector2.up, Boost = true }); Reset(me, 6); yield return new WaitForSeconds(0.6f);
            int k = 0; yield return Do("연속 베기", 3.4f, t => new GameInput.State { Saber = k++ % 6 == 0 }); yield return new WaitForSeconds(1.4f); p.Refill(); Reset(me); yield return new WaitForSeconds(0.8f); yield return Do("모아 베기", 2.6f, t => new GameInput.State { Saber = t == 0, SaberHeld = t < 1.3f }); p.Refill(); Reset(me, 14); yield return Do("찌르기", 1.6f, t => new GameInput.State { Move = Vector2.up, Boost = t < 0.4f, Saber = t > 0.15f && t < 0.18f }); yield return new WaitForSeconds(1); yield return Take(false); if (!args.Contains("-moves")) {
            yield return Touch(p); yield return Falls(p); yield return Bends(p); yield return Backs(p); yield return Burst(p); } Log($"관절 시험 끝: 실패 {failed}, 미측정 {unsure}"); Finish(failed > 0 || errors > 0 ? 6 : unsure > 0 ? 7 : 0);
        }
        // ---------------------------------------------------------------- 닿는 때와 다치는 때
        int unsure; /// <summary>한계를 넘었다. 시험을 실패로 끝낸다</summary>
        void Fail(string what) { failed++; Log($"조작 실패 · {what}"); }
        /// <summary>그 관절에 붙은 장갑의 겉을 고루 덮는 점들. 이미 고른 점에서 가장 먼 꼭짓점을 차례로 고른다. 매달린 다음 관절과 무기는 뺀다</summary>
        static (Transform on, Vector3 at)[] Shell(Transform joint, int most)
        {
            var f = joint ? joint.GetComponent<MeshFilter>() : null; if (!f || !f.sharedMesh) return Array.Empty<(Transform, Vector3)>(); var v = f.sharedMesh.isReadable ? f.sharedMesh.vertices : Corners(f.sharedMesh.bounds).ToArray(); if (v.Length > 1500) { int step = v.Length / 1500 + 1; v = v.Where((_, i) => i % step == 0).ToArray(); }
            var far = v.Select(q => (q - f.sharedMesh.bounds.center).sqrMagnitude).ToArray(); var picked = new List<(Transform, Vector3)>(); while (picked.Count < Mathf.Min(most, v.Length)) { int best = 0; for (int i = 1; i < v.Length; i++) if (far[i] > far[best]) best = i; picked.Add((joint, v[best])); for (int i = 0; i < v.Length; i++) far[i] = picked.Count == 1 ? (v[i] - v[best]).sqrMagnitude : Mathf.Min(far[i], (v[i] - v[best]).sqrMagnitude); } return picked.ToArray();
        }
        /// <summary>몸의 한 곳이 지나간 길. 프레임 사이를 나누어, 빠르게 스쳐도 놓치지 않는다</summary>
        sealed class Feeler
        {
            public string Name; public (Transform on, Vector3 at)[] Points; public float Near; Vector3[] was; bool ready; int blow = -1; public float Gap = 9; public readonly List<(float t, int blow)> Meets = new List<(float, int)>();
            public void Clear() { was = null; ready = false; blow = -1; Meets.Clear(); Gap = 9; }
            public void Tick(float t, int now, Collider[] body)
            {
                if (now != blow) { blow = now; ready = false; } var at = Points.Select(p => p.on.TransformPoint(p.at)).ToArray(); was ??= at; float least = 9, last = 9; const int Steps = 4;
                for (int s = 1; s <= Steps; s++) { last = 9; for (int i = 0; i < at.Length; i++) { var q = Vector3.Lerp(was[i], at[i], (float)s / Steps); foreach (var c in body) if (c && c.enabled) last = Mathf.Min(last, Vector3.Distance(q, c.ClosestPoint(q))); } least = Mathf.Min(least, last); }
                was = at; Gap = least; if (least > Near) ready = true; else if (ready) { ready = false; Meets.Add((t, now)); } if (last > Near) ready = true;
            }
        }
        static string Nearest((Transform on, Vector3 at)[] points, Collider[] body, Transform from) { float best = 9; string who = "없음"; foreach (var q in points) { var w = q.on.TransformPoint(q.at); foreach (var c in body) if (c && c.enabled) { float d = Vector3.Distance(w, c.ClosestPoint(w)); if (d < best) { best = d; who = $"{q.on.name}→{c.name} {d:0.00}m, 내 기준 {from.InverseTransformPoint(w):0.00}"; } } } return who; }
        IEnumerator Touch(PlayerPilot p)
        {
            var me = p.Mech; var rig = me.Rig; var pose = me.Pose; float at = 0; EnemyPilot foe = null; Collider[] body = null; string ride = p.B1 ? "B1" : "B2"; var sword = rig["WristL"].Find("BeamSaber") ?? rig["WristL"].Find("Blade") ?? rig["SkirtSL"].Find("BeamSaber") ?? rig["SkirtSL"].Find("Blade"); Reset(me); GameInput.BotState = new GameInput.State { Blade = true }; yield return null; GameInput.BotState = default; yield return new WaitForSeconds(1.2f); var tip = Points(sword).OrderByDescending(v => v.magnitude).First(); /* 빔 날은 뽑아야 다 나온다 */
            var blade = new Feeler { Name = "칼", Near = 0.12f, Points = Enumerable.Range(0, 11).Select(i => (sword, tip * (i / 10f))).ToArray() }; /* 자루, 가운데, 끝 */ var shoulder = new Feeler { Name = "어깨", Near = 0.1f, Points = Shell(rig["ShoulderR"], 40).Concat(Shell(rig["ArmR"], 30)).ToArray() }; var feelers = new[] { blade, shoulder }; var gaps = new Dictionary<int, float>();
            IEnumerator One(string name, bool gun, float far, Func<float, GameInput.State> s, float time, int want, float side = 0, float dodge = 0)
            {
                yield return Empty(); Reset(me, far > 9 ? 8 : 0); p.Refill(); GameInput.BotState = new GameInput.State { Blade = !gun, Gun = gun }; yield return null; GameInput.BotState = default; yield return new WaitForSeconds(1.2f); foe = Dummy(far); if (side != 0) foe.transform.position += lane * Vector3.right * side; Physics.SyncTransforms(); yield return new WaitForSeconds(0.5f); body = foe.GetComponentsInChildren<HitArea>().Select(h => h.GetComponent<Collider>()).ToArray();
                float hp = foe.Mech.HP; int from = p.Marks.Count, first = p.Blow; foreach (var f in feelers) f.Clear(); gaps.Clear(); foe.Mech.OnHurt += (d, z, x) => { if (d.Blow > 0) { (d.By == "어깨" ? shoulder : blade).Tick(Time.time - at, p.Blow, body); /* 다치는 그 순간의 자리도 본다. 화면이 그려질 때는 이미 밀려난 뒤다 */ gaps[d.Blow * 10 + (d.By == "어깨" ? 1 : 0)] = (d.By == "어깨" ? shoulder : blade).Gap; if (d.By == "칼" && pose.Playing == "Lance") Log($"칼 자리: 때 {Time.time - at:0.000}, 가운데 사이 {Vector3.Distance(me.transform.position, foe.transform.position):0.00}m, 적의 빠르기 {foe.Mech.Velocity:0.0}, 내 빠르기 {me.Velocity:0.0}, 적은 내 기준 {me.transform.InverseTransformPoint(foe.transform.position):0.00}, 동작 {pose.MoveTime:0.00}, 가까운 곳 {Nearest(blade.Points, body, me.transform)}"); if (d.By == "어깨" && gun) { float ahead = shoulder.Points.Max(q => Vector3.Dot(q.on.TransformPoint(q.at) - me.transform.position, me.transform.forward)), front = body.Where(c => c && c.enabled).Min(c => Vector3.Dot(c.ClosestPoint(me.Center) - me.transform.position, me.transform.forward)); Log($"어깨 자리: 가운데 사이 {Vector3.Distance(me.transform.position, foe.transform.position):0.00}m, 어깨 장갑이 나간 거리 {ahead:0.00}m, 적의 앞면 {front:0.00}m, 몸통 반지름 {me.Body.radius:0.00}+{foe.Mech.Body.radius:0.00}, 동작 {pose.Playing} {pose.MoveTime:0.00}, 가까운 곳 {Nearest(shoulder.Points, body, me.transform)}"); } Shot($"t_{name}_{far:0.0}"); } }; var start = me.transform.position; at = Time.time; p.Marks.Clear(); probe.Tick = () => { float t = Time.time - at; foreach (var f in feelers) f.Tick(t, p.Blow, body); }; bool gone = false; float free = -1, ready = -1; string seen = "", last = null;
                for (float t = 0; t < time; t += Time.deltaTime) { if (dodge != 0 && !gone && t > 0.12f) { gone = true; foe.Mech.Warp(foe.transform.position + lane * Vector3.right * dodge, foe.transform.rotation); Physics.SyncTransforms(); } GameInput.BotState = s(t); yield return null; if (p.Marks.Count > 0 || want == 0) { if (free < 0 && Time.time >= p.NextAt) free = t; if (ready < 0 && pose.Playing == null) ready = t; if (free >= 0 && t < free + 0.02f) { free = Time.time >= p.NextAt ? free : -1; } } if (pose.Playing != last) { last = pose.Playing; if (last != null) seen += " " + last; } } GameInput.BotState = default; probe.Tick = null;
                string all = ""; int bad = 0, blind = 0, twice = 0, direct = 0; foreach (var k in p.Marks)
                {
                    float hurt = k.At - at; if (k.Count > 1) twice++; if (k.By != "충격") direct++; var by = k.By == "어깨" ? shoulder : k.By == "칼" ? blade : null; string how; if (by == null) how = "곁에서 밀림"; else { var near = by.Meets.Where(x => x.blow == k.Blow).OrderBy(x => Mathf.Abs(x.t - hurt)).ToList(); if (near.Count == 0) { blind++; how = $"닿음 미측정(그때 거리 {(gaps.TryGetValue(k.Blow * 10 + (k.By == "어깨" ? 1 : 0), out float g) ? g : 9):0.00}m)"; } else { float off = (hurt - near[0].t) * 60; bool on = gaps.TryGetValue(k.Blow * 10 + (k.By == "어깨" ? 1 : 0), out float then) && then <= 0.15f; /* 다친 순간에 이미 닿아 있었다. 시험의 점이 게임보다 성겨 닿은 때를 놓칠 수 있다 */ if (Mathf.Abs(off) > 2.05f && !on) bad++; how = $"닿음 {near[0].t:0.000} {off:+0.0;-0.0;0}프레임(그때 거리 {(gaps.TryGetValue(k.Blow * 10 + (k.By == "어깨" ? 1 : 0), out float g) ? g : 9):0.00}m)"; } }
                    all += $" | {k.Blow - first}번 {k.Move} {k.By} {k.Amount:0} 피해 {hurt:0.000} {how}";
                }
                Log($"닿는 때 {ride} · {name} {far:0.0}m:{seen}{(all == "" ? " | 피해 없음" : all)} | 가장 가까이 칼 {blade.Gap:0.00} 어깨 {shoulder.Gap:0.00}, 내구 {hp:0}→{foe.Mech.HP:0}, 다시 누를 수 있는 때 {free:0.00} 자세가 돌아온 때 {ready:0.00}, 나아간 거리 {Vector3.Distance(start, me.transform.position):0.00}m");
                if (bad > 0) Fail($"닿는 때와 피해가 2프레임 넘게 다르다 {ride} {name} {far:0.0}m {bad}번"); if (twice > 0) Fail($"한 번 닿고 두 번 다쳤다 {ride} {name} {far:0.0}m {twice}번"); if (blind > 0) { unsure += blind; Log($"조작 미측정 · 피해는 들어갔는데 닿은 것을 재지 못했다 {ride} {name} {far:0.0}m {blind}번"); } if (want == 0 && direct > 0) Fail($"빗나갔는데 피해가 들어갔다 {ride} {name} {far:0.0}m"); if (want > 0 && direct < want) Fail($"닿아야 할 공격이 {direct}/{want}번만 닿았다 {ride} {name} {far:0.0}m"); yield return new WaitForSeconds(0.4f);
            }
            GameInput.State Tap(float t) => new GameInput.State { Saber = t == 0, SaberHeld = t == 0 }; GameInput.State Go(float t) => new GameInput.State { Move = Vector2.up, Boost = t < 0.5f, Saber = t > 0.1f && t < 0.13f };
            foreach (float far in new[] { 4.5f, 6.5f }) yield return One("첫 베기", false, far, Tap, 1.0f, 1); int k = 0; yield return One("연속 베기", false, 4.5f, t => new GameInput.State { Saber = k++ % 6 == 0 }, 3.2f, 3); foreach (float far in new[] { 8f, 12f }) yield return One("찌르기", false, far, Go, 1.4f, 1); foreach (float far in new[] { 4.5f, 6.5f }) yield return One("모아 베기", false, far, t => new GameInput.State { Saber = t == 0, SaberHeld = t < 1.3f }, 2.2f, 1); foreach (float far in new[] { 7f, 13f }) yield return One("어깨 돌진", true, far, Go, 1.4f, 1);
            yield return One("어깨 돌진 옆 스침", true, 9, Go, 1.4f, -1, 0, 1.8f); yield return One("어깨 돌진 빗나감", true, 9, Go, 1.4f, 0, 0, 9); yield return One("베기 빗나감", false, 4.5f, Tap, 1.0f, 0, 0, 9); yield return One("찌르기 빗나감", false, 9, Go, 1.4f, 0, 0, 9); yield return Empty();
        }
        // 떨어지는 빠르기마다 무릎과 상체가 언제 가장 깊고 언제 가라앉는지
        IEnumerator Falls(PlayerPilot p)
        {
            var me = p.Mech; var rig = me.Rig; foreach (float v in new[] { 4f, 6f, 8f, 10f, 13f, 18f, 25f })
            {
                me.Pose.NoIdle = true; Reset(me); yield return new WaitForSeconds(0.8f); float rootAt = rig["Root"].localPosition.y, chest = Lean(rig, me); Reset(me); me.Warp(field + Vector3.up * (v * v / 2 / Balance.Weight.Gravity + 0.05f), lane); float land = -1, deep = 0, deepAt = 0, bow = 0, bowAt = 0, still = 0; bool air = false; var samples = new List<(float t, float d, float b)>();
                probe.Tick = () => { if (!me.Grounded) air = true; if (air && me.Grounded && land < 0) land = Time.time; if (land < 0) return; float t = Time.time - land, d = rootAt - rig["Root"].localPosition.y, b = Lean(rig, me) - chest; samples.Add((t, d, b)); if (d > deep) { deep = d; deepAt = t; } if (Mathf.Abs(b) > Mathf.Abs(bow)) { bow = b; bowAt = t; } }; for (float t = 0; t < 2.2f; t += Time.deltaTime) yield return null; probe.Tick = null;
                foreach (var s in samples) if (s.t < 1.4f && (Mathf.Abs(s.d) > Mathf.Max(0.02f, deep * 0.1f) || Mathf.Abs(s.b) > Mathf.Max(0.6f, Mathf.Abs(bow) * 0.12f))) still = s.t; Log($"착지 {(p.B1 ? "B1" : "B2")} · {v:0}m/s: 무릎 {deep * 100:0}cm({deepAt:0.00}초), 상체 {bow:0.0}도({bowAt:0.00}초), 가라앉기 {still:0.00}초");
            } me.Pose.NoIdle = false;
        }
        static float Lean(MechRig rig, Mech me) { var up = Quaternion.Inverse(me.transform.rotation) * rig["Core"].up; return Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg; }
        // 달리던 쪽을 얼마나 꺾느냐에 따라 길이 갑자기 달라지지 않는지
        IEnumerator Bends(PlayerPilot p)
        {
            var me = p.Mech; foreach (bool boost in new[] { false, true }) foreach (float bend in new[] { 90f, 120f, 130f, 139f, 141f, 150f, 160f, 180f })
            {
                Reset(me, boost ? 14 : 5); p.Refill(); yield return new WaitForSeconds(0.25f); var run = new GameInput.State { Move = Vector2.up, Boost = boost }; for (float t = 0; t < (boost ? 0.75f : 0.8f); t += Time.deltaTime) { GameInput.BotState = run; yield return null; } float top = new Vector2(me.Velocity.x, me.Velocity.z).magnitude, least = top, back = -1; var from = me.transform.position; var way = Quaternion.Euler(0, bend, 0) * Vector3.forward; var turned = run; turned.Move = new Vector2(way.x, way.z); float side = 0; Vector3 at1 = default;
                for (float t = 0; t < 1; t += Time.deltaTime) { GameInput.BotState = turned; yield return null; var v = me.Velocity; v.y = 0; least = Mathf.Min(least, v.magnitude); if (back < 0 && t > 0.05f && Vector3.Angle(v, lane * way) < 15 && v.magnitude > top * 0.85f) back = t; at1 = Quaternion.Inverse(lane) * (me.transform.position - from); side = Mathf.Max(side, Mathf.Abs(at1.x)); }
                Log($"꺾기 {(p.B1 ? "B1" : "B2")} · {(boost ? "부스트" : "걷기")} {bend:0}도: {top:0.0}m/s, 가장 느릴 때 {least:0.0}m/s, 새 쪽으로 다 붙기 {back:0.00}초, 1초 뒤 옆 {at1.x:0.0}m 앞 {at1.z:0.0}m"); GameInput.BotState = default; yield return new WaitForSeconds(0.3f);
            }
        }
        // 부스트로 달리다 180도 되돌아설 때: 가던 쪽 힘이 언제 0이 되고 새 쪽으로 언제 붙는지, 벽이 앞에 있으면 부딪히는지
        IEnumerator Backs(PlayerPilot p)
        {
            var me = p.Mech; string ride = p.B1 ? "B1" : "B2"; foreach (float more in new[] { 0f, 0.1f, 0.2f })
            {
                Mech.Back = more; string line = ""; foreach (float far in new[] { 0f, 12f, 10.5f, 9f, 8f })
                {
                    Reset(me, 14); p.Refill(); yield return new WaitForSeconds(0.3f); var run = new GameInput.State { Move = Vector2.up, Boost = true }; for (float t = 0; t < 0.75f; t += Time.deltaTime) { GameInput.BotState = run; yield return null; } GameObject wall = null; var from = me.transform.position; if (far > 0) { wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = Layers.World; wall.transform.SetPositionAndRotation(from + lane * Vector3.forward * (far + me.Body.radius + 0.5f) + Vector3.up * 3, lane); wall.transform.localScale = new Vector3(14, 6, 1); Physics.SyncTransforms(); }
                    float top = me.Velocity.magnitude, zero = -1, back = -1, most = 0; bool bang = false; run.Move = Vector2.down; for (float t = 0; t < 2; t += Time.deltaTime) { GameInput.BotState = run; yield return null; float v = Vector3.Dot(me.Velocity, lane * Vector3.forward), ahead = Vector3.Dot(me.transform.position - from, lane * Vector3.forward); most = Mathf.Max(most, ahead); if (wall && ahead > far - 0.15f) bang = true; if (zero < 0 && v <= 0) zero = t; if (back < 0 && -v > me.BoostSpeed * 0.9f) back = t; } GameInput.BotState = default; if (wall) Destroy(wall);
                    line += far == 0 ? $"{top:0.0}m/s, 멈추는 데 {zero:0.00}초 {most:0.0}m, 새 쪽 90% {back:0.00}초" : $", 벽 {far:0.0}m {(bang ? "부딪힘" : "피함")}"; yield return new WaitForSeconds(0.3f);
                }
                Log($"되돌기 {ride} +{more * 100:0}%: {line}");
            }
            Mech.Back = -1;
        }
        // 이어 쏠 때 반동이 쌓이는 정도: 총구가 조준선에서 들린 각과 흔들리는 폭
        IEnumerator Burst(PlayerPilot p)
        {
            var me = p.Mech; Reset(me); p.Refill(); yield return new WaitForSeconds(1); var list = new List<(float t, float up)>(); float at = Time.time; probe.Tick = () => { var line = me.Rig.Muzzle.forward; list.Add((Time.time - at, Mathf.Asin(Mathf.Clamp(line.y, -1, 1)) * Mathf.Rad2Deg)); };
            for (float t = 0; t < 2.6f; t += Time.deltaTime) { GameInput.BotState = new GameInput.State { Fire = t > 0.6f && t < 1.9f }; yield return null; } probe.Tick = null; GameInput.BotState = default; float rest = list.Where(x => x.t > 0.4f && x.t < 0.58f).Average(x => x.up); var on = list.Where(x => x.t > 1.2f && x.t < 1.85f).Select(x => x.up - rest).ToList(); float over = list.Where(x => x.t > 1.92f && Mathf.Abs(x.up - rest) > 0.4f).Select(x => x.t - 1.9f).DefaultIfEmpty(0).Max(); Log($"반동 {(p.B1 ? "B1" : p.Live ? "B2 기관단총" : "B2")}: 쏘는 동안 총구 들림 평균 {on.Average():0.0}도, 폭 {on.Max() - on.Min():0.0}도, 놓은 뒤 돌아오기 {over:0.00}초");
        }

        // ---------------------------------------------------------------- 마무리의 카메라
        /// <summary>벽을 등지거나 옆에 끼고 마무리를 되풀이한다. 화면 가운데 가까이에 기체가 얼마나 들어오는지 잰다</summary>
        IEnumerator CloseCheck()
        {
            yield return Range(); var p = Mission.I.Player; var me = p.Mech; var cam = CameraRig.I; Time.captureFramerate = 60; var open = field; var spots = new List<(string, Vector3, float)> { ("평지", open, 0) }; int near = 0;
            // 벽이 등 뒤에 바짝(1.5~2.6m) 붙은 자리와 조금 떨어진(2.6~4.5m) 자리를 가까운 곳에서 찾는다
            for (int ring = 1; ring < 60 && spots.Count < 5; ring++) for (int a = 0; a < 30 && spots.Count < 5; a++)
            {
                var at = open + Quaternion.Euler(0, a * 12, 0) * Vector3.forward * ring * 2.5f; if (!Physics.Raycast(at + Vector3.up * 8, Vector3.down, out var g, 20, Layers.WorldMask) || Mathf.Abs(g.point.y - open.y) > 1.5f || Physics.CheckSphere(g.point + Vector3.up * 2.6f, 1.45f, Layers.WorldMask)) continue; at = g.point;
                for (int y = 0; y < 8; y++) { var look = Quaternion.Euler(0, y * 45, 0); var eye = at + Vector3.up * 2.6f; if (Physics.Raycast(eye, look * Vector3.back, out var w, 4.5f, Layers.WorldMask) && (w.distance < 2.6f ? near++ < 3 : spots.Count(q => q.Item1.StartsWith("먼")) < 1) && w.collider.bounds.size.y > 5 && !Physics.SphereCast(eye, 1.8f, look * Vector3.forward, out _, 9, Layers.WorldMask) && spots.All(s => Vector3.Distance(s.Item2, at) > 9)) { spots.Add(($"{(w.distance < 2.6f ? "가까운" : "먼")} 벽 {w.distance:0.0}m", at, y * 45)); break; } }
            }
            int covered = 0; foreach (var (name0, at, yaw) in spots) foreach (float turn in new[] { 0f, 55f, -55f }) foreach (string kind in turn == 0 ? new[] { "Pierce", "Cross", "Drop", "Back" } : new[] { "Pierce", "Cross" })
            {
                string name = turn == 0 ? name0 : $"{name0} 옆보기{turn:+0;-0}";
                field = at; lane = Quaternion.Euler(0, yaw, 0); yield return Empty(); Reset(me); p.Refill(); yield return new WaitForSeconds(0.5f); var foe = Dummy(5, kind == "Back" ? 0 : 180); yield return new WaitForSeconds(0.4f); foe.Mech.Stun(6, true, true); Finisher.Force = kind; float least = 9, block = 0, run = 0, worst = 0; string who = ""; int frames = 0; bool shot = false;
                probe.Tick = () =>
                {
                    if (!Finisher.On) return; frames++; var eye = cam.transform.position; float near_ = 9; string by_ = ""; foreach (var m in Mech.All) if (m) foreach (var r in m.GetComponentsInChildren<MeshRenderer>()) if (r.enabled && !r.forceRenderingOff && !CameraRig.Cleared(r)) { float d = Mathf.Sqrt(r.bounds.SqrDistance(eye)); if (d < near_) { near_ = d; by_ = (m == me ? "나 " : foe && m == foe.Mech ? "적 " : "곁의 적 ") + r.name; } } if (near_ < least) { least = near_; who = by_; }
                    float cover = Cover(cam.Cam, Mech.All.ToArray()); block = Mathf.Max(block, cover); if (cover > 0.5f) { run += Time.deltaTime; worst = Mathf.Max(worst, run); if (!shot) { shot = true; Shot($"close_{name}_{kind}"); } } else run = 0;
                };
                cam.Yaw = yaw + turn; var by = Dummy(-3.4f, 0); by.transform.position += lane * Vector3.right * 2.4f; /* 곁에 선 적 */ yield return null; bool began = Finisher.Begin(p, foe.Mech); for (float t = 0; t < 4 && Finisher.On; t += Time.deltaTime) yield return null; probe.Tick = null; if (worst > 0.05f) covered++; Log($"마무리 {name} {kind}: {(began ? "" : "시작 못 함 ")}기체와 카메라 {least:0.00}m({who}), 가까운 장갑이 가린 넓이 {block * 100:0}%, 절반 넘게 가린 시간 {worst:0.00}초, {frames}프레임"); if (!shot && kind == "Pierce") Shot($"after_{name}"); yield return new WaitForSeconds(0.3f);
            }
            Finisher.Force = null; Check("마무리 때 장갑이 화면을 덮지 않는다", covered == 0, $"{covered}번"); Finish(failed > 0 || errors > 0 ? 6 : 0);
        }
        // ---------------------------------------------------------------- 끊긴 공격
        /// <summary>공격하는 도중에 넘어지거나 스턴에 걸리거나 왼팔을 잃는다. 그 뒤에 피해가 들어가면 안 되고, 일어난 뒤에는 쥔 무기와 화면의 상태가 맞아야 한다</summary>
        IEnumerator CancelCheck()
        {
            yield return Range(); var p = Mission.I.Player; var me = p.Mech; var pose = me.Pose; Time.captureFramerate = 60; int k = 0; var ways = new (string name, bool blade, float far, float when, Func<float, GameInput.State> s)[] { ("찌르기", true, 9, 0.22f, t => new GameInput.State { Move = Vector2.up, Boost = t < 0.5f, Saber = t > 0.1f && t < 0.13f }), ("모아 베기", true, 4.5f, 0.8f, t => new GameInput.State { Saber = t == 0, SaberHeld = true }), ("첫 베기", true, 4.5f, 0.15f, t => new GameInput.State { Saber = t == 0, SaberHeld = t == 0 }), ("세 번째 베기", true, 4.5f, 1.15f, t => new GameInput.State { Saber = k++ % 6 == 0 }), ("어깨 돌진", false, 12, 0.3f, t => new GameInput.State { Move = Vector2.up, Boost = t < 0.5f, Saber = t > 0.1f && t < 0.13f }) };
            foreach (var way in ways) foreach (string how in new[] { "넘어짐", "스턴", "왼팔" })
            {
                if (!way.blade && how == "왼팔") continue; // 어깨로 들이받는 데에는 왼팔이 없어도 된다
                yield return Empty(); me.Heal(9999, 9999); Reset(me, way.far > 9 ? 6 : 0); p.Refill(); GameInput.BotState = new GameInput.State { Blade = way.blade, Gun = !way.blade }; yield return null; GameInput.BotState = default; yield return new WaitForSeconds(1.2f); var foe = Dummy(way.far); yield return new WaitForSeconds(0.4f); k = 0; for (float t = 0; t < way.when; t += Time.deltaTime) { GameInput.BotState = way.s(t); yield return null; }
                string at = pose.Playing; float hp = foe.Mech.HP; bool cutting = p.Cutting || p.Rushing; var hit = new Damage { Amount = 1, Point = me.Center + me.transform.forward, Dir = -me.transform.forward, From = foe.Mech }; if (how == "넘어짐") me.Knock(-me.transform.forward, 6); else if (how == "스턴") me.Stun(1.2f, false, true); else { hit.PartScale = 9999; me.Hurt(Zone.ArmL, hit); }
                GameInput.BotState = default; yield return null; float ghost = 0; bool hold = false; for (float t = 0; t < (how == "왼팔" ? 1 : 2.6f); t += Time.deltaTime) { ghost = Mathf.Max(ghost, hp - foe.Mech.HP); if (how == "왼팔" && t > 0.4f) hold |= pose.Drawn && pose.Joined > 0.2f || pose.Gripping > 0.2f; yield return null; } bool swinging = p.Cutting || p.Charging || p.Rushing;
                yield return new WaitForSeconds(0.8f); bool same = how == "왼팔" ? !p.Blade && !hold : p.Blade == pose.Sword && p.Blade == pose.Drawn && (p.Blade ? pose.Slung : p.GunUp); Check($"끊긴 {way.name} · {how}", cutting && ghost <= 0 && !swinging && same, $"끊을 때 {at}, 뒤늦은 피해 {ghost:0}, 공격 중 {swinging}, 칼 {p.Blade}/{pose.Drawn}, 총 준비 {p.GunUp}, 잃은 팔로 쥠 {hold}");
                if (how == "왼팔") { yield return Range(); p = Mission.I.Player; me = p.Mech; pose = me.Pose; Time.captureFramerate = 60; } // 잃은 팔은 돌아오지 않는다. 새로 시작한다
            }
            Log($"취소 시험 끝: 실패 {failed}"); Finish(failed > 0 || errors > 0 ? 6 : 0);
        }
        /// <summary>카메라에서 3m 안의 장갑이 화면을 가린 비율. 부위의 상자를 21x12개의 시선으로 어림한다. 솎아 낸 것은 세지 않는다</summary>
        static float Cover(Camera cam, params Mech[] who)
        {
            var list = new List<(Transform t, Bounds b)>(); foreach (var m in who) if (m) foreach (var f in m.GetComponentsInChildren<MeshFilter>()) { var r = f.GetComponent<Renderer>(); if (!f.sharedMesh || !r || !r.enabled || r.forceRenderingOff || CameraRig.Cleared(r) || r.bounds.SqrDistance(cam.transform.position) > 9) continue; var b = f.sharedMesh.bounds; b.extents *= 0.8f; list.Add((f.transform, b)); } if (list.Count == 0) return 0;
            int n = 0, all = 0; for (int x = 0; x < 21; x++) for (int y = 0; y < 12; y++) { all++; var ray = cam.ViewportPointToRay(new Vector3((x + 0.5f) / 21, (y + 0.5f) / 12)); foreach (var (t, b) in list) { var own = new Ray(t.InverseTransformPoint(ray.origin), t.InverseTransformDirection(ray.direction)); if (b.IntersectRay(own, out float d) && d < 3) { n++; break; } } } return (float)n / all;
        }
    }
}
