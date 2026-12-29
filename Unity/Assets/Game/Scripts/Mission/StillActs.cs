using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Ceasefire
{
    /// <summary>
    /// 장소 그림이나 장면 위에서 말 없이 벌어지는 일. 대본의 do가 여기 있는 이름이면 글로 읽어 주지 않고 화면이 움직인다.
    /// hold는 그 화면을 wait초 동안 그냥 보여 준다. act에 소리 이름을 적으면 함께 들린다(bell*3은 세 번, static~은 이어지는 소리).
    /// 다음 단추로 앞당길 수 있고, 넘기기 단추를 길게 누르면 나머지 장면도 넘어간다
    /// </summary>
    public static class StillActs
    {
        public static IEnumerator Of(Line l, DialogueView v)
        {
            opened = Time.unscaledTime; switch (l.Do)
            {
                case "hold": return Hold(l, v);
                case "door": return Door(v);
                case "windows": return Windows(v);
                case "mother": return Mother(v);
                case "last": return Last(v);
                case "front": return Front(v);
                case "papers": return Papers(v);
                case "sign": return Sign(v);
                case "depot": return Depot(v);
                case "dome": return Dome(v);
                case "shutter": return Shutter(v);
                case "press": return Press(v);
                case "eyes": return Eyes(v, l.Act);
                case "sentry": return Sentry(v);
                case "own": return Own(v);
                case "call": return Call(v);
                case "rest": return Rest(v);
                case "twice": return Twice(v);
                case "pa": return Pa(v, l.Act);
                default: return null; // 정비고와 싸움터의 연출은 그쪽이 맡는다
            }
        }
        // ---- 때
        static float opened; static bool Tap => GameInput.Next && Time.unscaledTime - opened > 0.35f;
        /// <summary>기다린다. 다음 단추를 누르면 그만 기다린다</summary>
        public static IEnumerator Wait(float s) { while (s > 0 && !Tap) { s -= Time.unscaledDeltaTime; yield return null; } }
        static IEnumerator Hold(Line l, DialogueView v)
        {
            opened = Time.unscaledTime; string name = l.Act; int times = 1; AudioSource loop = null; if (name != null && name.EndsWith("~")) loop = Sound.Loop(name.TrimEnd('~'), v.transform, 0.5f, true); else if (name != null && name.Contains("*")) { times = int.Parse(name.Split('*')[1]); name = name.Split('*')[0]; }
            if (loop == null && name != null) { float gap = Mathf.Max(0.3f, l.Wait * 0.8f / times); for (int i = 0; i < times; i++) { Sound.Ui(name, 0.7f); yield return Wait(times == 1 ? 0 : gap); if (Tap) yield break; } yield return Wait(l.Wait - (times == 1 ? 0 : gap * times)); yield break; }
            yield return Wait(l.Wait); if (loop) { for (float full = loop.volume, t = 1; t > 0; t -= Time.unscaledDeltaTime * 3) { loop.volume = full * t; yield return null; } Object.Destroy(loop.gameObject); }
        }
        /// <summary>대본의 sound. "plug", "plug@0.4", "static_loop~@0.3". 이어지는 소리는 돌려주고, 부른 쪽이 그 줄이 끝날 때 멈춘다</summary>
        public static AudioSource Cue(string sound, Transform host)
        {
            if (string.IsNullOrEmpty(sound)) return null; var part = sound.Split('@'); float loud = part.Length > 1 ? float.Parse(part[1], System.Globalization.CultureInfo.InvariantCulture) : 0.6f; string name = part[0].TrimEnd('~'); if (part[0].EndsWith("~")) return Sound.Loop(name, host, loud, true); Sound.Ui(name, loud); return null;
        }
        /// <summary>확성기. on은 하르벤, both는 두 나라가 함께 켜진다. off는 멀어지고, cut은 전기가 끊긴다. 대화가 끝날 때까지 뒤에 깔린다</summary>
        public static IEnumerator Pa(DialogueView v, string how)
        {
            opened = Time.unscaledTime + 0.5f; if (how == "off") { if (v.Air) v.Air.Set(0, 0.45f); yield break; } if (how == "cut") { if (v.Air) v.Air.Cut(); yield return Wait(1.1f); yield break; }
            if (v.Air) Object.Destroy(v.Air.gameObject); v.Air = Broadcast.Flat(v.transform, how == "both"); if (how == "both") { v.Air.Set(1, 0.6f); yield return Wait(3); yield break; } Sound.Ui("pa_on", 0.5f); yield return Wait(1.15f); v.Air.Set(1, 1.6f); yield return Wait(1.6f);
        }
        // ---- 12번. 정전
        // P-6 사택의 켜진 창문들(그림 안의 자리). 마지막이 세 번째 줄, 왼쪽에서 둘째. Tools/StillBuilder의 windows가 적어 준다
        static readonly Vector4[] Lit = { new Vector4(1, 0.56f, 0.014f, 0.06f), new Vector4(0.631f, 0.672f, 0.033f, 0.053f), new Vector4(0.787f, 0.542f, 0.034f, 0.054f), new Vector4(0.704f, 0.803f, 0.024f, 0.039f), new Vector4(0.779f, 0.790f, 0.033f, 0.051f), new Vector4(0.098f, 0.560f, 0.026f, 0.038f), new Vector4(0.319f, 0.807f, 0.035f, 0.053f), new Vector4(0.475f, 0.677f, 0.033f, 0.054f), new Vector4(0.710f, 0.555f, 0.025f, 0.041f), new Vector4(0.395f, 0.561f, 0.026f, 0.042f), new Vector4(0.025f, 0.287f, 0.020f, 0.031f), new Vector4(0.638f, 0.278f, 0.035f, 0.058f), new Vector4(0.232f, 0.564f, 0.027f, 0.042f), new Vector4(0.474f, 0.416f, 0.034f, 0.056f), new Vector4(0.717f, 0.290f, 0.026f, 0.043f), new Vector4(0.858f, 0.382f, 0.018f, 0.030f), new Vector4(0.222f, 0.290f, 0.028f, 0.045f), new Vector4(0.398f, 0.814f, 0.025f, 0.040f), new Vector4(0.307f, 0.278f, 0.037f, 0.059f), new Vector4(0.797f, 0.278f, 0.035f, 0.057f), new Vector4(0.555f, 0.426f, 0.025f, 0.043f), new Vector4(0.103f, 0.650f, 0.026f, 0.038f), new Vector4(0.554f, 0.685f, 0.025f, 0.040f), new Vector4(0.854f, 0.475f, 0.018f, 0.029f), new Vector4(0.313f, 0.551f, 0.036f, 0.056f) };
        /// <summary>문이 열리고 어두운 제어실에 계기판이 드러난다</summary>
        static IEnumerator Door(DialogueView v)
        {
            opened = Time.unscaledTime; Sound.Ui("cable", 0.5f); yield return Wait(0.5f); Sound.Ui("plug", 0.6f); v.Picture("control_dark"); yield return Wait(1.3f); v.Ready("control"); Sound.Ui("relay", 0.4f); yield return v.Turn(-1, 1.1f); yield return v.Lean(new Vector2(0.53f, 0.3f), 0.42f, 2.8f); yield return Wait(0.6f);
        }
        /// <summary>강가 사택의 창문이 하나씩 어두워진다. 하나만 남는다</summary>
        static IEnumerator Windows(DialogueView v)
        {
            opened = Time.unscaledTime; v.Picture("w_all"); v.Ready("w_dark", Lit); yield return Wait(1.4f); int n = Lit.Length - 1; bool fast = false;
            for (int i = 0; i < n; i++) { fast |= Tap; float k = i / (n - 1f); Sound.Ui("relay", fast ? 0.05f : Mathf.Lerp(0.26f, 0.1f, k)); if (fast) { v.Set(i, 1); yield return null; continue; } yield return v.Turn(i, 0.09f); yield return Wait(Mathf.Lerp(0.5f, 0.1f, Mathf.Sin(k * Mathf.PI)) + (i % 3 == 0 ? 0.08f : 0)); }
            opened = Time.unscaledTime; yield return Wait(1.2f);
        }
        static void Alone(DialogueView v) { v.Picture("w_all"); v.Ready("w_dark", Lit); for (int i = 0; i < Lit.Length - 1; i++) v.Set(i, 1); }
        /// <summary>아직 켜져 있는 창문 하나로 다가간다</summary>
        static IEnumerator Mother(DialogueView v) { opened = Time.unscaledTime; Alone(v); var at = Lit[Lit.Length - 1]; yield return v.Lean(new Vector2(at.x, at.y), 0.6f, 4.2f); yield return Wait(0.8f); }
        /// <summary>감시단의 손전등이 어두워진 사택을 집집마다 돈다. 문을 두드리면 안에서 난로 불빛이 잠깐 비친다. 끝까지 갔다가 돌아오며 한 번 더 본다</summary>
        static IEnumerator Twice(DialogueView v)
        {
            opened = Time.unscaledTime + 0.8f; /* 앞 대사를 넘기던 손에 지나가지 않게 한다 */ Alone(v); int n = Lit.Length - 1; var row = new int[n]; for (int i = 0; i < n; i++) row[i] = i; System.Array.Sort(row, (a, b) => Lit[a].x.CompareTo(Lit[b].x)); var warm = new float[n]; yield return Wait(0.8f);
            for (int pass = 0; pass < 2; pass++)
            {
                float time = pass == 0 ? 4.6f : 3.6f, last = -9; int at = 0;
                for (float t = 0; t < 1.25f; t += Time.unscaledDeltaTime / time)
                {
                    if (Tap) { Alone(v); yield break; } float x = pass == 0 ? t : 1 - t; while (at < n && (pass == 0 ? Lit[row[at]].x < x : Lit[row[n - 1 - at]].x > x)) { warm[row[pass == 0 ? at : n - 1 - at]] = 1; at++; if (Time.unscaledTime - last > 0.42f) { last = Time.unscaledTime; Sound.Ui("knock", pass == 0 ? 0.32f : 0.22f); } }
                    for (int i = 0; i < n; i++) { warm[i] = Mathf.MoveTowards(warm[i], 0, Time.unscaledDeltaTime / 1.1f); v.Set(i, 1 - 0.62f * Mathf.SmoothStep(0, 1, warm[i])); } yield return null;
                }
                yield return Wait(0.35f);
            }
            Alone(v); yield return Wait(0.7f);
        }
        /// <summary>강 건너의 불빛, 마지막 창문, 가로등이 차례로 꺼진다</summary>
        static IEnumerator Last(DialogueView v)
        {
            opened = Time.unscaledTime; v.Picture("p6_night"); float[] gaps = { 1.02f, 0.851f, 0.738f, 0.621f, 0.497f, 0.36f, 0.23f, -0.02f }; int n = gaps.Length - 1; var strips = new Vector4[n + 1]; for (int i = 0; i < n; i++) strips[i] = new Vector4((gaps[i] + gaps[i + 1]) / 2, 0.24f, (gaps[i] - gaps[i + 1]) / 2, 0.26f); strips[n] = new Vector4(0.5f, 0.78f, 0.6f, 0.28f); v.Ready("p6_off", strips); /* 건물 사이의 틈에서 나눈다. 마지막은 탑과 김 */ yield return Wait(1.1f); for (int i = 0; i < n; i++) { Sound.Ui("relay", 0.4f - i * 0.045f); yield return v.Turn(i, 0.16f); yield return Wait(0.32f + i * 0.07f); } yield return v.Turn(n, 1.8f);
            yield return Wait(1); Alone(v); yield return Wait(2.2f); Sound.Ui("relay", 0.22f); yield return v.Turn(Lit.Length - 1, 0.14f); yield return Wait(1.5f); v.Picture("w_dark"); v.Ready("w_off"); Sound.Ui("relay", 0.12f); yield return v.Turn(-1, 0.3f); opened = Time.unscaledTime; yield return Wait(3);
        }
        /// <summary>회랑의 전선. 스물네 기의 머리에서 불이 한꺼번에 나가고, 겨누던 총이 내려간다. 재밍의 잡음도 그때 끊긴다</summary>
        static IEnumerator Front(DialogueView v)
        {
            opened = Time.unscaledTime; var air = Sound.Loop("static_loop", v.transform, 0.5f, true); v.Reel("front", 0, 8); yield return Wait(2.4f); Object.Destroy(air.gameObject); Sound.Ui("relay", 0.6f); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.08f) { v.Reel("front", t, 8); yield return null; }
            v.Reel("front", 1, 8); yield return Wait(1.5f); var servo = Sound.Loop("servo_loop", v.transform, 0.3f, true); servo.pitch = 0.6f; float full = servo.volume; for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 3.4f) { v.Reel("front", 1 + 7 * Mathf.SmoothStep(0, 1, t), 8); servo.volume = full * Mathf.Sin(t * Mathf.PI); yield return null; } v.Reel("front", 8, 8); Object.Destroy(servo.gameObject); Sound.Ui("land", 0.25f); opened = Time.unscaledTime; yield return Wait(1.3f);
        }
        // ---- 그 밖의 미션
        /// <summary>1번. 책상 위의 서류 두 장. 배치 명령서의 이름과 아래의 인사말, 조사 요청서, 붉은 도장을 차례로 본다</summary>
        static IEnumerator Papers(DialogueView v)
        {
            opened = Time.unscaledTime; yield return Wait(0.9f); yield return v.Lean(new Vector2(0.28f, 0.72f), 0.58f, 1.1f); yield return Wait(1.5f); opened = Time.unscaledTime; yield return v.Lean(new Vector2(0.28f, 0.34f), 0.58f, 1.1f); yield return Wait(2.4f); opened = Time.unscaledTime; yield return v.Lean(new Vector2(0.71f, 0.7f), 0.58f, 1.3f); yield return Wait(3); opened = Time.unscaledTime; yield return v.Lean(new Vector2(0.68f, 0.3f), 0.72f, 0.8f); yield return Wait(1.6f);
        }
        /// <summary>1번. 도장에서 눈을 떼어 배치 명령서의 서명을 본다</summary>
        static IEnumerator Sign(DialogueView v) { opened = Time.unscaledTime; yield return v.Lean(new Vector2(0.38f, 0.16f), 0.72f, 1.3f); yield return Wait(0.7f); }
        /// <summary>2번. 천장에 매단 작업등이 차례로 켜진다</summary>
        static IEnumerator Depot(DialogueView v)
        {
            opened = Time.unscaledTime; var gen = Sound.Loop("generator_loop", v.transform, 0.35f, true); v.Reel("m02_depot", 0, 3); yield return Wait(1.6f); for (int i = 1; i <= 3; i++) { Sound.Ui("relay", 0.55f); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.12f) { v.Reel("m02_depot", i - 1 + t, 3); yield return null; } v.Reel("m02_depot", i, 3); yield return Wait(0.75f); } yield return Wait(0.6f); Object.Destroy(gen.gameObject);
        }
        /// <summary>2번. 뚜껑이 열린 상자에서 둥근 덮개가 굴러 나와, 기울어진 채 돌다가 엎어진다</summary>
        static IEnumerator Dome(DialogueView v)
        {
            opened = Time.unscaledTime; Sound.Ui("fall", 0.35f); v.Reel("dome", 0, 39); yield return Wait(0.5f); int beat = 0; for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 2.3f) { v.Reel("dome", 39 * t, 39); if (t > 0.5f + beat * (0.12f - beat * 0.008f)) Sound.Ui("ram_hit", 0.16f - 0.02f * beat++); yield return null; } v.Reel("dome", 39, 39); Sound.Ui("ram_hit", 0.2f); yield return Wait(1.8f);
        }
        /// <summary>7번. 니나가 들뜬 테이프의 끝을 눌러 붙인다. 앞에서 본 그림과 자리가 같다</summary>
        static IEnumerator Press(DialogueView v) { opened = Time.unscaledTime; v.Picture("tape_up"); v.Ready("tape_down"); yield return Wait(1); Sound.Ui("cable", 0.16f); yield return v.Turn(-1, 0.45f); yield return Wait(1.3f); }
        /// <summary>7번. 서류를 보던 사람이 눈을 든다. 상반신 그림을 크게 잡고 옷깃에서 눈으로 올라간다</summary>
        static IEnumerator Eyes(DialogueView v, string who)
        {
            opened = Time.unscaledTime; const float head = 700; var c = Ui.Canvas("EyesCanvas", 12); c.transform.SetParent(v.transform); v.Over = c.gameObject; var g = c.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0; Ui.Image(Ui.Fill(Ui.Box(c.transform, "Dark", Vector2.zero, Vector2.zero, Vector2.zero)), new Color(0.012f, 0.018f, 0.028f, 0.94f));
            var strip = Ui.Box(c.transform, "Strip", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 400)); strip.gameObject.AddComponent<RectMask2D>(); var box = Ui.Box(strip, "Face", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one); if (!Portraits.Show(box.gameObject.AddComponent<RawImage>(), who, "calm", head)) { Object.Destroy(c.gameObject); yield break; } void Put(float k) => box.anchoredPosition = new Vector2(0, Mathf.Lerp(head * 1.02f, head * 0.64f, Mathf.SmoothStep(0, 1, k)));
            Put(0); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.4f) { g.alpha = t; yield return null; } g.alpha = 1; yield return Wait(0.6f); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.9f) { Put(t); yield return null; } Put(1); opened = Time.unscaledTime; yield return Wait(2.1f); for (float t = 1; t > 0; t -= Time.unscaledDeltaTime / 0.4f) { g.alpha = t; yield return null; } Object.Destroy(c.gameObject);
        }
        /// <summary>9번. 파수 시험 보고를 읽어 내려간다. 90초, 세 번 가운데 세 번, 수동으로 잠글 것</summary>
        static IEnumerator Sentry(DialogueView v)
        {
            opened = Time.unscaledTime; Sound.Ui("ui_move", 0.3f); yield return Wait(0.8f); yield return v.Lean(new Vector2(0.52f, 0.7f), 0.5f, 1.1f); yield return Wait(1.3f); opened = Time.unscaledTime; yield return v.Lean(new Vector2(0.52f, 0.56f), 0.5f, 0.8f); yield return Wait(1.4f); opened = Time.unscaledTime; yield return v.Lean(new Vector2(0.44f, 0.4f), 0.62f, 0.9f); yield return Wait(2);
        }
        /// <summary>9번. 맨 아래의 서명으로 내려간다</summary>
        static IEnumerator Own(DialogueView v) { opened = Time.unscaledTime; yield return v.Lean(new Vector2(0.6f, 0.14f), 0.72f, 1.5f); yield return Wait(2); }
        /// <summary>11번. 초소를 불러 본다. 잡음뿐이고 답이 없다</summary>
        static IEnumerator Call(DialogueView v)
        {
            opened = Time.unscaledTime; Sound.Ui("radio", 0.7f); yield return Wait(0.35f); var air = Sound.Loop("static_loop", v.transform, 0.5f, true); float full = air.volume; yield return Wait(1.5f); Sound.Ui("radio", 0.7f); yield return Wait(1.9f); for (float t = 1; t > 0; t -= Time.unscaledDeltaTime * 5) { air.volume = full * t; yield return null; } Object.Destroy(air.gameObject); opened = Time.unscaledTime; yield return Wait(1.6f);
        }
        /// <summary>13번. 마지막 그림에 머문다. 3초 뒤에 작은 글자가 뜨고, 누르고 있던 단추를 놓은 다음에 새로 눌러야 넘어간다</summary>
        static IEnumerator Rest(DialogueView v)
        {
            for (float t = 0; t < 3; t += Time.unscaledDeltaTime) yield return null; while (GameInput.Grip) yield return null; var c = Ui.Canvas("RestCanvas", 26); c.transform.SetParent(v.transform); v.Over = c.gameObject; var word = Ui.Label(c.transform, $"{GameInput.Key("next")} 계속", 22, default, new Vector2(1, 0), new Vector2(-54, 34), new Vector2(500, 32), TextAnchor.MiddleRight);
            for (float t = 0; !GameInput.Next && !(GameInput.Bot && t > 1); t += Time.unscaledDeltaTime) { word.color = Ui.Alpha(Ui.Dim, Mathf.Clamp01(t * 1.5f) * 0.85f); yield return null; } Object.Destroy(c.gameObject);
        }
        /// <summary>10번. 셔터가 아래에서부터 올라간다</summary>
        static IEnumerator Shutter(DialogueView v)
        {
            opened = Time.unscaledTime; const int n = 24; var rows = new Vector4[n]; for (int i = 0; i < n; i++) rows[i] = new Vector4(0.67f, 0.2f + (i + 0.5f) * 0.8f / n, 0.36f, 0.4f / n); v.Picture("m10_shutter"); v.Ready("m10_open", rows); Sound.Ui("plug", 0.8f); yield return Wait(0.6f); var motor = Sound.Loop("servo_loop", v.transform, 0.7f, true); motor.pitch = 0.5f; for (int i = 0; i < n; i++) yield return v.Turn(i, 0.15f); Object.Destroy(motor.gameObject); Sound.Ui("land", 0.6f); yield return v.Turn(-1, 0.3f); opened = Time.unscaledTime; yield return Wait(1);
        }
    }
}
