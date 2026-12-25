using System.Collections;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>복구 보행기의 둥근 작업등 두 개. 사람에게 인사할 때 한 번 껐다 켠다.</summary>
    public sealed class WorkLamp : MonoBehaviour
    {
        public Light[] Lights; public Renderer[] Lenses; public Material Lit, Dark; public bool On { get; private set; } = true; float[] full;
        public void Set(bool on) { On = on; foreach (var l in Lights) l.enabled = on; foreach (var r in Lenses) r.sharedMaterial = on ? Lit : Dark; }
        /// <summary>가까운 벽이 하얗게 날아가지 않게 줄인다. 1이면 본래 밝기</summary>
        public void Dim(float k) { full ??= System.Array.ConvertAll(Lights, l => l.intensity); for (int i = 0; i < Lights.Length; i++) Lights[i].intensity = full[i] * k; }
        public Coroutine Blink() => StartCoroutine(Go());
        IEnumerator Go() { Set(false); Sound.Ui("ui_move", 0.5f); yield return new WaitForSeconds(0.32f); Set(true); Sound.Ui("ui_move", 0.5f); }
    }
}
