using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>맞은 부위가 한순간 하얗게 번쩍인다</summary>
    public sealed class HitFlash : MonoBehaviour
    {
        static Material white; Mech mech; readonly Dictionary<Zone, List<Renderer>> by = new Dictionary<Zone, List<Renderer>>(); readonly List<(Renderer r, Material[] was)> lit = new List<(Renderer, Material[])>(); float until;

        public static void On(Mech m, Zone zone, float scale = 1)
        {
            if (!m || !Application.isPlaying) return; var f = m.GetComponent<HitFlash>(); if (!f) { f = m.gameObject.AddComponent<HitFlash>(); f.mech = m; f.Sort(); } f.Light(zone, Balance.Of("Feel.Flash") * scale);
        }
        public static void Clear(Component on) { var f = on.GetComponentInParent<HitFlash>(); if (f) f.Back(); }
        void Sort()
        {
            var limbs = new Dictionary<Transform, Zone>(); void Add(string n, Zone z) { var j = mech.Rig[n]; if (j) limbs[j] = z; } Add("ArmL", Zone.ArmL); Add("ArmR", Zone.ArmR); Add("Head", Zone.Head); Add("HipL", Zone.Legs); Add("HipR", Zone.Legs);
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true)) { var z = Zone.Core; for (var t = r.transform; t && t != transform; t = t.parent) if (limbs.TryGetValue(t, out var is_)) { z = is_; break; } if (!by.TryGetValue(z, out var list)) by[z] = list = new List<Renderer>(); list.Add(r); }
        }
        void Light(Zone zone, float time)
        {
            Back(); if (!white) { white = new Material(Resources.Load<Shader>("Fx/HitFlash")) { name = "HitFlash" }; white.SetColor("_BaseColor", new Color(1.15f, 0.95f, 0.75f)); }
            if (!by.TryGetValue(zone, out var list)) return; foreach (var r in list) { if (!r || !r.enabled || r.name.StartsWith("Saber")) continue; var was = r.sharedMaterials; lit.Add((r, was)); var now = new Material[was.Length]; for (int i = 0; i < now.Length; i++) now[i] = white; r.sharedMaterials = now; } until = Time.unscaledTime + time; enabled = true;
        }
        void Back() { foreach (var (r, was) in lit) if (r) r.sharedMaterials = was; lit.Clear(); }
        void Update() { if (lit.Count > 0 && Time.unscaledTime >= until) Back(); if (lit.Count == 0) enabled = false; }
        void OnDisable() => Back();
    }
}
