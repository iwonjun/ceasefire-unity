using UnityEngine;

namespace Ceasefire
{
    /// <summary>묵직하게 맞은 순간 세상을 아주 잠깐 붙잡는다. 일시 정지나 느린 화면과 겹치면 아무것도 하지 않는다.</summary>
    public sealed class HitStop : MonoBehaviour
    {
        const float Slow = 0.06f; static HitStop it; float until, next, before = 1, slow = 1, slowUntil, set = -1; bool on, running;

        static HitStop Ready()
        {
            if (!Application.isPlaying) return null; if (!it) { it = new GameObject("HitStop").AddComponent<HitStop>(); DontDestroyOnLoad(it.gameObject); }
            if (it.running) return it; if (Time.timeScale < 0.9f) return null; it.before = Time.timeScale; it.running = true; it.set = Time.timeScale; it.on = false; it.slowUntil = 0; return it; // 멈춤 메뉴나 패배 장면이 시간을 쥐고 있으면 손대지 않는다
        }
        /// <summary>거의 멈춘다. 부딪힌 순간의 무게를 만든다</summary>
        public static void Do(float seconds)
        {
            float now = Time.unscaledTime; if (seconds <= 0 || it && !it.on && now < it.next && seconds < 0.07f) return; var h = Ready(); if (!h) return; // 잇달아 맞을 때 계속 끊기지 않게 한다
            h.until = Mathf.Max(h.on ? h.until : 0, now + seconds); h.on = true; h.Apply(now);
        }
        /// <summary>천천히 흐르다가 제 속도로 돌아온다</summary>
        public static void Drag(float scale, float seconds) { var h = Ready(); if (!h) return; float now = Time.unscaledTime; h.slow = now < h.slowUntil ? Mathf.Min(h.slow, scale) : scale; h.slowUntil = Mathf.Max(h.slowUntil, now + seconds); h.Apply(now); }
        void Apply(float now)
        {
            float to = on ? Slow : now < slowUntil ? Mathf.Lerp(before, slow * before, (slowUntil - now) / 0.16f) : before; Time.timeScale = set = to;
        }
        void Update()
        {
            if (!running) return; if (!Mathf.Approximately(Time.timeScale, set)) { running = on = false; slowUntil = 0; return; } // 다른 곳에서 시간을 바꿨으면 손대지 않는다
            float now = Time.unscaledTime; if (on && now >= until) { on = false; next = now + 0.2f; } Apply(now); if (!on && now >= slowUntil) running = false;
        }
    }
}
