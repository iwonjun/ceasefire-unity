using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>5번 미션 「남의 기체」: 준비 → 1차 교전 → 정비 → 2차 교전. 발전기나 카야의 기체를 잃으면 실패한다.</summary>
    public sealed class Mission05 : Mission
    {
        enum Stage { Prep, Wave1, Repair, Wave2 }
        Stage now; Generator generator;
        public override string StageName => now.ToString(); protected override bool Fighting => now != Stage.Prep;
        protected override string MechTip => "조준선이 켜지면 옆으로 대시하십시오. 체력이 낮으면 서쪽 수리 구역에서 고칠 수 있습니다.";
        public override Vector3? Errand => now == Stage.Repair ? RepairZone.I.transform.position : generator.transform.position + Vector3.forward * 9;

        IEnumerator Start()
        {
            marks = MapMarkers.I; Nav.Build(new Bounds(new Vector3(0, 5, 86), new Vector3(110, 50, 220))); bool second = Game.Checkpoint == "wave2";
            generator = GameObject.Find("Generator").AddComponent<Generator>(); generator.Label = "발전기"; generator.Setup(Balance.GeneratorHP); generator.Scale = Settings.Difficulty.Generator; Sound.Loop("generator_loop", generator.transform, 0.5f);
            if (second && Settings.Save.checkpoint == "wave2") generator.Set(Mathf.Max(0.35f, Settings.Save.generator));
            var rz = marks.One("repair"); new GameObject("RepairZone").AddComponent<RepairZone>().transform.position = rz.At;
            var start = marks.One("start"); Enter(second ? rz.At + new Vector3(4, 0.3f, 0) : start.At + Vector3.up * 0.2f, start.Look, !second);
            var post = marks.One("ally"); var b1 = Instantiate(GameAssets.Prefab("B1_S"), post.At + Vector3.up * 0.1f, post.Look); b1.name = "B1_Sea"; ally = b1.AddComponent<AllyPilot>(); // 2번기
            View(second ? 28 : 0); me.Heat.OnVentStart += () => vented = true; Rain.Begin(cam.transform); Sound.Ambience("rain_loop", 0.42f);
            generator.OnHurt += () => { if (generator.Ratio < 0.5f && now != Stage.Prep) Radio.Say("genHalf", 3, 6); }; generator.OnDestroyed += () => StartCoroutine(Lose("failGen", "발전기 정지", "돌격기 한 대는 늘 발전기를 노립니다. 쏘아 맞히면 이쪽을 봅니다."));
            if (second) foreach (var id in new[] { "fast", "hot", "graze", "vent", "vented", "cannon" }) Radio.Mute(id);
            while (Game.Busy) yield return null; began = Time.time; if (!second) { StartCoroutine(FirstVent()); yield return Prep(); if (!Alive) yield break; yield return Fight("wave1", new[] { "R21", "R21", "R22" }); if (!Alive) yield break; yield return Repair(); }
            if (!Alive) yield break; yield return Fight("wave2", new[] { "R21", "R21", "R21", "R22" }); if (!Alive) yield break; yield return Win();
        }

        IEnumerator Prep()
        {
            now = Stage.Prep; hud.Big($"{Story.Now.Number}  {Story.Now.Title}", $"{Story.Now.Place}  ·  B2 (RX-02)", 3.6f); hud.Goal("발전기 앞으로 이동", "북문까지 직선 80미터"); Radio.Say("prep"); var front = generator.transform.position + Vector3.forward * 8; hud.Point(front, "방어선");
            string[] tips = { $"{GameInput.Key("move")} 이동 · {GameInput.Key("dash")} 부스트 · {GameInput.Key("roll")} 구르기", Player.Live ? $"{GameInput.Key("fire")} 기관단총 — 열은 없지만 들고 온 탄이 전부다. 떨어지면 총을 버린다" : $"{GameInput.Key("fire")} 빔 라이플 — 쏠 때마다 열이 오른다. 70%를 넘기면 더 세다", $"{GameInput.Key("aim")} 누르고 있으면 정조준 — 탄이 모인다. 휠로 배율을 바꾼다. 머리가 약하다", $"부스트로 부딪친다 — 총이면 어깨로 들이받아 적을 멈추고, 칼이면 두 손으로 찌른다", Player.Live ? $"{GameInput.Key("vent")} 탄창 갈기 — 남은 탄은 버려지지 않는다" : $"{GameInput.Key("vent")} 방열판 열기 — 빨리 식지만 그동안 약해진다", $"{GameInput.Key("saber")} 세이버 · {GameInput.Key("swap")} 총과 칼 바꿔 들기 · {GameInput.Key("focus")} 세아에게 집중 공격", $"{GameInput.Key("missile")} 누르고 있으면 적을 잡고, 놓으면 다연장 미사일 · {GameInput.Key("flare")} 채프 · 플레어" };
            float until = Time.time + 41; int tip = 0; float nextTip = Time.time + 1.5f; while (Time.time < until) { if (tip < tips.Length && Time.time > nextTip) { hud.Hint(tips[tip++], 6.4f); nextTip = Time.time + 7; } if (Flat(me.transform.position - front) < 13 && Time.time > began + 14 && !Radio.Busy) break; yield return null; }
            hud.Point(null, "");
        }
        /// <summary>처음 방열판을 여는 동안 총소리와 음악이 멀어지고 김 소리만 남는다. 유리의 말이 끝나면 돌아온다</summary>
        IEnumerator FirstVent()
        {
            while (!(Fighting && me.Heat.Venting)) yield return null; float from = Time.time; while (Alive && Time.time < from + 14 && (me.Heat.Venting || Radio.Busy)) { Sound.Lull(0.35f, 0.2f); yield return null; }
        }
        IEnumerator Fight(string wave, string[] who)
        {
            now = wave == "wave1" ? Stage.Wave1 : Stage.Wave2; Radio.Say(wave, 2); Sound.Music("music_battle", 0.62f); hud.Big(wave == "wave1" ? "1차 교전" : "2차 교전", "발전기를 지키고 적을 모두 멈추십시오", 2.8f); ally.Active = true;
            if (wave == "wave2") yield return new WaitForSeconds(4); var from = marks.All(wave); var hold = marks.All("hold"); int rifles = 0;
            for (int i = 0; i < who.Length; i++) { var p = from[i]; var post = who[i] == "R22" ? hold[wave == "wave1" ? 2 : 3 + i % 2].At : hold[i % 3].At; Watch(EnemyPilot.Spawn(who[i], p.At + Vector3.up * 0.2f, p.Look, post, who[i] == "R21" && rifles++ == 0)); yield return new WaitForSeconds(0.35f); }
            Horde(null, wave == "wave1" ? 2 : 3, from[0], from[1]); bool told = false;
            while (Alive)
            {
                var left = EnemyPilot.All.Where(e => !e.Mech.Stopped).ToList(); hud.Goal("적을 모두 멈춘다", $"남은 적 {left.Count}"); if (left.Count == 0) break;
                if (left.Any(e => Vector3.Distance(e.transform.position, me.transform.position) < 75)) enemySeen = true;
                if (wave == "wave2" && !Radio.Said("legs")) { var r = left.FirstOrDefault(e => e.Spec.Id == "R21" && Vector3.Distance(e.transform.position, me.transform.position) < 40); if (r) Radio.Say("legs", 2, 6, false, Fill("side", Side(r.transform.position))); }
                if (wave == "wave2" && !told && left.Count == 1 && !Radio.Busy) { told = true; LastOne(left[0]); }
                yield return null;
            }
            ally.Active = Alive && wave == "wave2";
        }
        IEnumerator Repair()
        {
            now = Stage.Repair; Sound.Music("music_tension", 0.45f); hud.Big("전방 적 정지", "수리 구역에서 정비하십시오", 3); hud.Goal("수리 구역에서 정비", "서쪽 보급차 옆 초록 원"); var z = RepairZone.I.transform.position; hud.Point(z, "수리 구역"); Radio.Say("clear1", 2, 20); generator.Restore(0.55f);
            Settings.Save.mission = "05"; Settings.Save.checkpoint = "wave2"; Settings.Save.generator = generator.Ratio; Settings.SaveProgress(); Game.Checkpoint = "wave2"; Carry();
            float end = Time.time + 55, done = 0; while (Time.time < end && Alive) { hud.GoalSub($"서쪽 보급차 옆 초록 원 · 다음 적까지 {Mathf.CeilToInt(end - Time.time)}초"); bool fixedUp = me.HP >= me.MaxHP - 1 && me.LostLimbs == 0; done = fixedUp && !Radio.Busy ? done + Time.deltaTime : 0; if (done > 1.5f) break; yield return null; } hud.Point(null, ""); if (Alive && !vented && !Player.Live && end - Time.time > 6) yield return Try(Mathf.Min(end, Time.time + 14));
        }
        bool vented;
        /// <summary>아직 방열판을 연 적이 없으면 조용할 때 한 번 열어 보게 한다. 열면 기다리지 않고 다음으로 넘어간다</summary>
        IEnumerator Try(float end)
        {
            hud.Goal("방열판을 한 번 열어 본다", "여는 동안은 쏘지 못하고 장갑이 약해진다"); while (Alive && !vented && Time.time < end) { if (me.Heat.Ratio < 0.45f) me.Heat.Force(Mathf.MoveTowards(me.Heat.Ratio, 0.45f, 0.5f * Time.deltaTime)); hud.Hint($"{GameInput.Key("vent")} — 방열판 열기", 0.3f); if (GameInput.Bot && me.Heat.Ratio > 0.44f) me.Heat.Vent(true); yield return null; }
            if (!Alive || !vented) yield break; hud.Check(me.Center + Vector3.up * 2.4f, "방열"); while (Alive && me.Heat.Venting) yield return null; yield return new WaitForSeconds(0.6f);
        }
        IEnumerator Win()
        {
            Won = true; bool hot = heatAtDown > 70 && finishedByMe && !Player.Live; Radio.Clear(); Radio.Say(hot ? "finish" : "finishCool", 3, 5, false, Fill("last", heatAtDown.ToString())); Radio.Say("clear2", 2, 20); Sound.Music(null, 0); hud.Goal("임무 완료", ""); Record();
            Time.timeScale = 0.35f; yield return new WaitForSecondsRealtime(1.1f); Time.timeScale = 1; hud.Big("교전 종료", "", 4); while (Radio.Busy) yield return null; yield return new WaitForSeconds(1); Game.Hangar(Game.HangarPart.After, Story.Now.Back);
        }
    }
}
