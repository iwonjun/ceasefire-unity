using System.Collections;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>길목에 선 파수. 불이 돌아오면 둥근 머리의 육각판이 하나씩 밝아지고, 몸을 돌려 보행기를 겨눈다.</summary>
    public sealed class PasuWatch : MonoBehaviour
    {
        public Renderer[] Plates; public Material Lit, Dark; public Light Glow; MechPose pose; Quaternion turn; public bool Online { get; private set; } /// <summary>기체로 움직이는 파수. 몸은 기체가 돌린다</summary>
        [System.NonSerialized] public bool Driven; float Power = 2.5f;
        public Vector3 Dome => Glow.transform.position;
        void Start() { pose = GetComponent<MechPose>(); turn = transform.rotation; if (!Online) foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false; }
        void Update() { if (!Driven) transform.rotation = Quaternion.RotateTowards(transform.rotation, turn, 46 * Time.deltaTime); }
        public IEnumerator Wake(float gap)
        {
            Online = true; Glow.enabled = true; for (int i = 0; i < Plates.Length; i++) { Plates[i].enabled = true; Plates[i].sharedMaterial = Lit; Glow.intensity = Power * (i + 1) / Plates.Length; if (i % 3 == 0) Sound.Ui("signal", 0.16f); yield return new WaitForSeconds(gap); }
        }
        /// <summary>표적 쪽으로 몸을 돌리고 총을 든다</summary>
        public void Aim(Vector3 at) { var d = at - transform.position; d.y = 0; turn = Quaternion.LookRotation(d); pose.Aiming = true; pose.AimPitch = 0; }
        /// <summary>켜진 판의 색을 바꾼다. 쏘는 동안은 붉고, 아군을 알아보면 희다</summary>
        public void Tint(Material m, Color c) { Lit = m; Glow.color = c; Power = c.g < 0.5f ? 0.8f : 2.5f; Glow.intensity = Power; if (Online) foreach (var p in Plates) p.sharedMaterial = m; }
        public void Sleep() { Online = false; Glow.enabled = false; Show(Dark); }
        /// <summary>판을 한꺼번에 바꾼다. 꺼진 판은 숨겨서 모델의 흰 장갑이 보인다</summary>
        public void Show(Material m) { foreach (var p in Plates) { p.sharedMaterial = m; p.enabled = m != Dark; } }
    }
}
