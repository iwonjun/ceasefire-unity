using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>설정과 자동 저장. 사용자 폴더의 JSON 파일 두 개를 쓴다.</summary>
    public static class Settings
    {
        [Serializable] class Data
        {
            public int difficulty = 1, subtitle = 1, quality = 1, alarm = 2; public float bright = 1, shake = 1, assist = 0.5f, mouse = 1, pad = 1, music = 0.7f, effects = 0.9f, alarmVolume = 0.9f; public bool invertY, fullscreen = true, blur = true; public string enemyColor = "red";
        }
        /// <summary>generator, cleared, bestTime은 5번의 값이다. 이름을 바꾸면 예전 저장을 읽지 못한다</summary>
        [Serializable] public class Progress
        {
            public string mission = ""; public string checkpoint = ""; public float generator = 1; public bool cleared; public float bestTime; public float bus = 1, bus2 = 1; public bool cleared6; public float bestTime6; public bool cleared7; public float bestTime7; public bool cleared8; public float bestTime8; /// <summary>8번에서 고른 기체</summary>
            public string ride = "B2"; /// <summary>B2의 오른손 무장. beam은 빔 라이플, smg는 기관단총</summary>
            public string gun = "beam";
            /// <summary>미션마다 가장 빠른 기록. 있으면 끝낸 것이다. 05~08의 옛 저장은 위의 값으로 읽는다</summary>
            [Serializable] public class Clear { public string number; public float time; }
            public List<Clear> clears = new List<Clear>(); /// <summary>고르기에서 고른 답. "08.manner=joke" 꼴이다</summary>
            public List<string> picks = new List<string>();
            /// <summary>들은 정비고 이야기와, 그것으로 열린 도색과 부대 마크 가운데 고른 것. 비어 있으면 원래 모습이다</summary>
            public List<string> heard = new List<string>(); public string paintB1 = "", paintB2 = "", mark = "";
            Clear Of(string number) => clears.Find(c => c.number == number);
            public bool Cleared(string number) => Of(number) != null || (number == "08" ? cleared8 : number == "07" ? cleared7 : number == "06" ? cleared6 : number == "05" && cleared);
            public float Best(string number) => Of(number)?.time ?? (number == "08" ? bestTime8 : number == "07" ? bestTime7 : number == "06" ? bestTime6 : number == "05" ? bestTime : 0);
            public void Finish(string number, float time)
            {
                if (Cleared(number)) time = Mathf.Min(time, Best(number)); var c = Of(number); if (c == null) clears.Add(c = new Clear { number = number }); c.time = time; mission = number; checkpoint = "";
            }
            /// <summary>그 미션에서 고른 답. 고른 적이 없으면 null</summary>
            public string Pick(string number, string what) { string key = $"{number}.{what}="; var p = picks.Find(x => x.StartsWith(key, StringComparison.Ordinal)); return p?.Substring(key.Length); }
            public void Choose(string number, string what, string id) { string key = $"{number}.{what}="; picks.RemoveAll(x => x.StartsWith(key, StringComparison.Ordinal)); picks.Add(key + id); if (what == "ride") ride = id; }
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
        /// <summary>화면 밝기. 1이 기본이다</summary>
        public static float Bright { get => D.bright; set => D.bright = value; }
        public static float Shake { get => D.shake; set => D.shake = value; }
        public static float Assist { get => D.assist; set => D.assist = value; }
        public static float Mouse { get => D.mouse; set => D.mouse = value; }
        public static float Pad { get => D.pad; set => D.pad = value; }
        public static float Music { get => D.music; set => D.music = value; }
        public static float Effects { get => D.effects; set => D.effects = value; }
        /// <summary>기체 경보. 0 끔, 1 소리만, 2 소리와 음성</summary>
        public static int Alarm { get => D.alarm; set => D.alarm = value; }
        /// <summary>경보음과 경보 음성의 크기. 효과음과 따로 맞춘다</summary>
        public static float AlarmVolume { get => D.alarmVolume; set => D.alarmVolume = value; }
        public static bool InvertY { get => D.invertY; set => D.invertY = value; }
        /// <summary>빠르게 움직이는 배경이 번져 보이는 효과</summary>
        public static bool Blur { get => D.blur; set => D.blur = value; }
        public static bool Fullscreen { get => D.fullscreen; set => D.fullscreen = value; }
        public static bool BlueEnemies { get => D.enemyColor == "blue"; set => D.enemyColor = value ? "blue" : "red"; }
        public static Color Enemy => BlueEnemies ? new Color(0.35f, 0.75f, 1f) : new Color(1f, 0.33f, 0.27f);
    }
}
