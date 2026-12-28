using UnityEngine;
using static Ceasefire.Rbx;

namespace Ceasefire
{
    /// <summary>
    /// 디딘 발. 발이 바닥에 닿은 자리에 묶어 두고, 몸이 지나가는 동안 다리가 그 발을 따라 굽고 펴진다. 다리가 다 펴지면 발을 뗀다.
    /// 자세는 겉모습일 뿐이라 이동 속도, 회피, 공격 판정은 바뀌지 않는다. 부스트로 떠서 달리거나 미끄러질 때는 묶지 않는다.
    /// </summary>
    public sealed partial class MechPose
    {
        struct Foot { public float Tilt, Low; public bool On; public Vector3 At, Off, From; public float Yaw, Turn, Lift, Step, Rest; public Vector3 Was, Toe, Last; }
        readonly Foot[] feet = new Foot[2]; static readonly string[] Sides = { "L", "R" }; const float Touch = 0.09f, Leave = 0.14f, StepTime = 0.26f, Uneven = 0.42f; float standing, fresh;
        /// <summary>그 발이 바닥에 묶여 있다</summary>
        public bool Planted(int i) => feet[i].On; /// <summary>발을 고쳐 놓기 전, 동작이 정한 발바닥의 높이(m)와 들어 올린 높이</summary>
        public (float low, float lift) Sole(int i) => (feet[i].Low, feet[i].Lift); /// <summary>멈춘 뒤 벌어진 발을 모으느라 짧게 디딘 수</summary>
        public int Settles { get; private set; }
        /// <summary>게임이 돌지 않을 때도 발을 묶는다. 시험에서만 켠다. 편집기에서 찍는 그림은 자세만 본다</summary>
        [System.NonSerialized] public bool Rooted;
        /// <summary>발밑 바닥이 향한 쪽과, 그 바닥에서 기체의 자리가 뜬 높이(m). 경사로에서 두 발의 높이와 발바닥의 기울기를 맞춘다</summary>
        [System.NonSerialized] public Vector3 Ground = Vector3.up; [System.NonSerialized] public float Above; Vector3 slope = Vector3.up; float slant, above; /// <summary>경사에 맞추기. 시험에서 앞뒤를 견줄 때만 끈다</summary>
        public static bool Slopes = true;
        float Rise(Vector3 at) => Mathf.Clamp(-(slope.x * (at.x - transform.position.x) + slope.z * (at.z - transform.position.z)) / slope.y - above, -0.8f, 0.8f);
        static Vector3 Level(Vector3 v) { v.y = 0; return v; }
        float Sole(Transform ankle, Bounds b) { float low = float.MaxValue; for (int i = 0; i < 8; i++) low = Mathf.Min(low, ankle.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) > 0 ? 1 : -1, (i & 2) > 0 ? 1 : -1, (i & 4) > 0 ? 1 : -1))).y); return low; }

        void Plant(float dt)
        {
            if (!Application.isPlaying && !Rooted || !rig["KneeL"] || !rig["AnkleL"] || !rig["KneeR"] || !rig["AnkleR"]) return; float size = Mathf.Max(0.01f, rig["HipL"].lossyScale.x), speed = Level(Velocity).magnitude, ground = transform.position.y;
            bool acting = move != null, loose = Airborne || air > 0.8f || Stopped || Kneeling || kneel > 0.05f || Boosting || !acting && (glide > 0.3f || Skidding || skid > 0.35f) || down > 0.05f || speed > 11 && !acting || floating > 0.25f; fresh = loose || Airborne ? 0.3f : Mathf.Max(0, fresh - dt);
            // 경사로: 아래쪽 발이 닿을 만큼 골반을 낮추고, 발마다 바닥의 높이와 기울기에 맞춘다
            bool flat_ = !Slopes || Airborne || Stopped || down > 0.05f; slope = Vector3.Slerp(slope, flat_ ? Vector3.up : Ground, 1 - Mathf.Exp(-10 * dt)).normalized; bool hill = slope.y < 0.9994f; above = Mathf.Lerp(above, hill && !flat_ ? Above : 0, 1 - Mathf.Exp(-10 * dt)); slant = Mathf.MoveTowards(slant, hill ? Mathf.Clamp(-Mathf.Min(Rise(rig["AnkleL"].position), Rise(rig["AnkleR"].position)), 0, 0.5f) : 0, dt * 1.6f); if (slant > 0) { sunk += slant; rig["Root"].position += Vector3.down * slant; }
            float Up(Vector3 at) => hill ? Rise(at) + 0.35f * size * (1 / slope.y - 1) : 0; // 그 자리의 바닥이 기체의 발밑보다 얼마나 높은지
            standing = speed < 0.4f && !loose && shuffle < 0.1f && move == null ? standing + dt : 0;
            for (int i = 0; i < 2; i++)
            {
                ref var f = ref feet[i]; string s = Sides[i]; Transform hip = rig["Hip" + s], knee = rig["Knee" + s], ankle = rig["Ankle" + s]; Vector3 at = ankle.position + Vector3.up * sunk; float low = Sole(ankle, Shape_(ankle)) + sunk - ground, tilt = 0, face = ankle.eulerAngles.y; var pace = f.Was == Vector3.zero ? Vector3.zero : Level(at - f.Was) / dt; f.Was = at; f.Low = low; float dig = loose ? 0 : Mathf.Max(0, -0.025f - low); at.y += dig; low += dig; // 자세를 섞는 동안 다리보다 몸이 먼저 낮아지면 발이 땅속으로 든다
                if (f.On)
                {
                    var far = Level(f.At - at); if (far.magnitude > 2.5f * size) { f = default; continue; } /* 자리를 통째로 옮겼다 */ float turned = Mathf.DeltaAngle(face, f.Yaw); bool high = low > Leave; tilt = Heel(hip, knee, ankle, new Vector3(f.At.x, at.y + Up(f.At), f.At.z), turned, size, out f.Toe); bool over = far.magnitude > 1.15f * size || tilt > HeelMost || Mathf.Abs(turned) > (feet[1 - i].Step > 0 ? 62 : 38); /* 제자리에서 돌 때는 한 발씩 옮긴다. 두 발이 함께 뜨면 몸이 떠 보인다 */ // 다리가 다 펴지면 먼저 뒤꿈치가 들리고 앞코로 버틴다
                    if (loose || high || over) { f.On = false; f.Off = f.From = f.Tilt > 0.5f ? Level(f.Last - at) : far; tilt = 0; f.Turn = turned; f.Rest = over && !high && !loose ? StepTime : 0; f.Step = f.Rest; } // 다리가 모자라거나 몸이 너무 돌았으면 발을 들어 새 자리로 옮긴다
                    else if (standing > 0.12f && far.magnitude > Uneven * size && feet[1 - i].On) { f.On = false; f.Off = f.From = far; tilt = 0; f.Turn = turned; f.Step = f.Rest = StepTime; Settles++; } // 멈춘 뒤 두 발이 너무 벌어졌을 때만 한 번 모은다
                }
                else if (!loose && f.Step <= 0 && low < Touch && (speed < 9 || move != null) && pace.magnitude < Mathf.Max(fresh > 0 ? 16 : 4.8f, speed * 1.3f + 2)) { f.On = true; f.At = at + f.Off; f.Yaw = face + f.Turn; }
                float lift = 0, quick = f.On ? 3.4f : 2.6f; if (f.On) { f.Off = Level(f.At - at); f.Turn = Mathf.DeltaAngle(face, f.Yaw); }
                else
                {
                    if (f.Step > 0) { bool leave = f.Step > f.Rest - 0.03f; if (leave) f.From = Level(f.Last - at); /* 떼는 순간에는 끌지 않고 곧장 들어 올린다 */ f.Step = Mathf.Max(0, f.Step - dt); float u = f.Step / Mathf.Max(0.01f, f.Rest); f.Off = f.From * Mathf.SmoothStep(0, 1, u); if (!leave) f.Turn *= Mathf.Clamp01(1 - dt * 12); lift = 0.34f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(1 - u)); if (leave) { f.Off = f.From; lift = 0.2f; quick = acting ? 8 : 4; } }
                    else { float k = Mathf.Exp(-(loose ? 9 : 15) * dt); f.Off *= k; f.Turn *= k; }
                    // 공격하며 발을 옮길 때는 끌지 않고 들어서 옮긴다. 두 발 가운데 더 빨리 움직이는 발만 든다
                    if ((!loose || Boosting && acting && !Airborne && air < 0.5f && !Stopped && floating <= 0.25f) && move != null && low < 0.3f && pace.magnitude > 3 && (!feet[1 - i].On || pace.magnitude > 5)) { lift = Mathf.Max(lift, Mathf.Clamp((pace.magnitude - 3) * 0.05f, 0.13f - Mathf.Max(0, low), 0.3f)); quick = 7; }
                }
                f.Lift = Mathf.MoveTowards(f.Lift, lift, dt * quick); f.Tilt = f.On ? tilt : Mathf.MoveTowards(f.Tilt, 0, dt * 260); if (!hill && f.Off.sqrMagnitude < 1e-6f && f.Lift < 0.002f && Mathf.Abs(f.Turn) < 0.05f && sunk < 0.001f && dig < 0.001f && f.Tilt < 0.05f) continue; var to = at + f.Off + Vector3.up * (f.Lift * size); if (f.On && f.Tilt > 0) to = f.Toe + Vector3.up * (f.Lift * size); else { if (f.Tilt > 0) to.y += Droop(ankle, f.Turn, f.Tilt, size); /* 뒤꿈치를 내리는 동안 앞코가 땅을 파고들지 않게 */ to.y += Up(to); } f.Last = to; Bend(s, hip, knee, ankle, to, f.Turn, size, Mathf.Clamp01(f.Off.magnitude / 0.08f + f.Lift / 0.05f + Mathf.Abs(f.Turn) / 5 + (sunk + dig) / 0.02f + f.Tilt / 3 + (hill ? Vector3.Angle(slope, Vector3.up) / 4 : 0)), f.Tilt);
            }
        }
        Bounds soleL, soleR; Bounds Shape_(Transform ankle) { if (soleL.size == Vector3.zero) { soleL = rig["AnkleL"].GetComponent<MeshFilter>().sharedMesh.bounds; soleR = rig["AnkleR"].GetComponent<MeshFilter>().sharedMesh.bounds; } return ankle == rig["AnkleL"] ? soleL : soleR; }
        const float HeelMost = 36;
        /// <summary>발바닥을 붙인 채로는 다리가 모자랄 때 뒤꿈치를 몇 도 들면 닿는지. 앞코는 그 자리에 있고 발목만 앞 위로 돈다</summary>
        float Heel(Transform hip, Transform knee, Transform ankle, Vector3 to, float turn, float size, out Vector3 place)
        {
            place = to; if (Reaches(hip, knee, ankle, to, size)) return 0; var b = Shape_(ankle); var foot = Quaternion.Euler(0, turn, 0) * ankle.rotation; var tip = foot * (b.center + new Vector3(0, -b.extents.y, b.extents.z * 0.86f)) * size; var side = Vector3.Cross(Vector3.up, Level(foot * Vector3.forward).normalized);
            var hold = slope.y < 0.9994f ? Quaternion.FromToRotation(Vector3.up, slope) : Quaternion.identity;
            for (float up = 3; up <= HeelMost; up += 3) { place = to + hold * (tip - Quaternion.AngleAxis(up, side) * tip); if (!Reaches(hip, knee, ankle, place, size)) continue; float lo = up - 3, hi = up; for (int i = 0; i < 6; i++) { float mid = (lo + hi) / 2; if (Reaches(hip, knee, ankle, to + hold * (tip - Quaternion.AngleAxis(mid, side) * tip), size)) hi = mid; else lo = mid; } place = to + hold * (tip - Quaternion.AngleAxis(hi, side) * tip); return hi; }
            place = to; return 99;
        }
        float Droop(Transform ankle, float turn, float tilt, float size) { var b = Shape_(ankle); var foot = Quaternion.Euler(0, turn, 0) * ankle.rotation; var tip = foot * (b.center + new Vector3(0, -b.extents.y, b.extents.z * 0.86f)) * size; return Mathf.Max(0, tip.y - (Quaternion.AngleAxis(tilt, Vector3.Cross(Vector3.up, Level(foot * Vector3.forward).normalized)) * tip).y); }
        static bool Reaches(Transform hip, Transform knee, Transform ankle, Vector3 to, float size) => Vector3.Distance(hip.position, to) / size < (knee.localPosition.magnitude + ankle.localPosition.magnitude) * 0.999f;
        // 고관절과 무릎을 다시 풀어 발목을 그 자리에 둔다. 무릎은 한 축으로만 굽고 발바닥의 기울기는 그대로다
        void Bend(string s, Transform hip, Transform knee, Transform ankle, Vector3 to, float turn, float size, float w, float tilt = 0)
        {
            Vector3 e = knee.localPosition, f = ankle.localPosition, way = (to - hip.position) / size; var foot = Quaternion.Euler(0, turn, 0) * ankle.rotation; if (tilt > 0) foot = Quaternion.AngleAxis(tilt, Vector3.Cross(Vector3.up, Level(foot * Vector3.forward).normalized)) * foot; if (slope.y < 0.9994f) foot = Quaternion.FromToRotation(Vector3.up, slope) * foot; var front = Quaternion.Euler(0, turn, 0) * Level(hip.parent.forward).normalized; float d = Mathf.Clamp(way.magnitude, 0.3f, (e.magnitude + f.magnitude) * 0.9985f), lo = 0.02f, hi = 2.5f;
            for (int i = 0; i < 18; i++) { float mid = (lo + hi) / 2; if ((e + Rx(-mid) * f).magnitude > d) lo = mid; else hi = mid; } float bend = (lo + hi) / 2; var p = e + Rx(-bend) * f; var side = e - Vector3.Project(e, p); if (side.sqrMagnitude < 1e-6f) return;
            // 허벅지의 앞면이 다리가 향한 쪽을 보게 푼다. 무릎이 거의 펴졌을 때도 뒤집히지 않는다
            Vector3 right = Vector3.Cross(Vector3.up, front); var upper = Quaternion.LookRotation(way, Vector3.Cross(way, right)) * Quaternion.Inverse(Quaternion.LookRotation(p, Vector3.Cross(p, Vector3.right))); hip.rotation = Quaternion.Slerp(hip.rotation, upper, w); knee.localRotation = Quaternion.Slerp(knee.localRotation, Rx(-bend), w); ankle.rotation = foot;
            float lean = Mathf.Asin(Mathf.Clamp((hip.localRotation * Vector3.down).z, -1, 1)); Set("SkirtF" + s, Rx(Mathf.Max(0, lean * 0.8f))); Set("SkirtB" + s, Rx(Mathf.Min(0, lean * 0.6f)));
        }
    }
}
