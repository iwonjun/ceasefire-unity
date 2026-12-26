using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Ceasefire
{
    public sealed class CallSpec { public string Id, Say, Text, Tone, Group; public int Rank; public float Cool, Stale, Lead, Rest; public bool Grave => Rank >= 55; /// <summary>음성 파일의 이름. 같은 낱말은 한 파일을 같이 쓴다</summary>
        public string Clip => Say == "" ? null : "vws_" + System.Text.RegularExpressions.Regex.Replace(Say.ToLowerInvariant(), "[^a-z]+", "_").Trim('_'); }

    /// <summary>
    /// 경보의 차례. 한 번에 한 마디만 하고, 훨씬 급한 말은 하던 말을 끊고, 때를 놓친 말은 버린다.
    /// 시간을 밖에서 받아 소리 없이도 시험할 수 있다. 말의 목록은 alarms.json에 있다.
    /// </summary>
    public sealed class Callouts
    {
        public const int Cut = 10; /// <summary>말과 말 사이(초), 같은 묶음의 다른 말(왼쪽 → 오른쪽)을 다시 하기까지(초)</summary>
        public const float Gap = 0.15f, Turn = 1;
        static Dictionary<string, CallSpec> all;
        public static Dictionary<string, CallSpec> All
        {
            get
            {
                if (all != null) return all; all = new Dictionary<string, CallSpec>();
                foreach (var p in ((JObject)JObject.Parse(Resources.Load<TextAsset>("Data/alarms").text)["Calls"]).Properties()) { var v = p.Value; all[p.Name] = new CallSpec { Id = p.Name, Say = (string)v["Say"], Text = (string)v["Text"], Tone = (string)v["Tone"], Group = (string)v["Group"] ?? p.Name, Rank = (int)v["Rank"], Cool = (float)v["Cool"], Stale = (float)v["Stale"], Lead = (float)v["Lead"], Rest = (float)v["Rest"] }; }
                return all;
            }
        }
        readonly Func<CallSpec, bool, float> length; readonly Dictionary<string, float> spoken = new Dictionary<string, float>(); readonly List<(CallSpec call, float born)> waiting = new List<(CallSpec, float)>(); readonly Dictionary<string, (string id, float at)> last = new Dictionary<string, (string, float)>(); float until = -1;
        public CallSpec Now { get; private set; } /// <summary>지금 것을 말로도 하는가. 같은 낱말을 방금 했으면 소리와 글로만 알린다</summary>
        public bool Aloud { get; private set; }

        /// <param name="length">그 말이 끝나기까지 걸리는 시간(초). 둘째 인자는 말로도 하는지</param>
        public Callouts(Func<CallSpec, bool, float> length) { this.length = length; }
        /// <summary>할 말을 맡긴다. 방금 한 말이면 받지 않는다</summary>
        public bool Ask(string id, float t)
        {
            var c = All[id]; if (last.TryGetValue(c.Group, out var was) && t - was.at < (was.id == id ? c.Cool : c.Rank > All[was.id].Rank ? 0 : Turn)) return false; // 더 나빠졌으면 바로 말한다
            waiting.RemoveAll(w => w.call.Group == c.Group); waiting.Add((c, t)); return true;
        }
        /// <summary>지금 시작할 말. 없으면 null</summary>
        public CallSpec Step(float t)
        {
            waiting.RemoveAll(w => t - w.born > w.call.Stale); if (Now != null && t >= until) Now = null; if (waiting.Count == 0) return null;
            var best = waiting[0]; foreach (var w in waiting) if (w.call.Rank > best.call.Rank) best = w;
            if (Now != null ? best.call.Rank < Now.Rank + Cut : t < until + Gap && best.call.Rank < 55) return null; // 급한 말은 숨을 고르지 않는다
            waiting.Remove(best); Now = best.call; Aloud = Now.Clip != null && !(spoken.TryGetValue(Now.Clip, out var said) && t - said < Now.Rest); if (Aloud) spoken[Now.Clip] = t; until = t + length(Now, Aloud); last[Now.Group] = (Now.Id, t); return Now;
        }
        /// <summary>기다리는 동안 사실이 아니게 된 말을 뺀다</summary>
        public void Drop(string id) => waiting.RemoveAll(w => w.call.Id == id);
        public void Clear() { waiting.Clear(); Now = null; until = -1; }
    }
}
