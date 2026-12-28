using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 조종석의 경보. 전투기처럼 신호음(RWR)이 먼저고, 음성은 꼭 필요한 영어 낱말만 한다: Evade, Missile, Lock, Warning, Caution, Bingo, Low, Out.
    /// 총포와 유도탄은 음높이로 가르고, 유도탄은 조준 → 발사 → 쫓아옴(되풀이) → 코앞(이어지는 소리, 화면의 M) 차례로 알린다.
    /// 무엇을 말할지만 정한다. 차례와 끼어들기는 Callouts가, 소리는 Sound가 맡는다. PlayerPilot이 스스로 붙인다.
    /// </summary>
    public sealed class Alarms : MonoBehaviour
    {
        public static Alarms I { get; private set; }
        /// <summary>화면에 띄울 말. 소리를 끄거나 듣지 못해도 같은 것을 알 수 있다</summary>
        public string Caption => Marked ? "M  " + (Time.time < captionUntil && caption != "" ? caption : "미사일 접근") + (pilot.Flares > 0 ? $" — {GameInput.Key("flare")} 플레어" : "") : Time.time < captionUntil ? caption : ""; public bool Grave => Marked || grave; bool Marked => Time.time < markUntil; /// <summary>유도탄이 코앞까지 왔다</summary>
        public bool Active { get; private set; } /// <summary>이제까지 한 말. 시험이 읽는다</summary>
        public readonly List<string> Log = new List<string>(), Words = new List<string>(); public int Recycles { get; private set; }
        // 겨눔이 이만큼 차면 피하라고 한다. 대포와 빔의 조준이 굳기 바로 앞이다
        const float EvadeAt = 0.55f, NearRange = 15, NearClosing = 3, NearAngle = 55, HotAt = 0.85f, LowEN = 0.25f, ActiveRange = 30, Recycle = 0.45f;
        PlayerPilot pilot; Mech me; Callouts calls; AudioSource missiles; string caption = ""; float captionUntil, markUntil, beepAt, bootAt, lastHeat, lastEN, lastHP = 1; int lastRounds, flying; float samAt, recycleAt, aimSide, nearSide, missileSide; bool grave, warned, samWarned, evaded, contact, worn; readonly Dictionary<Ward, float> wards = new Dictionary<Ward, float>();
        float Pitch => pilot.B1 ? 0.93f : 1; // 두 기체의 목소리를 조금 다르게 한다

        void Awake()
        {
            I = this; pilot = GetComponent<PlayerPilot>(); me = pilot.Mech; calls = new Callouts(Length); missiles = Sound.Loop("tone_missile", transform, 0, true); lastEN = 1; lastRounds = pilot.Rounds; bootAt = Time.time + 2.5f;
            me.Heat.OnOverheat += () => Say("overheat"); me.Heat.OnVentEnd += () => { if (me.Heat.Value < 5) Say("cooled"); };
            pilot.OnEmpty += () => Say("ammoOut"); pilot.OnThrow += () => Say("gunOut"); me.OnBreak += (z, d) => { if (z != Zone.Core) Say(z == Zone.Legs ? "legs" : z == Zone.ArmL ? "armL" : z == Zone.ArmR ? "armR" : "head"); };
            // 기본 무장: 기만체가 줄고, 유도탄을 끌어가고, 미사일이 다시 채워진 것을 알린다
            pilot.OnFlare += left => { if (left <= 1) Say(left == 1 ? "flareLow" : "flareOut"); }; pilot.OnNoFlare += () => Say("flareOut"); pilot.OnFlareFill += () => { if (pilot.Flares == pilot.FlareMax) Say("flareFull"); }; pilot.OnDecoy += n => { markUntil = 0; missiles.volume = 0; calls.Drop("launch"); Say("decoy"); }; pilot.OnSwarmReady += () => Say("swarmReady");
            me.OnStop += d => { calls.Clear(); if (!Mission.I || !Mission.I.Over) Say("stop"); };
        }
        void OnDestroy() { if (I == this) I = null; Sound.Hush(); }
        float Length(CallSpec c, bool aloud) { var clip = !aloud || Settings.Alarm < 2 ? null : GameAssets.Clip(c.Clip); return clip ? c.Lead + clip.length / Pitch : 0.5f; }
        void Say(string id) => calls.Ask(id, Time.time);
        // 카메라가 보는 쪽을 기준으로 한 방향
        static float Bearing(Vector3 to) { float yaw = CameraRig.I ? CameraRig.I.Yaw : 0; return Vector3.SignedAngle(Quaternion.Euler(0, yaw, 0) * Vector3.forward, new Vector3(to.x, 0, to.z), Vector3.up); }
        float Pan(Vector3 at) => Mathf.Sin(Bearing(at - me.transform.position) * Mathf.Deg2Rad) * 0.7f;
        public static string Side(float angle) { float a = Mathf.Abs(angle); return a < 35 ? "Front" : a > 135 ? "Back" : angle < 0 ? "Left" : "Right"; }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0) return; var m = Mission.I; bool off = Settings.Alarm == 0 || m && (m.Talking || m.Over && !me.Stopped) || !pilot.Control && !me.Stopped;
            if (off) { if (calls.Now != null) Sound.Hush(); calls.Clear(); captionUntil = markUntil = 0; missiles.volume = 0; Active = false; flying = 0; Remember(); return; }
            if (me.Stopped) { missiles.volume = 0; Active = false; } else { Threats(); Foes(); Machine(); Guarded(); }
            Remember(); var c = calls.Step(Time.time); if (c == null) return;
            bool aloud = calls.Aloud && Settings.Alarm > 1; if (c.Tone != "") Sound.Ping(c.Tone, 0.7f, c.Group == "near" ? nearSide : c.Id == "launch" ? missileSide : c.Group == "aim" || c.Id == "sam" || c.Id == "evade" ? aimSide : 0); if (aloud) Sound.Speak(c.Clip, c.Lead, Pitch); else Sound.Hush();
            caption = c.Text; grave = c.Grave; if (aloud) Words.Add(c.Clip); captionUntil = c.Text == "" ? 0 : Time.time + Mathf.Max(1.4f, Length(c, calls.Aloud) + 0.5f); Log.Add(c.Id); if (GameInput.Bot) Debug.Log($"[CF] 경보 {Time.time:0.0} {c.Id}{(aloud ? " 말" : "")}");
        }
        // 총포의 겨눔은 높은 소리, 유도탄은 낮은 소리다. 소리는 위협이 있는 쪽에서 난다
        void Threats()
        {
            bool now = pilot.LockWarning, sam = now && pilot.MissileWarning; float t = Time.time, k = pilot.Threat; if (now) aimSide = Pan(pilot.WarnFrom); int n = Projectile.Chasing(me, out float near, out var at); if (n > 0) missileSide = Pan(at);
            if (now && !warned && !sam) Say("aim" + Side(Bearing(pilot.WarnFrom - me.transform.position))); if (sam && !samWarned) Say("sam");
            if (now && k > 0 && t >= beepAt) { Sound.Ping("tone_aim", Mathf.Lerp(0.45f, 0.75f, k), aimSide); beepAt = t + Mathf.Lerp(0.3f, 0.085f, k); } if (sam && n == 0 && t >= samAt) { Sound.Ping("tone_sam", 0.6f, aimSide); samAt = t + 0.28f; }
            if (k >= EvadeAt && !evaded) Say("evade"); evaded = k >= EvadeAt; warned = now; samWarned = sam;
            // 발사 → 쫓아오는 동안 되풀이 → 코앞
            Active = n > 0 && near < ActiveRange; if (Active) markUntil = t + 0.7f; if (n > flying) { Say("launch"); recycleAt = t + Recycle; } else if (n > 0 && !Active && t >= recycleAt) { Sound.Ping("tone_recycle", 0.65f, missileSide); recycleAt = t + Mathf.Lerp(0.2f, Recycle + 0.15f, near / 90); Recycles++; } /* 가까울수록 빨라진다 */ flying = n;
            missiles.volume = Mathf.MoveTowards(missiles.volume, Active ? 0.3f * Settings.AlarmVolume : 0, Time.deltaTime * 6); missiles.pitch = Mathf.Lerp(1.3f, 0.95f, near / ActiveRange); missiles.panStereo = missileSide;
        }
        // 적: 새로 나타난 무리, 보지 않는 쪽에서 다가오는 적, 칼을 든 적
        void Foes()
        {
            int foes = 0; EnemyPilot worst = null; float best = float.MaxValue;
            foreach (var e in EnemyPilot.All)
            {
                if (e.Mech.Stopped || !e.Active) continue; foes++; var to = e.transform.position - me.transform.position; to.y = 0; float d = to.magnitude; if (d > NearRange || d >= best) continue;
                bool closing = Vector3.Dot(me.Velocity - e.Mech.Velocity, to.normalized) > NearClosing; if (e.Slashing || closing && Mathf.Abs(Bearing(to)) > NearAngle) { best = d; worst = e; }
            }
            if (worst) nearSide = Pan(worst.transform.position); if (worst) Say("near" + Side(Bearing(worst.transform.position - me.transform.position))); if (foes > 0 && !contact) Say("contact"); contact = foes > 0;
        }
        void Machine()
        {
            float heat = me.Heat.Ratio, hp = me.HP / me.MaxHP, en = pilot.EN / Balance.EnMax; if (bootAt > 0 && Time.time > bootAt) { bootAt = 0; Say("boot"); }
            if (!me.Heat.Overheated && !me.Heat.Venting) { if (heat >= HotAt && lastHeat < HotAt) Say("hot"); else if (heat >= Balance.Overcharge && lastHeat < Balance.Overcharge) Say("charge"); }
            if (heat < 0.75f || me.Heat.Venting) calls.Drop("hot"); if (!me.Heat.Overheated) calls.Drop("overheat"); // 이미 식었으면 말하지 않는다
            if (en <= 0.001f && lastEN > 0.001f) Say("enOut"); else if (en < LowEN && lastEN >= LowEN) Say("enLow");
            if (hp < 0.3f && lastHP >= 0.3f) Say("hullLow"); else if (hp < 0.5f && lastHP >= 0.5f) Say("hullHalf");
            if (pilot.B1) { if (pilot.Rounds == 3 && lastRounds > 3) Say("ammoLow"); if (pilot.Rounds == pilot.Mag && lastRounds == 0) Say("loaded"); }
            else if (pilot.Live && pilot.Rounds > lastRounds) Say(pilot.Reserve == 0 ? "magLast" : "loaded");
            if (me.LostLimbs > 0 || hp < 0.7f) worn = true; else if (worn && me.LostLimbs == 0 && hp > 0.999f) { worn = false; if (pilot.InRepair) Say("repaired"); }
        }
        // 지켜야 하는 것: 절반과 4분의 1 아래로 떨어질 때 한 번씩
        void Guarded()
        {
            foreach (var w in Ward.All) { float r = w.Ratio; if (wards.TryGetValue(w, out var was) && r > 0 && (r < 0.5f && was >= 0.5f || r < 0.25f && was >= 0.25f)) Say(w is Generator ? "genLow" : "busLow"); wards[w] = r; }
        }
        void Remember() { lastHeat = me.Heat.Ratio; lastEN = pilot.EN / Balance.EnMax; lastHP = me.HP / me.MaxHP; lastRounds = pilot.Rounds; }
    }
}
