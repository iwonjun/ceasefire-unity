using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ceasefire.Tests
{
    /// <summary>전장 맵 장면을 하나씩 열어, 게임과 같은 길찾기 바닥으로 임무 자리까지 갈 수 있는지 본다. 게임은 실행하지 않는다.</summary>
    public sealed class FieldTests
    {
        const string Dir = "Assets/Game/Scenes/Field"; NavMeshDataInstance nav;
        static readonly HashSet<string> Aloft = new HashSet<string> { "platform", "dome", "flash", "fire", "smoke", "steam", "stove", "camera", "look", "lamps", "power" }; // 걸어서 갈 자리가 아니다
        public static string[] Names() => Directory.Exists(Dir) ? Directory.GetFiles(Dir, "*.unity").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n).ToArray() : new string[0];

        /// <summary>움직이는 문과 간판을 치운 상태로 바닥을 만든다</summary>
        MapMarkers Open(string name, bool cleared = true, float radius = 1.5f, float height = 4.6f)
        {
            EditorSceneManager.OpenScene($"{Dir}/{name}.unity"); var map = Object.FindFirstObjectByType<MapMarkers>(); var city = Object.FindFirstObjectByType<Mission06>(); if (city) city.Walker.SetActive(false); var october = Object.FindFirstObjectByType<Mission07>(); if (october) october.Pasu.gameObject.SetActive(false); /* 카야의 보행기는 kaya 자리에 앉아 있다. 맵만 본다 */ if (cleared) foreach (Transform t in map.transform) if (t.name == "Movers") t.gameObject.SetActive(false); Physics.SyncTransforms();
            nav.Remove(); nav = NavMesh.AddNavMeshData(Nav.Make(new Bounds(new Vector3(0, 10, 0), new Vector3(700, 80, 500)), radius, height)); return map;
        }
        [TearDown] public void Clean() => nav.Remove();
        static string Walk(Vector3 from, Vector3 to, float near)
        {
            if (!NavMesh.SamplePosition(from, out var a, near, NavMesh.AllAreas)) return $"출발 자리 {from}에 바닥이 없다"; if (!NavMesh.SamplePosition(to, out var b, near, NavMesh.AllAreas)) return $"{to}에 설 바닥이 없다";
            var p = new NavMeshPath(); NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, p); return p.status == NavMeshPathStatus.PathComplete ? null : $"{from}에서 {to}까지 길이 끊겼다";
        }
        static void Line(string what, IEnumerable<Vector3> route, float near, List<string> bad) { var r = route.ToArray(); for (int i = 1; i < r.Length; i++) { var e = Walk(r[i - 1], r[i], near); if (e != null) bad.Add(what + ": " + e); } }

        [TestCaseSource(nameof(Names))] public void 시작에서_모든_자리까지_걸어갈_수_있다(string name)
        {
            var map = Open(name); if (name == "Camp_Base") { Assert.IsNotEmpty(map.Spots); return; } var start = map.Spots.First(s => s.Name == "start").At; var bad = new List<string>(); foreach (var s in map.Spots) if (!Aloft.Contains(s.Name)) { var e = Walk(start, s.At, 2.5f); if (e != null) bad.Add(s.Name + ": " + e); }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
        [TestCase("Factory_M02", "route", 2.4f, 5f)] [TestCase("Ridge_M04", "route", 2.25f, 5f)] [TestCase("City_M07", "busroute", 2.3f, 5f)] [TestCase("Plant_M12", "bossPath", 6f, 16.5f)] public void 큰_것이_지나갈_폭이_있다(string name, string route, float radius, float height)
        {
            var map = Open(name, true, radius, height); var bad = new List<string>(); Line(route, map.Spots.Where(s => s.Name == route).Select(s => s.At), 3.5f, bad); Assert.IsEmpty(bad, string.Join("\n", bad));
        }
        [Test] public void 셔터와_북문은_열기_전에_막혀_있다()
        {
            var map = Open("Camp_M10", false); Vector3 At(string n) => map.Spots.First(s => s.Name == n).At; Assert.IsNotNull(Walk(At("start"), At("gate"), 2.5f), "셔터가 닫혀 있는데 마당으로 나갈 수 있다"); Assert.IsNotNull(Walk(At("gate"), At("goal"), 2.5f), "북문이 닫혀 있는데 밖으로 나갈 수 있다");
        }
        [TestCaseSource(nameof(Names))] public void 서는_자리가_벽_속이_아니다(string name)
        {
            var map = Open(name); var bad = new List<string>(); foreach (var s in map.Spots) if (!Aloft.Contains(s.Name) && !s.Name.StartsWith("b1") && s.Name != "b2")
            {
                if (!Physics.Raycast(s.At + Vector3.up * 2.5f, Vector3.down, out var h, 6, Layers.WorldMask)) { bad.Add($"{s.Name} {s.At}: 아래에 바닥이 없다"); continue; }
                var o = Physics.OverlapCapsule(h.point + Vector3.up * 1.7f, h.point + Vector3.up * 3.6f, 1.1f, Layers.WorldMask); if (o.Length > 0) bad.Add($"{s.Name} {s.At}: {string.Join(", ", o.Select(c => c.name))}에 끼인다");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
        [Test] public void 이어서_켜지는_등이_온전하다()
        {
            foreach (var name in Names()) { Open(name); var row = Object.FindFirstObjectByType<LampRow>(); if (!row) continue; foreach (var g in row.Lamps.GroupBy(l => l.Group)) { foreach (var l in g) { Assert.IsNotNull(l.Light); Assert.IsNotNull(l.Glow); Assert.AreEqual(l.Light.enabled, l.Glow.activeSelf, name); } } }
        }
    }
}
