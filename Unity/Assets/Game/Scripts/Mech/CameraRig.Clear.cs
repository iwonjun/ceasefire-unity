using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ceasefire
{
    /// <summary>
    /// 카메라 바로 앞을 막은 기체를 비운다. 벽을 등지고 싸우면 카메라와 내 기체 사이에 다른 적이 서서 그 장갑이 화면을 덮는다.
    /// 그 기체는 그림자만 남기고 잠시 그리지 않는다. 카메라의 방향, 조준, 맞는 판정은 바뀌지 않는다. 내 기체는 렌즈에 닿는 부위만 비운다.
    /// </summary>
    public sealed partial class CameraRig
    {
        const float Other = 1.3f, OtherFinish = 4f, Own = 0.9f, Again = 0.5f; // m. 처형하는 동안은 나도 상대도 맞지 않으므로 더 멀리까지 비운다
        sealed class Part { public Renderer R; public Transform T; public Bounds B; public ShadowCastingMode Was; public bool Off; public float Gap(Vector3 eye) => Vector3.Distance(eye, T.TransformPoint(B.ClosestPoint(T.InverseTransformPoint(eye)))); public void Hide(bool on) { if (on == Off || !R) return; Off = on; if (on) { Was = R.shadowCastingMode; R.shadowCastingMode = ShadowCastingMode.ShadowsOnly; } else R.shadowCastingMode = Was; } }
        sealed class Shape { public bool Part; public readonly List<Part> Parts = new List<Part>(); public bool Off; public float At; }
        readonly Dictionary<Mech, Shape> shapes = new Dictionary<Mech, Shape>(); static readonly List<Mech> gone = new List<Mech>();
        /// <summary>카메라 앞이라 지금 그리지 않는 부위인지</summary>
        public static bool Cleared(Renderer r) => r.shadowCastingMode == ShadowCastingMode.ShadowsOnly;

        Shape Of(Mech m)
        {
            if (shapes.TryGetValue(m, out var s) && Time.time < s.At + 2) return s; if (s != null) foreach (var p in s.Parts) p.Hide(false); bool off = s != null && s.Off; s = shapes[m] = new Shape { At = Time.time, Off = off }; // 무기를 바꾸거나 부위가 떨어지면 목록이 달라진다
            foreach (var f in m.GetComponentsInChildren<MeshFilter>()) { var r = f.GetComponent<MeshRenderer>(); if (r && f.sharedMesh && r.shadowCastingMode != ShadowCastingMode.ShadowsOnly) s.Parts.Add(new Part { R = r, T = f.transform, B = f.sharedMesh.bounds }); } if (off) foreach (var p in s.Parts) p.Hide(true); return s;
        }
        void Unblock()
        {
            var eye = transform.position; bool finish = Finisher.On; foreach (var m in Mech.All)
            {
                if (!m) continue; if (!shapes.ContainsKey(m) && (m.Center - eye).sqrMagnitude > 81) continue; bool mine = m == Target; if ((m.Center - eye).sqrMagnitude > 81) { Show(m); continue; }
                var s = Of(m); if (mine) { bool aim = Sights > 0.05f || veiled != null; foreach (var p in s.Parts) if (p.R && p.T) p.Hide(!aim && p.Gap(eye) < Own + (p.Off ? 0.2f : 0)); continue; }
                bool front = Vector3.Dot(transform.forward, m.Center - eye) > -2.5f; // 등 뒤에 선 기체는 화면에 없다
                if (front && (Finisher.Is(m) || !finish && m.TryGetComponent<EnemyPilot>(out var foe) && foe.Slashing)) // 처형하는 상대와 지금 덤비는 적은 통째로 지우지 않는다. 렌즈에 닿는 부위와 날만 비워 어디 있는지 보이게 한다
                {
                    s.Part = true; s.Off = false; foreach (var p in s.Parts) if (p.R && p.T) p.Hide(p.Gap(eye) < Own + (p.Off ? 0.2f : 0)); continue;
                }
                if (s.Part) { s.Part = false; foreach (var p in s.Parts) p.Hide(s.Off); }
                float least = float.MaxValue; foreach (var p in s.Parts) if (p.R && p.T && p.R.enabled) least = Mathf.Min(least, p.Gap(eye));
                bool off = front && least < (finish ? OtherFinish : Other) + (s.Off ? Again : 0); if (off != s.Off) { s.Off = off; foreach (var p in s.Parts) p.Hide(off); }
            }
            gone.Clear(); foreach (var m in shapes.Keys) if (!m || !Mech.All.Contains(m)) gone.Add(m); foreach (var m in gone) Show(m);
        }
        void Show(Mech m) { if (!shapes.TryGetValue(m, out var s)) return; foreach (var p in s.Parts) p.Hide(false); shapes.Remove(m); }
        void ShowAll() { foreach (var s in shapes.Values) foreach (var p in s.Parts) p.Hide(false); shapes.Clear(); }
    }
}
