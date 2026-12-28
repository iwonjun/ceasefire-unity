using System;
using System.Collections.Generic;
using UnityEngine;
using static Ceasefire.Rbx;

namespace Ceasefire
{
    /// <summary>
    /// 절차적 자세. Roblox 판 MechPose.luau에서 출발했고, 순간 반응은 모두 임계 감쇠 스프링이다.
    /// 새 게임에서는 스프링을 느리게, 걸음을 길고 무겁게 바꾸고 가속과 제동에 따라 몸이 쏠리게 했다.
    /// 각도 부호와 길이(스터드)는 원본 그대로 계산하고 관절에 넣을 때만 Rbx 함수로 바꾼다.
    /// </summary>
    public sealed partial class MechPose : MonoBehaviour
    {
        const float Tau = Mathf.PI * 2;
        const float Lift = 0.55f; // 스터드
        const float KneelHip = 1.75f, KneelBack = 0.05f, KneelFoot = -2.75f; // 무릎 꿇을 때 앞다리와 뒷다리의 고관절 각, 뒤로 눕힌 발의 각
        public const float CarryElbow = 1.0f; // 긴 총을 겨누지 않을 때 팔꿈치를 굽혀 총구를 땅에서 띄운다
        public const float BladeWrist = -0.5f; // 칼을 들고 다닐 때 손목을 숙여 칼끝을 앞 아래로 둔다
        struct Spring { public float X, V; }
        struct Swing { public Quaternion Arm; public float Elbow, Wrist, Twist, Pitch; }
        public struct Kick { public float Arm, Elbow, Pitch, Z; }

        static readonly Dictionary<string, float> Freq = new Dictionary<string, float>
        {
            ["Vent"] = 2.4f, ["ArmKick"] = 2.6f, ["ElbowKick"] = 2.4f, ["BodyP"] = 1.7f, ["BodyR"] = 1.8f, ["BodyZ"] = 1.9f, ["Land"] = 1.95f, ["Press"] = 2.5f, ["Over"] = 1.5f, ["Tip"] = 1.6f, ["Sink"] = 1.7f, ["Draw"] = 2.1f,
            ["PodL"] = 2.4f, ["PodR"] = 2.4f, ["LeanP"] = 1.15f, ["LeanR"] = 1.15f, ["Sway"] = 1.5f, ["Nod"] = 0.75f, ["NodYaw"] = 0.6f,
        };
        static readonly Dictionary<string, Kick> Kicks = new Dictionary<string, Kick>
        {
            ["Shotgun"] = new Kick { Arm = 0.32f, Elbow = 0.25f, Pitch = 0.05f, Z = 0.3f }, ["Marksman"] = new Kick { Arm = 0.2f, Elbow = 0.1f, Pitch = 0.035f, Z = 0.18f },
            ["SMG"] = new Kick { Arm = 0.05f, Elbow = 0.035f, Pitch = 0.008f, Z = 0.04f },
            ["BeamRifle"] = new Kick { Arm = 0.42f, Elbow = 0.24f, Pitch = 0.1f, Z = 0.6f },
        };
        static readonly Swing[] Winds =
        {
            new Swing { Arm = Rz(-0.45f) * Rx(1.75f), Elbow = 1.05f, Wrist = -0.8f, Twist = 0.32f, Pitch = 0.05f },
            new Swing { Arm = Rz(0.8f) * Rx(-0.5f), Elbow = 0.3f, Wrist = -0.5f, Twist = -0.3f, Pitch = -0.1f },
        };
        static readonly Swing[] Hits =
        {
            new Swing { Arm = Rz(0.75f) * Rx(0.7f), Elbow = 0.1f, Wrist = -0.4f, Twist = -0.38f, Pitch = -0.12f },
            new Swing { Arm = Rz(-0.6f) * Rx(1.7f), Elbow = 0.3f, Wrist = 0.2f, Twist = 0.3f, Pitch = 0.03f },
        };
        public const float SwingWind = 0.2f, SwingHit = 0.33f, SwingEnd = 0.95f;

        // 움직임 코드가 매 프레임 넣어 주는 값
        [NonSerialized] public Vector3 Velocity;       // m/s, 월드
        [NonSerialized] public Vector3 Pull;           // m/s², 월드. 붙고 멈추는 힘
        [NonSerialized] public float LegYaw, AimPitch, AimYaw; // 도. 몸통 기준 다리 방향(오른쪽 +), 위쪽이 +인 조준 각, 덜 돈 몸통을 팔이 메우는 각
        [NonSerialized] public bool NoIdle; /* 시험에서 숨 쉬는 흔들림을 끈다 */ [NonSerialized] public bool Airborne, Boosting, Aiming, Venting, Overheated, Kneeling, Stopped, Skidding, Shuffle;
        /// <summary>한 걸음 안에서 몸이 나아가는 빠르기의 오르내림(-1~1). 발을 디딜 때 느려지고 밀 때 빨라진다</summary>
        public float Surge { get; private set; }
        public Action OnStep; public Action<float> OnLand;

        MechRig rig;
        readonly Dictionary<string, Spring> springs = new Dictionary<string, Spring>();
        readonly Dictionary<string, float> values = new Dictionary<string, float>();
        readonly Dictionary<Transform, Vector3> rest = new Dictionary<Transform, Vector3>();
        float phase, leg, pitch, yaw, aim, air, glide, kneel, down, fall, skid, shuffle, legLength = 4.4f, swingAt = -10, seed, kneelDrop = 1.9f, kneelShin, kneelKnee = -1.35f, carry = 0.25f, hold, clock, nodAt, nodBy;
        bool wasAir; int swingKind;

