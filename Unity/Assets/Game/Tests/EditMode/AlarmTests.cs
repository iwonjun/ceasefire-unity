using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Ceasefire.Tests
{
    public sealed class AlarmTests
    {
        static Callouts New(float length = 1) => new Callouts((_, aloud) => length);

        [Test] public void 경보마다_소리와_음성이_있다()
        {
            foreach (var c in Callouts.All.Values)
            {
                if (c.Tone != "") Assert.IsTrue(GameAssets.Clip(c.Tone), $"{c.Id} 소리 {c.Tone}"); if (c.Clip != null) { var v = GameAssets.Clip(c.Clip); Assert.IsTrue(v, $"{c.Id} 음성 {c.Clip}"); Assert.Less(v.length, 1.6f, c.Id + ": 경보는 짧아야 한다"); }
                Assert.IsTrue(c.Tone != "" || c.Clip != null, c.Id + ": 아무 소리도 없다"); Assert.Greater(c.Stale, 0, c.Id);
            }
            foreach (var s in new[] { "tone_aim", "tone_sam", "tone_recycle", "tone_missile", "tone_seek", "tone_lock", "tone_locked", "tone_deny" }) Assert.IsTrue(GameAssets.Clip(s), s);
            Assert.LessOrEqual(GameAssets.Clip("vws_evade").length, 0.5f, "대포가 나가기 전에 말이 끝나야 한다");
        }
        [Test] public void 경보_음량은_효과음과_따로다()
        {
            float a = Settings.AlarmVolume, e = Settings.Effects; try { Settings.AlarmVolume = 0.4f; Settings.Effects = 0.8f; Assert.AreEqual(0.4f, Settings.AlarmVolume, 1e-4f); Assert.AreEqual(0.8f, Settings.Effects, 1e-4f); } finally { Settings.AlarmVolume = a; Settings.Effects = e; }
            Assert.IsTrue(GameAssets.Clip("part_ring"), "부위가 부서질 때 뒤에 남는 쇳소리");
        }
        [Test] public void 말은_짧은_영어_낱말뿐이다()
        {
            var words = Callouts.All.Values.Where(c => c.Clip != null).Select(c => c.Clip).Distinct().OrderBy(w => w, System.StringComparer.Ordinal); CollectionAssert.AreEqual(new[] { "vws_bingo", "vws_caution", "vws_evade", "vws_lock", "vws_low", "vws_missile", "vws_out", "vws_warning" }, words);
        }
        [Test] public void 같은_낱말은_쉬었다가_다시_한다()
        {
            var q = New(0.5f); q.Ask("legs", 0); q.Step(0); Assert.IsTrue(q.Aloud); q.Ask("hullLow", 2); Assert.AreEqual("hullLow", q.Step(2).Id); Assert.IsFalse(q.Aloud, "방금 한 낱말은 소리와 글로만"); q.Ask("genLow", 9); q.Step(9); Assert.IsTrue(q.Aloud); q.Ask("contact", 12); q.Step(12); Assert.IsFalse(q.Aloud, "말이 없는 경보");
        }
        [Test] public void 네_방향이_모두_있다()
        {
            foreach (var kind in new[] { "aim", "near" }) for (int a = -180; a <= 180; a += 5) Assert.IsTrue(Callouts.All.ContainsKey(kind + Alarms.Side(a)), $"{kind} {a}도"); Assert.AreEqual("Left", Alarms.Side(-90)); Assert.AreEqual("Right", Alarms.Side(90)); Assert.AreEqual("Front", Alarms.Side(0)); Assert.AreEqual("Back", Alarms.Side(180));
        }
        [Test] public void 급한_말이_하던_말을_끊는다()
        {
            var q = New(); q.Ask("contact", 0); Assert.AreEqual("contact", q.Step(0).Id); q.Ask("evade", 0.2f); Assert.AreEqual("evade", q.Step(0.2f).Id); q.Ask("launch", 0.3f); Assert.IsNull(q.Step(0.3f), "비슷하게 급한 말은 끊지 않는다");
        }
        [Test] public void 때를_놓친_말은_버린다()
        {
            var q = New(2); q.Ask("legs", 0); q.Step(0); q.Ask("aimLeft", 0.1f); Assert.IsNull(q.Step(0.1f)); Assert.IsNull(q.Step(2.5f), "늦은 방향은 틀린 방향이다"); q.Ask("armL", 3); Assert.AreEqual("armL", q.Step(3).Id);
        }
        [Test] public void 같은_말을_되풀이하지_않는다()
        {
            var q = New(0.5f); Assert.IsTrue(q.Ask("aimLeft", 0)); q.Step(0); Assert.IsFalse(q.Ask("aimLeft", 3)); Assert.IsFalse(q.Ask("aimRight", 0.5f)); Assert.IsTrue(q.Ask("aimRight", 2), "방향이 바뀌면 다시 말한다"); q.Step(2); Assert.IsTrue(q.Ask("aimLeft", 4));
        }
        [Test] public void 겨눔을_당해도_열_경보를_잃지_않는다()
        {
            var q = New(0.85f); q.Ask("aimFront", 0); q.Step(0); q.Ask("hot", 0.02f); Assert.IsNull(q.Step(0.1f)); Assert.AreEqual("hot", q.Step(1.1f)?.Id); Assert.IsTrue(q.Ask("overheat", 1.3f), "더 나빠지면 바로 말한다"); Assert.AreEqual("overheat", q.Step(1.3f)?.Id);
        }
        [Test] public void 겹치지_않고_급한_차례로_나온다()
        {
            var q = New(1); foreach (var id in new[] { "armL", "genLow", "legs" }) q.Ask(id, 0); var said = new List<(string id, float at)>(); for (float t = 0; t < 5; t += 0.02f) if (q.Step(t) is CallSpec c) said.Add((c.Id, t));
            CollectionAssert.AreEqual(new[] { "legs", "armL", "genLow" }, said.Select(s => s.id)); for (int i = 1; i < said.Count; i++) Assert.GreaterOrEqual(said[i].at - said[i - 1].at, 0.99f);
        }
    }
}
