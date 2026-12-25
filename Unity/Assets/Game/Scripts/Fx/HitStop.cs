using UnityEngine;

namespace Ceasefire
{
    /// <summary>묵직하게 맞은 순간 세상을 아주 잠깐 붙잡는다. 일시 정지나 느린 화면과 겹치면 아무것도 하지 않는다.</summary>
    public sealed class HitStop : MonoBehaviour
    {
        const float Slow = 0.06f; static HitStop it; float until, next, before = 1; bool on;

        public static void Do(float seconds)
        {
            if (seconds <= 0 || !Application.isPlaying) return; if (!it) { it = new GameObject("HitStop").AddComponent<HitStop>(); DontDestroyOnLoad(it.gameObject); }
            float now = Time.unscaledTime; if (it.on) { it.until = Mathf.Max(it.until, now + seconds); return; }
            if (Time.timeScale < 0.9f || now < it.next && seconds < 0.09f) return; // 잇달아 맞을 때 계속 끊기지 않게 한다
            it.before = Time.timeScale; it.on = true; it.until = now + seconds; Time.timeScale = Slow;
        }
        void Update()
        {
            if (!on) return; if (!Mathf.Approximately(Time.timeScale, Slow)) { on = false; return; } // 다른 곳에서 시간을 바꿨으면 손대지 않는다
            if (Time.unscaledTime < until) return; on = false; next = Time.unscaledTime + 0.25f; Time.timeScale = before;
        }
    }
}