        /// <summary>0 이상이면 베는 동작을 그 순간에 멈춰 둔다. 칼끝을 겨눈 채 서 있을 때 쓴다</summary>
        [NonSerialized] public float Frozen = -1;
        public bool Slashing { get { float t = Now - swingAt; return t >= SwingWind && t < SwingHit + 0.04f; } }

        float Now => Application.isPlaying ? Time.time : clock; // 편집기에서 자세만 찍어 볼 때는 넘겨받은 시간을 쓴다

        void Awake() { rig = GetComponent<MechRig>(); seed = UnityEngine.Random.value * 10; foreach (var j in rig.Joints) if (j.At) rest[j.At] = j.At.localPosition; if (rig["KneeL"] && rig["AnkleL"]) legLength = (rig["KneeL"].localPosition.magnitude + rig["AnkleL"].localPosition.magnitude) / Unit; Measure(); }
        /// <summary>무릎 꿇는 깊이와 뒷다리 각을 다리 길이에서 구한다. 기체마다 허벅지와 정강이의 비율이 다르다</summary>
        void Measure()
        {
            if (rig.Muzzle && rig["WristR"] && rig.Muzzle.IsChildOf(rig["WristR"]) && Vector3.Distance(rig.Muzzle.position, rig["WristR"].position) > 1.5f) carry = CarryElbow;
            Kit();
            if (!rig["KneeL"] || !rig["AnkleL"]) return; Vector3 thigh = rig["KneeL"].localPosition / Unit, shin = rig["AnkleL"].localPosition / Unit; Bounds foot = Shape("AnkleL"), leg = Shape("KneeL");
            float Drop(Quaternion q, Vector3 v) => -(q * v).y; float sole = -foot.min.y, front = Drop(Rx(KneelHip), thigh), back = Drop(Rx(KneelBack), thigh), stand = Drop(Quaternion.identity, thigh + shin) + sole;
            // 뒷무릎의 앞판이 바닥에 닿을 만큼 앞 정강이를 기울여 몸을 낮춘다
            float want = Mathf.Clamp(leg.max.z * 0.85f, 0.8f, 1.8f) + back; kneelShin = Solve(-0.9f, 0, a => sole + Drop(Rx(a), shin) + front, want); float hip = sole + Drop(Rx(kneelShin), shin) + front; kneelDrop = stand - hip;
            // 뒷발은 발등을 바닥에 눕힌다. 발의 상자가 바닥에 닿는 높이에 발목이 오게 무릎을 굽힌다
            float low = 0; for (int i = 0; i < 8; i++) low = Mathf.Max(low, Drop(Rx(KneelFoot), new Vector3((i & 1) > 0 ? foot.max.x : foot.min.x, (i & 2) > 0 ? foot.max.y * 0.6f : foot.min.y, (i & 4) > 0 ? foot.max.z : foot.min.z)));
            kneelKnee = Solve(-2.2f, 0, a => low + Drop(Rx(KneelBack + a), shin), hip - back);
        }
        Bounds Shape(string joint) { var b = rig[joint].GetComponent<MeshFilter>().sharedMesh.bounds; return new Bounds(b.center / Unit, b.size / Unit); }
        /// <summary>각이 커질수록 커지는 식에서 목표값이 되는 각을 찾는다</summary>
        static float Solve(float lo, float hi, Func<float, float> f, float target) { for (int i = 0; i < 24; i++) { float mid = (lo + hi) / 2; if (f(mid) < target) lo = mid; else hi = mid; } return (lo + hi) / 2;
        }
        /// <summary>몸을 그만큼(스터드) 낮추려면 무릎을 얼마나 굽혀야 하는지</summary>
        float Bend(float drop) => 2 * Mathf.Acos(Mathf.Clamp(1 - Mathf.Max(0, drop) / legLength, 0.35f, 1));

        // 빔 날은 벨 때만 켜지고, 날 끝을 따라 빛 자국이 남는다
        TrailRenderer trail; float bladeOn; Vector3 bladeSize = Vector3.one;
        void Start()
        {
            if (!rig.SaberBlade) return; bladeSize = rig.SaberBlade.transform.localScale; var mesh = rig.SaberBlade.GetComponent<MeshFilter>().sharedMesh.bounds; var e = mesh.extents; var axis = e.x > e.y && e.x > e.z ? Vector3.right : e.y > e.z ? Vector3.up : Vector3.forward; float half = Vector3.Dot(e, axis);
            var a = mesh.center + axis * half; var b = mesh.center - axis * half; var tip = a.sqrMagnitude > b.sqrMagnitude ? a : b; var go = new GameObject("SaberTrail"); go.transform.SetParent(rig.SaberBlade.transform, false); go.transform.localPosition = Vector3.Lerp(mesh.center, tip, 0.35f);
            trail = go.AddComponent<TrailRenderer>(); trail.time = 0.2f; trail.minVertexDistance = 0.06f; trail.sharedMaterial = GameAssets.Mat("FxBeam"); trail.widthMultiplier = half * 1.3f; trail.widthCurve = AnimationCurve.Linear(0, 1, 1, 0.25f); trail.startColor = new Color(1.6f, 0.45f, 0.75f, 0.8f); trail.endColor = new Color(1.2f, 0.2f, 0.5f, 0); trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; trail.emitting = false;
        }
        void Blade(float t, float step)
        {
            if (!rig.SaberBlade) return; bool own = move != null && move.BladeOn >= 0; float mt = moveTime; bool on = own && mt >= move.BladeOn && mt < move.BladeOff || !own && t >= 0 && t < SwingEnd * 0.8f && !Stopped || guard > 0.3f && drawn > 0.6f; /* 칼을 들고 있는 동안은 날을 켜 둔다 */ bladeOn = Mathf.MoveTowards(bladeOn, on ? 1 : 0, step * (on ? 9 : 5)); if (rig.SaberBlade.activeSelf != bladeOn > 0.01f) { rig.SaberBlade.SetActive(bladeOn > 0.01f); trail.Clear(); }
            rig.SaberBlade.transform.localScale = bladeSize * Mathf.Lerp(0.2f, 1, bladeOn); trail.emitting = own ? mt > move.TrailOn && mt < move.TrailOff : t > SwingWind * 0.85f && t < SwingHit + 0.12f;
        }

