using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>전투 중 무전. 같은 묶음은 한 번만 나가고, 급한 말은 덜 급한 말을 밀어낸다.</summary>
    public sealed class Radio : MonoBehaviour
    {
        sealed class Entry { public string Id; public List<Line> Lines; public int Priority; public Dictionary<string, string> Fill; public float Born, Stale; public string Step; /* 이어서 말할 줄 */ public int From; }
        readonly List<Entry> queue = new List<Entry>(); readonly HashSet<string> said = new HashSet<string>(); Entry now; int at; float until, gap;
        public Line Current { get; private set; } public string CurrentText { get; private set; } public float Shown { get; private set; }
        public bool Busy => now != null || queue.Count > 0; public readonly List<string> Log = new List<string>();
        public bool Said(string id) => said.Contains(id);
        public void Mute(string id) => said.Add(id); /// <summary>지금 나가는 무전의 묶음 이름</summary>
        public string On => now?.Id; /// <summary>차례를 기다리는 묶음인지</summary>
        public bool Waiting(string id) => queue.Exists(e => e.Id == id);
        /// <summary>싸움 소리를 낮추고 들려줄 말: 10번 도라의 고백, 11번에서 나가는 기록</summary>
        public static bool Heard(string mission, string id, string who) => mission == "10" && id == "dora" || mission == "11" && who == "log";
        /// <summary>지금의 단계. 배우는 미션에서만 쓴다. 단계를 달고 온 안내는 그 단계가 지나면 틀지 않는다</summary>
        public string Step { get; private set; }
        /// <summary>다음 단계로 넘어간다. 아직 나가지 않은 지난 안내는 버리고, 나가던 안내는 잠깐 안에 끊는다. 이미 한 일을 또 시키는 말이 새 목표와 겹치지 않는다. 단계가 없는 대화와 습격 무전은 그대로 둔다</summary>
        public void Next(string step) { Step = step; queue.RemoveAll(Past); if (now != null && Past(now)) until = Mathf.Min(until, Time.time + 0.9f); }
        bool Past(Entry e) => e.Step != null && e.Step != Step;
        public void Forget(params string[] ids) { foreach (var i in ids) said.Remove(i); }

        /// <param name="stale">이 시간(초) 안에 내보내지 못하면 버린다. 순간을 놓친 말은 하지 않는다</param>
        /// <param name="step">이 단계에서만 쓸모 있는 안내. null이면 언제 나가도 되는 말이다</param>
        public bool Say(string id, int priority = 1, float stale = 12, bool again = false, Dictionary<string, string> fill = null, string step = null)
        {
            var lines = Story.Now.Radio(id); if (lines.Count == 0 || !again && !said.Add(id)) return false; // 이 미션에 없는 무전은 조용히 넘어간다
            var e = new Entry { Id = id, Lines = lines, Priority = priority, Fill = fill, Born = Time.time, Stale = stale, Step = step };
            if (now != null && priority > now.Priority) { Keep(); now = null; Current = null; }
            queue.Add(e); queue.Sort((a, b) => a.Priority != b.Priority ? b.Priority.CompareTo(a.Priority) : a.Born.CompareTo(b.Born)); return true;
        }
        /// <summary>긴 이야기는 급한 말에 끊겨도 버리지 않고, 끊긴 줄부터 이어 말한다. 짧은 안내는 그대로 버린다</summary>
        public const int Long = 4;
        void Keep()
        {
            if (now.Lines.Count < Long || now.Step != null) return; int next = Current == null || Time.time > until - 0.8f ? at + 1 : at; if (next >= now.Lines.Count) return; now.From = next; now.Born = Time.time; now.Stale = Mathf.Max(now.Stale, 45); queue.Add(now);
        }
        public void Clear() { queue.Clear(); now = null; Current = null; }
        /// <summary>재밍이 낀 무전. 3월의 회랑에서만 말 뒤에 잡음이 깔린다. 10월(7번)과 스위치를 내린 뒤(13번)에는 없다</summary>
        static bool Jammed => Game.Mission != "07" && Game.Mission != "13"; AudioSource air;
        void Update()
        {
            if (Jammed) { if (!air) { air = Sound.Loop("static_loop", transform, 0, true); air.volume = 0; } air.volume = Mathf.MoveTowards(air.volume, Current != null && Shown > 0 ? 0.16f * Settings.Effects : 0, Time.unscaledDeltaTime * 1.6f); }
            if (now != null && Heard(Game.Mission, now.Id, Current?.Who)) Sound.Lull(0.35f, 0.5f);
            Shown += Time.deltaTime; if (Time.time < until) return;
            if (Current != null) { Current = null; gap = Time.time + 0.18f; }
            if (Time.time < gap) return;
            if (now != null && ++at < now.Lines.Count && !Past(now)) { Show(now.Lines[at]); return; }
            now = null; foreach (var e in queue) if (Time.time - e.Born > e.Stale && e.From == 0) said.Remove(e.Id); queue.RemoveAll(e => Time.time - e.Born > e.Stale); if (queue.Count == 0) return;
            now = queue[0]; queue.RemoveAt(0); at = now.From; Show(now.Lines[at]);
        }
        void Show(Line l)
        {
            string t = l.Text; if (now.Fill != null) foreach (var f in now.Fill) t = t.Replace("{" + f.Key + "}", f.Value);
            Current = l; CurrentText = t; Shown = -l.Wait; until = Time.time + l.Wait + 1.1f + t.Length * 0.072f; if (Broadcast.Voice(l.Who) == null) Sound.Ui("radio", 0.5f); else Broadcast.Say(l.Who, until - Time.time); StillActs.Cue(l.Sound, transform); Log.Add(Story.Now.Who(l.Who).Name + ": " + t);
        }
    }
}
