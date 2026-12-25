using UnityEngine;

namespace Ceasefire
{
    /// <summary>광장에 남은 카야의 옛 보행기. 다섯 달째 무릎을 꿇은 채, 전지가 조금 남아 계기판 하나만 깜빡인다.</summary>
    public sealed class OldWalker : MonoBehaviour
    {
        Light dial;
        void Start()
        {
            GetComponent<MechPose>().Stopped = true; dial = new GameObject("Dial").AddComponent<Light>(); dial.transform.SetParent(transform, false); dial.transform.localPosition = new Vector3(0.35f, 2.3f, 1.5f); dial.type = LightType.Point; dial.color = new Color(1, 0.72f, 0.3f); dial.range = 3.5f;
        }
        void Update() => dial.intensity = Mathf.Repeat(Time.time, 1.9f) < 0.16f ? 9 : 0.6f;
    }
}