        public void Impulse(string name, float peak) { springs.TryGetValue(name, out var s); s.V += peak * Tau * Freq[name] * (float)Math.E; springs[name] = s; }
        /// <summary>총을 버렸다. 긴 총을 들던 팔 모양을 푼다</summary>
        public void Unarm() { carry = 0.25f; gun = null; }
        public void Fire(string weapon)
        {
            if (!Kicks.TryGetValue(weapon, out var k)) k = new Kick { Arm = 0.08f, Elbow = 0.05f, Pitch = 0.01f, Z = 0.05f };
            bool beam = rig.IsB2 && weapon == "BeamRifle";
            Impulse("ArmKick", k.Arm); Impulse("ElbowKick", k.Elbow * (beam ? 1.4f : 1)); Impulse("BodyP", k.Pitch * (beam ? 0.7f : 1)); Impulse("BodyZ", k.Z * (beam ? 0.75f : 1)); Impulse("BodyR", beam ? 0.05f : 0.02f);
        }
        public void Pod(bool right, bool heavy)
        {
            Impulse(right ? "PodR" : "PodL", heavy ? 0.38f : 0.13f);
            Impulse("BodyP", heavy ? 0.16f : 0.02f);
            if (heavy) { Impulse("BodyZ", 0.75f); Impulse("Land", 0.45f); }
        }
        /// <summary>말하는 사람의 기체가 고개를 조금 움직인다. 큰 머리라 천천히 숙였다 돌아온다</summary>
        public void Nod(float way) { Impulse("Nod", 0.075f * way); Impulse("NodYaw", UnityEngine.Random.Range(-0.05f, 0.05f)); Impulse("BodyP", 0.012f * way); }
        public void Flinch(bool heavy) { Impulse("BodyP", heavy ? 0.2f : 0.03f); Impulse("BodyR", (UnityEngine.Random.value < 0.5f ? -1 : 1) * (heavy ? 0.14f : 0.02f)); if (heavy) { Impulse("BodyZ", 0.45f); Impulse("Land", 0.25f); } }
        /// <summary>왼손에 칼이 있으면 손목을 숙여 든다. 칼을 나중에 쥐여 주면 다시 부른다</summary>
        public void Grip() => Kit();
        public void Slash() { swingKind = Now - swingAt < SwingEnd + 1.2f && swingKind == 0 ? 1 : 0; swingAt = Now; }

