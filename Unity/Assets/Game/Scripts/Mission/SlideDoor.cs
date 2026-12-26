using System.Collections;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>양쪽으로 밀려 열리는 큰 문. 닫혀 있는 동안은 카야만 막고, 길찾기 바닥은 문이 없는 것으로 본다.</summary>
    public sealed class SlideDoor : MonoBehaviour
    {
        public Transform[] Leaves; /// <summary>한 짝이 옆으로 가는 거리(m)</summary>
        public float Slide = 6; public Collider Block; public Light Inside; Vector3[] shut; public float Opened { get; private set; }
        void Awake() { shut = new Vector3[Leaves.Length]; for (int i = 0; i < Leaves.Length; i++) shut[i] = Leaves[i].localPosition; }
        /// <summary>첫 짝은 왼쪽, 다음 짝은 오른쪽으로 연다. 0은 닫힘, 1은 열림</summary>
        public void Set(float t)
        {
            Opened = t; for (int i = 0; i < Leaves.Length; i++) Leaves[i].localPosition = shut[i] + Vector3.right * ((i % 2 == 0 ? -1 : 1) * Slide * t); if (Block) Block.enabled = t < 0.5f;
        }
        public IEnumerator Open(float time)
        {
            var hum = Sound.Loop("hum_loop", transform, 0.5f, false); for (float t = Opened * time; t < time; t += Time.deltaTime) { float k = t / time; Set(k * k * (3 - 2 * k)); if (Random.value < Time.deltaTime * 3) CameraRig.Shake(transform.position, 0.05f, 60); yield return null; } Set(1); if (hum) Destroy(hum.gameObject); Sound.At("mech_stop", transform.position, 0.6f);
        }
    }
}
