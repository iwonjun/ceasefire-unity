using System;
using System.Collections;
using System.Collections.Generic;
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
        void Link()
        {
            var on = buttons.FindAll(b => b.interactable); for (int i = 0; i < on.Count; i++) { var n = on[i].navigation; n.mode = Navigation.Mode.Explicit; n.selectOnUp = on[(i + on.Count - 1) % on.Count]; n.selectOnDown = on[(i + 1) % on.Count]; on[i].navigation = n; }
            StartCoroutine(Pick(on.Count > 0 ? on[0] : null));
        }
        static IEnumerator Pick(Button b) { yield return null; if (b) { EventSystem.current.SetSelectedGameObject(null); b.Select(); } }

        public static void Title()
        {
            Game.Mouse(true); var m = I; var p = m.Page(0, true); var s = Settings.Save; var L = new Vector2(0, 0.5f);
            Ui.Label(p, "정전", 128, Ui.Text, L, new Vector2(116, 304), new Vector2(900, 160), TextAnchor.MiddleLeft, true); Ui.Label(p, "CEASEFIRE", 30, Ui.Teal, L, new Vector2(126, 172), new Vector2(900, 40), TextAnchor.MiddleLeft, true); Ui.Label(p, "열두 개의 미션과 결말", 23, Ui.Dim, L, new Vector2(126, 128), new Vector2(900, 36), TextAnchor.MiddleLeft);
            var at = MissionSpec.Of(s.mission); string point = at.Point(s.checkpoint); int last = Array.FindLastIndex(MissionSpec.All, x => s.Cleared(x.Number)); var next = last + 1 < MissionSpec.All.Length ? MissionSpec.All[last + 1] : null; /* 05번부터 하던 옛 저장도 이어진다 */ float y = 38; bool on = true;
            if (point != null) m.Add($"이어서 하기 — {at.Number} {point}", 122, y, () => { Close(); Game.Mission = at.Number; Game.Battle(s.checkpoint, at.Place); }, 560);
            else if (next != null && next != MissionSpec.All[0]) m.Add($"이어서 하기 — {next.Name}", 122, y, () => Begin(next), 560);
            else on = false; if (on) y -= 66;
            m.Add(on ? "처음부터" : "시작", 122, y, () => { s.checkpoint = ""; Settings.SaveProgress(); Begin(MissionSpec.All[0]); }); y -= 66;
            m.Add("미션 고르기", 122, y, Missions); y -= 66; m.Add("설정", 122, y, () => Options(Title)); y -= 66; m.Add("끝내기", 122, y, Game.Quit); m.Link();
        }
        /// <summary>정비고 대화부터 시작한다</summary>
        static void Begin(MissionSpec to) { Close(); Game.Mission = to.Number; HangarStage.I.Play(Game.HangarPart.Briefing); }
        public static void Missions()
        {
            var m = I; var p = m.Page(0, true); var s = Settings.Save; var L = new Vector2(0, 0.5f); Ui.Image(Ui.Fill(Ui.Box(p, "Veil", L, Vector2.zero, Vector2.zero)), new Color(0.015f, 0.025f, 0.04f, 0.76f)); Ui.Label(p, "미션 고르기", 60, Ui.Text, L, new Vector2(120, 330), new Vector2(900, 80), TextAnchor.MiddleLeft, true); const int Rows = 7; const float step = 98, drop = 47, top = 262; int n = 0; // 두 줄로 나눠 놓는다
            foreach (var spec in MissionSpec.All)
            {
                float x = n / Rows * 880, y = top - n++ % Rows * step; Ui.Label(p, spec.Name, 27, Ui.Text, L, new Vector2(124 + x, y), new Vector2(380, 44), TextAnchor.MiddleLeft, true); Ui.Label(p, Story.Of(spec.Number).Place + (s.Cleared(spec.Number) ? $"  ·  {Clock(s.Best(spec.Number))}" : ""), 19, Ui.Dim, L, new Vector2(410 + x, y - 3), new Vector2(500, 32), TextAnchor.MiddleLeft);
                if (Story.Of(spec.Number).Straight) { m.Add("시작", 122 + x, y - drop, () => Begin(spec), 250); continue; }
                void Go(string ride) { Close(); if (ride != null) s.ride = ride; Game.Mission = spec.Number; Game.Tries = 0; Game.Battle("", spec.Place); }
                m.Add("대화부터", 122 + x, y - drop, () => Begin(spec), 250); if (spec.Rides) { m.Add("B1로 출격", 382 + x, y - drop, () => Go("B1"), 190); m.Add("B2로 출격", 582 + x, y - drop, () => Go("B2"), 190); } else m.Add("바로 출격", 382 + x, y - drop, () => Go(null), 250);
            }
            m.Add("돌아가기", 1002, top - 6.6f * step, Title); m.Link();
        }
        public static string Clock(float t) => $"{(int)t / 60}:{(int)t % 60:00}";

        static int optionAt;
        public static void Options(Action back)
        {
            var m = I; var p = m.Page(0.72f, false); var L = new Vector2(0, 0.5f); Ui.Label(p, "설정", 56, Ui.Text, L, new Vector2(300, 400), new Vector2(600, 80), TextAnchor.MiddleLeft, true); Ui.Label(p, "눌러서 값을 바꾼다. 전투 중에도 바로 적용된다.", 22, Ui.Dim, L, new Vector2(302, 344), new Vector2(900, 32), TextAnchor.MiddleLeft); int row = 0;
            void Row(string name, Func<string> value, Action next)
            {
                int at = row; var b = m.Add(name, 300, 288 - row++ * 57, () => { }, 860); var r = (RectTransform)b.transform; r.sizeDelta = new Vector2(860, 50); var v = Ui.Label(r, value(), 25, Ui.Teal, new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(420, 40), TextAnchor.MiddleRight, true, false); b.onClick.AddListener(() => { next(); v.text = value(); optionAt = at; });
            }
            string Pct(float v) => $"{Mathf.RoundToInt(v * 100)}%"; float Step(float v, float step, float max, float min = 0) => v + step > max + 0.001f ? min : v + step;
            Row("난이도", () => Settings.Difficulty.Name, () => Settings.DifficultyIndex = (Settings.DifficultyIndex + 1) % Balance.Difficulties.Count);
            Row("자막 크기", () => new[] { "작게", "보통", "크게" }[Settings.Subtitle], () => Settings.Subtitle = (Settings.Subtitle + 1) % 3);
            Row("화면 흔들림", () => Pct(Settings.Shake), () => Settings.Shake = Step(Settings.Shake, 0.25f, 1)); Row("조준 보정", () => Pct(Settings.Assist), () => Settings.Assist = Step(Settings.Assist, 0.25f, 1));
            Row("마우스 감도", () => Pct(Settings.Mouse), () => Settings.Mouse = Step(Settings.Mouse, 0.2f, 2.4f, 0.2f)); Row("패드 감도", () => Pct(Settings.Pad), () => Settings.Pad = Step(Settings.Pad, 0.2f, 2, 0.4f)); Row("위아래 반전", () => Settings.InvertY ? "켬" : "끔", () => Settings.InvertY = !Settings.InvertY);
            Row("배경 음악", () => Pct(Settings.Music), () => Settings.Music = Step(Settings.Music, 0.1f, 1)); Row("효과음", () => Pct(Settings.Effects), () => Settings.Effects = Step(Settings.Effects, 0.1f, 1)); Row("기체 경보", () => new[] { "끔", "소리만", "소리와 음성" }[Settings.Alarm], () => Settings.Alarm = (Settings.Alarm + 1) % 3); Row("적 표시 색", () => Settings.BlueEnemies ? "파랑" : "빨강", () => Settings.BlueEnemies = !Settings.BlueEnemies); Row("전체 화면", () => Settings.Fullscreen ? "켬" : "끔", () => { Settings.Fullscreen = !Settings.Fullscreen; Settings.Apply(); });
            m.Add("돌아가기", 300, 288 - row * 57 - 14, () => { Settings.Apply(); back(); }); m.Link();
        }
        public static void Pause()
        {
            Time.timeScale = 0; AudioListener.pause = true; Game.Mouse(true); var m = I; var p = m.Page(0.6f, true); var L = new Vector2(0, 0.5f); Ui.Label(p, "일시 정지", 60, Ui.Text, L, new Vector2(120, 250), new Vector2(700, 80), TextAnchor.MiddleLeft, true);
            m.Add("계속하기", 122, 110, Resume); m.Add("체크포인트부터 다시", 122, 44, () => { Leave(); Game.Battle(Game.Checkpoint, ""); }); m.Add("설정", 122, -22, () => Options(Pause)); m.Add("제목 화면으로", 122, -88, () => { Leave(); Game.Hangar(Game.HangarPart.Title); });
            var keys = new[] { ("move", "이동"), ("dash", "누르기: 대시 · 유지: 부스트"), ("jump", "누르기: 점프 · 유지: 호버"), ("fire", "빔 라이플"), ("saber", "빔 세이버"), ("pod", "유도 바주카"), ("coolant", "냉각 탱크"), ("vent", "방열판 열기"), ("focus", "세아에게 집중 공격 지시") }; if (MissionSpec.Now.Quiet) keys = new[] { ("move", "걷기 · 크레인 움직이기"), ("saber", "갈고리 걸기 · 스위치 올리기") };
            else if (MissionSpec.OnB1) keys = new[] { ("move", "이동"), ("dash", "누르기: 대시 · 유지: 부스트"), ("jump", "누르기: 점프 · 유지: 호버"), ("fire", "마크스맨"), ("saber", "블레이드"), ("vent", "탄창 갈기") };
            for (int i = 0; i < keys.Length; i++) { Ui.Label(p, GameInput.Key(keys[i].Item1), 24, Ui.Teal, new Vector2(1, 0.5f), new Vector2(-560, 190 - i * 46), new Vector2(260, 36), TextAnchor.MiddleRight, true); Ui.Label(p, keys[i].Item2, 24, Ui.Text, new Vector2(1, 0.5f), new Vector2(-100, 190 - i * 46), new Vector2(430, 36), TextAnchor.MiddleLeft); }
            m.Link();
        }
        static void Leave() { Close(); Time.timeScale = 1; AudioListener.pause = false; }
        public static void Resume() { Settings.Apply(); Leave(); Game.Mouse(false); }
        public static void Failed(string why, string tip)
        {
            Game.Mouse(true); var m = I; var p = m.Page(0.72f, true); var L = new Vector2(0, 0.5f); Ui.Label(p, why, 60, Ui.Red, L, new Vector2(120, 272), new Vector2(1200, 80), TextAnchor.MiddleLeft, true); Ui.Label(p, tip, 25, Ui.Dim, L, new Vector2(124, 160), new Vector2(1000, 70), TextAnchor.UpperLeft);
            m.Add(MissionSpec.Now.Point(Game.Checkpoint) is string from ? from + "부터 다시" : "다시 시도", 122, 60, () => { Close(); Game.Battle(Game.Checkpoint, ""); }); if (Settings.DifficultyIndex > 0) m.Add("난이도를 낮추고 다시", 122, -6, () => { Settings.DifficultyIndex--; Settings.Apply(); Close(); Game.Battle(Game.Checkpoint, ""); }); m.Add("제목 화면으로", 122, Settings.DifficultyIndex > 0 ? -72 : -6, () => { Close(); Game.Hangar(Game.HangarPart.Title); }); m.Link();
        }
        public static void Result()
        {
            Game.Mouse(true); var m = I; var p = m.Page(0.55f, true); var L = new Vector2(0, 0.5f); var r = Game.Last; var spec = MissionSpec.Now; Ui.Label(p, spec.Name + " 끝", 52, Ui.Text, L, new Vector2(120, 330), new Vector2(1200, 80), TextAnchor.MiddleLeft, true);
            var rows = new List<(string, string)> { ("걸린 시간", Clock(r.Time)) }; if (r.Guarded != null) rows.AddRange(r.Guarded); if (!spec.Quiet && r.B1) rows.AddRange(new[] { ("탄 기체", "B1"), ("남은 내구", $"{Mathf.RoundToInt(r.HP * 100)}%"), ("쏜 탄", $"{r.Shots}발"), ("탄창 갈기", $"{r.Reloads}번") }); else if (!spec.Quiet) rows.AddRange(new[] { ("남은 내구", $"{Mathf.RoundToInt(r.HP * 100)}%"), ("가장 높은 열", $"{r.MaxHeat}%"), ("70%를 넘겨 쏜 사격", $"{r.Hot}번"), ("과열", $"{r.Overheats}번") });
            if (spec.Number == "06") rows.Add(("방열판을 맞힌 사격", $"{r.Weak}번")); if (!spec.Quiet) { if (spec.Number != "08") rows.Add(("앉힌 기체", $"{r.Legs}기")); rows.Add(("다시 시도", $"{r.Tries}번")); } float end = 246 - rows.Count * 44;
            for (int i = 0; i < rows.Count; i++) { Ui.Label(p, rows[i].Item1, 26, Ui.Dim, L, new Vector2(124, 246 - i * 44), new Vector2(380, 36), TextAnchor.MiddleLeft); Ui.Label(p, rows[i].Item2, 26, Ui.Text, L, new Vector2(470, 246 - i * 44), new Vector2(300, 36), TextAnchor.MiddleLeft, true); }
            Ui.Label(p, spec.Ending, 27, Ui.Amber, L, new Vector2(124, end - 26), new Vector2(900, 40), TextAnchor.MiddleLeft); var next = MissionSpec.After(spec.Number); float y = end - 96;
            if (next != null) { m.Add($"다음 미션 — {next.Name}", 122, y, () => Begin(next), 560); y -= 66; } else { Ui.Label(p, "여기까지가 지금 만든 분량입니다.", 22, Ui.Dim, L, new Vector2(124, end - 62), new Vector2(900, 34), TextAnchor.MiddleLeft); y -= 30; }
            m.Add(spec.Quiet ? "다시 하기" : "전투 다시 하기", 122, y, () => { Close(); Game.Tries = 0; Game.Battle("", spec.Place); }); m.Add("제목 화면으로", 122, y - 66, () => { Close(); Game.Hangar(Game.HangarPart.Title); }); m.Link();
        }
    }
}