        float Follow(string name, float target, float dt)
        {
            springs.TryGetValue(name, out var s);
            float w = Tau * Freq[name]; if (!rig.IsB2 && (name == "BodyP" || name == "Land" || name == "Press")) w *= 0.84f; // B1은 무거워서 천천히 일어선다
            int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120)); float h = dt / n;
            for (int i = 0; i < n; i++) { s.V += (w * w * (target - s.X) - 2 * w * s.V) * h; s.X += s.V * h; }
            springs[name] = s; return s.X;
        }
        float Near(string name, float target, float rate, float dt) { values.TryGetValue(name, out var v); v += (target - v) * Mathf.Min(1, rate * dt); return values[name] = v; }
        static bool Crossed(float a, float b, float p)
        {
            float d = Wrap(b - a), r = Wrap(p - a);
            return Mathf.Abs(d) > 1e-4f && (d > 0 ? r > 0 && r <= d : r < 0 && r >= d);
        }
        static float Wrap(float a) => Mathf.Repeat(a + Mathf.PI, Tau) - Mathf.PI;
        // ---------------------------------------------------------------- 큰 동작(MechMoves). 걷기 자세 위에 겹친다
        Move move, wasMove; float moveTime, wasTime, moveBlend, wasBlend, moveSpeed = 1, moveGain = 1, wasGain = 1, thigh, shin, bow1, bow2; Vector3 rollWay = Vector3.forward;
        public string Playing => move?.Name; /// <summary>공격이나 구르기처럼 끊기면 안 되는 동작 중</summary>
        public bool Busy => move != null && !move.Name.StartsWith("Hit") && MoveLeft > 0.15f; public float MoveTime => moveTime; /// <summary>동작이 끝나기까지 남은 시간(초)</summary>
        public float MoveLeft => move == null ? 0 : (move.Length - moveTime) / moveSpeed;
        /// <param name="way">구르는 쪽. 몸통 기준</param>
        /// <param name="from">동작의 이 때부터 시작한다</param>
        public void Play(string name, float speed = 1, Vector3? way = null, float gain = 1, float from = 0)
        {
            if (name == "Roll" && way is Vector3 go && Side(go) < 0) name = "RollR"; var m = Move.Of(name); if (m == null) return; if (move != null && moveBlend > 0.01f) { wasMove = move; wasTime = moveTime; wasBlend = moveBlend; } wasGain = moveGain; move = m; moveTime = from; moveBlend = 0; moveGain = gain; moveSpeed = speed * m.Speed; waitLeft = 0; if (way is Vector3 w && w.sqrMagnitude > 0.01f) rollWay = w.normalized; swingAt = -10; if (m.BladeOn >= 0 && trail) trail.Clear();
        }
        /// <summary>구를 때 앞서는 어깨. 왼쪽이면 1, 오른쪽이면 -1. 곧장 앞뒤로 구르면 총을 든 오른쪽을 아낀다</summary>
        static float Side(Vector3 way) { float turn = Vector3.SignedAngle(way, Vector3.forward, Vector3.up); return turn < -3 && turn > -177 ? -1 : 1; }
        (Transform At, Bounds Box)[] hull; static readonly string[] Hull = { "Root", "Torso", "Waist", "Chest", "Head", "ShoulderL", "ShoulderR", "ArmL", "ArmR", "HipL", "HipR", "KneeL", "KneeR", "AnkleL", "AnkleR" };
        /// <summary>몸에서 가장 낮은 점의 높이(m, 발밑 기준). 총과 칼은 치지 않는다</summary>
        float Lowest()
        {
            if (hull == null) { var list = new List<(Transform, Bounds)>(); foreach (var n in Hull) { var j = rig[n]; var f = j ? j.GetComponent<MeshFilter>() : null; if (f && f.sharedMesh) list.Add((j, f.sharedMesh.bounds)); } hull = list.ToArray(); }
            float low = float.MaxValue; foreach (var (at, box) in hull) { var m = transform.worldToLocalMatrix * at.localToWorldMatrix; Vector3 c = m.MultiplyPoint3x4(box.center), e = box.extents; low = Mathf.Min(low, c.y - (Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z) * 0.86f); } // 모서리가 깎여 있어 상자보다 조금 안쪽이 닿는다
            return hull.Length > 0 ? low : 0;
        }
        /// <summary>버티는 자세의 깊이를 밖에서 정한다. 무게에 눌리면 무릎이 더 굽는다</summary>
        public void Bear(float t) { if (move != null && move.Hold) moveTime = Mathf.MoveTowards(moveTime, t, 0.06f); }
        float waitAt, waitLeft; /// <summary>동작이 그 때에 이르면 time초를 그 자세로 버틴다. 먼 상대에게 달려드는 동안 칼을 당겨 쥐고 있다가 닿을 때 내지른다</summary>
        public void Wait(float at, float time) { waitAt = at; waitLeft = Mathf.Max(0, time); }
        /// <summary>벤 결과가 몸에 남는다. 빗나가면 몇 도 더 돌며 뒷발로 버티고, 닿으면 팔꿈치가 접히며 자루가 몸 쪽으로 오고, 장갑에 막히면 튕겨 나오며 앞무릎이 가라앉는다. 멈칫하는 시간은 HitStop 하나가 맡고, 다음 공격까지의 시간은 바뀌지 않는다</summary>
        /// <param name="side">칼이 간 쪽. 오른쪽 1, 왼쪽 -1, 찌르거나 내려찍으면 0</param>
        public void Result(int side, bool hit, bool blocked)
        {
            if (!hit) { Impulse("Over", side * 6); Impulse("Tip", side == 0 ? 4 : 2.2f); Impulse("Draw", -0.05f); Impulse("Sink", 0.05f); return; } // 빗나감: 힘이 남아 더 돌고 앞으로 쏠린다
            if (blocked) { Impulse("Over", side * -6); Impulse("Tip", -3); Impulse("Draw", 0.2f); Impulse("Sink", 0.12f); return; } // 막힘: 칼이 되밀려 온다
            Impulse("Over", side * 2.5f); Impulse("Tip", -1); Impulse("Draw", 0.11f); Impulse("Sink", 0.04f);
        }
        float draw, sunk; void Lean_(float dt) // 다리는 디딘 채 윗몸만 더 돌거나 튕긴다
        {
            float over = Follow("Over", 0, dt), tip = Follow("Tip", 0, dt), sink = Follow("Sink", 0, dt), still = Stopped || Airborne ? 0 : 1 - Mathf.Clamp01(floating * 4); draw = Follow("Draw", 0, dt) * still; sunk = 0; if (Stopped || still <= 0) return;
            if (move != null && !move.Both && Mathf.Abs(draw) > 0.002f) { var e = rig["ElbowL"]; if (e) e.localRotation *= Rx(draw * 2.2f); } if (Mathf.Abs(over) < 0.02f && Mathf.Abs(tip) < 0.02f && Mathf.Abs(sink) < 0.001f) return;
            var by = Quaternion.AngleAxis(over, transform.up) * Quaternion.AngleAxis(tip * still, transform.right); var root = rig["Root"]; var legs = rig["Legs"]; var was = legs ? legs.rotation : Quaternion.identity; root.rotation = by * root.rotation; if (legs) legs.rotation = was; sunk = Mathf.Max(0, sink * still) * Mathf.Max(0.01f, root.lossyScale.x); root.position += Vector3.down * sunk; // 낮아진 만큼은 Plant가 무릎으로 받는다
        }
        public void Cut(float fade = 0.18f) { if (move == null) return; moveTime = Mathf.Max(moveTime, move.Length - fade * moveSpeed); }
        float floating; // 지금 자세가 두 발로 서 있지 않은 정도: 구르거나 뜨거나 누운 동작
        void Layer(float dt)
        {
            floating = 0; if (move == null) { waitLeft = 0; wasMove = null; return; } if (thigh == 0) { Vector3 a = rig["KneeL"].localPosition, b = rig["AnkleL"].localPosition; thigh = new Vector2(a.y, a.z).magnitude; shin = new Vector2(b.y, b.z).magnitude; bow1 = Mathf.Atan2(a.z, -a.y) * Mathf.Rad2Deg; bow2 = Mathf.Atan2(b.z, -b.y) * Mathf.Rad2Deg; } // 무릎과 발목은 고관절 바로 밑에 있지 않다. 그 어긋난 각을 빼면 깊이 디딘 앞발이 한 뼘쯤 뜬다
            float step = dt; if (waitLeft > 0 && moveTime + step * moveSpeed >= waitAt) { float spare = Mathf.Max(0, step - waitLeft); waitLeft -= step; step = waitLeft > 0 ? 0 : spare; moveTime = Mathf.Max(moveTime, waitAt); }
            moveTime += step * moveSpeed; wasTime += dt * moveSpeed; if (moveBlend >= 1) wasMove = null; /* 앞 동작은 새 동작이 다 덮을 때까지 제자리에 둔다. 둘을 함께 옅게 하면 그 사이에 걷는 자세가 비쳐 팔과 어깨가 한 번 움찔한다 */ if (move.Hold) moveTime = Mathf.Min(moveTime, move.Length - 0.21f * moveSpeed); float left = (move.Length - moveTime) / moveSpeed; moveBlend = Mathf.MoveTowards(moveBlend, 1, dt / 0.09f);
            if (left <= 0) { move = null; wasMove = null; return; }
            if (wasMove != null) Put(wasMove, wasTime, wasBlend * wasGain); Put(move, moveTime, moveBlend * moveGain * Mathf.SmoothStep(0, 1, left / 0.2f));
        }
        float kArm, kTip; static float Mix(float a, float b, float k) => a + (b - a) * k;
        static Quaternion ArmAt(Move.Arm a, float side) => Quaternion.Euler(0, a.Turn, 0) * Quaternion.Euler(0, 0, side * a.Side) * Quaternion.Euler(-a.Fore, 0, 0);
        void Put(Move m, float t, float w)
        {
            if (w <= 0.001f) return; m.At(t, out var a, out var b, out float k); bool end = m.BladeOn >= 0 && m.Length < 5 && b == m.Keys[m.Keys.Length - 1]; kArm = end ? Mathf.Pow(k, 1.25f) : k; kTip = end ? Mathf.Pow(k, 1.6f) : k; Take(m, a, b, k, w); float ka = kArm; if (end) k = Mathf.Pow(k, 0.8f); /* 베고 나서 돌아올 때는 골반이 먼저, 어깨와 팔이 그다음, 칼끝이 마지막에 멎는다 */ floating = Mathf.Max(floating, w * Mathf.Max(Mix(a.Free, b.Free, k), Mix(a.Tuck, b.Tuck, k), a.Up < -0.5f || b.Up < -0.5f ? 1 : 0));
            float free = Mix(a.Free, b.Free, k), hipL = Mix(a.HipL, b.HipL, k), kneeL = Mix(a.KneeL, b.KneeL, k), hipR = Mix(a.HipR, b.HipR, k), kneeR = Mix(a.KneeR, b.KneeR, k), pitch = Mix(a.Pitch, b.Pitch, k), roll = Mix(a.Roll, b.Roll, k), tuck = Mix(a.Tuck, b.Tuck, k), tumble = m.Spin(t);
            var root = rig["Root"]; float high = rest[root].y, full = thigh * Mathf.Cos(bow1 * Mathf.Deg2Rad) + shin * Mathf.Cos(bow2 * Mathf.Deg2Rad), stand = Mathf.Max(thigh * Mathf.Cos((hipL + bow1) * Mathf.Deg2Rad) + shin * Mathf.Cos((hipL - kneeL + bow2) * Mathf.Deg2Rad), thigh * Mathf.Cos((hipR + bow1) * Mathf.Deg2Rad) + shin * Mathf.Cos((hipR - kneeR + bow2) * Mathf.Deg2Rad));
            // 짧은 쪽 다리도 바닥을 딛는다. 앞으로 높이 든 다리와 무릎 꿇은 다리는 그대로 둔다
            void Plant(ref float hip, ref float knee)
            {
                float rh = (hip + bow1) * Mathf.Deg2Rad, rs = (hip - knee + bow2) * Mathf.Deg2Rad, fore = thigh * Mathf.Sin(rh) + shin * Mathf.Sin(rs), low = thigh * Mathf.Cos(rh) + shin * Mathf.Cos(rs); if (stand - low < 0.02f || stand < 0.3f) return;
                float use = (1 - free) * (1 - tuck) * (1 - Mathf.SmoothStep(0, 1, m.BladeOn >= 0 ? Mathf.InverseLerp(92, 97, hip) : Mathf.InverseLerp(70, 95, hip)) /* 칼을 깊이 디디며 내지를 때 앞발은 땅에 있다 */) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.7f, 0.9f, thigh * Mathf.Cos(rh) / stand))); if (use < 0.01f) return;
                float far = Mathf.Clamp(Mathf.Sqrt(fore * fore + stand * stand), 0.2f, (thigh + shin) * 0.998f); if (fore * fore + stand * stand > far * far) fore = Mathf.Sign(fore) * Mathf.Sqrt(Mathf.Max(0, far * far - stand * stand));
                float bend = 180 - Mathf.Acos(Mathf.Clamp((thigh * thigh + shin * shin - far * far) / (2 * thigh * shin), -1, 1)) * Mathf.Rad2Deg, up = Mathf.Atan2(fore, stand) * Mathf.Rad2Deg + Mathf.Acos(Mathf.Clamp((thigh * thigh + far * far - shin * shin) / (2 * thigh * far), -1, 1)) * Mathf.Rad2Deg; hip = Mix(hip, up - bow1, use); knee = Mix(knee, bend - bow1 + bow2, use);
            }
            Plant(ref hipL, ref kneeL); Plant(ref hipR, ref kneeR);
            float UpOf(Move.Key q) => q.Up < -90 ? 0.75f - high : q.Up; // -99는 바닥에 누운 높이
            var at = new Vector3(Mix(a.X, b.X, k), Mix(UpOf(a), UpOf(b), k) - (full - stand) * (1 - free), Mix(a.Z, b.Z, k)); var lay = Quaternion.identity; float lead = Mix(a.Lead, b.Lead, k), yaw = Mix(a.Yaw, b.Yaw, k);
            if (lead > 0.001f) { float side = Side(rollWay), face = Vector3.SignedAngle(rollWay, Vector3.forward, Vector3.up); yaw += lead * Mathf.DeltaAngle(face, side * (Mathf.Abs(face) <= 100 ? 50 : 130)); roll -= side * Mix(a.Lean, b.Lean, k); lay = Quaternion.AngleAxis(side * Mix(a.Lay, b.Lay, k), rollWay); } // 가는 쪽으로 어깨를 비스듬히 앞세운다
            var turn = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(pitch, 0, -roll);
            if (tuck > 0.001f || tumble % 360 > 0.01f)
            {
                // 공처럼 말려 가는 쪽으로 넘어간다. 높이는 아래에서 바닥에 맞춘다
                const float Middle = 0.9f; var spin = Quaternion.AngleAxis(tumble, Vector3.Cross(Vector3.up, rollWay)) * lay; var ball = new Vector3(0, 1.85f - high, 0) + spin * (Vector3.down * Middle); at = Vector3.Lerp(at, ball, tuck); turn = spin * turn;
            }
            root.localPosition = Vector3.Lerp(root.localPosition, rest[root] + at, w); root.localRotation = Quaternion.Slerp(root.localRotation, turn, w);
            void To(string name, Quaternion q) { var j = rig[name]; if (j) j.localRotation = Quaternion.Slerp(j.localRotation, q, w); }
            // 다리는 몸이 숙여도 바닥을 딛는다. 구르거나 누웠을 때는 몸에 붙는다
            float stick = Mathf.Max(tuck, free); To("Legs", Quaternion.Slerp(Quaternion.Inverse(Quaternion.Euler(pitch, 0, -roll)), Quaternion.identity, stick));
            To("HipL", Quaternion.Euler(-hipL, 0, 0)); To("KneeL", Quaternion.Euler(kneeL, 0, 0)); To("AnkleL", Quaternion.Euler((hipL - kneeL) * (1 - 0.7f * stick), 0, 0)); To("HipR", Quaternion.Euler(-hipR, 0, 0)); To("KneeR", Quaternion.Euler(kneeR, 0, 0)); To("AnkleR", Quaternion.Euler((hipR - kneeR) * (1 - 0.7f * stick), 0, 0));
            To("SkirtFL", Quaternion.Euler(-Mathf.Max(0, hipL * 0.8f), 0, 0)); To("SkirtFR", Quaternion.Euler(-Mathf.Max(0, hipR * 0.8f), 0, 0)); To("SkirtBL", Quaternion.Euler(-Mathf.Min(0, hipL * 0.6f), 0, 0)); To("SkirtBR", Quaternion.Euler(-Mathf.Min(0, hipR * 0.6f), 0, 0));
            To("ArmL", Quaternion.Slerp(ArmAt(a.L, -1), ArmAt(b.L, -1), ka)); To("ElbowL", Quaternion.Euler(-Mix(a.L.Elbow, b.L.Elbow, ka), 0, 0)); To("WristL", Quaternion.Euler(-Mix(a.L.Wrist, b.L.Wrist, kTip), 0, 0));
            if (!m.KeepGun) { To("ArmR", Quaternion.Slerp(ArmAt(a.R, 1), ArmAt(b.R, 1), ka)); To("ElbowR", Quaternion.Euler(-Mix(a.R.Elbow, b.R.Elbow, ka), 0, 0)); }
            To("Head", Quaternion.Euler(Mix(a.Head, b.Head, k) - pitch * 0.4f * (1 - stick), 0, 0));
            if (tuck > 0.001f) root.localPosition += Vector3.down * (Lowest() * w * Mathf.SmoothStep(0, 1, tuck / 0.5f)); // 무릎, 골반, 어깨, 등이 차례로 실제로 바닥에 닿게 한다
        }
        void Set(string name, Quaternion q) { var t = rig[name]; if (t) t.localRotation = q; }

        void LateUpdate() => Step(Time.deltaTime);
        /// <summary>자세를 dt초만큼 나아가게 한다</summary>
        public void Step(float dt)
        {
            if (dt <= 0) return; clock += dt; float now = Now + seed;
            const float boost = 48, trot = 12; // 스터드/초. 부스트와 걷기의 기준 빠르기
            Vector3 flat = new Vector3(Velocity.x, 0, Velocity.z) / Unit; // 원본 식은 스터드 속도로 맞춰져 있다
            float speed = flat.magnitude;
            Vector3 look = transform.rotation * Quaternion.Euler(0, leg * Mathf.Rad2Deg, 0) * Vector3.forward;
            float forward = Vector3.Dot(flat, look);
            float stride = 8.5f + 0.4f * Mathf.Min(speed, 18);

            if (Airborne) fall = Mathf.Min(fall, Velocity.y / Unit);
            else if (wasAir)
            {
                if (fall < -14) { float k = Mathf.Clamp((-fall - 6) / 60, 0.12f, 0.9f); Impulse("Land", k * (rig.IsB2 ? 1.9f : 2.3f)); nodAt = now + (rig.IsB2 ? 0.05f : 0.07f); nodBy = k; OnLand?.Invoke(k); } // 발이 닿고, 무릎이 눌리고, 그 뒤에 상체가 숙는다. B1은 더 깊고 느리다
                fall = 0;
            }
            wasAir = Airborne; if (nodAt > 0 && now >= nodAt) { nodAt = 0; Impulse("Press", (rig.IsB2 ? -0.15f : -0.28f) * nodBy); }
            air += ((Airborne ? 1 : 0) - air) * Mathf.Min(1, dt * 6);
            bool gliding = Boosting && !Airborne && speed > 8;
            glide += ((gliding ? 1 : 0) - glide) * Mathf.Min(1, dt * (gliding ? 5 : 3.2f));
            skid += ((Skidding ? 1 : 0) - skid) * Mathf.Min(1, dt * (Skidding ? 8 : 3.5f)); shuffle += ((Shuffle && speed < 3 ? 1 : 0) - shuffle) * Mathf.Min(1, dt * 7);
            kneel += ((Kneeling || Stopped ? 1 : 0) - kneel) * Mathf.Min(1, dt * 5);
            down += ((Stopped ? 1 : 0) - down) * Mathf.Min(1, dt * 2.6f);
            float g = glide * (1 - air), prev = phase;
            phase = Mathf.Repeat(phase + dt * (Mathf.Clamp(forward, -18, 18) / stride * (1 - skid) + shuffle * 0.95f) * Tau, Tau);
            float amp = Mathf.Clamp01(speed / trot) * (1 - air) * (1 - glide) * (1 - kneel) * (1 - skid); amp = Mathf.Max(amp, 0.42f * shuffle * (1 - kneel));
            bool right = Crossed(prev, phase, 3 * Mathf.PI / 2); // 오른발이 닿는 순간
            if (amp > 0.2f && (right || Crossed(prev, phase, Mathf.PI / 2))) { Impulse("Land", 0.2f * amp); Impulse("Sway", (right ? 1 : -1) * 0.22f * amp); Impulse("BodyP", -0.022f * amp); OnStep?.Invoke(); }
            Surge = amp * Mathf.Cos(2 * phase + 0.7f);
            float walk = phase - 0.2f * Mathf.Sin(2 * phase); // 발은 천천히 들고 빠르게 내리꽂는다

            // 기울기와 반동. rel은 원본 축(앞 -Z)의 몸통 기준 속도
            Vector3 local = Quaternion.Inverse(transform.rotation) * flat; float relX = local.x, relZ = -local.z, airK = Airborne ? 0.5f : 1;
            var tug = Quaternion.Inverse(transform.rotation) * new Vector3(Pull.x, 0, Pull.z) / 30; // 붙을 때는 앞으로, 멈출 때는 뒤로 쏠린다
            float leanP = Follow("LeanP", (-Mathf.Clamp(-relZ / boost, -1.5f, 1.5f) * 0.11f * (1 + 1.1f * g) - Mathf.Clamp(tug.z, -1.2f, 1.2f) * (tug.z > 0 ? 0.15f : 0.24f)) * airK, dt);
            float leanR = Follow("LeanR", (-Mathf.Clamp(relX / boost, -1.5f, 1.5f) * 0.09f * (1 + 1.2f * g) - Mathf.Clamp(tug.x, -1.2f, 1.2f) * 0.17f) * airK, dt);
            float armKick = Follow("ArmKick", 0, dt), elbowKick = Follow("ElbowKick", 0, dt), bodyP = Follow("BodyP", 0, dt) + Follow("Press", 0, dt), bodyR = Follow("BodyR", 0, dt), bodyZ = Follow("BodyZ", 0, dt);
            float sway = Follow("Sway", 0, dt), land = Mathf.Max(-0.2f, Follow("Land", 0, dt)), podL = Follow("PodL", 0, dt), podR = Follow("PodR", 0, dt);

            // 베기
            float arm = 0.26f * amp * Mathf.Sin(phase - 0.35f), steady = hold != 0 ? Mathf.Clamp(0.4f * land, 0, 0.6f) - arm : 0; // 긴 칼은 무거워서 팔이 흔들려도 각이 그대로다. 몸이 내려앉으면 칼끝을 든다
            var calm = new Swing { Arm = Rx(arm - 0.3f * g + 0.2f * skid), Elbow = 0.25f + 0.25f * g + 0.25f * skid, Wrist = (hold + steady) * (1 - kneel) };
            var swing = calm; float t = Frozen >= 0 ? Frozen : Now - swingAt; bool swinging = t >= 0 && t < SwingEnd; Ready(dt, swinging); Blade(t, dt);
            if (swinging)
            {
                Swing from, to; float k;
                if (t < SwingWind) { from = calm; to = Winds[swingKind]; float u = t / SwingWind; k = 1 - (1 - u) * (1 - u); }
                else if (t < SwingHit) { from = Winds[swingKind]; to = Hits[swingKind]; float u = (t - SwingWind) / (SwingHit - SwingWind); k = 1 - Mathf.Pow(1 - u, 3); }
                else { from = Hits[swingKind]; to = calm; k = Mathf.SmoothStep(0, 1, (t - SwingHit) / (SwingEnd - SwingHit)); }
                swing = new Swing { Arm = Quaternion.Slerp(from.Arm, to.Arm, k), Elbow = Mathf.Lerp(from.Elbow, to.Elbow, k), Wrist = Mathf.Lerp(from.Wrist, to.Wrist, k), Twist = Mathf.Lerp(from.Twist, to.Twist, k), Pitch = Mathf.Lerp(from.Pitch, to.Pitch, k) };
            }

            // 몸통
            float bob = -0.3f * amp * (1 - Mathf.Cos(2 * phase)) / 2 - 0.55f * skid, low = land - bob;
            float breathe = amp < 0.15f && air < 0.5f && !Stopped && !NoIdle ? 0.035f * Mathf.Sin(now * 1.1f) : 0;
            float bodyPitch = leanP + bodyP + swing.Pitch - (rig.IsB2 ? 5 * Mathf.Deg2Rad : 0) - 0.34f * down;
            float roll = leanR + bodyR + 0.055f * amp * Mathf.Sin(phase - 0.5f) + 0.07f * down, turn = swing.Twist + 0.07f * amp * Mathf.Sin(phase);
            bob += g * ((rig.IsB2 ? 0.34f : Lift) + 0.02f * Mathf.Sin(now * 9));
            var spun = Quaternion.Euler(0, twist, 0); var tilt = Ry(turn) * Rx(bodyPitch) * Rz(roll) * spun; // 상체를 튼 채로도 기울기는 나아가는 쪽을 따른다
            var root = rig["Root"];
            root.localPosition = rest[root] + Point(sway, bob + breathe - land - kneelDrop * kneel, bodyZ);
            root.localRotation = tilt;

            // 다리
            float legTarget = -LegYaw * Mathf.Deg2Rad; // 원본은 왼쪽이 +
            float legNow = legTarget; leg = -legNow; // 늦게 따라오는 일은 Mech.Turn이 맡는다
            float keep = 0.7f - 0.45f * g;
            Set("Legs", Quaternion.Inverse(spun) * Rx(-bodyPitch * keep) * Rz(-roll * keep) * Ry(legNow * (1 - kneel) - turn));
            float knees = low > 0 ? Bend(low) * (1 - kneel) * (1 - air) : 0;
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0; string side = left ? "L" : "R"; float ph = walk + (left ? 0 : Mathf.PI);
                float hip = 0.58f * amp * Mathf.Sin(ph) + 0.12f * amp * Mathf.Max(0, Mathf.Cos(ph)), knee = -1.05f * amp * Mathf.Max(0, Mathf.Cos(ph));
                hip = Mathf.Lerp(hip, left ? 0.5f : -0.12f, skid); knee = Mathf.Lerp(knee, left ? -0.2f : -0.45f, skid); // 미끄러질 때는 앞발로 버틴다
                hip = Mathf.Lerp(hip, left ? 0.4f : -0.05f, air); knee = Mathf.Lerp(knee, left ? -0.8f : -0.35f, air);
                float gHip = rig.IsB2 ? -0.25f : left ? 0.32f : -0.3f, gKnee = rig.IsB2 ? -0.7f : left ? -0.45f : -0.7f;
                hip = Mathf.Lerp(hip, gHip, g) + knees * 0.5f; knee = Mathf.Lerp(knee, gKnee, g) - knees;
                // 무릎 꿇기: 왼발은 앞을 딛고 오른 무릎은 바닥에 댄다
                hip = Mathf.Lerp(hip, left ? KneelHip : KneelBack, kneel); knee = Mathf.Lerp(knee, left ? kneelShin - KneelHip : kneelKnee, kneel);
                hip = Near("Hip" + side, hip, 15, dt); knee = Near("Knee" + side, knee, 15, dt);
                float ankle = Mathf.Lerp(-(hip + knee) * 0.85f, left ? -(hip + knee) : KneelFoot - (hip + knee), kneel);
                Set("Hip" + side, Rz(-(left ? 1 : -1) * 0.07f * g) * Rx(hip)); Set("Knee" + side, Rx(knee)); Set("Ankle" + side, Rx(ankle));
                // 스커트: 앞판은 올라오는 허벅지에 밀려 들리고, 뒤판은 뒤로 뻗을 때만 들린다
                Set("SkirtF" + side, Rx(Mathf.Max(0, hip * 0.8f))); Set("SkirtS" + side, Rx(hip * 0.45f)); Set("SkirtB" + side, Rx(Mathf.Min(0, hip * 0.6f)));
            }

            // 오른팔: 몸통 기울기를 빼고 조준 방향을 맞춘다
            aim += ((Aiming && !Stopped ? 1 : 0) - aim) * Mathf.Min(1, dt * 5);
            pitch += (AimPitch * Mathf.Deg2Rad - pitch) * Mathf.Min(1, dt * 11); yaw += (AimYaw * Mathf.Deg2Rad - yaw) * Mathf.Min(1, dt * 12);
            var want = Quaternion.Inverse(tilt) * new Vector3(Mathf.Cos(pitch) * Mathf.Sin(yaw), Mathf.Sin(pitch), Mathf.Cos(pitch) * Mathf.Cos(yaw));
            var aimed = Quaternion.FromToRotation(rig.BarrelAxis, want);
            Set("ArmR", Quaternion.Slerp(Rx(0.18f * amp * Mathf.Sin(phase + Mathf.PI)), aimed, aim) * Rx(-elbowKick)); // 반동: 위팔이 뒤로 밀리고 팔꿈치가 굽으며 총구가 조금 뜬다
            Set("ElbowR", Rx(carry * (1 - aim) + armKick));
            Set("WristR", Quaternion.identity); Set("ArmL", swing.Arm); Set("ElbowL", Rx(swing.Elbow)); Set("WristL", Rx(swing.Wrist));
            Set("ShoulderL", Rx(podL)); Set("ShoulderR", Rx(podR));
            float vent = Follow("Vent", Venting ? Balance.VentOpen : Overheated ? Balance.VentHalf : 0, dt) * Mathf.Deg2Rad;
            Set("VentL", Rx(0.12f * vent) * Rz(vent)); Set("VentR", Rx(0.12f * vent) * Rz(-vent));
            float nod = Follow("Nod", 0, dt), nodYaw = Follow("NodYaw", 0, dt); Set("Head", Quaternion.Inverse(spun) * Ry(-yaw * 0.7f * (1 - down) - turn * 0.6f + nodYaw) * Rx(-nod) * Rx(pitch * 0.35f * (1 - down) - bodyPitch * 0.5f - 0.3f * down));
            Layer(dt); Lean_(dt); Plant(dt); handDt = dt; Hands(armKick, elbowKick);
        }
    }
}
