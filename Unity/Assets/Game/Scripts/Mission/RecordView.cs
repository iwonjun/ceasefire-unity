using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Ceasefire
{
    /// <summary>B2의 봉인 기록이 일부 열리는 화면. 소리의 간격은 대본 파일의 숫자와 같다.</summary>
    public sealed class RecordView : MonoBehaviour
    {
        const float Locked = 240, Scale = 38, Wide = 1000, First = 1.2f; // 잠긴 앞부분의 너비, 1초의 너비, 전체 너비(화소), 첫 발의 시각
        Canvas canvas; CanvasGroup group; RectTransform head; Text three, two, gap, hint;

        /// <summary>세 발이 울린 시각과, 그 뒤 이 기체가 쏜 시각</summary>
        public static float[] Times()
        {
            var t = new float[3 + Story.Record.Own]; for (int i = 0; i < 3; i++) t[i] = First + i * Story.Record.Gap; for (int i = 0; i < Story.Record.Own; i++) t[3 + i] = t[2] + Story.Record.After + i * 0.7f; return t;
        }
        public static IEnumerator Run() { var v = new GameObject("Record").AddComponent<RecordView>(); v.Build(); yield return v.Play(); Destroy(v.gameObject); }
        /// <summary>눈을 감으면 같은 간격으로 다시 들린다. 화면은 어두운 채로 끝난다</summary>
        public static IEnumerator Echo()
        {
            Sound.Music(null, 0); yield return Game.Shade(1, 0.6f); yield return Wait(1.1f); for (int i = 0; i < 3; i++) { Sound.Ui("shot_far", 0.9f); yield return Wait(Story.Record.Gap); } yield return Wait(0.9f);
        }
        /// <summary>같은 간격의 망치 소리에 깬다</summary>
        public static IEnumerator Hammer() { for (int i = 0; i < 3; i++) { Sound.Ui("hammer", 0.9f); yield return Wait(Story.Record.Gap); } }
        static IEnumerator Wait(float s) { while (s > 0) { s -= Time.unscaledDeltaTime; yield return null; } }

        void Build()
        {
            canvas = Ui.Canvas("RecordCanvas", 25); canvas.transform.SetParent(transform); group = canvas.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0; var c = new Vector2(0.5f, 0.5f); var p = Ui.Panel(canvas.transform, "Panel", c, new Vector2(0, 30), new Vector2(1120, 560), new Color(0.012f, 0.02f, 0.03f, 0.94f)).transform; Ui.Panel(p, "Bar", new Vector2(0, 1), Vector2.zero, new Vector2(1120, 4), Ui.Teal);
            var tl = new Vector2(0, 1); Ui.Label(p, "봉인 기록 · 일부 열림", 34, Ui.Text, tl, new Vector2(60, -36), new Vector2(700, 46), TextAnchor.MiddleLeft, true); Ui.Label(p, "협정 11년 10월  ·  밤 9시 58분  ·  C-7 시계탑 광장", 22, Ui.Dim, tl, new Vector2(60, -84), new Vector2(900, 32), TextAnchor.MiddleLeft);
            var wave = Ui.Box(p, "Wave", tl, new Vector2(60, -140), new Vector2(Wide, 170)); var raw = wave.gameObject.AddComponent<RawImage>(); raw.texture = Wave(); raw.raycastTarget = false;
            Ui.Label(wave, "잠김", 26, Ui.Dim, new Vector2(0, 0.5f), Vector2.zero, new Vector2(Locked, 40), TextAnchor.MiddleCenter, true); head = Ui.Panel(wave, "Head", new Vector2(0, 0.5f), Vector2.zero, new Vector2(2, 186), Ui.Teal).rectTransform;
            gap = Ui.Label(wave, "", 21, Ui.Amber, new Vector2(0, 0), new Vector2(X((Times()[2] + Times()[3]) / 2) - 150, 6), new Vector2(300, 30), TextAnchor.MiddleCenter, true);
            three = Ui.Label(p, "", 25, Ui.Text, tl, new Vector2(60, -346), new Vector2(1000, 40), TextAnchor.MiddleLeft); two = Ui.Label(p, "", 25, Ui.Text, tl, new Vector2(60, -396), new Vector2(1000, 40), TextAnchor.MiddleLeft); hint = Ui.Label(p, "", 20, Ui.Dim, new Vector2(1, 0), new Vector2(-40, 24), new Vector2(600, 30), TextAnchor.MiddleRight);
        }
        static float X(float t) => Locked + t * Scale;
        // 세로줄로 그린 소리의 크기. 잠긴 앞부분은 빗금이다
        static Texture2D Wave()
        {
            int w = (int)Wide, h = 170; var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[w * h]; var times = Times(); var rnd = new System.Random(958); Color32 back = new Color32(16, 26, 34, 255), line = new Color32(28, 40, 50, 255), quiet = new Color32(96, 128, 138, 255), loud = new Color32(255, 190, 84, 255), own = new Color32(115, 236, 212, 255);
            for (int x = 0; x < w; x++)
            {
                float s = (x - Locked) / Scale, a = 0.05f + 0.05f * (float)rnd.NextDouble(); var c = quiet; for (int i = 0; i < times.Length; i++) { float d = s - times[i]; if (d >= 0 && d < 0.9f) { float k = Mathf.Exp(-d * 9) * (i < 3 ? 0.95f : 0.8f); if (k > a) { a = k * (0.75f + 0.25f * (float)rnd.NextDouble()); c = i < 3 ? loud : own; } } }
                for (int y = 0; y < h; y++) { float v = Mathf.Abs(y - h / 2f) / (h / 2f); px[y * w + x] = x < Locked - 6 ? ((x + y) % 18 < 7 ? line : back) : x < Locked ? new Color32(0, 0, 0, 0) : v < a ? c : v < 0.012f ? line : back; }
            }
            t.SetPixels32(px); t.Apply(); return t;
        }
        IEnumerator Play()
        {
            var times = Times(); for (float a = 0; a < 1; a += Time.unscaledDeltaTime * 3) { group.alpha = a; yield return null; } group.alpha = 1; float t = 0, last = times[times.Length - 1] + 0.8f; int n = 0; bool skip = false; string unit = Story.Record.Gap.ToString("0.0");
            while (t < last)
            {
                t += Time.unscaledDeltaTime * (n == 3 && t > times[2] + 1.4f && t < times[3] - 0.8f ? 6 : 1); if (GameInput.Next && n >= 1) { skip = true; t = last; } head.anchoredPosition = new Vector2(X(t), 0); // 아무 소리도 없는 14초는 빨리 감는다
                while (n < times.Length && t >= times[n])
                {
                    if (!skip) Sound.Ui("shot_far", n < 3 ? 0.95f : 0.7f); n++;
                    if (n == 3) three.text = $"<color=#FFBE54>세 발</color>   간격 {unit}초 · {unit}초   쏜 총: 알 수 없음"; if (n == 4) gap.text = $"{Story.Record.After:0}초"; if (n == times.Length) two.text = $"<color=#73ECD4>{Story.Record.After:0}초 뒤 두 발</color>   쏜 총: 이 기체의 라이플";
                }
                yield return null;
            }
            hint.text = $"{GameInput.Key("next")} 다음"; yield return null; while (!GameInput.Next) yield return null; for (float a = 1; a > 0; a -= Time.unscaledDeltaTime * 4) { group.alpha = a; yield return null; }
        }
    }
}
