using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Ceasefire.Tests
{
    /// <summary>정비고 이야기와 거기서 열리는 도색, 마크, 일러스트</summary>
    public class TalkTests
    {
        [SetUp] public void 저장을_쓰지_않는다() { Settings.Volatile = true; var s = Settings.Save; s.heard.Clear(); s.clears.Clear(); s.paintB1 = s.paintB2 = s.mark = ""; s.cleared = s.cleared6 = s.cleared7 = s.cleared8 = false; }
        [TearDown] public void 되돌린다() => 저장을_쓰지_않는다();
        [Test] public void 이야기는_열아홉_편이고_이름과_자리가_모두_있다()
        {
            Assert.AreEqual(19, Talks.All.Count); Assert.AreEqual(19, Talks.All.Select(t => t.Id).Distinct().Count()); CollectionAssert.AreEqual(new[] { 4, 5, 5, 5 }, Enumerable.Range(1, 4).Select(c => Talks.All.Count(t => t.Chapter == c)));
            foreach (var t in Talks.All)
            {
                Assert.IsNotNull(Story.Of("01").Who(t.Who), t.Id); Assert.AreEqual(t.After, MissionSpec.Of(t.After).Number, t.Id); string stage = t.Stage.Substring(0, 2); Assert.AreEqual(stage, MissionSpec.Of(stage).Number, t.Id); Assert.IsNotNull(t.Lines[0].Cam, t.Id + ": 첫 줄에 자리가 있어야 한다"); Assert.IsNotNull(t.Lines[0].Place, t.Id);
                foreach (var l in t.Lines) { Assert.IsFalse(string.IsNullOrEmpty(l.Text), t.Id); if (l.Who != null) Assert.IsNotNull(Story.Of("01").Who(l.Who), $"{t.Id} {l.Who}"); if (l.Cam == null) continue; if (l.Cam.StartsWith("still:")) Assert.IsNotNull(Resources.Load<Texture2D>("Stills/" + l.Cam.Substring(6)), l.Cam); else Assert.IsTrue(HangarStage.Shots.ContainsKey(l.Cam), l.Cam); }
            }
        }
        [Test] public void 이야기마다_받는_것이_하나씩_있고_자산이_있다()
        {
            Assert.AreEqual(19, Talks.All.Select(t => t.Gift).Distinct().Count()); CollectionAssert.AreEquivalent(Paints.For.Keys, Talks.Gifts("paint").Select(t => t.Gift)); Assert.AreEqual(5, Talks.Gifts("mark").Count()); Assert.AreEqual(8, Talks.Gifts("art").Count());
            foreach (var t in Talks.All) { if (t.Kind == "paint") { var m = Resources.Load<Material>("Paints/" + t.Gift); Assert.IsNotNull(m, t.Gift); Assert.IsNotNull(m.GetTexture("_BaseMap"), t.Gift); } else if (t.Kind == "mark") Assert.IsNotNull(Paints.Icon(t.Gift), t.Gift); else Assert.IsNotNull(Resources.Load<Texture2D>("Stills/" + t.Gift), t.Gift); }
        }
        [Test] public void 미션을_끝내야_열리고_들어야_받는다()
        {
            Assert.AreEqual(0, Talks.All.Count(t => t.Open)); var s = Settings.Save; s.Finish("01", 60); CollectionAssert.AreEquivalent(new[] { "marta1", "nina1" }, Talks.All.Where(t => t.Open).Select(t => t.Id)); Assert.AreEqual(2, Talks.Fresh); s.mark = "bull"; Assert.AreEqual("", Paints.Mark, "듣기 전에는 붙일 수 없다"); Talks.Hear(Talks.All[0]); Assert.AreEqual("bull", Paints.Mark); Assert.AreEqual(1, Talks.Fresh);
            foreach (var m in MissionSpec.All) s.Finish(m.Number, 60); Assert.IsTrue(Talks.All.All(t => t.Open));
        }
        [Test] public void 도색을_입혔다_벗기면_원래_재질로_돌아온다()
        {
            foreach (var t in Talks.All) Talks.Hear(t); var s = Settings.Save;
            foreach (var (name, paints) in new[] { ("RX02", new[] { "nor", "contour", "minutes", "plates" }), ("B1", new[] { "pencil", "first" }) })
            {
                var o = Object.Instantiate(GameAssets.Prefab(name)); var rig = o.GetComponent<MechRig>(); var before = All(o); foreach (var p in paints) { s.paintB1 = s.paintB2 = p; Paints.Dress(rig); var now = All(o); Assert.AreEqual(before.Count, now.Count); Assert.Greater(now.Count(m => m && m.name == p), 40, $"{name} {p}: 멀리 있을 때의 모양까지 모두 바뀌어야 한다"); }
                Assert.IsTrue(o.GetComponentsInChildren<Transform>(true).Any(t => t.name == "MarkSpot"), name); s.mark = "cup"; Paints.Dress(rig); Assert.IsTrue(o.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "MarkSpot").All(r => r.enabled && r.sharedMaterial.GetTexture("_BaseMap") == Paints.Icon("cup")));
                s.paintB1 = s.paintB2 = s.mark = ""; Paints.Dress(rig); CollectionAssert.AreEqual(before, All(o)); Assert.IsTrue(o.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "MarkSpot").All(r => !r.enabled)); Object.DestroyImmediate(o);
            }
        }
        static List<Material> All(GameObject o) => o.GetComponentsInChildren<Renderer>(true).Where(r => r.name != "MarkSpot").SelectMany(r => r.sharedMaterials).ToList();
    }
}
