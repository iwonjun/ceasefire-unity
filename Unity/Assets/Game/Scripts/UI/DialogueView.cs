using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ceasefire
{
    /// <summary>정비고와 야외의 대화 화면. 아래에 말과 이름, 옆에 말하는 사람의 상반신을 보여 준다.</summary>
    public sealed class DialogueView : MonoBehaviour
    {
        Canvas canvas; CanvasGroup group; Text body, plate, act, hint; Image plateBar, shade, front, back; RawImage bust; RectTransform bustBox, box; string bustOf, cam; float skipHold; Image skipFill; GameObject skipBox;
        public Action<string> OnCamera; public Action<Line> OnLine; public Func<string, IEnumerator> OnAction; public bool Skipped { get; private set; } public string OnScreen; // 장면 속 화면에 이미 나오는 사람은 상반신을 겹쳐 그리지 않는다
        public static int LinesShown; /// <summary>대화나 기록 재생이 화면을 차지하고 있다</summary>
        public static bool Playing { get; private set; }
        void OnDestroy() => Playing = false; static readonly Vector2 Stand = new Vector2(-655, 850); // 정수리의 자리

        public static DialogueView Create()
        {
            var v = new GameObject("Dialogue").AddComponent<DialogueView>(); v.Build(); return v;
        }
        void Build()
        {
            canvas = Ui.Canvas("DialogueCanvas", 20); canvas.transform.SetParent(transform); group = canvas.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0;
            shade = Ui.Panel(canvas.transform, "Shade", new Vector2(0.5f, 0), Vector2.zero, new Vector2(4000, 620), new Color(0.01f, 0.016f, 0.026f, 0.96f), Ui.Fade);
            bustBox = Ui.Box(canvas.transform, "Bust", new Vector2(0.5f, 0), Stand, new Vector2(620, 775)); bust = bustBox.gameObject.AddComponent<RawImage>(); bust.raycastTarget = false; bust.enabled = false; front = Ui.Panel(canvas.transform, "Front", new Vector2(0.5f, 0), Vector2.zero, new Vector2(4000, 470), new Color(0.01f, 0.016f, 0.026f, 0.95f), Ui.Fade); // 그림 위로 글자가 읽히게 아래를 덮는다
            back = Ui.Panel(canvas.transform, "Back", new Vector2(0.5f, 0), new Vector2(250, 4), new Vector2(1420, 380), new Color(0.01f, 0.016f, 0.026f, 0.9f), Soft()); // 머리카락이나 옷자락 위에서도 글자가 읽히게 뒤를 어둡게 받친다
            box = Ui.Box(canvas.transform, "Words", new Vector2(0.5f, 0), new Vector2(262, 62), new Vector2(1040, 220));
            plateBar = Ui.Panel(box, "PlateBar", new Vector2(0, 1), new Vector2(0, 52), new Vector2(6, 34), Ui.Teal); plate = Ui.Label(box, "", 30, Ui.Text, new Vector2(0, 1), new Vector2(20, 56), new Vector2(800, 44), TextAnchor.MiddleLeft, true); act = Ui.Label(box, "", 23, Ui.Dim, new Vector2(0, 1), new Vector2(0, 4), new Vector2(1040, 34), TextAnchor.UpperLeft);
            body = Ui.Label(box, "", 33, Ui.Text, new Vector2(0, 1), new Vector2(0, -34), new Vector2(1040, 170)); hint = Ui.Label(canvas.transform, "", 20, Ui.Dim, new Vector2(1, 0), new Vector2(-54, 28), new Vector2(700, 30), TextAnchor.MiddleRight);
            skipBox = Ui.Panel(canvas.transform, "Skip", new Vector2(1, 1), new Vector2(-54, -40), new Vector2(250, 8), new Color(1, 1, 1, 0.15f)).gameObject; skipFill = Ui.Bar(skipBox.transform, Vector2.zero, Vector2.zero, new Vector2(250, 8), Ui.Amber); skipBox.SetActive(false);
        }
        public IEnumerator Play(List<Line> lines)
        {
            Skipped = false; Playing = true; yield return FadeTo(1, 0.35f);
            foreach (var l in lines)
            {
                if (l.Cam != null) Aim(l.Cam); if (l.Place != null && !Skipped) StartCoroutine(Where(l.Place));
                if (l.Do != null) { if (!Skipped) { yield return FadeTo(0, 0.2f); yield return OnAction?.Invoke(l.Do); yield return FadeTo(1, 0.2f); } continue; }
                if (Skipped && l.Pick == "ride") Skipped = false; // 넘기더라도 탈 기체는 고르게 한다
                if (Skipped) continue;
                yield return Show(l); if (l.Options == null || Skipped) continue;
                yield return Choose(l); foreach (var t in l.Options[Picked].Then) { if (t.Cam != null) Aim(t.Cam); if (!Skipped) yield return Show(t); }
            }
            yield return FadeTo(0, 0.35f); Playing = false;
        }
        // ---- 이 자리에 없는 곳의 이야기는 그 장소의 그림 한 장 위에서 한다. 대본의 cam이 "still:이름"이면 Resources/Stills의 그림이다
        Canvas far; RawImage photo; string photoOf; float photoAt; Text where;
        void Aim(string id) { cam = id; if (id.StartsWith("still:")) { if (!Skipped) Photo(id.Substring(6)); } else { Photo(null); OnCamera?.Invoke(id); } }
        void Photo(string name)
        {
            if (photoOf == name) return; photoOf = name; if (name == null) { if (far) far.gameObject.SetActive(false); return; } var t = Resources.Load<Texture2D>("Stills/" + name); if (!t) { Debug.LogError("장소 그림이 없다: " + name); return; }
            if (!far) { far = Ui.Canvas("StillCanvas", 10); far.transform.SetParent(transform); photo = Ui.Fill(Ui.Box(far.transform, "Photo", Vector2.zero, Vector2.zero, Vector2.zero)).gameObject.AddComponent<RawImage>(); photo.raycastTarget = false; } far.gameObject.SetActive(true); photo.texture = t; photoAt = Time.unscaledTime; fresh = StartCoroutine(Fresh());
        }
        /// <summary>연출이 직접 그림을 바꾼다. 천천히 다가가던 자리는 이어 간다</summary>
        public void Picture(string name) { float since = photoAt; bool cut = photoOf != null; Photo(name); if (cut) { StopAllFresh(); photoAt = since; } }
        /// <summary>깔아 둔 그림을 걷는다</summary>
        public void Clear() => Photo(null);
        void StopAllFresh() { if (fresh != null) StopCoroutine(fresh); photo.color = Color.white; } Coroutine fresh;
        IEnumerator Fresh() { for (float t = 0; t < 1; t += Time.unscaledDeltaTime * 1.8f) { photo.color = Color.Lerp(Color.black, Color.white, t); yield return null; } photo.color = Color.white; }
        /// <summary>천천히 다가간다. 멈춘 그림처럼 보이지 않게 한다</summary>
        void LateUpdate() { if (photoOf == null || !photo) return; float k = 0.02f + 0.045f * (1 - Mathf.Exp(-(Time.unscaledTime - photoAt) * 0.03f)); photo.uvRect = new Rect(k, k * 0.8f, 1 - 2 * k, 1 - 2 * k); }
        IEnumerator Where(string text)
        {
            if (!where) { var c = Ui.Canvas("PlaceCanvas", 24); c.transform.SetParent(transform); where = Ui.Label(c.transform, "", 28, Ui.Text, new Vector2(0, 1), new Vector2(64, -58), new Vector2(1200, 44), TextAnchor.MiddleLeft, true); } where.text = text; string mine = text;
            for (float t = 0; t < 5.5f; t += Time.unscaledDeltaTime) { if (where.text != mine) yield break; where.color = Ui.Alpha(Ui.Text, Mathf.Clamp01(Mathf.Min(t * 2, (5.5f - t) * 1.5f))); yield return null; } where.text = "";
        }
        /// <summary>마지막에 고른 번호</summary>
        public int Picked { get; private set; } public Action<string, string> OnPick; public static int BotPick;
        /// <summary>고르기. 줄거리는 같고 다음 한두 줄만 달라진다. 가리키는 동안 그 답의 카메라를 보여 준다</summary>
        IEnumerator Choose(Line l)
        {
            var c = Ui.Canvas("ChoiceCanvas", 25, true); c.transform.SetParent(transform); int done = -1, seen = -1; var list = new List<Button>(); float top = 70 + (l.Options.Count - 1) * 36;
            for (int i = 0; i < l.Options.Count; i++) { int k = i; list.Add(Ui.Button(c.transform, l.Options[i].Label, new Vector2(0.5f, 0.5f), new Vector2(430, top - i * 72), new Vector2(820, 60), () => done = k, 27)); }
            for (int i = 0; i < list.Count; i++) { var n = list[i].navigation; n.mode = Navigation.Mode.Explicit; n.selectOnUp = list[(i + list.Count - 1) % list.Count]; n.selectOnDown = list[(i + 1) % list.Count]; list[i].navigation = n; }
            hint.text = "위아래로 고르고 눌러서 정한다"; Game.Mouse(true); yield return null; UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null); list[0].Select();
            while (done < 0)
            {
                var on = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject; int at = list.FindIndex(b => b.gameObject == on); if (at < 0) { list[Mathf.Max(0, seen)].Select(); at = Mathf.Max(0, seen); }
                if (at != seen) { seen = at; if (l.Options[at].Cam != null) Aim(l.Options[at].Cam); } if (GameInput.Bot && GameInput.Next) done = Mathf.Min(l.Pick == "ride" ? BotPick : 0, list.Count - 1); yield return null;
            }
            Picked = done; Game.Mouse(false); Destroy(c.gameObject); OnPick?.Invoke(l.Pick, l.Options[done].Id); yield return null;
        }
        /// <summary>장면 연출 중에 같은 자리에 한 줄만 띄운다. 그림 없이 이름과 말, 누를 단추만 보인다</summary>
        public void Prompt(string who, string text, string key)
        {
            var w = Story.Now.Who(who); Shade(0.62f, 0.55f); bust.enabled = false; bustOf = null; group.alpha = text == "" ? 0 : 1; plateBar.gameObject.SetActive(w != null); act.text = ""; if (w != null) { plate.text = w.Full.Split('·')[0].Trim(); plateBar.color = w.Color; }
            body.text = text; body.color = Ui.Text; body.fontStyle = FontStyle.Normal; body.fontSize = Mathf.RoundToInt(33 * Settings.SubtitleScale); body.rectTransform.anchoredPosition = new Vector2(0, -8); hint.text = key;
        }
        // 연출 중에는 화면이 더 보이게 그늘을 낮춘다
        void Shade(float tall, float dark) { shade.rectTransform.localScale = new Vector3(1, tall, 1); front.rectTransform.localScale = new Vector3(1, tall, 1); var c = front.color; c.a = 0.95f * dark; front.color = c; c = back.color; c.a = 0.9f * Mathf.Max(dark, 0.78f); back.color = c; }
        // 가운데가 짙고 가장자리로 갈수록 스러지는 바탕
        static Sprite Soft()
        {
            const int w = 128, h = 48; var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float a = Mathf.SmoothStep(0, 1, x / 16f) * Mathf.SmoothStep(0, 1, (w - 1 - x) / 40f) * Mathf.SmoothStep(0, 1, (h - 1 - y) / 16f); px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255)); }
            t.SetPixels32(px); t.Apply(); return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }
        IEnumerator Show(Line l)
        {
            Shade(1, 1); LinesShown++; OnLine?.Invoke(l); var who = Story.Now.Who(l.Who); float size = Settings.SubtitleScale; body.fontSize = Mathf.RoundToInt(33 * size);
            plateBar.gameObject.SetActive(who != null); var name = who == null ? null : (who.Full + "·").Split('·'); plate.text = who == null ? "" : $"{name[0].Trim()}  <size=23><color=#D3DBE3>{name[1].Trim()}</color></size>"; if (who != null) plateBar.color = who.Color; act.text = l.Act == null ? "" : $"({l.Act})";
            body.color = who == null ? new Color(0.82f, 0.86f, 0.9f) : Ui.Text; body.fontStyle = who == null ? FontStyle.Italic : FontStyle.Normal; body.rectTransform.anchoredPosition = new Vector2(0, l.Act == null ? -8 : -40);
            string face = who == null || who.Id == OnScreen && cam == "terminal" ? null : who.Id; if (Portraits.Show(bust, face, l.Mood, 236) && bustOf != face) StartCoroutine(Slide()); bustOf = face;
            hint.text = $"{GameInput.Key("next")} 다음    {GameInput.Key("skip")} 길게 눌러 장면 넘기기";
            yield return null; float shown = 0, voice = 0; string t = l.Text;
            while (shown < t.Length)
            {
                shown += Time.unscaledDeltaTime * 42; int n = Mathf.Min(t.Length, (int)shown); body.text = t.Substring(0, n) + $"<color=#00000000>{t.Substring(n)}</color>"; voice -= Time.unscaledDeltaTime; if (voice <= 0) { voice = 0.07f; Sound.Ui("text", 0.35f); }
                if (GameInput.Next) { shown = t.Length; body.text = t; yield return null; break; }
                if (Skip()) yield break; yield return null;
            }
            body.text = t; if (l.Options != null) { yield return null; yield break; } while (!GameInput.Next) { if (Skip()) yield break; yield return null; }
            Sound.Ui("ui_move", 0.7f); yield return null;
        }
        bool Skip()
        {
            skipHold = GameInput.FastForward ? skipHold + Time.unscaledDeltaTime : 0; skipBox.SetActive(skipHold > 0.1f); skipFill.fillAmount = skipHold / 1.1f; if (skipHold < 1.1f) return false; Skipped = true; skipBox.SetActive(false); skipHold = 0; return true;
        }
        IEnumerator Slide() { for (float t = 0; t < 1; t += Time.unscaledDeltaTime * 5) { float k = 1 - (1 - t) * (1 - t); bustBox.anchoredPosition = Stand - new Vector2(34 * (1 - k), 0); bust.color = new Color(1, 1, 1, k); yield return null; } bustBox.anchoredPosition = Stand; bust.color = Color.white; }
        IEnumerator FadeTo(float a, float time) { float from = group.alpha; for (float t = 0; t < 1; t += Time.unscaledDeltaTime / time) { group.alpha = Mathf.Lerp(from, a, t); yield return null; } group.alpha = a; }
    }
}
