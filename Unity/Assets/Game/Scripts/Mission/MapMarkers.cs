using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>생성기가 정한 자리(출발점, 적이 오는 곳 등)를 장면에 담아 둔다.</summary>
    public sealed class MapMarkers : MonoBehaviour
    {
        [Serializable] public struct Spot { public string Name; public Vector3 At; public float Yaw; public Quaternion Look => Quaternion.Euler(0, Yaw, 0); }
        public Spot[] Spots;
        public static MapMarkers I { get; private set; }
        void Awake() => I = this;
        void OnDestroy() { if (I == this) I = null; }
        public Spot One(string name) { foreach (var s in Spots) if (s.Name == name) return s; throw new Exception("자리가 없다: " + name); }
        public List<Spot> All(string name) { var r = new List<Spot>(); foreach (var s in Spots) if (s.Name == name) r.Add(s); return r; }
    }
}
