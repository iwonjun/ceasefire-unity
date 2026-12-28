using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ceasefire
{
    /// <summary>제목, 설정, 일시 정지, 실패, 결과 화면</summary>
    public sealed class Menus : MonoBehaviour
    {
        Canvas canvas; RectTransform page; readonly List<Button> buttons = new List<Button>(); static Menus it;
        public static bool Open => it && it.page;
        static Menus I { get { if (it) return it; it = new GameObject("Menus").AddComponent<Menus>(); it.canvas = Ui.Canvas("MenuCanvas", 40, true); it.canvas.transform.SetParent(it.transform); return it; } }
        void OnDestroy() { if (it == this) it = null; }
        public static void Close() { if (it && it.page) { Destroy(it.page.gameObject); it.page = null; it.buttons.Clear(); } }

        RectTransform Page(float shade, bool side)
        {
            Close(); page = Ui.Fill(Ui.Box(canvas.transform, "Page", Vector2.zero, Vector2.zero, Vector2.zero)); var bg = Ui.Image(Ui.Fill(Ui.Box(page, "Back", Vector2.zero, Vector2.zero, Vector2.zero)), new Color(0.01f, 0.016f, 0.026f, shade)); bg.raycastTarget = true;
            if (side) { var s = Ui.Panel(page, "Side", new Vector2(0, 0.5f), Vector2.zero, new Vector2(1500, 1080), new Color(0.01f, 0.016f, 0.026f, 0.9f), Ui.Fade); s.rectTransform.localRotation = Quaternion.Euler(0, 0, -90); s.rectTransform.pivot = new Vector2(0.5f, 0); s.rectTransform.anchoredPosition = new Vector2(0, 0); s.rectTransform.sizeDelta = new Vector2(1600, 900); }
            return page;
        }
        Button Add(string text, float x, float y, Action click, float width = 430) { var b = Ui.Button(page, text, new Vector2(0, 0.5f), new Vector2(x, y), new Vector2(width, 56), click, 26); buttons.Add(b); return b; }
        void Link(int first = 0)
        {
            var on = buttons.FindAll(b => b.interactable); for (int i = 0; i < on.Count; i++) { var n = on[i].navigation; n.mode = Navigation.Mode.Explicit; n.selectOnUp = on[(i + on.Count - 1) % on.Count]; n.selectOnDown = on[(i + 1) % on.Count]; on[i].navigation = n; }
            StartCoroutine(Pick(on.Count > first ? on[first] : null));
        }
        static IEnumerator Pick(Button b) { yield return null; if (b) { EventSystem.current.SetSelectedGameObject(null); b.Select(); } }

        public static void Title()
        {
            Game.Mouse(true); if (HangarStage.I) HangarStage.I.Look("title"); var m = I; var p = m.Page(0, true); var s = Settings.Save; var L = new Vector2(0, 0.5f);
            Ui.Label(p, "정전", 128, Ui.Text, L, new Vector2(116, 304), new Vector2(900, 160), TextAnchor.MiddleLeft, true); bool over = s.Cleared("13"); Ui.Label(p, over ? "停戰" : "停電", 46, over ? new Color(1, 0.84f, 0.56f, 0.9f) : Ui.Dim, L, new Vector2(392, 268), new Vector2(300, 70), TextAnchor.MiddleLeft); /* 처음에는 전기가 끊긴다는 말이고, 끝까지 하면 싸움을 멈춘다는 말이 된다 */ Ui.Label(p, "CEASEFIRE", 30, Ui.Teal, L, new Vector2(126, 172), new Vector2(900, 40), TextAnchor.MiddleLeft, true); Ui.Label(p, "열두 개의 미션과 결말", 23, Ui.Dim, L, new Vector2(126, 128), new Vector2(900, 36), TextAnchor.MiddleLeft);
            var at = MissionSpec.Of(s.mission); string point = at.Point(s.checkpoint); int last = Array.FindLastIndex(MissionSpec.All, x => s.Cleared(x.Number)); var next = last + 1 < MissionSpec.All.Length ? MissionSpec.All[last + 1] : null; /* 05번부터 하던 옛 저장도 이어진다 */ float y = 38; bool on = true;
            if (point != null) m.Add($"이어서 하기 — {at.Number} {point}", 122, y, () => { Close(); Game.Mission = at.Number; Game.Battle(s.checkpoint, at.Place); }, 560);
            else if (next != null && next != MissionSpec.All[0]) m.Add($"이어서 하기 — {next.Name}", 122, y, () => Begin(next), 560);
            else on = false; if (on) y -= 66;
            m.Add(on ? "처음부터" : "시작", 122, y, () => { s.checkpoint = ""; Settings.SaveProgress(); Begin(MissionSpec.All[0]); }); y -= 66;
            m.Add("미션 고르기", 122, y, Missions); y -= 66; if (Talks.All.Exists(t => t.Open)) { m.Add("정비고 이야기" + New(), 122, y, Stories); y -= 66; m.Add("도색과 마크", 122, y, Wardrobe); y -= 66; } m.Add("설정", 122, y, () => Options(Title)); y -= 66; m.Add("끝내기", 122, y, Game.Quit); m.Link();
        }
        /// <summary>정비고 대화부터 시작한다</summary>
        static void Begin(MissionSpec to) { Close(); Game.Mission = to.Number; HangarStage.I.Play(Game.HangarPart.Briefing); }
        public static void Missions()
        {
            var m = I; var p = m.Page(0, true); var s = Settings.Save; var L = new Vector2(0, 0.5f); Ui.Image(Ui.Fill(Ui.Box(p, "Veil", L, Vector2.zero, Vector2.zero)), new Color(0.015f, 0.025f, 0.04f, 0.76f)); Ui.Label(p, "미션 고르기", 60, Ui.Text, L, new Vector2(120, 330), new Vector2(900, 80), TextAnchor.MiddleLeft, true); Ui.Label(p, "대화부터 — 정비고 대화와 출격 준비부터   ·   바로 출격 — 전장에 내린 때부터", 20, Ui.Dim, L, new Vector2(520, 326), new Vector2(1200, 34), TextAnchor.MiddleLeft); const int Rows = 7; const float step = 98, drop = 47, top = 262; int n = 0; // 두 줄로 나눠 놓는다
            foreach (var spec in MissionSpec.All)
            {
                float x = n / Rows * 880, y = top - n++ % Rows * step; var row = Ui.Panel(p, "Row", L, new Vector2(108 + x, y - 25), new Vector2(856, 94), new Color(0.01f, 0.018f, 0.03f, 0.72f)); row.raycastTarget = false; Ui.Label(p, spec.Name, 27, Ui.Text, L, new Vector2(124 + x, y), new Vector2(380, 44), TextAnchor.MiddleLeft, true); Ui.Label(p, Story.Of(spec.Number).Place + (s.Cleared(spec.Number) ? $"  ·  {Clock(s.Best(spec.Number))}" : ""), 19, Ui.Dim, L, new Vector2(410 + x, y - 3), new Vector2(500, 32), TextAnchor.MiddleLeft);
                if (Story.Of(spec.Number).Straight) { m.Add("시작", 122 + x, y - drop, () => Begin(spec), 250); continue; }
                void Go(string ride) { Close(); if (ride != null) s.ride = ride; Game.Mission = spec.Number; Game.Tries = 0; if (MissionSpec.Picks) Guns(() => Game.Battle("", spec.Place), Missions); else Game.Battle("", spec.Place); }
                m.Add("대화부터", 122 + x, y - drop, () => Begin(spec), 250); if (spec.Rides) { m.Add("B1로 출격", 382 + x, y - drop, () => Go("B1"), 190); m.Add("B2로 출격", 582 + x, y - drop, () => Go("B2"), 190); } else m.Add("바로 출격", 382 + x, y - drop, () => Go(null), 250);
            }
            m.Add("돌아가기", 1002, top - 6.6f * step, Title); m.Link();
        }
        public static bool Ask; // 시험 조종사에게도 묻는다(-pick)
        /// <summary>시험할 때만: 그 글자가 적힌 버튼을 누른다</summary>
        public static bool Click(string text) { var b = it ? it.buttons.Find(x => x && x.GetComponentInChildren<Text>().text == text) : null; if (b) b.onClick.Invoke(); return b; }
        /// <summary>B2의 오른손 무장을 고른다. 정비고에서는 겨누고 있는 총을 기체가 바로 들어 보인다</summary>
        public static void Guns(Action go, Action back = null)
        {
            Game.Mouse(true); var s = Settings.Save; var stage = HangarStage.I; if (stage) stage.Look("title"); var m = I; var p = m.Page(stage ? 0 : 0.72f, true); var L = new Vector2(0, 0.5f); if (stage) Ui.Image(Ui.Box(p, "Veil", L, new Vector2(96, 0), new Vector2(620, 680)), new Color(0.01f, 0.016f, 0.026f, 0.62f)); Ui.Label(p, "오른손 무장", 60, Ui.Text, L, new Vector2(120, 270), new Vector2(900, 80), TextAnchor.MiddleLeft, true); Ui.Label(p, "허리의 세이버와 어깨 무장은 그대로다", 22, Ui.Dim, L, new Vector2(126, 216), new Vector2(900, 34), TextAnchor.MiddleLeft);
            void Row(string id, string name, float y, params string[] lines)
            {
                var b = m.Add(name, 122, y, () => { s.gun = id; Settings.SaveProgress(); if (stage) stage.Dress(); Close(); go(); }, 560); for (int i = 0; i < lines.Length; i++) Ui.Label(p, lines[i], 21, i == 0 ? Ui.Teal : Ui.Dim, L, new Vector2(146, y - 50 - i * 32), new Vector2(760, 32), TextAnchor.MiddleLeft);
                if (!stage) return; var e = new EventTrigger.Entry { eventID = EventTriggerType.Select }; e.callback.AddListener(_ => stage.Show(id == "smg")); b.GetComponent<EventTrigger>().triggers.Add(e);
            }
            var g = Balance.Weapons["SMG"]; Row("beam", "빔 라이플 BR-07", 128, "빔 무기 — 끝까지 쓴다", "쏠 때마다 열이 오른다. 열을 식히며 싸운다"); Row("smg", "기관단총 SG-40", -40, $"실탄 무기 — {g.Mag * (g.Packs + 1)}발이 전부다", "열이 없고 빠르게 이어 쏜다", "다 쓰면 총을 버리고 세이버로 싸운다"); if (back != null) m.Add("돌아가기", 122, -240, () => { if (stage) stage.Dress(); back(); }); Aims(p, Game.Tries > 0); m.Link(s.gun == "smg" ? 1 : 0);
        }
        /// <summary>이번 출격의 목표를 오른쪽 위에 적는다. 다시 할 때는 한 줄로 접는다</summary>
        static void Aims(RectTransform p, bool folded)
        {
            var all = Story.Now.Aims; if (all.Count == 0) return; var R = new Vector2(1, 1); var box = Ui.Panel(p, "Aims", R, new Vector2(-80, -80), new Vector2(560, folded ? 58 : 84 + all.Count * 44), new Color(0.01f, 0.016f, 0.026f, 0.78f)).transform; var T = new Vector2(0, 1); Ui.Panel(box, "Bar", T, Vector2.zero, new Vector2(5, folded ? 58 : 84 + all.Count * 44), Ui.Teal);
            Ui.Label(box, folded ? $"할 일 {all.Count}가지  ·  일시 정지에서 다시 본다" : "이번 출격에서 할 일", folded ? 21 : 24, folded ? Ui.Dim : Ui.Teal, T, new Vector2(26, -12), new Vector2(520, 34), TextAnchor.MiddleLeft, !folded); if (!folded) for (int i = 0; i < all.Count; i++) Ui.Label(box, all[i], 25, Ui.Text, T, new Vector2(26, -60 - i * 44), new Vector2(520, 38), TextAnchor.MiddleLeft);
        }
        /// <summary>일시 정지에서 서류나 할 일을 다시 펼친다</summary>
        static void Sheet()
        {
            var m = I; var s = Story.Now; var p = m.Page(1, false); if (s.Paper != null) Picture(p, s.Paper); if (s.Aims.Count > 0) { Ui.Panel(p, "Foot", new Vector2(0.5f, 0), Vector2.zero, new Vector2(4000, 130), new Color(0.01f, 0.016f, 0.026f, 0.92f)); Ui.Label(p, "할 일    " + string.Join("   ·   ", s.Aims), 24, Ui.Text, new Vector2(0, 0.5f), new Vector2(410, -480), new Vector2(1440, 40), TextAnchor.MiddleLeft); } m.Add("돌아가기", 122, -480, Pause, 250); m.Link();
        }
        static string New() => Talks.Fresh > 0 ? $"  ·  새 이야기 {Talks.Fresh}" : "";
        /// <summary>정비고 이야기 목록. 장마다 한 줄로 세운다</summary>
        public static void Stories()
        {
            var m = I; var p = m.Page(0, true); var L = new Vector2(0, 0.5f); Ui.Image(Ui.Fill(Ui.Box(p, "Veil", L, Vector2.zero, Vector2.zero)), new Color(0.015f, 0.025f, 0.04f, 0.93f)); Ui.Label(p, "정비고 이야기", 60, Ui.Text, L, new Vector2(120, 400), new Vector2(900, 80), TextAnchor.MiddleLeft, true); Ui.Label(p, $"미션 사이에 사람들이 나눈 이야기. 들은 것 {Talks.All.Count(t => t.Heard)} / {Talks.All.Count}", 22, Ui.Dim, L, new Vector2(124, 340), new Vector2(1200, 32), TextAnchor.MiddleLeft);
            for (int c = 1; c <= 4; c++)
            {
                float x = 122 + (c - 1) * 424, y = 210; Ui.Label(p, new[] { "1장 · 복구소대", "2장 · 노획기", "3장 · C-7의 밤", "4장 · 정전" }[c - 1], 25, Ui.Teal, L, new Vector2(x + 2, 274), new Vector2(400, 36), TextAnchor.MiddleLeft, true);
                foreach (var t in Talks.All.Where(t => t.Chapter == c))
                {
                    var b = m.Add(t.Open ? t.Title : "아직 듣지 못한 이야기", x, y, () => { Close(); HangarStage.I.Tell(t); }, 404); b.interactable = t.Open; var word = b.GetComponentInChildren<Text>(); word.fontSize = 22; if (!t.Open) word.color = Ui.Alpha(Ui.Dim, 0.55f);
                    Ui.Label(p, !t.Open ? $"{t.After} 「{Story.Of(t.After).Title}」을 끝내면 열린다" : $"{Story.Now.Who(t.Who).Name}  ·  " + (t.Heard ? t.GiftLine : "새 이야기"), 18, t.Fresh ? Ui.Amber : Ui.Dim, L, new Vector2(x + 4, y - 43), new Vector2(410, 28), TextAnchor.MiddleLeft); y -= 104;
                }
            }
            m.Add("일러스트 보기", 122, -400, () => Gallery(0)); m.Add("돌아가기", 572, -400, Title); m.Link();
        }
        /// <summary>처음 들은 뒤에 열린 것을 알린다</summary>
        public static void Got(Talk t)
        {
            var m = I; var p = m.Page(t.Kind == "art" ? 1 : 0, t.Kind != "art"); var L = new Vector2(0, 0.5f); if (t.Kind == "art") { Picture(p, t.Gift); var foot = Ui.Panel(p, "Foot", new Vector2(0.5f, 0), Vector2.zero, new Vector2(4000, 460), new Color(0.01f, 0.016f, 0.026f, 0.95f), Ui.Fade); foot.raycastTarget = false; }
            float y = t.Kind == "art" ? -300 : 150; if (t.Kind == "mark") { Emblem(p, t.Gift, new Vector2(124, 320), 220); }
            Ui.Label(p, "열렸다", 24, Ui.Amber, L, new Vector2(124, y + 60), new Vector2(700, 36), TextAnchor.MiddleLeft, true); Ui.Label(p, t.GiftLine, 46, Ui.Text, L, new Vector2(120, y + 6), new Vector2(1200, 66), TextAnchor.MiddleLeft, true); if (t.GiftNote != null) Ui.Label(p, t.GiftNote, 24, Ui.Dim, L, new Vector2(124, y - 48), new Vector2(1000, 36), TextAnchor.MiddleLeft); y -= 116;
            if (t.Kind == "paint") { bool two = Paints.For[t.Gift] == "B2"; m.Add($"{(two ? "B2" : "B1")}에 바로 입히기", 122, y, () => { if (two) Settings.Save.paintB2 = t.Gift; else Settings.Save.paintB1 = t.Gift; Settings.SaveProgress(); HangarStage.I.Dress(); Wardrobe(); }); y -= 66; }
            if (t.Kind == "mark") { m.Add("바로 붙이기", 122, y, () => { Settings.Save.mark = t.Gift; Settings.SaveProgress(); HangarStage.I.Dress(); Wardrobe(); }); y -= 66; }
            m.Add("이야기 목록으로", 122, y, Stories, 430); if (t.Kind == "art") m.Add("제목 화면으로", 572, y, Title); else m.Add("제목 화면으로", 122, y - 66, Title); m.Link();
        }
        static void Picture(RectTransform p, string name) { var r = Ui.Fill(Ui.Box(p, "Picture", Vector2.zero, Vector2.zero, Vector2.zero)); var i = r.gameObject.AddComponent<RawImage>(); i.texture = Resources.Load<Texture2D>("Stills/" + name); i.raycastTarget = false; var f = r.gameObject.AddComponent<AspectRatioFitter>(); f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; f.aspectRatio = 16f / 9; }
        static void Emblem(RectTransform p, string mark, Vector2 at, float size) { var i = Ui.Box(p, "Emblem", new Vector2(0, 0.5f), at, new Vector2(size, size)).gameObject.AddComponent<RawImage>(); i.texture = Paints.Icon(mark); i.raycastTarget = false; }
        /// <summary>받은 일러스트를 크게 넘겨 본다</summary>
        static void Gallery(int at)
        {
            var m = I; var got = Talks.Gifts("art").Where(t => t.Heard).ToList(); int all = Talks.Gifts("art").Count(); var p = m.Page(got.Count > 0 ? 1 : 0.8f, false); var L = new Vector2(0, 0.5f);
            if (got.Count == 0) Ui.Label(p, "아직 받은 일러스트가 없다. 정비고 이야기를 들으면 열린다.", 30, Ui.Dim, L, new Vector2(124, 0), new Vector2(1400, 60), TextAnchor.MiddleLeft);
            else { at = (at + got.Count) % got.Count; var t = got[at]; Picture(p, t.Gift); Ui.Panel(p, "Foot", new Vector2(0.5f, 0), Vector2.zero, new Vector2(4000, 380), new Color(0.01f, 0.016f, 0.026f, 0.95f), Ui.Fade); Ui.Label(p, $"「{t.GiftName}」", 44, Ui.Text, L, new Vector2(116, -326), new Vector2(1200, 64), TextAnchor.MiddleLeft, true); Ui.Label(p, $"{Story.Now.Who(t.Who).Name}  ·  {t.Title}      {at + 1} / {got.Count}  (모두 {all}장)", 22, Ui.Dim, L, new Vector2(124, -374), new Vector2(1300, 32), TextAnchor.MiddleLeft); if (got.Count > 1) { m.Add("다음", 122, -440, () => Gallery(at + 1), 250); m.Add("이전", 392, -440, () => Gallery(at - 1), 250); } }
            m.Add("돌아가기", got.Count > 1 ? 662 : 122, -440, Stories, 250); m.Link();
        }
        static int wardrobeAt;
        /// <summary>B1과 B2의 도색, 부대 마크를 고른다. 고르면 뒤에 선 기체에 바로 입힌다</summary>
        public static void Wardrobe()
        {
            var m = I; var p = m.Page(0, true); var s = Settings.Save; var L = new Vector2(0, 0.5f); Ui.Label(p, "도색과 마크", 60, Ui.Text, L, new Vector2(120, 330), new Vector2(900, 80), TextAnchor.MiddleLeft, true); Ui.Label(p, "정비고 이야기를 들으면 하나씩 열린다. 성능은 바뀌지 않는다.", 22, Ui.Dim, L, new Vector2(124, 268), new Vector2(1000, 32), TextAnchor.MiddleLeft); int row = 0;
            string Name(string id, string none) => id == "" ? none : Talks.All.First(t => t.Gift == id).GiftName;
            void Row(string name, string cam, Func<string> get, Action<string> set, List<string> all, string none)
            {
                int at = row; var have = all.Where(Talks.Has).ToList(); float y = 176 - row++ * 112; var b = m.Add(name, 122, y, () => { }, 640); var v = Ui.Label(b.transform, Name(get(), none), 25, Ui.Teal, new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(380, 40), TextAnchor.MiddleRight, true, false); Ui.Label(p, $"열린 것 {have.Count} / {all.Count}" + (have.Count == 0 ? "  ·  아직 고를 것이 없다" : "  ·  눌러서 바꾼다"), 18, Ui.Dim, L, new Vector2(128, y - 44), new Vector2(620, 28), TextAnchor.MiddleLeft);
                b.onClick.AddListener(() => { if (have.Count == 0) return; set(have.IndexOf(get()) + 1 < have.Count ? have[have.IndexOf(get()) + 1] : ""); Settings.SaveProgress(); HangarStage.I.Dress(); HangarStage.I.Look(cam); wardrobeAt = at; Wardrobe(); });
            }
            Row("B2 도색", "title", () => Paints.Worn(true), v => s.paintB2 = v, Paints.For.Where(x => x.Value == "B2").Select(x => x.Key).ToList(), "원래 색"); Row("B1 도색", "b1", () => Paints.Worn(false), v => s.paintB1 = v, Paints.For.Where(x => x.Value == "B1").Select(x => x.Key).ToList(), "원래 색"); Row("부대 마크", "mark", () => Paints.Mark, v => s.mark = v, Talks.Gifts("mark").Select(t => t.Gift).ToList(), "없음");
            if (Paints.Mark != "") Emblem(p, Paints.Mark, new Vector2(800, 176 - 2 * 112), 104); m.Add("정비고 이야기" + New(), 122, 176 - row * 112, Stories); m.Add("돌아가기", 122, 110 - row * 112, () => { wardrobeAt = 0; HangarStage.I.Look("title"); Title(); }); m.Link(wardrobeAt);
        }
        public static string Clock(float t) => $"{(int)t / 60}:{(int)t % 60:00}";

        static int optionAt;
        public static void Options(Action back)
        {
            var m = I; var p = m.Page(0.72f, false); var L = new Vector2(0, 0.5f); Ui.Label(p, "설정", 56, Ui.Text, L, new Vector2(300, 452), new Vector2(600, 80), TextAnchor.MiddleLeft, true); Ui.Label(p, "눌러서 값을 바꾼다. 전투 중에도 바로 적용된다.", 22, Ui.Dim, L, new Vector2(302, 398), new Vector2(900, 32), TextAnchor.MiddleLeft); int row = 0;
            void Row(string name, Func<string> value, Action next)
            {
                int at = row; var b = m.Add(name, 300, 350 - row++ * 51, () => { }, 860); var r = (RectTransform)b.transform; r.sizeDelta = new Vector2(860, 46); var v = Ui.Label(r, value(), 25, Ui.Teal, new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(420, 40), TextAnchor.MiddleRight, true, false); b.onClick.AddListener(() => { next(); v.text = value(); optionAt = at; });
            }
            string Pct(float v) => $"{Mathf.RoundToInt(v * 100)}%"; float Step(float v, float step, float max, float min = 0) => v + step > max + 0.001f ? min : v + step;
            Row("난이도", () => Settings.Difficulty.Name, () => Settings.DifficultyIndex = (Settings.DifficultyIndex + 1) % Balance.Difficulties.Count);
            Row("자막 크기", () => new[] { "작게", "보통", "크게" }[Settings.Subtitle], () => Settings.Subtitle = (Settings.Subtitle + 1) % 3);
            Row("화면 밝기", () => Pct(Settings.Bright), () => { Settings.Bright = Step(Settings.Bright, 0.2f, 2, 0.6f); Bright.Apply(); }); Row("모션 블러", () => Settings.Blur ? "켬" : "끔", () => { Settings.Blur = !Settings.Blur; Bright.Apply(); }); Row("화면 흔들림", () => Pct(Settings.Shake), () => Settings.Shake = Step(Settings.Shake, 0.25f, 1)); Row("조준 보정", () => Pct(Settings.Assist), () => Settings.Assist = Step(Settings.Assist, 0.25f, 1));
            Row("마우스 감도", () => Pct(Settings.Mouse), () => Settings.Mouse = Step(Settings.Mouse, 0.2f, 2.4f, 0.2f)); Row("패드 감도", () => Pct(Settings.Pad), () => Settings.Pad = Step(Settings.Pad, 0.2f, 2, 0.4f)); Row("위아래 반전", () => Settings.InvertY ? "켬" : "끔", () => Settings.InvertY = !Settings.InvertY);
            Row("배경 음악", () => Pct(Settings.Music), () => Settings.Music = Step(Settings.Music, 0.1f, 1)); Row("효과음", () => Pct(Settings.Effects), () => Settings.Effects = Step(Settings.Effects, 0.1f, 1)); Row("기체 경보", () => new[] { "끔", "소리만", "소리와 음성" }[Settings.Alarm], () => Settings.Alarm = (Settings.Alarm + 1) % 3); Row("경보 음량", () => Pct(Settings.AlarmVolume), () => Settings.AlarmVolume = Step(Settings.AlarmVolume, 0.1f, 1)); Row("적 표시 색", () => Settings.BlueEnemies ? "파랑" : "빨강", () => Settings.BlueEnemies = !Settings.BlueEnemies); Row("전체 화면", () => Settings.Fullscreen ? "켬" : "끔", () => { Settings.Fullscreen = !Settings.Fullscreen; Settings.Apply(); });
            m.Add("돌아가기", 300, 350 - row * 51 - 14, () => { Settings.Apply(); back(); }); m.Link();
        }
        public static void Pause()
        {
            Time.timeScale = 0; AudioListener.pause = true; Game.Mouse(true); var m = I; var p = m.Page(0.6f, true); var L = new Vector2(0, 0.5f); Ui.Label(p, "일시 정지", 60, Ui.Text, L, new Vector2(120, 340), new Vector2(700, 80), TextAnchor.MiddleLeft, true);
            m.Add("계속하기", 122, 200, Resume); m.Add("체크포인트부터 다시", 122, 134, () => { Leave(); Game.Battle(Game.Checkpoint, ""); }); m.Add("설정", 122, 68, () => Options(Pause)); float low = 0; if (Story.Now.Paper != null || Story.Now.Aims.Count > 0) { low = 66; m.Add(Story.Now.Aims.Count > 0 ? "할 일과 서류 보기" : "서류 보기", 122, 2, Sheet); } m.Add("제목 화면으로", 122, 2 - low, () => { Leave(); Game.Hangar(Game.HangarPart.Title); });
            var keys = new[] { ("move", "이동"), ("dash", "누르기: 대시 · 유지: 부스트 · 들이받으면 스턴"), ("roll", "구르기 · 맞는 순간 구르면 완벽 회피"), ("jump", "누르기: 점프 · 유지: 호버"), ("fire", "빔 라이플"), ("aim", "누르고 있기: 정조준"), ("saber", "칼 연타: 연속 베기 · 유지: 모아 베기"), ("rush", "총: 어깨 돌진 · 칼: 두 손 찌르기"), ("swap", "총 ↔ 칼 · 조준 중 배율"), ("missile", "유지: 적 잡기 · 놓기: 다연장 미사일"), ("flare", "채프 · 플레어 — 유도탄을 따돌린다"), ("coolant", "냉각 탱크"), ("vent", "방열판 열기"), ("focus", "세아에게 집중 공격 지시"), ("back", "누르고 있기: 등 뒤 돌아보기") }; if (MissionSpec.Now.Quiet) keys = new[] { ("move", "걷기 · 크레인 움직이기"), ("use", "갈고리 걸기 · 스위치 올리기") };
            else if (MissionSpec.OnB1) keys = new[] { ("move", "이동"), ("dash", "누르기: 대시 · 유지: 부스트 · 들이받으면 스턴"), ("roll", "구르기 · 맞는 순간 구르면 완벽 회피"), ("jump", "누르기: 점프 · 유지: 호버"), ("fire", "마크스맨"), ("aim", "누르고 있기: 정조준"), ("saber", "칼 연타: 연속 베기 · 유지: 모아 베기"), ("rush", "총: 어깨 돌진 · 칼: 두 손 찌르기"), ("swap", "총 ↔ 칼 · 조준 중 배율"), ("missile", "유지: 적 잡기 · 놓기: 다연장 미사일"), ("flare", "채프 · 플레어 — 유도탄을 따돌린다"), ("vent", "탄창 갈기"), ("back", "누르고 있기: 등 뒤 돌아보기") };
            if (MissionSpec.Live) for (int i = 0; i < keys.Length; i++) if (keys[i].Item1 == "fire") keys[i].Item2 = "기관단총 — 다 쓰면 버린다"; else if (keys[i].Item1 == "vent") keys[i].Item2 = "탄창 갈기 · 뜨거우면 방열판 열기";
            float gap = Mathf.Min(44, 528f / (keys.Length - 1)); /* 줄이 늘어도 아래 무기 목록에 닿지 않게 */ for (int i = 0; i < keys.Length; i++) { Ui.Label(p, GameInput.Key(keys[i].Item1), 24, Ui.Teal, new Vector2(1, 0.5f), new Vector2(-560, 326 - i * gap), new Vector2(260, 36), TextAnchor.MiddleRight, true); Ui.Label(p, keys[i].Item2, 24, Ui.Text, new Vector2(1, 0.5f), new Vector2(-100, 326 - i * gap), new Vector2(430, 36), TextAnchor.MiddleLeft); }
            var said = Mission.I && Mission.I.Radio ? Mission.I.Radio.Log : null; if (said != null && said.Count > 0) { Ui.Label(p, "지난 무전", 20, Ui.Teal, L, new Vector2(124, -62 - low), new Vector2(400, 30), TextAnchor.MiddleLeft, true); var text = Ui.Label(p, string.Join("\n", said.Skip(Mathf.Max(0, said.Count - 6))), 21, Ui.Text, L, new Vector2(124, -180 - low), new Vector2(760, 200), TextAnchor.UpperLeft); text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate; }
            m.Link();
        }
        static void Leave() { Close(); Time.timeScale = 1; AudioListener.pause = false; }
        public static void Resume() { Settings.Apply(); Leave(); Game.Mouse(false); }
        public static void Failed(string why, string tip)
        {
            Game.Mouse(true); var m = I; var p = m.Page(0.72f, true); var L = new Vector2(0, 0.5f); Ui.Label(p, why, 60, Ui.Red, L, new Vector2(120, 272), new Vector2(1200, 80), TextAnchor.MiddleLeft, true); Ui.Label(p, tip, 25, Ui.Dim, L, new Vector2(124, 160), new Vector2(1000, 70), TextAnchor.UpperLeft);
            m.Add(MissionSpec.Now.Point(Game.Checkpoint) is string from ? from + "부터 다시" : "다시 시도", 122, 60, () => { Close(); Game.Battle(Game.Checkpoint, ""); }); float y = -6; if (MissionSpec.Picks) { m.Add("오른손 무장 바꾸기", 122, y, () => Guns(() => Game.Battle(Game.Checkpoint, ""), () => Failed(why, tip))); y -= 66; } if (Settings.DifficultyIndex > 0) { m.Add("난이도를 낮추고 다시", 122, y, () => { Settings.DifficultyIndex--; Settings.Apply(); Close(); Game.Battle(Game.Checkpoint, ""); }); y -= 66; } m.Add("제목 화면으로", 122, y, () => { Close(); Game.Hangar(Game.HangarPart.Title); }); m.Link();
        }
        public static void Result()
        {
            Game.Mouse(true); var m = I; var p = m.Page(0.55f, true); var L = new Vector2(0, 0.5f); var r = Game.Last; var spec = MissionSpec.Now; Ui.Label(p, spec.Name + " 끝", 52, Ui.Text, L, new Vector2(120, 330), new Vector2(1200, 80), TextAnchor.MiddleLeft, true);
            var rows = new List<(string, string)> { ("걸린 시간", Clock(r.Time)) }; if (r.Guarded != null) rows.AddRange(r.Guarded); if (!spec.Quiet && r.B1) rows.AddRange(new[] { ("탄 기체", "B1"), ("남은 내구", $"{Mathf.RoundToInt(r.HP * 100)}%"), ("쏜 탄", $"{r.Shots}발"), ("탄창 갈기", $"{r.Reloads}번") }); else if (!spec.Quiet && r.Live) rows.AddRange(new[] { ("오른손 무장", r.Thrown ? "기관단총 (버림)" : "기관단총"), ("남은 내구", $"{Mathf.RoundToInt(r.HP * 100)}%"), ("쏜 탄", $"{r.Shots}발"), ("탄창 갈기", $"{r.Reloads}번") }); else if (!spec.Quiet) rows.AddRange(new[] { ("남은 내구", $"{Mathf.RoundToInt(r.HP * 100)}%"), ("가장 높은 열", $"{r.MaxHeat}%"), ("70%를 넘겨 쏜 사격", $"{r.Hot}번"), ("과열", $"{r.Overheats}번") });
            if (spec.Number == "06") rows.Add(("방열판을 맞힌 사격", $"{r.Weak}번")); if (!spec.Quiet) { if (spec.Number != "08") rows.Add(("앉힌 기체", $"{r.Legs}기")); rows.Add(("다시 시도", $"{r.Tries}번")); } float end = 246 - rows.Count * 44;
            for (int i = 0; i < rows.Count; i++) { Ui.Label(p, rows[i].Item1, 26, Ui.Dim, L, new Vector2(124, 246 - i * 44), new Vector2(380, 36), TextAnchor.MiddleLeft); Ui.Label(p, rows[i].Item2, 26, Ui.Text, L, new Vector2(470, 246 - i * 44), new Vector2(300, 36), TextAnchor.MiddleLeft, true); }
            Ui.Label(p, spec.Ending, 27, Ui.Amber, L, new Vector2(124, end - 26), new Vector2(900, 40), TextAnchor.MiddleLeft); var next = MissionSpec.After(spec.Number); float y = end - 96;
            if (next != null) { m.Add($"다음 미션 — {next.Name}", 122, y, () => Begin(next), 560); y -= 66; } else { m.Add("제목 화면으로", 122, y, () => { Close(); Game.Hangar(Game.HangarPart.Title); }, 560); y -= 66; } // 끝난 뒤에는 저절로 다시 시작되지 않게 제목 화면이 먼저다
            m.Add(next == null ? $"{Story.Of(spec.Number).Title} 다시 하기" : spec.Quiet ? "다시 하기" : "전투 다시 하기", 122, y, () => { Close(); Game.Tries = 0; Game.Battle("", spec.Place); }); if (Talks.Fresh > 0) { y -= 66; m.Add($"정비고 이야기 — 새 이야기 {Talks.Fresh}", 122, y, () => { Game.Part = Game.HangarPart.Title; HangarStage.I.Look("title"); Stories(); }, 560); } if (next != null) m.Add("제목 화면으로", 122, y - 66, () => { Close(); Game.Hangar(Game.HangarPart.Title); }); m.Link(); m.StartCoroutine(Release(p));
        }
        /// <summary>앞 장면에서 누르고 있던 단추로 바로 넘어가지 않게, 손을 뗀 뒤부터 받는다</summary>
        static IEnumerator Release(RectTransform p) { var g = p.gameObject.AddComponent<CanvasGroup>(); g.interactable = false; for (float t = 0; p && (t < 0.5f || GameInput.Grip); t += Time.unscaledDeltaTime) yield return null; if (g) g.interactable = true; }
    }
}
