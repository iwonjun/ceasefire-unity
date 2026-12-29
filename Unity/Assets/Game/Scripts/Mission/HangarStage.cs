using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ceasefire
{
    /// <summary>정비고: 제목 화면, 출격 전 대화, 전투 뒤 대화</summary>
    public sealed class HangarStage : MonoBehaviour
    {
        public static HangarStage I { get; private set; }
        public struct Shot { public Vector3 From, To; public float Fov; public Vector3 Drift; public Shot(Vector3 f, Vector3 t, float v, Vector3 d) { From = f; To = t; Fov = v; Drift = d; } }
        // 단위는 미터. 기체는 (0, 0.3, 10)에서 카메라 쪽(-Z)을 본다
        public static readonly Dictionary<string, Shot> Shots = new Dictionary<string, Shot>
        {
            ["title"] = new Shot(new Vector3(-3.6f, 1.7f, 1.2f), new Vector3(-2.3f, 3.5f, 10), 46, new Vector3(0.9f, 0.25f, 0)), ["wide"] = new Shot(new Vector3(6.8f, 3.4f, -7.5f), new Vector3(-0.6f, 3.2f, 10), 48, new Vector3(-0.8f, 0, 0.5f)),
            ["b2"] = new Shot(new Vector3(-3.4f, 1.6f, 1.6f), new Vector3(0.2f, 3.1f, 10), 44, new Vector3(0.6f, 0.15f, 0.3f)), ["b1"] = new Shot(new Vector3(-9.8f, 2.4f, 1.2f), new Vector3(-14.8f, 2.6f, 11), 44, new Vector3(-0.5f, 0.1f, 0.4f)),
            ["chest"] = new Shot(new Vector3(2.4f, 3.7f, 5.2f), new Vector3(0, 3.5f, 10), 38, new Vector3(-0.35f, 0.1f, 0.2f)), ["back"] = new Shot(new Vector3(4.4f, 4.6f, 14.6f), new Vector3(0, 3.6f, 10.6f), 44, new Vector3(-0.3f, 0.1f, 0.2f)),
            ["terminal"] = new Shot(new Vector3(14.6f, 3.3f, -5.1f), new Vector3(19.4f, 2.85f, -3.3f), 42, new Vector3(0.4f, 0, 0.14f)), ["mark"] = new Shot(new Vector3(-4.3f, 4.25f, 8.1f), new Vector3(-2.1f, 3.95f, 10.1f), 42, new Vector3(0.15f, 0.05f, 0.1f)), ["number"] = new Shot(new Vector3(-13.2f, 3.6f, 5.2f), new Vector3(-14.9f, 3.6f, 10.6f), 30, new Vector3(-0.2f, 0, 0.35f)), ["cockpit"] = new Shot(new Vector3(-1.5f, 4.5f, 6.4f), new Vector3(0, 3.9f, 10), 36, new Vector3(0.3f, -0.1f, 0.3f)),
        };
        Camera cam; Material call; GameObject callQuad; Shot now; float at; MechPose b2; Light lamp; float lampPower, nudge; DialogueView view; bool playing;

        void Awake() { I = this; cam = Camera.main; }
        void OnDestroy() { if (I == this) I = null; }
        void Start()
        {
            foreach (var p in FindObjectsByType<MechPose>(FindObjectsSortMode.None)) if (p.name == "RX02") b2 = p;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Spot && Mathf.Abs(l.transform.position.x) < 0.5f) { lamp = l; lampPower = l.intensity; }
            var t = GameObject.Find("HGR_Terminal").transform; callQuad = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(callQuad.GetComponent<Collider>()); callQuad.transform.SetPositionAndRotation(t.TransformPoint(Rbx.Point(0, 6.97f, 0.42f)), t.rotation * Rbx.Rx(-6 * Mathf.Deg2Rad)); callQuad.transform.localScale = new Vector3(4.9f, 3.1f, 1) * Rbx.Unit; call = new Material(GameAssets.Mat("FxCall")); callQuad.GetComponent<MeshRenderer>().sharedMaterial = call; callQuad.SetActive(false);
            if (Raining) Sound.Ambience("rain_loop", 0.16f); else Sound.Ambience("hangar_loop", 0.3f); Tune(0.5f); wall = Broadcast.Here(transform).Mount("pa_harven", HornAt, HornWay, 1.7f); Play(Game.Part); Dress();
        }
        /// <summary>결말 뒤에는 마지막 곡이 이어진다</summary>
        static void Tune(float volume) => Sound.Music(Game.Mission == "13" && Game.Part == Game.HangarPart.After ? "music_end" : "music_hangar", volume);
        static bool Raining => Game.Mission == "05" || Game.Mission == "04"; // 6번은 비가 그친 새벽에 시작한다
        /// <summary>이름 없는 자리를 비춘다. fresh가 아니면 흐르던 카메라를 이어 간다</summary>
        public void Hold(Shot shot, bool fresh = false) { now = shot; if (fresh) { at = 0; Bright.Cut(); } }
        public void Nudge(float x) => nudge = x;
        public void Look(string id) { if (!Shots.TryGetValue(id, out now)) now = Shots["wide"]; at = 0; Bright.Cut(); }
        void LateUpdate()
        {
            at += Time.unscaledDeltaTime; float k = 1 - Mathf.Exp(-at * 0.12f); var from = now.From + now.Drift * k; from.y += Mathf.Sin(Time.unscaledTime * 0.7f) * 0.015f + nudge; cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(now.To - from)); cam.fieldOfView = now.Fov;
            if (lamp) { float n = Mathf.PerlinNoise(Time.time * 7, 3); lamp.intensity = lampPower * (n > 0.78f && Mathf.PerlinNoise(Time.time * 0.35f, 8) > 0.6f ? 0.45f : 1); } // 백열등이 가끔 깜빡인다
            bool hot = Game.Part == Game.HangarPart.After && Game.Mission == "05"; if (b2) b2.Venting = hot; if (b2 && hot) { var r = b2.GetComponent<MechRig>(); foreach (var v in new[] { r["VentL"], r["VentR"] }) if (v) Fx.Steam(v.position + v.up * 0.4f, Vector3.up * 1.2f - b2.transform.forward * 0.3f, Time.deltaTime * 14); }
        }
        public void Play(Game.HangarPart part)
        {
            Game.Part = part; if (playing) return; Legs();
            if (part == Game.HangarPart.Title) { Sound.Music("music_title", 0.55f); Look("title"); Menus.Title(); return; }
            Game.Mouse(false); StartCoroutine(part == Game.HangarPart.Briefing ? Before() : After());
        }
        /// <summary>카야의 기체에 고른 도색과 마크를 입힌다. 왼쪽에 온전한 B1이 서 있으면 7번까지는 세아의 것이다</summary>
        public void Dress()
        {
            if (b2) { Paints.Dress(b2.GetComponent<MechRig>()); b2.GetComponent<MechRig>().Hold(Settings.Save.gun == "smg"); } if (bull) Paints.Dress(bull.GetComponent<MechRig>()); if (whole && whole.name.StartsWith("B1_H")) Paints.Dress(whole.GetComponent<MechRig>());
            foreach (var r in FindObjectsByType<MechRig>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (r.name == "B1_Repair") Paints.Dress(r);
        }
        /// <summary>무장을 고르는 동안 B2가 그 총을 들어 보인다</summary>
        public void Show(bool live) { if (b2) b2.GetComponent<MechRig>().Hold(live); }
        /// <summary>정비고 이야기 한 편. 이야기의 때에 맞는 정비고를 차려 놓고, 끝나면 목록으로 돌아간다</summary>
        public void Tell(Talk t) { if (playing) return; Game.Mouse(false); StartCoroutine(Telling(t)); }
        IEnumerator Telling(Talk t)
        {
            playing = true; string was = Game.Mission; bool had = t.Heard; yield return Game.Shade(1, 0.5f); Game.Mission = t.Stage.Substring(0, 2); Game.Part = t.Stage.EndsWith("after") ? Game.HangarPart.After : Game.HangarPart.Briefing; Legs(); Dress(); Look("wide"); Sound.Music("music_talk", 0.42f); if (t.Lines[0].Cam is string c && !c.StartsWith("still:")) Look(c);
            yield return Game.Shade(0, 0.6f); var card = Card(t.Lines.Count > 0 ? Story.Now.Who(t.Who).Name : "", t.Title, t.Time); yield return new WaitForSecondsRealtime(GameInput.Bot ? 0.6f : 2.6f); yield return FadeOut(card); yield return View().Play(t.Lines);
            Talks.Hear(t); yield return Game.Shade(1, 0.6f); Game.Mission = was; Game.Part = Game.HangarPart.Title; Legs(); Dress(); Look("title"); View().Clear(); Sound.Music("music_title", 0.55f); playing = false; Game.Mouse(true); if (had) Menus.Stories(); else Menus.Got(t); yield return Game.Shade(0, 0.6f);
        }
        GameObject whole, bull, cargo; Vector3 side; Quaternion turned;
        static bool Early(string number) => string.CompareOrdinal(number, "05") < 0; // 유리가 07소대에 오기 전
        GameObject Stand(string name, Vector3 at, Quaternion look) { var g = Instantiate(GameAssets.Prefab(name), at, look); g.name = name + "_Hangar"; g.GetComponent<CharacterController>().enabled = false; return g; }
        /// <summary>
        /// 가운데와 왼쪽 자리에 누가 서 있는지. 4번을 마치기 전에는 가운데가 카야의 B1이고 왼쪽이 세아의 B1이다. 3번 뒤에는 다리를 잃은 B1이 가운데 매달려 있고,
        /// 4번 뒤에는 번호 없는 검은 기체가 가운데 무릎을 꿇는다. 8번부터는 카야의 B1에 새 다리가 달려 있다
        /// </summary>
        void Legs()
        {
            string n = Game.Mission; bool early = Early(n) && Game.Part != Game.HangarPart.Title, after = Game.Part == Game.HangarPart.After, cut = early && after && n == "03", caught = early && after && n == "04", mine = early && !cut && !caught; if (!b2) return; var mid = b2.transform; b2.gameObject.SetActive(!early);
            if (mine && !bull) bull = Stand("B1", mid.position, mid.rotation); if (bull) bull.SetActive(mine); if (caught && !cargo) { cargo = Stand("RX02_0", mid.position, mid.rotation); cargo.GetComponent<MechPose>().Kneeling = true; } if (cargo) cargo.SetActive(caught);
            foreach (var r in FindObjectsByType<MechRig>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (r.name == "B1_Repair")
                {
                    if (side == default) { side = r.transform.position; turned = r.transform.rotation; } bool sound = early && !caught || !early && string.CompareOrdinal(n, "08") >= 0; r.gameObject.SetActive(cut || !sound); r.transform.SetPositionAndRotation(cut ? new Vector3(mid.position.x, side.y, mid.position.z) : side, cut ? mid.rotation : turned);
                    if (sound && !whole) whole = Stand(early ? "B1_S" : "B1", side, turned); if (whole) { if (sound && early != whole.name.StartsWith("B1_S")) { Destroy(whole); whole = Stand(early ? "B1_S" : "B1", side, turned); } whole.SetActive(sound); }
                }
        }
        void Call(bool on) { callQuad.SetActive(on); View().OnScreen = on ? "yuri" : null; if (on) Face("calm"); }
        void Face(string mood) { var a = Portraits.Get("yuri", mood); if (!a) return; call.mainTexture = a; call.SetVector("_Frame", Portraits.Frame("yuri", a, 2.5f)); }
        /// <summary>고른 답을 저장한다. 정비고와 야외의 대화가 함께 쓴다</summary>
        public static void Picked(string what, string id) { Settings.Save.Choose(Game.Mission, what, id); Settings.SaveProgress(); }
        DialogueView View() { if (!view) { view = DialogueView.Create(); view.OnCamera = Look; view.OnPick = Picked; view.OnLine = l => { if (l.Who == "yuri") Face(l.Mood); }; view.OnAction = id => id == "wire" ? WiringScene.Run(this, view) : id == "echo" ? RecordView.Echo() : id == "hammer" ? RecordView.Hammer() : id == "tape" ? Tape() : id == "table" ? Table() : id == "lamp" ? Lamp() : id == "seven" ? Seven() : id == "night" ? Night() : id == "broadcast" ? OnAir() : id == "slam" ? Slam() : id == "gaze" ? Gaze() : id == "morrow" ? Morrow() : null; } return view; }
        IEnumerator Before()
        {
            playing = true; var s = Story.Now; if (s.Straight) { Settings.Save.mission = s.Number; Settings.SaveProgress(); Game.Tries = 0; Game.Battle("", s.Go); yield break; } Look("wide"); if (Raining) Sound.Ambience("rain_loop", 0.16f); else Sound.Ambience("hangar_loop", 0.3f); Sound.Music("music_hangar", 0.5f); var card = Card(s.Number, s.Title, s.Place + "\n" + s.Time); yield return new WaitForSecondsRealtime(GameInput.Bot ? 1.2f : 3.2f); yield return FadeOut(card);
            var v = View(); yield return v.Play(s.Scene("briefing")); bool here = Here(s.Number) || Early(s.Number); if (!here) Call(true); yield return v.Play(s.Scene("sortie")); Call(false); if (MissionSpec.Picks && (!GameInput.Bot || Menus.Ask)) { bool chosen = false; v.Clear(); Menus.Guns(() => chosen = true); while (!chosen) yield return null; Game.Mouse(false); } Sound.Music("music_hangar", 0); Settings.Save.mission = s.Number; Settings.SaveProgress(); Game.Tries = 0; Game.Battle("", s.Go);
        }
        /// <summary>9번부터는 유리가 단말이 아니라 정비고 안에 있다</summary>
        static bool Here(string number) => string.CompareOrdinal(number, "09") >= 0;
        IEnumerator After()
        {
            playing = true; bool late = Early(Story.Now.Number) || Story.Now.Straight || Story.Now.Number == "08" || Here(Story.Now.Number); /* 8번 뒤에는 유리가 정비고에 와 있다 */ Look(late ? "chest" : "b2"); if (late) Tune(0.3f); else Call(true); yield return new WaitForSecondsRealtime(late ? 0.1f : 1.4f); /* 7번 뒤에는 유리가 나중에 불려 온다 */ yield return View().Play(Story.Now.Scene("after")); Call(false); yield return Game.Shade(1, 1.2f); Lights(true); if (desk > 0) { lampPower = desk; desk = nudge = 0; Sound.Ambience("hangar_loop", 0.3f); } /* 장면을 넘겨도 불과 소리는 제자리로 온다 */ yield return new WaitForSecondsRealtime(0.5f); if (Game.Mission != "13") Sound.Music("music_title", 0.55f); Look("title"); playing = false; Menus.Result(); yield return Game.Shade(0, 1f);
        }
        /// <summary>1번. 어깨의 07을 올려다보다가 한 걸음 물러난다. 걷는 사람의 눈으로 본다</summary>
        IEnumerator Seven()
        {
            Vector3 from = Number + new Vector3(0.75f, -0.1f, -2.2f), away = Number + new Vector3(1.6f, -1.5f, -5.4f); Hold(new Shot(from, Number, 36, Vector3.zero), true); yield return StillActs.Wait(1.8f); Sound.Ui("step_3", 0.12f); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.9f) { float k = Mathf.SmoothStep(0, 1, t); Hold(new Shot(Vector3.Lerp(from, away, k), Number + Vector3.down * (0.5f * k), Mathf.Lerp(36, 46, k), Vector3.zero)); yield return null; } yield return StillActs.Wait(1.7f);
        }
        static readonly Vector3 Number = new Vector3(0.35f, 4.35f, 9.3f); // 가운데 선 B1의 가슴에 적힌 07
        List<(Light Light, float Power)> dimmed; float sky, bulb;
        /// <summary>1번. 불 꺼진 정비고. 어깨의 숫자로 다가가다가 닿기 전에 멈추고, 물러난다</summary>
        IEnumerator Night()
        {
            Lights(false); Sound.Ambience("hangar_loop", 0.12f); Vector3 to = Number, a = to + new Vector3(1.4f, -2.5f, -6.8f), b = to + new Vector3(0.5f, -0.6f, -1.9f), c = to + new Vector3(0.65f, -0.9f, -2.8f); Hold(new Shot(a, to, 42, Vector3.zero), true); yield return StillActs.Wait(1.2f);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 3.6f) { float k = Mathf.SmoothStep(0, 1, t); Hold(new Shot(Vector3.Lerp(a, b, k), to, Mathf.Lerp(42, 36, k), Vector3.zero)); yield return null; } yield return StillActs.Wait(1.5f); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 1.5f) { Hold(new Shot(Vector3.Lerp(b, c, Mathf.SmoothStep(0, 1, t)), to, 36, Vector3.zero)); yield return null; } yield return StillActs.Wait(1.2f);
        }
        /// <summary>벽의 확성기가 걸린 자리와 향하는 쪽</summary>
        static readonly Vector3 HornAt = new Vector3(15.6f, 5.6f, -1.2f), HornWay = new Vector3(-0.75f, -0.3f, -0.6f); Transform wall;
        /// <summary>8번. 어두운 정비고에서 벽의 확성기가 저절로 켜진다. 밑에서 올려다본다</summary>
        IEnumerator OnAir()
        {
            Lights(false); Sound.Music(null, 0); Sound.Ambience("hangar_loop", 0.1f); yield return StillActs.Wait(1); var way = wall.forward; var side = Vector3.Cross(Vector3.up, way).normalized; Pilot(way, side); pilot.SetActive(false); Hold(new Shot(HornAt + way * 2.3f + side * 3 + Vector3.down * 1.2f, HornAt - way * 0.1f, 32, way * -0.5f - side * 0.5f), true); yield return StillActs.Wait(0.7f); pilot.SetActive(true); Sound.Ui("relay", 0.3f); yield return StillActs.Pa(View(), "on");
        }
        GameObject pilot;
        /// <summary>확성기의 붉은 전원 표시등과, 창에서 들어와 나팔의 테두리를 긋는 빛</summary>
        void Pilot(Vector3 way, Vector3 side)
        {
            if (pilot) Destroy(pilot); foreach (var old in wall.GetComponentsInChildren<Light>()) Destroy(old.gameObject); var red = new Color(1, 0.2f, 0.12f); pilot = new GameObject("Pilot"); pilot.transform.SetParent(wall, false); pilot.transform.position = HornAt - way * 0.45f + side * 0.3f; pilot.transform.rotation = Quaternion.LookRotation(-side); Torch.Disc(pilot.transform, 0.07f, red, 9); Torch.Disc(pilot.transform, 0.4f, red, 0.5f); var l = pilot.AddComponent<Light>(); l.type = LightType.Point; l.color = red; l.range = 2.2f; l.intensity = 2;
            var rim = new GameObject("Moon").AddComponent<Light>(); rim.transform.SetParent(wall, false); rim.transform.position = HornAt + way * 1.6f + side * 2.6f + Vector3.up * 2.4f; rim.transform.rotation = Quaternion.LookRotation(HornAt - rim.transform.position); rim.type = LightType.Spot; rim.spotAngle = 40; rim.range = 9; rim.intensity = 70; rim.color = new Color(0.62f, 0.76f, 1);
        }
        /// <summary>8번. 니나가 콘솔을 내리친다. 화면이 튀고, 아무도 끄지 않던 방송이 끊긴다</summary>
        IEnumerator Slam()
        {
            Look("terminal"); yield return StillActs.Wait(0.35f); Sound.Ui("ram_hit", 0.55f); Sound.Ui("part_break", 0.16f); if (View().Air) View().Air.Cut(); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.5f) { nudge = -0.11f * Mathf.Sin(t * Mathf.PI * 5) * (1 - t) * (1 - t); yield return null; } nudge = 0; yield return StillActs.Wait(1.5f);
        }
        /// <summary>8번. 세아의 눈이 카야의 기체, 유리가 앉은 배선반 쪽, 니나의 자리를 차례로 지나 제자리로 온다</summary>
        IEnumerator Gaze() { foreach (var id in new[] { "b2", "back", "terminal" }) { Look(id); yield return StillActs.Wait(1.35f); } Look("b1"); yield return StillActs.Wait(0.7f); }
        /// <summary>8번. 하룻밤이 지난다. 화면이 어두워진 사이에 정비고의 등이 돌아온다</summary>
        IEnumerator Morrow() { yield return Game.Shade(1, 0.7f); if (View().Air) { Destroy(View().Air.gameObject); View().Air = null; } Lights(true); Tune(0.3f); Look("terminal"); yield return new WaitForSecondsRealtime(0.5f); yield return Game.Shade(0, 0.8f); }
        /// <summary>정비고의 등을 끄거나 되돌린다</summary>
        void Lights(bool on)
        {
            if (on && wall) foreach (var l in wall.GetComponentsInChildren<Light>()) l.gameObject.SetActive(false);
            if (!on && dimmed == null) { dimmed = new List<(Light, float)>(); bulb = lampPower; sky = RenderSettings.ambientIntensity; foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) { dimmed.Add((l, l == lamp ? lampPower : l.intensity)); l.intensity *= 0.1f; } lampPower *= 0.24f; RenderSettings.ambientIntensity = sky * 0.5f; }
            else if (on && dimmed != null) { foreach (var (l, p) in dimmed) if (l) l.intensity = p; lampPower = bulb; RenderSettings.ambientIntensity = sky; dimmed = null; Sound.Ambience("hangar_loop", 0.3f); }
        }
        float desk; // 탁자의 등을 켜기 전에 재어 둔 밝기
        /// <summary>7번. 기록 장치를 탁자에 놓는다. 공구 소리가 잦아든다. 탁자의 등은 아직 꺼져 있다</summary>
        IEnumerator Table() { Sound.Ambience("hangar_loop", 0.06f); if (desk == 0) { desk = lampPower; lampPower *= 0.55f; } Sound.Ui("ram_hit", 0.1f); yield return StillActs.Wait(1.5f); }
        /// <summary>7번. 마르타가 탁자의 등을 켠다. 딸깍 소리에 화면이 움찔한다</summary>
        IEnumerator Lamp() { yield return StillActs.Wait(0.5f); Sound.Ui("relay", 1); if (desk > 0) lampPower = desk * 1.2f; for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.45f) { nudge = -0.07f * Mathf.Sin(t * Mathf.PI) * (1 - t); yield return null; } nudge = 0; yield return StillActs.Wait(1.2f); }
        /// <summary>기록 장치를 켠다. 유리의 얼굴도 단말에 떠 있다. 세 발의 간격은 6번의 봉인 기록과 같다</summary>
        IEnumerator Tape()
        {
            // 듣는 동안 카메라가 아주 천천히 기체 쪽으로 다가간다
            Vector3 from = cam.transform.position, look = now.To, near = new Vector3(2.9f, 2.7f, 0.6f), chest = new Vector3(0, 3.7f, 10); float wide = now.Fov, gone = 0; IEnumerator Still(float s) { while (s > 0) { s -= Time.unscaledDeltaTime; gone += Time.unscaledDeltaTime; float k = Mathf.SmoothStep(0, 1, gone / 26); Hold(new Shot(Vector3.Lerp(from, near, k), Vector3.Lerp(look, chest, k), Mathf.Lerp(wide, 42, k), Vector3.zero)); yield return null; } }
            Call(true); Sound.Music(null, 0); Sound.Ui("plug", 0.5f); yield return Still(0.5f); var air = Sound.Loop("wind_loop", View().transform, 0.3f, true); /* 대화 화면에 매달아 두면 장면을 넘길 때 함께 멎는다 */ AudioSource hum = null; int n = 0;
            foreach (var l in Story.Now.Scene("tape")) { if (++n == 4) hum = Sound.Loop("hum_loop", View().transform, 0.3f, true); yield return Still(l.Wait); View().Prompt(null, l.Text, ""); Sound.Ui("radio", 0.4f); yield return Still(1.1f + l.Text.Length * 0.072f); View().Prompt(null, "", ""); }
            yield return Still(0.7f); for (int i = 0; i < 3; i++) { Sound.Ui("shot_far", 0.85f); if (i < 2) yield return Still(Story.Record.Gap); } Destroy(hum.gameObject); yield return Still(0.7f); Destroy(air.gameObject); Sound.Ui("plug", 0.7f); yield return Still(1.4f); Sound.Music("music_hangar", 0.22f);
        }
        static CanvasGroup Card(string number, string title, string sub)
        {
            var c = Ui.Canvas("TitleCard", 30); var g = c.gameObject.AddComponent<CanvasGroup>(); var L = new Vector2(0, 0.5f); Ui.Panel(c.transform, "Bar", L, new Vector2(118, 20), new Vector2(6, 170), Ui.Teal); Ui.Label(c.transform, number, 36, Ui.Teal, L, new Vector2(150, 82), new Vector2(300, 44), TextAnchor.MiddleLeft, true); Ui.Label(c.transform, title, 78, Ui.Text, L, new Vector2(146, 16), new Vector2(1200, 100), TextAnchor.MiddleLeft, true); Ui.Label(c.transform, sub, 25, Ui.Dim, L, new Vector2(150, -62), new Vector2(1000, 80)); return g;
        }
        static IEnumerator FadeOut(CanvasGroup g) { while (g.alpha > 0) { g.alpha -= Time.unscaledDeltaTime * 2; yield return null; } Destroy(g.gameObject); }
    }
}
