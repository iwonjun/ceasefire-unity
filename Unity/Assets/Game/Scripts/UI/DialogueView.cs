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
        void OnDestroy() => Playing = Acting = OnStill = false; static readonly Vector2 Stand = new Vector2(-655, 850); // 정수리의 자리

        public static DialogueView Create()
        {
            var v = new GameObject("Dialogue").AddComponent<DialogueView>(); v.Build(); return v;
        }
        void Build()
        {
            canvas = Ui.Canvas("DialogueCanvas", 20); canvas.transform.SetParent(transform); group = canvas.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0;
            shade = Ui.Panel(canvas.transform, "Shade", new Vector2(0.5f, 0), Vector2.zero, new Vector2(4000, 500), new Color(0.01f, 0.016f, 0.026f, 0.84f), Ui.Fade); // 뒤의 장면이 보이도록 낮고 옅게 깐다
            bustBox = Ui.Box(canvas.transform, "Bust", new Vector2(0.5f, 0), Stand, new Vector2(620, 775)); bust = bustBox.gameObject.AddComponent<RawImage>(); bust.raycastTarget = false; bust.enabled = false; front = Ui.Panel(canvas.transform, "Front", new Vector2(0.5f, 0), Vector2.zero, new Vector2(4000, 370), new Color(0.01f, 0.016f, 0.026f, 0.8f), Ui.Fade); // 그림 위로 글자가 읽히게 아래를 덮는다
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
                if (!l.Fits) continue; if (l.Cam != null) Aim(l.Cam); if (l.Place != null && !Skipped) StartCoroutine(Where(l.Place));
                if (l.Do != null) { Hush(); if (!Skipped) { Doing = l; yield return FadeTo(0, 0.2f); for (float w = 0; Game.Busy && w < 4; w += Time.unscaledDeltaTime) yield return null; /* 화면이 밝아진 뒤에 움직인다 */ Acting = true; var act_ = StillActs.Of(l, this); yield return act_ != null ? Perform(act_) : OnAction?.Invoke(l.Do); Acting = false; body.text = plate.text = act.text = hint.text = ""; plateBar.gameObject.SetActive(false); bust.enabled = false; bustOf = null; yield return FadeTo(1, 0.2f); } continue; }
                if (Skipped && l.Pick == "ride") Skipped = false; // 넘기더라도 탈 기체는 고르게 한다
                if (Skipped) continue;
                yield return Show(l); if (l.Options == null || Skipped) continue;
                yield return Choose(l); foreach (var t in l.Options[Picked].Then) { if (t.Cam != null) Aim(t.Cam); if (!Skipped) yield return Show(t); }
            }
            Hush(); if (Air) { Destroy(Air.gameObject); Air = null; } yield return FadeTo(0, 0.35f); Playing = false;
        }
        AudioSource cue; /// <summary>대화 뒤에 깔리는 확성기 방송. 대화가 끝나면 함께 걷는다</summary>
        public Broadcast Air;
        void Hush() { if (cue) Destroy(cue.gameObject); cue = null; }
        /// <summary>그림의 연출을 돌린다. 도는 동안에도 장면을 넘길 수 있다</summary>
        IEnumerator Perform(IEnumerator e) { var s = new Stack<IEnumerator>(); s.Push(e); while (s.Count > 0) { if (Skip()) { foreach (var a in GetComponentsInChildren<AudioSource>()) Destroy(a.gameObject); if (Over) Destroy(Over); yield break; } var top = s.Peek(); if (!top.MoveNext()) { s.Pop(); continue; } if (top.Current is IEnumerator inner) { s.Push(inner); continue; } yield return top.Current; } }
        /// <summary>연출이 그림 위에 따로 얹은 것. 장면을 넘기면 함께 걷는다</summary>
        public GameObject Over;
        /// <summary>지금 하는 연출의 대본 줄. 글이 함께 적혀 있으면 연출이 때를 맞춰 띄운다</summary>
        public Line Doing { get; private set; } /// <summary>말 없이 화면이 움직이는 중이다. 자동 시험이 촘촘히 찍는다</summary>
        public static bool Acting; /// <summary>지금 장소 그림이 깔려 있다</summary>
        public static bool OnStill { get; private set; }
        // ---- 이 자리에 없는 곳의 이야기는 그 장소의 그림 한 장 위에서 한다. 대본의 cam이 "still:이름"이면 Resources/Stills의 그림이다
        Canvas far; RawImage photo; string photoOf; float photoAt; Text where;
        void Aim(string id) { cam = id; if (id.StartsWith("still:")) { if (!Skipped) Photo(id.Substring(6)); } else { Photo(null); OnCamera?.Invoke(id); } }
        void Photo(string name)
        {
            if (photoOf == name) return; string before = photoOf; photoOf = name; OnStill = name != null; bool mixed = photo && mix && photo.material == mix; if (mixed) { if (!past) past = new Material(mix); past.CopyPropertiesFromMaterial(mix); } Settle(); if (name == null) { if (far) far.gameObject.SetActive(false); Bright.Cut(); return; } var t = Resources.Load<Texture2D>("Stills/" + name); if (!t) { Debug.LogError("장소 그림이 없다: " + name); return; }
            if (!far) { far = Ui.Canvas("StillCanvas", 10); far.transform.SetParent(transform); under = Ui.Fill(Ui.Box(far.transform, "Under", Vector2.zero, Vector2.zero, Vector2.zero)).gameObject.AddComponent<RawImage>(); under.raycastTarget = false; photo = Ui.Fill(Ui.Box(far.transform, "Photo", Vector2.zero, Vector2.zero, Vector2.zero)).gameObject.AddComponent<RawImage>(); photo.raycastTarget = false; } far.gameObject.SetActive(true); under.enabled = before != null; if (before != null) { under.texture = photo.texture; under.uvRect = photo.uvRect; under.material = mixed ? past : null; } /* 바뀐 자리는 바뀐 채로 넘어간다 */ photo.texture = t; photoAt = Time.unscaledTime; near = 0; StopAllFresh(); fresh = StartCoroutine(Fresh());
        }
        /// <summary>연출이 직접 그림을 바꾼다. 천천히 다가가던 자리는 이어 간다</summary>
        public void Picture(string name) { float since = photoAt; bool cut = photoOf != null; Photo(name); if (cut) { StopAllFresh(); photoAt = since; } }
        /// <summary>깔아 둔 그림을 걷는다</summary>
        public void Clear() => Photo(null);
        void StopAllFresh() { if (fresh != null) StopCoroutine(fresh); photo.color = Color.white; } Coroutine fresh; RawImage under; Material past;
        /// <summary>앞 그림이나 장면 위로 겹치며 들어온다. 까만 화면을 거치지 않는다</summary>
        IEnumerator Fresh() { for (float t = 0; t < 1; t += Time.unscaledDeltaTime * 2.2f) { photo.color = new Color(1, 1, 1, t); yield return null; } photo.color = Color.white; under.enabled = false; }
        // ---- 움직이는 그림. 같은 자리에서 만든 다른 그림으로 부분마다 바꾼다
        Material mix; readonly Vector4[] spots = new Vector4[32]; readonly float[] level = new float[32]; static readonly Vector2 Middle = new Vector2(0.5f, 0.5f); float near; Vector2 toward = Middle;
        void Settle() { if (photo) photo.material = null; toward = Middle; near = 0; }
        /// <summary>깔린 그림의 정한 자리들을 next 그림으로 바꿀 준비를 한다. 자리는 그림 안의 가운데와 반 크기(0~1, 왼쪽 아래가 0)</summary>
        public void Ready(string next, params Vector4[] at)
        {
            var t = Resources.Load<Texture2D>("Stills/" + next); if (!t) { Debug.LogError("장소 그림이 없다: " + next); return; } if (!mix) mix = new Material(Resources.Load<Shader>("Fx/StillMix")); for (int i = 0; i < 32; i++) { spots[i] = i < at.Length ? at[i] : Vector4.zero; level[i] = 0; }
            mix.SetTexture("_Next", t); mix.SetFloat("_All", 0); mix.SetInt("_Count", Mathf.Min(32, at.Length)); mix.SetVectorArray("_Spots", spots); mix.SetFloatArray("_Level", level); photo.material = mix;
        }
        /// <summary>자리 하나를 바꾼다. -1이면 그림 전체</summary>
        public IEnumerator Turn(int i, float time) { for (float t = 0; t < 1; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, time)) { Put(i, t); yield return null; } Put(i, 1); }
        /// <summary>자리 하나를 바로 바꾼다</summary>
        public void Set(int i, float k) => Put(i, k);
        // ---- 이어 찍은 그림. 이름_0, 이름_1 … 이고 마지막 장은 번호 없는 이름일 수도 있다
        string reelOf; readonly Dictionary<string, Texture2D> frames = new Dictionary<string, Texture2D>();
        Texture2D Frame(string name, int i, int last) { string k = name + "_" + i; if (frames.TryGetValue(k, out var t)) return t; t = Resources.Load<Texture2D>("Stills/" + k); if (!t && i == last) t = Resources.Load<Texture2D>("Stills/" + name); if (!t) Debug.LogError("장소 그림이 없다: " + k); return frames[k] = t; }
        /// <summary>이어 찍은 그림의 at번째를 보여 준다. 소수는 앞뒤 두 장을 겹친다</summary>
        public void Reel(string name, float at, int last)
        {
            if (reelOf != name) { reelOf = name; for (int i = 0; i <= last; i++) Frame(name, i, last); } if (photoOf != name + "_0") Picture(name + "_0"); if (photo.material != mix || !mix) Ready(name + "_0"); int k = Mathf.Clamp((int)at, 0, last); photo.texture = Frame(name, k, last); mix.SetTexture("_Next", Frame(name, Mathf.Min(k + 1, last), last)); Put(-1, Mathf.Clamp01(at - k));
        }
        void Put(int i, float k) { if (!mix) return; if (i < 0) mix.SetFloat("_All", k); else { level[i] = k; mix.SetFloatArray("_Level", level); } if (photo.materialForRendering != mix) photo.materialForRendering.CopyPropertiesFromMaterial(mix); }
        /// <summary>그림의 한 곳으로 다가간다. k는 다가간 정도(0~1)</summary>
        public IEnumerator Lean(Vector2 at, float k, float time) { var a = toward; float from = near; for (float t = 0; t < 1; t += Time.unscaledDeltaTime / time) { float e = Mathf.SmoothStep(0, 1, t); toward = Vector2.Lerp(a, at, e); near = Mathf.Lerp(from, k, e); yield return null; } toward = at; near = k; }
        /// <summary>천천히 다가간다. 멈춘 그림처럼 보이지 않게 한다</summary>
        void LateUpdate() { if (photoOf == null || !photo) return; float k = 0.02f + 0.045f * (1 - Mathf.Exp(-(Time.unscaledTime - photoAt) * 0.03f)); k = Mathf.Max(k, near * 0.46f); float w = 1 - 2 * k; photo.uvRect = new Rect(Mathf.Clamp(Mathf.Lerp(0.5f, toward.x, near * 1.6f) - w / 2, 0, 1 - w), Mathf.Clamp(Mathf.Lerp(0.5f - k * 0.2f, toward.y, near * 1.6f) - w / 2, 0, 1 - w), w, w); }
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
            var c = Ui.Canvas("ChoiceCanvas", 25, true); c.transform.SetParent(transform); int done = -1, seen = -1; var list = new List<Button>(); float shown = Time.unscaledTime, top = 70 + (l.Options.Count - 1) * 36;
            bool ride = l.Pick == "ride"; if (ride) Ui.Label(c.transform, "오늘 탈 기체", 25, Ui.Teal, new Vector2(0.5f, 0.5f), new Vector2(430, 232), new Vector2(820, 36), TextAnchor.MiddleLeft, true); // 말투가 아니라 싸우는 법이 달라지는 고르기다. 모양을 다르게 한다
            for (int i = 0; ride && i < l.Options.Count; i++)
            {
                int k = i; var o = l.Options[i]; var part = (o.Label + " — ").Split(new[] { " — " }, StringSplitOptions.None); var b = Ui.Button(c.transform, "", new Vector2(0.5f, 0.5f), new Vector2(430, 130 - i * 160), new Vector2(820, 144), () => done = k); list.Add(b); var r = b.transform; var L = new Vector2(0, 0.5f);
                Ui.Panel(r, "Bar", L, Vector2.zero, new Vector2(6, 144), Ui.Teal); Ui.Label(r, part[0], 52, Ui.Text, L, new Vector2(34, 0), new Vector2(130, 80), TextAnchor.MiddleLeft, true); Ui.Label(r, o.Role ?? part[1], 30, Ui.Text, L, new Vector2(176, 26), new Vector2(630, 44), TextAnchor.MiddleLeft, true); if (o.Role != null) Ui.Label(r, part[1], 22, Ui.Dim, L, new Vector2(176, -26), new Vector2(630, 36), TextAnchor.MiddleLeft);
            }
            for (int i = 0; !ride && i < l.Options.Count; i++) { int k = i; list.Add(Ui.Button(c.transform, l.Options[i].Label, new Vector2(0.5f, 0.5f), new Vector2(430, top - i * 72), new Vector2(820, 60), () => done = k, 27)); }
            for (int i = 0; i < list.Count; i++) { var n = list[i].navigation; n.mode = Navigation.Mode.Explicit; n.selectOnUp = list[(i + list.Count - 1) % list.Count]; n.selectOnDown = list[(i + 1) % list.Count]; list[i].navigation = n; }
            hint.text = "위아래로 고르고 눌러서 정한다"; Game.Mouse(true); yield return null; UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null); list[0].Select();
            while (done < 0)
            {
                var on = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject; int at = list.FindIndex(b => b.gameObject == on); if (at < 0) { list[Mathf.Max(0, seen)].Select(); at = Mathf.Max(0, seen); }
                if (at != seen) { seen = at; if (l.Options[at].Cam != null) Aim(l.Options[at].Cam); } if (GameInput.Bot && GameInput.Next && Time.unscaledTime - shown > 0.8f /* 시험할 때 고르는 화면이 찍힐 틈 */) done = Mathf.Min(l.Pick == "ride" ? BotPick : 0, list.Count - 1); yield return null;
            }
            Picked = done; Game.Mouse(false); Destroy(c.gameObject); OnPick?.Invoke(l.Pick, l.Options[done].Id); yield return null;
        }
        /// <summary>장면 연출 중에 같은 자리에 한 줄만 띄운다. 그림 없이 이름과 말, 누를 단추만 보인다</summary>
        public void Prompt(string who, string text, string key)
        {
            var w = Story.Now.Who(who); Shade(0.62f, 0.55f); bust.enabled = false; bustOf = null; group.alpha = text == "" ? 0 : 1; plateBar.gameObject.SetActive(w != null); act.text = plate.text = ""; if (w != null) { plate.text = w.Full.Split('·')[0].Trim(); plateBar.color = w.Color; }
            body.text = text; body.color = Ui.Text; body.fontStyle = FontStyle.Normal; body.fontSize = Mathf.RoundToInt(33 * Settings.SubtitleScale); body.rectTransform.anchoredPosition = new Vector2(0, -8); hint.text = key;
        }
        // 표정이 적힌 줄에서는 그림도 조금 다가간다
        void near_(string mood) { if (photoOf != null && photo.material != mix && mood != null && mood != "calm" && near < 0.06f) StartCoroutine(Lean(toward, 0.09f, 1.6f)); }
        // 연출 중에는 화면이 더 보이게 그늘을 낮춘다
        void Shade(float tall, float dark) { shade.rectTransform.localScale = new Vector3(1, tall, 1); front.rectTransform.localScale = new Vector3(1, tall, 1); var c = front.color; c.a = 0.8f * dark; front.color = c; c = back.color; c.a = 0.9f * Mathf.Max(dark, 0.78f); back.color = c; }
        // 가운데가 짙고 가장자리로 갈수록 스러지는 바탕
        static Sprite Soft()
        {
            const int w = 128, h = 48; var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float a = Mathf.SmoothStep(0, 1, x / 16f) * Mathf.SmoothStep(0, 1, (w - 1 - x) / 40f) * Mathf.SmoothStep(0, 1, (h - 1 - y) / 16f); px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255)); }
            t.SetPixels32(px); t.Apply(); return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }
        IEnumerator Show(Line l)
        {
            Shade(1, 1); near_(l.Mood); Hush(); cue = StillActs.Cue(l.Sound, transform); LinesShown++; OnLine?.Invoke(l); var who = Story.Now.Who(l.Who); float size = Settings.SubtitleScale; body.fontSize = Mathf.RoundToInt(33 * size);
            plateBar.gameObject.SetActive(who != null); var name = who == null ? null : (who.Full + "·").Split('·'); plate.text = who == null ? "" : $"{name[0].Trim()}  <size=23><color=#D3DBE3>{name[1].Trim()}</color></size>"; if (who != null) plateBar.color = who.Color; act.text = l.Act == null ? "" : $"({l.Act})";
            body.color = who == null ? new Color(0.82f, 0.86f, 0.9f) : Ui.Text; body.fontStyle = who == null ? FontStyle.Italic : FontStyle.Normal; body.rectTransform.anchoredPosition = new Vector2(0, l.Act == null ? -8 : -40);
            string face = who == null || who.Id == OnScreen && cam == "terminal" ? null : who.Id; if (Portraits.Show(bust, face, l.Mood, 236) && bustOf != face) StartCoroutine(Slide()); bustOf = face;
            hint.text = $"{GameInput.Key("next")} 다음    {GameInput.Key("skip")} 길게 눌러 장면 넘기기";
            yield return null; float shown = 0, voice = 0; string t = l.Text;
            while (shown < t.Length)
            {
                shown += Time.unscaledDeltaTime * 42; int n = Mathf.Min(t.Length, (int)shown); body.text = t.Substring(0, n) + $"<color=#00000000>{t.Substring(n)}</color>"; voice -= Time.unscaledDeltaTime; if (voice <= 0) { voice = 0.07f; Sound.Ui("text", 0.35f); }
                if (GameInput.Next) { shown = t.Length; body.text = t; yield return null; break; }
                if (Air) Broadcast.Say(l.Who); if (Skip()) yield break; yield return null;
            }
            body.text = t; if (l.Options != null) { yield return null; yield break; } while (!GameInput.Next) { if (Air) Broadcast.Say(l.Who); if (Skip()) yield break; yield return null; }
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
