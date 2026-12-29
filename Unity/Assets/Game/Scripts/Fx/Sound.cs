using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>소리 재생. 소리 파일은 Tools/SoundBuilder가 합성한 임시 음이다.</summary>
    public sealed class Sound : MonoBehaviour
    {
        static Sound it;
        static readonly Dictionary<string, float> last = new Dictionary<string, float>();
        readonly List<AudioSource> pool = new List<AudioSource>(); int next;
        AudioSource ui, music, past, ambience, voice, rwr; float duckUntil, duck = 1; float musicTarget, ambienceTarget; string musicName; float level; readonly float[] loud = new float[28]; float lullUntil, fightTo = 1, songTo = 1, fight = 1, song = 1;

        static Sound I
        {
            get
            {
                if (it) return it;
                var go = new GameObject("Sound"); DontDestroyOnLoad(go); it = go.AddComponent<Sound>();
                it.ui = it.Make(false); it.ui.ignoreListenerPause = true; it.music = it.Make(false); it.music.loop = true; it.past = it.Make(false); it.past.loop = true; it.ambience = it.Make(false); it.ambience.loop = true; it.voice = it.Make(false); it.rwr = it.Make(false);
                for (int i = 0; i < 28; i++) it.pool.Add(it.Make(true));
                return it;
            }
        }
        AudioSource Make(bool space)
        {
            var go = new GameObject(space ? "Voice" : "Flat"); go.transform.SetParent(transform); var s = go.AddComponent<AudioSource>(); s.playOnAwake = false;
            if (space) { s.spatialBlend = 0.92f; s.minDistance = 9; s.maxDistance = 260; s.rolloffMode = AudioRolloffMode.Logarithmic; s.dopplerLevel = 0; }
            return s;
        }
        public static void At(string name, Vector3 at, float volume = 1, float pitch = 0)
        {
            var clip = GameAssets.Clip(name); if (!clip) return;
            if (last.TryGetValue(name, out var t) && Time.unscaledTime - t < 0.03f) return;
            last[name] = Time.unscaledTime;
            if (name == "smg_fire") I.Thin(clip, 2); // 연사의 꼬리가 여럿 겹쳐 경보를 덮지 않게, 앞선 것은 빨리 줄인다
            var s = I.pool[I.next = (I.next + 1) % I.pool.Count]; it.fade[it.next] = 0;
            s.transform.position = at; s.clip = clip; it.loud[it.next] = volume * Settings.Effects; s.volume = it.loud[it.next] * it.fight; s.pitch = pitch > 0 ? pitch : Random.Range(0.94f, 1.06f); s.Play();
        }
        readonly float[] fade = new float[28];
        /// <summary>같은 소리 가운데 가장 최근 것 몇 개만 남기고 나머지를 짧게 줄여 끈다</summary>
        void Thin(AudioClip clip, int keep) { for (int i = 0, seen = 0; i < pool.Count; i++) { int k = (next - i + pool.Count * 2) % pool.Count; if (pool[k].isPlaying && pool[k].clip == clip && ++seen > keep && fade[k] <= 0) fade[k] = 1; } }
        /// <summary>지금 울리고 있는 그 소리의 수. 줄어드는 것은 빼고 센다</summary>
        public static int Count(string name) { int n = 0; var c = GameAssets.Clip(name); if (it && c) for (int i = 0; i < it.pool.Count; i++) if (it.pool[i].isPlaying && it.pool[i].clip == c && it.fade[i] <= 0) n++; return n; }
        public static void Ui(string name, float volume = 1) { var c = GameAssets.Clip(name); if (c) I.ui.PlayOneShot(c, volume * Settings.Effects); }
        /// <summary>기체의 경보음. side는 위협이 있는 쪽(-1 왼쪽, 1 오른쪽)</summary>
        public static void Ping(string name, float volume, float side = 0) { var c = GameAssets.Clip(name); if (!c) return; I.rwr.panStereo = side; it.rwr.PlayOneShot(c, volume * Settings.AlarmVolume); }
        /// <summary>기체의 경보 음성. 하던 말은 끊고, 말하는 동안 배경 음악을 낮춘다</summary>
        public static void Speak(string name, float delay, float pitch)
        {
            var c = GameAssets.Clip(name); if (!c) return; var v = I.voice; v.Stop(); v.clip = c; v.pitch = pitch; v.volume = Settings.AlarmVolume; v.PlayDelayed(delay); it.duckUntil = Time.unscaledTime + delay + c.length / pitch;
        }
        /// <summary>꼭 들어야 할 말이나 소리가 나는 동안 싸움 소리와 음악을 멀리 보낸다. 매 프레임 부르고, 부르지 않으면 저절로 돌아온다. 경보음, 무전, 이어지는 소리는 그대로다</summary>
        public static void Lull(float fight, float song) { var s = I; s.fightTo = fight; s.songTo = song; s.lullUntil = Time.unscaledTime + 0.4f; }
        /// <summary>지금 싸움 소리가 얼마나 남아 있는지(0~1). 풀에 없는 이어지는 소리가 함께 낮아질 때 쓴다</summary>
        public static float Fight => it ? it.fight : 1;
        public static void Hush() { if (!it) return; it.voice.Stop(); it.duckUntil = 0; }
        public static AudioSource Loop(string name, Transform parent, float volume, bool flat = false)
        {
            var go = new GameObject("Loop_" + name); go.transform.SetParent(parent, false); var s = go.AddComponent<AudioSource>();
            s.clip = GameAssets.Clip(name); s.loop = true; s.volume = volume * Settings.Effects; s.dopplerLevel = 0;
            if (!flat) { s.spatialBlend = 1; s.minDistance = 6; s.maxDistance = 90; }
            s.Play(); return s;
        }
        public static void Music(string name, float volume)
        {
            var s = I; s.musicTarget = volume;
            if (s.musicName == name) return;
            (s.music, s.past) = (s.past, s.music); s.musicName = name; s.music.clip = name == null ? null : GameAssets.Clip(name); s.music.volume = s.level = 0; if (s.music.clip) s.music.Play(); // 앞 곡은 past에서 줄어들며 끝난다
        }
        public static void Ambience(string name, float volume)
        {
            var s = I; s.ambienceTarget = volume; var c = name == null ? null : GameAssets.Clip(name);
            if (s.ambience.clip == c) return;
            s.ambience.clip = c; if (c) s.ambience.Play();
        }
        void Update()
        {
            duck = Mathf.MoveTowards(duck, Time.unscaledTime < duckUntil ? 0.5f : 1, Time.unscaledDeltaTime * 4); level = Mathf.MoveTowards(level, musicTarget * Settings.Music, Time.unscaledDeltaTime * 0.35f); bool low = Time.unscaledTime < lullUntil; float was = fight; fight = Mathf.MoveTowards(fight, low ? fightTo : 1, Time.unscaledDeltaTime * 0.9f); song = Mathf.MoveTowards(song, low ? songTo : 1, Time.unscaledDeltaTime * 0.7f); for (int i = 0; i < pool.Count; i++) if (fade[i] > 0) { fade[i] -= Time.unscaledDeltaTime / 0.09f; if (fade[i] <= 0) { fade[i] = 0; pool[i].Stop(); } else pool[i].volume = loud[i] * fight * fade[i]; } else if (fight != was && pool[i].isPlaying) pool[i].volume = loud[i] * fight; music.volume = level * duck * song; if (past.isPlaying) { past.volume = Mathf.MoveTowards(past.volume, 0, Time.unscaledDeltaTime * 0.3f); if (past.volume <= 0) past.Stop(); }
            ambience.volume = Mathf.MoveTowards(ambience.volume, ambienceTarget * Settings.Effects, Time.unscaledDeltaTime * 0.6f);
        }
    }
}
