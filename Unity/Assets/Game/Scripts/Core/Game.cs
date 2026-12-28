using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ceasefire
{
    /// <summary>장면 사이의 흐름: 제목 → 정비고 → 전투 → 정비고 → 다음 미션 예고</summary>
    public sealed class Game : MonoBehaviour
    {
        public enum HangarPart { Title, Briefing, After }
        public static HangarPart Part = HangarPart.Title;
        public static string Mission = "01"; // 지금 미션의 번호. MissionSpec과 Story가 이 값을 따른다
        public static string Checkpoint = ""; // 전투를 시작할 곳
        public struct Report { public float Time, HP; public int MaxHeat, Overheats, Hot, Shots, Legs, Tries, Weak, Reloads; public bool B1, Live, Thrown; public (string Name, string Value)[] Guarded; }
        public static Report Last; public static int Tries;
        static Game it; Image shade; Text label; bool busy;

        static Game I
        {
            get
            {
                if (it) return it; var go = new GameObject("Game"); DontDestroyOnLoad(go); it = go.AddComponent<Game>(); var c = Ui.Canvas("Curtain", 100); c.transform.SetParent(go.transform);
                it.shade = Ui.Image(Ui.Fill(Ui.Box(c.transform, "Shade", Vector2.zero, Vector2.zero, Vector2.zero)), new Color(0.008f, 0.012f, 0.02f, 0)); it.label = Ui.Label(c.transform, "", 30, Ui.Dim, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 300), TextAnchor.MiddleCenter); return it;
            }
        }
        public static bool Busy => it && it.busy;
        public static void Open(string scene, string text = "") { if (!I.busy) it.StartCoroutine(it.Change(scene, text)); }
        public static void Hangar(HangarPart part, string text = "") { Part = part; Open("Hangar", text); }
        /// <param name="checkpoint">비어 있으면 미션의 처음부터</param>
        public static void Battle(string checkpoint, string text = "") { var m = MissionSpec.Now; Checkpoint = checkpoint == "" ? m.Start : checkpoint; Open(m.Scene, text); }
        IEnumerator Change(string scene, string text)
        {
            busy = true; yield return FadeTo(1, 0.6f); label.text = text; float until = Time.unscaledTime + (text == "" ? 0 : 1.8f); Time.timeScale = 1; var load = SceneManager.LoadSceneAsync(scene); while (!load.isDone) yield return null;
            while (Time.unscaledTime < until) yield return null; label.text = ""; busy = false; yield return FadeTo(0, 0.9f);
        }
        /// <summary>화면을 어둡게(1) 또는 밝게(0)</summary>
        public static IEnumerator Shade(float to, float time) => I.FadeTo(to, time);
        IEnumerator FadeTo(float to, float time) { float from = shade.color.a; for (float t = 0; t < 1; t += Time.unscaledDeltaTime / time) { shade.color = Ui.Alpha(shade.color, Mathf.Lerp(from, to, t)); yield return null; } shade.color = Ui.Alpha(shade.color, to); }
        public static void Mouse(bool free) { Cursor.lockState = free || GameInput.Bot ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = free || GameInput.Bot; }
        public static void Quit() { Application.Quit(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { AutoPlay.Begin(); Settings.Apply(); }
    }
}
