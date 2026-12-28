using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Ceasefire
{
    /// <summary>화면 요소를 코드로 만드는 도구. 기준 크기는 1920×1080이다.</summary>
    public static class Ui
    {
        public static readonly Color Ink = new Color(0.03f, 0.045f, 0.065f, 0.82f), Text = new Color(0.93f, 0.95f, 0.97f), Dim = new Color(0.66f, 0.71f, 0.76f), Teal = new Color(0.45f, 0.93f, 0.83f), Amber = new Color(1f, 0.74f, 0.32f), Red = new Color(1f, 0.36f, 0.32f), Line = new Color(1, 1, 1, 0.16f);
        static Font font, heavy; static Sprite white, ring, arc, fade, dot;
        /// <summary>게임에 넣은 글꼴(Noto Sans KR, SIL OFL 1.1). 컴퓨터에 깔린 글꼴에 기대지 않는다</summary>
        public static Font Font => font ? font : font = Resources.Load<Font>("Fonts/NotoSansKR-Regular"); public static Font Heavy => heavy ? heavy : heavy = Resources.Load<Font>("Fonts/NotoSansKR-Bold");

        public static Sprite White => white ? white : white = Draw(4, 4, (x, y) => 1);
        /// <summary>안이 빈 얇은 원</summary>
        public static Sprite Ring => ring ? ring : ring = Draw(256, 256, (x, y) => { float r = Mathf.Sqrt(x * x + y * y); return Band(r, 0.93f, 0.985f, 0.012f); });
        /// <summary>열 게이지에 쓰는 두꺼운 원</summary>
        public static Sprite Arc => arc ? arc : arc = Draw(512, 512, (x, y) => { float r = Mathf.Sqrt(x * x + y * y); return Band(r, 0.9f, 0.99f, 0.006f); });
        public static Sprite Fade => fade ? fade : fade = Draw(8, 128, (x, y) => Mathf.SmoothStep(1, 0, (y + 1) / 2));
        public static Sprite Dot => dot ? dot : dot = Draw(64, 64, (x, y) => Mathf.Clamp01((1 - Mathf.Sqrt(x * x + y * y)) * 18));
        static float Band(float r, float a, float b, float soft) => Mathf.Clamp01((r - a) / soft) * Mathf.Clamp01((b - r) / soft);
        static Sprite Draw(int w, int h, Func<float, float, float> alpha)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(alpha((x + 0.5f) / w * 2 - 1, (y + 0.5f) / h * 2 - 1))));
            t.SetPixels32(px); t.Apply(); return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
        }

        public static Canvas Canvas(string name, int order, bool clicks = false)
        {
            var go = new GameObject(name); var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order; var s = go.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 1;
            if (clicks) { go.AddComponent<GraphicRaycaster>(); if (!EventSystem.current && !UnityEngine.Object.FindAnyObjectByType<EventSystem>()) { var e = new GameObject("EventSystem"); e.AddComponent<EventSystem>(); e.AddComponent<InputSystemUIInputModule>(); } }
            return c;
        }
        /// <param name="anchor">화면에서 붙을 곳 (0~1). 같은 점을 요소의 기준점으로도 쓴다</param>
        public static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size; return r;
        }
        public static RectTransform Fill(RectTransform r, float l = 0, float b = 0, float rr = 0, float t = 0) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f); r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t); return r; }
        public static Image Image(RectTransform r, Color c, Sprite s = null) { var i = r.gameObject.AddComponent<Image>(); i.sprite = s ? s : White; i.color = c; i.raycastTarget = false; return i; }
        public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color c, Sprite s = null) => Image(Box(parent, name, anchor, pos, size), c, s);
        public static Text Label(Transform parent, string text, int size, Color c, Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align = TextAnchor.UpperLeft, bool bold = false, bool shadow = true)
        {
            var r = Box(parent, "Text", anchor, pos, box); var t = r.gameObject.AddComponent<Text>(); t.font = bold ? Heavy : Font; t.fontSize = size; t.color = c; t.text = text; t.alignment = align; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 1.03f; t.supportRichText = true;
            if (shadow) { var s = r.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, 0.75f); s.effectDistance = new Vector2(1.5f, -1.5f); }
            return t;
        }
        /// <summary>왼쪽에서 차오르는 막대. 돌려주는 것은 채워지는 부분이다.</summary>
        public static Image Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
        {
            var back = Panel(parent, "Bar", anchor, pos, size, new Color(0, 0, 0, 0.55f)); var f = Image(Fill(Box(back.transform, "Fill", Vector2.zero, Vector2.zero, Vector2.zero), 2, 2, 2, 2), c); f.type = UnityEngine.UI.Image.Type.Filled; f.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal; return f;
        }
        public static Button Button(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, Action click, int font = 28)
        {
            var r = Box(parent, "Button", anchor, pos, size); var img = r.gameObject.AddComponent<Image>(); img.sprite = White; img.color = Color.white; var b = r.gameObject.AddComponent<Button>(); var k = b.colors; k.normalColor = new Color(0.05f, 0.075f, 0.1f, 0.72f); k.highlightedColor = k.selectedColor = new Color(0.16f, 0.42f, 0.42f, 0.95f); k.pressedColor = new Color(0.3f, 0.66f, 0.62f, 1); k.disabledColor = new Color(0.05f, 0.06f, 0.08f, 0.4f); k.fadeDuration = 0; b.colors = k; k.fadeDuration = 0.08f; b.colors = k; // 처음 뜰 때 흰 바탕에서 바뀌어 번쩍이지 않게, 첫 색은 바로 넣는다
            b.onClick.AddListener(() => { Sound.Ui("ui_ok"); click(); }); var t = Label(r, text, font, Text, new Vector2(0, 0.5f), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft, false, false); Fill(t.rectTransform, 24, 0, 12, 0);
            var ev = r.gameObject.AddComponent<EventTrigger>(); var e = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter }; e.callback.AddListener(_ => { if (b.interactable) b.Select(); }); ev.triggers.Add(e); var e2 = new EventTrigger.Entry { eventID = EventTriggerType.Select }; e2.callback.AddListener(_ => Sound.Ui("ui_move")); ev.triggers.Add(e2); return b;
        }
        /// <summary>물건 위에 붙는 글씨. 보는 사람 쪽에서 부모의 +Z를 바라볼 때 바로 읽힌다</summary> <param name="unit">글자 하나의 화소가 몇 미터인지</param>
        public static Text Sign(Transform parent, string text, int size, Color c, Vector2 box, float unit)
        {
            var go = new GameObject("Sign", typeof(RectTransform)); go.transform.SetParent(parent, false); var v = go.AddComponent<Canvas>(); v.renderMode = RenderMode.WorldSpace; var r = (RectTransform)go.transform; r.sizeDelta = box; r.localScale = Vector3.one * unit; return Label(r, text, size, c, new Vector2(0.5f, 0.5f), Vector2.zero, box, TextAnchor.MiddleCenter, true, false);
        }
        public static Color Alpha(Color c, float a) { c.a = a; return c; }
        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
        public static Color FromHex(string s) { ColorUtility.TryParseHtmlString(s, out var c); return c; }
    }
}
