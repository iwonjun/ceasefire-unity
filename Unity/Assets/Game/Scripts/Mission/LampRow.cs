using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>차례로 켜지고 꺼지는 등. 10월의 밤의 가로등, 파수의 전력 복구, 정전, 결말의 골목이 같이 쓴다.</summary>
    public sealed class LampRow : MonoBehaviour
    {
        [Serializable] public struct Lamp { public string Group; public int Order; public Light Light; public GameObject Glow; }
        public Lamp[] Lamps;
        public static LampRow I { get; private set; }
        void Awake() => I = this;
        void OnDestroy() { if (I == this) I = null; }
        static void Set(in Lamp l, bool on) { if (l.Light) l.Light.enabled = on; if (l.Glow) l.Glow.SetActive(on); }
        public int Steps(string group) { int n = -1; foreach (var l in Lamps) if (l.Group == group) n = Mathf.Max(n, l.Order); return n + 1; }
        public void All(string group, bool on) { foreach (var l in Lamps) if (l.Group == group) Set(l, on); }
        public void Step(string group, int order, bool on) { foreach (var l in Lamps) if (l.Group == group && l.Order == order) Set(l, on); }
        /// <summary>한 칸씩 켜거나 끈다. 결말처럼 손으로 하나씩 켤 때는 Step을 쓴다.</summary>
        public Coroutine Run(string group, bool on, float gap, Action<int> each = null) => StartCoroutine(Go(group, on, gap, each));
        IEnumerator Go(string group, bool on, float gap, Action<int> each) { int n = Steps(group); for (int i = 0; i < n; i++) { if (!Array.Exists(Lamps, l => l.Group == group && l.Order == i)) continue; Step(group, i, on); each?.Invoke(i); yield return new WaitForSeconds(gap); } }
    }
}
