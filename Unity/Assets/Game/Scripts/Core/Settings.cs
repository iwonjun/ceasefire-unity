using System;
using System.IO;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>설정과 자동 저장. 사용자 폴더의 JSON 파일 두 개를 쓴다.</summary>
    public static class Settings
    {
        [Serializable] class Data
        {
            public int difficulty = 1, subtitle = 1, quality = 1, alarm = 2; public float shake = 1, assist = 0.5f, mouse = 1, pad = 1, music = 0.7f, effects = 0.9f; public bool invertY, fullscreen = true; public string enemyColor = "red";
        }
        /// <summary>generator, cleared, bestTime은 5번의 값이다. 이름을 바꾸면 예전 저장을 읽지 못한다</summary>
        [Serializable] public class Progress
        {
            public string mission = ""; public string checkpoint = ""; public float generator = 1; public bool cleared; public float bestTime; public float bus = 1, bus2 = 1; public bool cleared6; public float bestTime6; public bool cleared7; public float bestTime7; public bool cleared8; public float bestTime8; /// <summary>8번에서 고른 기체</summary>
            public string ride = "B2";
            public bool Cleared(string number) => number == "08" ? cleared8 : number == "07" ? cleared7 : number == "06" ? cleared6 : cleared;
            public float Best(string number) => number == "08" ? bestTime8 : number == "07" ? bestTime7 : number == "06" ? bestTime6 : bestTime;
            public void Finish(string number, float time)
            {
                if (!Cleared(number) || time < Best(number)) { if (number == "08") bestTime8 = time; else if (number == "07") bestTime7 = time; else if (number == "06") bestTime6 = time; else bestTime = time; }
                if (number == "08") cleared8 = true; else if (number == "07") cleared7 = true; else if (number == "06") cleared6 = true; else cleared = true; mission = number; checkpoint = "";
            }
        }
        static Data d; static Progress p; public static bool Volatile; // 자동 시험 때는 파일에 쓰지 않는다
        static string FileOf(string n) => Path.Combine(Application.persistentDataPath, n);
        static T Load<T>(string name) where T : new()
        {
            try { if (!Volatile && File.Exists(FileOf(name))) return JsonUtility.FromJson<T>(File.ReadAllText(FileOf(name))) ?? new T(); }
            catch (Exception e) { Debug.LogWarning("저장 파일을 읽지 못해 새로 시작한다: " + e.Message); }
            return new T();
        }
        static void Write(string name, object o) { if (Volatile) return; try { File.WriteAllText(FileOf(name), JsonUtility.ToJson(o, true)); } catch (Exception e) { Debug.LogWarning("저장 실패: " + e.Message); } }
        static Data D => d ??= Load<Data>("settings.json");
        public static Progress Save => p ??= Load<Progress>("save.json");
        public static void SaveProgress() => Write("save.json", Save);
        public static void Apply() { Write("settings.json", D); if (!Volatile) Screen.fullScreenMode = D.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed; QualitySettings.vSyncCount = 1; }

        public static DifficultySpec Difficulty => Balance.Difficulties[Mathf.Clamp(D.difficulty, 0, Balance.Difficulties.Count - 1)];
        public static int DifficultyIndex { get => D.difficulty; set => D.difficulty = value; }
        public static int Subtitle { get => D.subtitle; set => D.subtitle = value; }     // 0 작게, 1 보통, 2 크게
        public static float SubtitleScale => D.subtitle == 0 ? 0.85f : D.subtitle == 2 ? 1.3f : 1f;
        public static float Shake { get => D.shake; set => D.shake = value; }
        public static float Assist { get => D.assist; set => D.assist = value; }
        public static float Mouse { get => D.mouse; set => D.mouse = value; }
        public static float Pad { get => D.pad; set => D.pad = value; }
        public static float Music { get => D.music; set => D.music = value; }
        public static float Effects { get => D.effects; set => D.effects = value; }
        /// <summary>기체 경보. 0 끔, 1 소리만, 2 소리와 음성</summary>
        public static int Alarm { get => D.alarm; set => D.alarm = value; }
        public static bool InvertY { get => D.invertY; set => D.invertY = value; }
        public static bool Fullscreen { get => D.fullscreen; set => D.fullscreen = value; }
        public static bool BlueEnemies { get => D.enemyColor == "blue"; set => D.enemyColor = value ? "blue" : "red"; }
        public static Color Enemy => BlueEnemies ? new Color(0.35f, 0.75f, 1f) : new Color(1f, 0.33f, 0.27f);
    }
}
