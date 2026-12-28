using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Ceasefire.Tests
{
    /// <summary>Blender 기체 4종이 게임의 관절, 자세, 무기와 맞는지 본다. 단위는 미터</summary>
    public sealed class MechTests
    {
        static readonly string[] Names = { "RX02", "B1", "R22", "R21", "R24" }; readonly List<GameObject> made = new List<GameObject>();
        [TearDown] public void Clear() { foreach (var g in made) UnityEngine.Object.DestroyImmediate(g); made.Clear(); }

        MechPose Put(string name)
        {
            var g = UnityEngine.Object.Instantiate(GameAssets.Prefab(name)); made.Add(g); var p = g.GetComponent<MechPose>(); foreach (var m in new[] { "Awake", "Start" }) typeof(MechPose).GetMethod(m, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(p, null); return p;
        }
        static void Run(MechPose p, float seconds) { for (int i = 0; i < seconds * 60; i++) p.Step(1 / 60f); }
        static float Lowest(MechRig rig, string joint) { var t = rig[joint]; return t.GetComponent<MeshFilter>().sharedMesh.vertices.Min(v => t.TransformPoint(v).y); }

        [Test] public void 부품마다_가벼운_모양이_두_단계씩_있다([ValueSource(nameof(Names))] string name)
        {
            var rig = GameAssets.Prefab(name).GetComponent<MechRig>(); var total = new long[3];
            foreach (var j in rig.Joints.Where(j => j.Name != "Root"))
            {
                var g = j.At.GetComponent<LODGroup>(); Assert.IsNotNull(g, j.Name); var l = g.GetLODs(); Assert.AreEqual(3, l.Length, j.Name);
                for (int i = 0; i < 3; i++) { var r = l[i].renderers.Single(); var m = r.GetComponent<MeshFilter>().sharedMesh; Assert.AreEqual(m.subMeshCount, r.sharedMaterials.Length, m.name); Assert.IsTrue(r.sharedMaterials.All(x => x), m.name + "의 재질이 비었다"); for (int s = 0; s < m.subMeshCount; s++) total[i] += m.GetIndexCount(s) / 3; }
            }
            Assert.Less(total[0], 200000); Assert.Less(total[1], total[0] * 0.5f); Assert.Less(total[2], total[0] * 0.25f);
        }
        [Test] public void 스커트가_다리에_달려_있다([ValueSource(nameof(Names))] string name)
        {
            var rig = GameAssets.Prefab(name).GetComponent<MechRig>(); foreach (var s in new[] { "SkirtFL", "SkirtFR", "SkirtSL", "SkirtSR", "SkirtBL", "SkirtBR" }) { Assert.IsNotNull(rig[s], s); Assert.AreSame(rig["Legs"], rig[s].parent, s); }
        }
        [Test] public void 서거나_꿇어도_발과_총이_바닥에_묻히지_않는다([ValueSource(nameof(Names))] string name)
        {
            var p = Put(name); var rig = p.GetComponent<MechRig>(); Run(p, 2); foreach (var f in new[] { "AnkleL", "AnkleR" }) Assert.AreEqual(0, Lowest(rig, f), 0.06f, f); Assert.Greater(rig.Muzzle.position.y, 0.3f, "선 자세의 총구");
            p.Kneeling = true; Run(p, 2.5f); foreach (var f in new[] { "AnkleL", "AnkleR" }) Assert.Greater(Lowest(rig, f), -0.08f, f + " 무릎"); Assert.Greater(Lowest(rig, "KneeR"), -0.3f, "뒷무릎"); Assert.Greater(rig.Muzzle.position.y, 0.3f, "꿇은 자세의 총구");
        }
        static Transform Gear(MechRig rig, string name) => rig.GetComponentsInChildren<Transform>(true).First(t => t.name == name && t.GetComponent<MeshFilter>());
        [Test] public void 무기마다_가벼운_모양이_있고_총구가_모양의_끝에_있다([Values("RX02:BeamRifle", "B1:Marksman", "RX02:BeamSaber", "R21:Blade")] string pair)
        {
            var s = pair.Split(':'); var rig = GameAssets.Prefab(s[0]).GetComponent<MechRig>(); var g = Gear(rig, s[1]); var l = g.GetComponent<LODGroup>().GetLODs(); Assert.AreEqual(3, l.Length); var tris = new long[3];
            for (int i = 0; i < 3; i++) { var r = l[i].renderers.Single(); var m = r.GetComponent<MeshFilter>().sharedMesh; Assert.AreEqual(m.subMeshCount, r.sharedMaterials.Length, m.name); Assert.IsTrue(r.sharedMaterials.All(x => x), m.name + "의 재질이 비었다"); for (int k = 0; k < m.subMeshCount; k++) tris[i] += m.GetIndexCount(k) / 3; }
            Assert.Less(tris[0], 40000); Assert.Less(tris[1], tris[0] * 0.5f); Assert.Less(tris[2], tris[0] * 0.25f);
            if (s[1] != "BeamRifle" && s[1] != "Marksman") return; float front = l[0].renderers[0].GetComponent<MeshFilter>().sharedMesh.vertices.Max(v => v.z), muzzle = g.InverseTransformPoint(rig.Muzzle.position).z; Assert.That(muzzle - front, Is.InRange(0f, 0.1f), "총구 자리");
        }
        [Test] public void 들고_다니는_칼이_바닥에_묻히지_않는다([Values("서기", "걷기", "뒷걸음", "제자리 돌기", "미끄러짐", "부스트", "착지", "무릎")] string how)
        {
            var p = Put("R21"); var rig = p.GetComponent<MechRig>(); var blade = Gear(rig, "Blade"); if (how == "걷기") p.Velocity = p.transform.forward * 6.2f; if (how == "부스트") { p.Velocity = p.transform.forward * 24; p.Boosting = true; } if (how == "뒷걸음") p.Velocity = p.transform.forward * -5; p.Shuffle = how == "제자리 돌기"; p.Kneeling = how == "무릎"; if (how == "착지") { p.Airborne = true; p.Velocity = Vector3.down * 22; } Run(p, 1.5f); if (how == "착지") { p.Airborne = false; p.Velocity = Vector3.zero; } p.Skidding = how == "미끄러짐";
            var vs = blade.GetComponent<MeshFilter>().sharedMesh.vertices.Where((_, i) => i % 7 == 0).ToArray(); float low = 9; for (int i = 0; i < 90; i++) { p.Step(1 / 60f); low = Mathf.Min(low, vs.Min(v => blade.TransformPoint(v).y)); } Assert.Greater(low, 0.05f, how); Debug.Log($"[CF] 칼끝 {how} {low:0.00}m");
        }
        [Test] public void 큰_동작이_모두_움직이고_끝나면_제자리로_돌아온다([ValueSource(nameof(Moves))] string name)
        {
            var p = Put(name.StartsWith("V_") || name == "Leap" || name == "Tackle" ? "R21" : "RX02"); var rig = p.GetComponent<MechRig>(); Run(p, 1); var hand = rig["ElbowR"].position; var leg = rig["HipL"].rotation; float moved = 0; p.Play(name); Assert.AreEqual(name, p.Playing); for (int i = 0; i < 60 * 5; i++) { p.Step(1 / 60f); moved = Mathf.Max(moved, Vector3.Distance(hand, rig["ElbowR"].position) + Quaternion.Angle(leg, rig["HipL"].rotation) / 60); Assert.IsFalse(float.IsNaN(rig["ElbowR"].position.x)); }
            Assert.Greater(moved, 0.25f, "눈에 띄게 움직여야 한다"); if (Move.Of(name).Hold) return; /* 쓰러진 채로 남는 동작 */ p.Cut(0.1f); Run(p, 2); Assert.Less(Vector3.Distance(hand, rig["ElbowR"].position), 0.6f, "끝나면 선 자세로 돌아온다");
        }
        static System.Collections.Generic.IEnumerable<string> Moves => Move.Names;
        [Test] public void 빔_날은_벨_때만_켜진다()
        {
            var p = Put("RX02"); var rig = p.GetComponent<MechRig>(); Run(p, 1); Assert.IsFalse(rig.SaberBlade.activeSelf); p.Slash(); Run(p, MechPose.SwingHit); Assert.IsTrue(rig.SaberBlade.activeSelf); Assert.AreEqual(2, rig.SaberBlade.GetComponent<MeshFilter>().sharedMesh.subMeshCount); Run(p, 2); Assert.IsFalse(rig.SaberBlade.activeSelf);
        }
        [Test] public void 겨누면_총열이_그쪽을_본다([Values("RX02", "B1", "R21")] string name, [Values(-12f, 0f, 20f)] float up)
        {
            var p = Put(name); var rig = p.GetComponent<MechRig>(); p.Aiming = true; p.AimPitch = up; Run(p, 3); var barrel = name == "R21" ? rig["ElbowR"].rotation * rig.BarrelAxis : rig.Muzzle.parent.forward; var want = p.transform.rotation * Quaternion.Euler(-up, 0, 0) * Vector3.forward;
            Assert.Less(Vector3.Angle(barrel, want), 1.5f); Assert.Greater(Vector3.Dot(rig.Muzzle.position - rig["ElbowR"].position, want), 1, "총구가 팔꿈치보다 앞에 있다");
        }
        [Test] public void 평소에는_총을_두_손으로_들고_칼은_허리에_찬다([Values("RX02", "B1", "R23")] string name, [Values(false, true)] bool aiming)
        {
            var p = Put(name); var rig = p.GetComponent<MechRig>(); p.Aiming = aiming; Run(p, 1.5f); Assert.IsTrue(p.GunReady); Assert.Greater(p.Support, 0.95f); Assert.Less(Vector3.Distance(rig.HandL.position, p.Foregrip), 0.2f, "왼손이 총열 덮개를 받친다"); Assert.IsFalse(p.Drawn); if (name == "RX02") Assert.AreSame(rig["SkirtSL"], rig.SaberBlade.transform.parent.parent == rig["SkirtSL"] ? rig["SkirtSL"] : rig.SaberBlade.transform.parent, "칼은 옆 스커트에 붙는다");
        }
        [Test] public void 칼을_뽑으면_총은_등에_걸고_두_손으로_쥔다()
        {
            var p = Put("RX02"); var rig = p.GetComponent<MechRig>(); var grip = rig.Muzzle.parent.localPosition; Run(p, 1); p.Sword = true; Run(p, 1); Assert.IsTrue(p.Drawn && p.Slung && p.TwoHanded); Assert.IsFalse(p.GunReady); Assert.Greater(p.Joined, 0.95f); Assert.Less(Vector3.Distance(rig.HandR.position, p.HiltEnd), 0.08f, "오른손이 자루 끝을 쥔다"); Assert.IsTrue(rig.SaberBlade.activeSelf);
            p.Sword = false; Run(p, 1.5f); Assert.IsTrue(p.GunReady); Assert.IsFalse(p.Drawn || p.Slung); Assert.Less(Vector3.Distance(grip, rig.Muzzle.parent.localPosition), 0.001f, "총이 손에 그대로 돌아온다"); Assert.IsFalse(rig.SaberBlade.activeSelf);
        }
        [Test] public void 두_손_동작에서는_내내_두_손이_자루를_쥔다([Values("Slash2B", "Slash3B", "Thrust", "ChargeHoldB", "ChargeCutB")] string name)
        {
            var p = Put("RX02"); var rig = p.GetComponent<MechRig>(); p.Sword = true; Run(p, 1.5f); p.Play(name); float worst = 0; for (int i = 0; i < 50; i++) { p.Step(1 / 60f); worst = Mathf.Max(worst, Vector3.Distance(rig.HandR.position, p.HiltEnd)); } Assert.Less(worst, 0.2f);
        }
        [Test] public void 바꿔_드는_사이에_팔이_튀지_않는다([Values(true, false)] bool draw)
        {
            var p = Put("RX02"); var rig = p.GetComponent<MechRig>(); p.Aiming = true; p.Sword = !draw; Run(p, 1.5f); p.Sword = draw; Vector3 l = rig.HandL.position, r = rig.HandR.position, m = rig.Muzzle.position; float hand = 0, gun = 0, jerk = 0, a0 = 0, b0 = 0; string way = ""; for (int i = 0; i < 90; i++) { p.Step(1 / 60f); float a = Vector3.Distance(l, rig.HandL.position), b = Vector3.Distance(r, rig.HandR.position); way += $"{i}:{a:0.00}/{b:0.00} "; hand = Mathf.Max(hand, a, b); jerk = Mathf.Max(jerk, Mathf.Abs(a - a0), Mathf.Abs(b - b0)); a0 = a; b0 = b; { float g = Vector3.Distance(m, rig.Muzzle.position); gun = Mathf.Max(gun, g); way += $"총 {g:0.00}{(p.Slung ? "등" : "")} "; } l = rig.HandL.position; r = rig.HandR.position; m = rig.Muzzle.position; }
            TestContext.WriteLine($"한 장면에 손 {hand:0.00}m(바뀜 {jerk:0.00}m), 총구 {gun:0.00}m · 왼손/오른손 {way}"); Assert.Less(jerk, 0.3f, "손의 빠르기가 갑자기 바뀌지 않는다"); Assert.Less(hand, 0.7f); Assert.Less(gun, 1.4f);
        }
        [Test] public void 칼을_든_대기에서_칼끝이_왼쪽_어깨_밖으로_보인다([Values("RX02")] string name)
        {
            var p = Put(name); var rig = p.GetComponent<MechRig>(); p.Sword = true; Run(p, 1.5f); var sword = rig["WristL"].Find("Blade") ?? rig["WristL"].Find("BeamSaber"); Assert.IsNotNull(sword); float tip = p.transform.InverseTransformPoint(sword.TransformPoint(0, 0, 2.6f)).x, shoulder = p.transform.InverseTransformPoint(rig["ShoulderL"].position).x;
            TestContext.WriteLine($"칼끝 {tip:0.00}m, 왼쪽 어깨 {shoulder:0.00}m"); Assert.Less(tip, shoulder - 0.3f); Assert.Less(Vector3.Distance(rig.HandR.position, p.HiltEnd), 0.08f, "두 손으로 쥔다");
        }
        [Test] public void 걸을_때_디딘_발이_바닥에서_밀리지_않는다([Values("RX02", "B1")] string name)
        {
            var p = Put(name); p.Rooted = true; var rig = p.GetComponent<MechRig>(); Run(p, 1); var v = p.transform.forward * 6.2f; var feet = new[] { rig["AnkleL"], rig["AnkleR"] }; var was = new Vector3[2]; float slip = 0, way = 0; int held = 0; p.Velocity = v;
            for (int i = 0; i < 150; i++) { bool a = p.Planted(0), b = p.Planted(1); was[0] = feet[0].position; was[1] = feet[1].position; p.transform.position += v / 60; way += 6.2f / 60; p.Step(1 / 60f); if (i < 40) continue; for (int k = 0; k < 2; k++) if ((k == 0 ? a : b) && p.Planted(k)) { held++; var d = feet[k].position - was[k]; slip += new Vector2(d.x, d.z).magnitude; } }
            TestContext.WriteLine($"디딘 장면 {held}, 밀림 {slip:0.00}m, 걸은 길 {way:0.0}m"); Assert.Greater(held, 20, "발을 묶는다"); Assert.Less(slip, way * 0.05f);
        }
        [Test] public void 경사에서_두_발바닥이_바닥에_맞는다([Values("RX02", "B1")] string name, [Values(0, 90, 180)] int face)
        {
            // 20도 비탈을 오르는 쪽, 옆, 내려가는 쪽으로 서서 뒤꿈치와 앞코가 비탈에서 뜨거나 묻히지 않는지 본다
            var p = Put(name); p.Rooted = true; var rig = p.GetComponent<MechRig>(); var up = Quaternion.AngleAxis(20, Quaternion.Euler(0, face, 0) * -p.transform.right) * Vector3.up; p.Ground = up; Run(p, 2); float worst = 0;
            foreach (var ankle in new[] { rig["AnkleL"], rig["AnkleR"] }) { var b = ankle.GetComponent<MeshFilter>().sharedMesh.bounds; foreach (float end in new[] { -0.86f, 0.86f }) { var at = ankle.TransformPoint(b.center + new Vector3(0, -b.extents.y, end * b.extents.z)) - p.transform.position; worst = Mathf.Max(worst, Mathf.Abs(Vector3.Dot(at, up))); } }
            TestContext.WriteLine($"비탈과 발바닥의 차이 {worst * 100:0.0}cm"); Assert.Less(worst, 0.08f);
        }
        [Test] public void 부스트로_방향을_바꿀_때_갑자기_서는_각이_없다()
        {
            Assert.AreEqual(1, Mech.Carve(120), 0.001f); Assert.AreEqual(0, Mech.Carve(180), 0.001f); for (int a = 1; a <= 180; a++) { float d = Mech.Carve(a - 1) - Mech.Carve(a); Assert.That(d, Is.InRange(-0.0001f, 0.05f), a + "도"); }
        }
        [Test] public void 팔꿈치와_무릎은_사람처럼_굽는다([ValueSource(nameof(Names))] string name)
        {
            // 팔꿈치를 굽히면 손이 앞으로, 무릎을 굽히면 발이 뒤로 간다
            var p = Put(name); var rig = p.GetComponent<MechRig>(); p.Velocity = p.transform.forward * 24; p.Boosting = true; Run(p, 2);
            foreach (var s in new[] { "L", "R" }) { Assert.Greater((rig["Elbow" + s].localRotation * Vector3.down).z, 0.1f, "팔꿈치 " + s); Assert.Less((rig["Knee" + s].localRotation * Vector3.down).z, -0.1f, "무릎 " + s); }
        }
    }
}
