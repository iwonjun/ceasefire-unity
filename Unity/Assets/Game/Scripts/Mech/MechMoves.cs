using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 큰 동작의 시간표: 구르기, 연속 베기, 처형, 휘청임, 넘어짐. MechPose가 걷기 자세 위에 겹쳐 놓는다.
    /// 각은 도. 몸은 Pitch(앞으로 숙임 +), Yaw(오른쪽 +), Roll(오른쪽으로 기움 +), 팔은 Fore(앞으로 듦 +), Side(바깥 +), Turn(오른쪽 +), 팔꿈치와 무릎은 굽힘이 +.
    /// 칼은 팔뚝과 직각으로 앞을 보므로 Wrist -90이면 팔과 한 줄이 된다. 길이는 미터.
    /// </summary>
    public sealed class Move
    {
        public struct Arm { public float Fore, Side, Turn, Elbow, Wrist; public Arm(float fore, float side = 8, float turn = 0, float elbow = 15, float wrist = -30) { Fore = fore; Side = side; Turn = turn; Elbow = elbow; Wrist = wrist; } }
        public sealed class Key
        {
            public float T, Pitch, Yaw, Roll, X, Up, Z, Tumble, Tuck, Free; /// <summary>구를 때 몸을 틀어 한쪽 어깨를 앞세우는 정도(0~1)와, 그 어깨 쪽으로 기우는 각, 그쪽 옆으로 눕는 각</summary>
            public float Lead, Lean, Lay; public Arm L = new Arm(8), R = new Arm(8); public float HipL = 12, KneeL = 22, HipR = -8, KneeR = 22, Head;
            /// <summary>이 자세까지 가는 빠르기. 0은 부드럽게, +는 처음에 확, -는 끝에 확</summary>
            public float Ease; /// <summary>두 손으로 쥔 칼자루의 자리(두 어깨의 가운데 기준, 팔 길이가 1)와 칼끝이 향하는 쪽. Point는 오른쪽 +, Rise는 위쪽 +인 각이고 몸통 기준이다</summary>
            public Vector3 Hilt = new Vector3(-0.05f, -0.44f, 0.62f); public float Point = -10, Rise = 50;
        }
        public string Name; public float Length, Speed = 1; public Key[] Keys;
        /// <summary>빔 날을 켜는 때와 빛 자국이 남는 때</summary>
        public float BladeOn = -1, BladeOff = -1, TrailOn, TrailOff;
        /// <summary>오른팔은 겨누던 대로 둔다</summary>
        public bool KeepGun; /// <summary>마지막 자세로 남는다(쓰러진 기체)</summary>
        public bool Hold; /// <summary>칼을 두 손으로 쥔다. 팔은 L, R이 아니라 Hilt, Point, Rise를 따른다</summary>
        public bool Both; /// <summary>총을 두 손으로 가슴 앞에 끌어안는다</summary>
        public bool Port;

        static readonly Dictionary<string, Move> all = new Dictionary<string, Move>();
        public static Move Of(string name) => all.TryGetValue(name, out var m) ? m : null; public static IEnumerable<string> Names => all.Keys;
        static Move Add(string name, float length, params Key[] keys) { var m = new Move { Name = name, Length = length, Keys = keys }; all[name] = m; return m; }
        /// <summary>몸과 다리의 좌우를 뒤집은 동작을 만든다. 총과 칼을 든 손이 다르므로 팔은 그대로 둔다</summary>
        static Move Mirror(string name, Move m)
        {
            var keys = new Key[m.Keys.Length];
            for (int i = 0; i < keys.Length; i++) { var k = m.Keys[i]; keys[i] = new Key { T = k.T, Pitch = k.Pitch, Yaw = -k.Yaw, Roll = -k.Roll, X = -k.X, Up = k.Up, Z = k.Z, Tumble = k.Tumble, Tuck = k.Tuck, Free = k.Free, Lead = k.Lead, Lean = k.Lean, Lay = k.Lay, L = k.L, R = k.R, Hilt = k.Hilt, Point = k.Point, Rise = k.Rise, HipL = k.HipR, KneeL = k.KneeR, HipR = k.HipL, KneeR = k.KneeL, Head = k.Head, Ease = k.Ease }; }
            return Add(name, m.Length, keys);
        }
        Move Blade(float on, float off, float trailOn, float trailOff) { BladeOn = on; BladeOff = off; TrailOn = trailOn; TrailOff = trailOff; return this; }

        static Move()
        {
            Arm rest = new Arm(10), fold = new Arm(38, 6, -10, 95, 0), foldL = new Arm(38, 6, 10, 95, -20), gun = new Arm(20, 18, 0, 40, 0);
            // ---------------------------------------------------------------- 구르기. 낙법이다: 발, 무릎, 골반, 어깨의 차례로 땅에 닿으며 충격을 나누고, 그 힘으로 일어선다
            // 왼쪽 어깨가 앞서는 때의 자세. 오른쪽이 앞서면 좌우를 뒤집은 RollR을 쓴다. Tumble은 가는 쪽으로 넘어간 각, Lay는 옆으로 누운 각
            Arm hug = new Arm(18, 4, -42, 84, 0); // 총을 가슴 앞으로 끌어안는다
            var roll = Add("Roll", 0.9f,
                new Key { T = 0, L = foldL, R = fold },
                new Key { T = 0.1f, Pitch = 34, Lead = 0.7f, Lean = 8, HipL = 84, KneeL = 132, HipR = 98, KneeR = 128, L = new Arm(62, 4, 30, 56, -20), R = hug, Head = 20, Ease = 1 }, // 두 발로 받고 무릎을 깊이 굽힌다
                new Key { T = 0.2f, Tumble = 32, Tuck = 0.75f, Pitch = 14, Lead = 1, Lean = 12, Lay = 48, HipL = 62, KneeL = 138, HipR = 92, KneeR = 126, L = new Arm(72, 6, 40, 60, -20), R = hug, Head = 34 }, // 앞선 쪽 무릎과 골반으로 무너진다
                new Key { T = 0.34f, Tumble = 150, Tuck = 1, Pitch = 24, Lead = 1, Lean = 10, Lay = 56, HipL = 112, KneeL = 142, HipR = 104, KneeR = 132, L = new Arm(48, 12, 30, 84, -20), R = hug, Head = 40 }, // 어깨에서 등으로 비스듬히 흘린다
                new Key { T = 0.48f, Tumble = 262, Tuck = 1, Pitch = 18, Lead = 1, Lean = 6, Lay = 50, HipL = 110, KneeL = 142, HipR = 92, KneeR = 104, L = new Arm(30, 58, 0, 14, -10), R = hug, Head = 30 }, // 팔로 바닥을 치고 반대쪽 골반으로 넘어간다
                new Key { T = 0.6f, Tumble = 342, Tuck = 0.5f, Pitch = 26, Lead = 0.7f, Lay = 16, HipL = 30, KneeL = 124, HipR = 96, KneeR = 104, L = new Arm(20, 44, 0, 24, -20), R = hug, Head = 6 }, // 뒤에 있던 발이 먼저 딛는다
                new Key { T = 0.7f, Tumble = 360, Pitch = 26, Lead = 0.3f, HipL = -4, KneeL = 88, HipR = 78, KneeR = 94, L = new Arm(6, 36, 0, 30, -30), R = new Arm(30, 14, -8, 78, 0), Head = -8 },
                new Key { T = 0.9f, Tumble = 360, Pitch = 4, HipL = 22, KneeL = 34, HipR = -8, KneeR = 30, L = rest, R = gun });
            Mirror("RollR", roll);
            // ---------------------------------------------------------------- 연속 베기. 왼손의 칼
            Add("Slash1", 0.8f, // 앞발을 먼저 디디고 그 위에서 벤다
                new Key { T = 0, L = rest },
                new Key { T = 0.12f, Yaw = -34, Pitch = 3, Roll = -5, L = new Arm(92, 0, -66, 46, -42), R = fold, HipL = 24, KneeL = 62, HipR = 12, KneeR = 34, Ease = 1 },
                new Key { T = 0.225f, Yaw = -43, Pitch = 6, Roll = -6, L = new Arm(97, 0, -80, 48, -40), R = fold, HipL = 40, KneeL = 46, HipR = -10, KneeR = 30 },
                new Key { T = 0.34f, Yaw = 48, Pitch = 18, Roll = 8, L = new Arm(72, 0, 62, 4, -84), R = new Arm(-20, 34, 0, 60, 0), HipL = 46, KneeL = 48, HipR = -30, KneeR = 30, Ease = 2 },
                new Key { T = 0.5f, Yaw = 56, Pitch = 20, Roll = 9, L = new Arm(62, 0, 78, 14, -80), R = new Arm(-24, 36, 0, 60, 0), HipL = 48, KneeL = 52, HipR = -30, KneeR = 32 },
                new Key { T = 0.8f, L = rest }).Blade(0.02f, 0.64f, 0.18f, 0.46f);
            Add("Slash2", 0.76f,
                new Key { T = 0, Yaw = 40, L = new Arm(66, 0, 70, 20, -70), HipL = 30, KneeL = 40, HipR = -20 },
                new Key { T = 0.19f, Yaw = 58, Pitch = 8, Roll = 4, L = new Arm(84, 0, 92, 62, -50), R = fold, HipL = 34, KneeL = 46, HipR = -18, KneeR = 36, Ease = 1 },
                new Key { T = 0.31f, Yaw = -46, Pitch = 10, Roll = -10, L = new Arm(92, 0, -66, 4, -86), R = new Arm(10, 48, 0, 60, 0), HipL = -26, KneeL = 30, HipR = 46, KneeR = 48, Ease = 2 },
                new Key { T = 0.47f, Yaw = -56, Pitch = 9, Roll = -12, L = new Arm(100, 0, -84, 10, -84), R = new Arm(6, 52, 0, 60, 0), HipL = -28, KneeL = 32, HipR = 48, KneeR = 52 },
                new Key { T = 0.76f, L = rest }).Blade(0, 0.62f, 0.15f, 0.43f);
            Add("Slash3", 1.12f,
                new Key { T = 0, Yaw = -30, L = new Arm(96, 0, -50, 30, -70) },
                new Key { T = 0.3f, Yaw = -10, Pitch = -20, Up = 0.7f, Free = 1, L = new Arm(178, 0, 10, 62, -30), R = new Arm(150, 10, -20, 70, 0), HipL = 58, KneeL = 88, HipR = -6, KneeR = 60, Head = -12, Ease = 1 },
                new Key { T = 0.42f, Yaw = 6, Pitch = 46, L = new Arm(44, 0, 18, 2, -76), R = new Arm(30, 20, -10, 60, 0), HipL = 82, KneeL = 88, HipR = -22, KneeR = 62, Head = -20, Ease = 2 },
                new Key { T = 0.66f, Yaw = 6, Pitch = 48, L = new Arm(40, 0, 20, 4, -72), R = new Arm(26, 24, -10, 60, 0), HipL = 84, KneeL = 92, HipR = -22, KneeR = 64, Head = -20 },
                new Key { T = 1.12f, L = rest }).Blade(0, 0.9f, 0.24f, 0.56f);
            Add("DashSlash", 0.95f,
                new Key { T = 0, Pitch = 16, L = rest },
                new Key { T = 0.16f, Yaw = 64, Pitch = 30, L = new Arm(58, 0, 96, 50, -60), R = new Arm(-30, 20, 0, 40, 0), HipL = 60, KneeL = 78, HipR = -34, KneeR = 44, Ease = 1 },
                new Key { T = 0.29f, Yaw = -58, Pitch = 26, Roll = -14, L = new Arm(84, 0, -74, 0, -90), R = new Arm(-10, 60, 0, 40, 0), HipL = -34, KneeL = 40, HipR = 70, KneeR = 80, Ease = 2 },
                new Key { T = 0.6f, Yaw = -64, Pitch = 24, Roll = -14, L = new Arm(90, 0, -92, 6, -88), R = new Arm(-12, 62, 0, 40, 0), HipL = -36, KneeL = 44, HipR = 72, KneeR = 84 },
                new Key { T = 0.95f, L = rest }).Blade(0, 0.75f, 0.12f, 0.5f);
            Arm chamber = new Arm(-38, 10, 30, 122, -84); // 칼끝을 앞으로 둔 채 팔꿈치를 뒤로 뺀다
            Add("Lance", 1.24f, // 오른쪽 어깨로 들이받고, 뒤로 뺐던 칼을 몸을 풀며 찌른다
                new Key { T = 0, Yaw = -26, L = new Arm(60, 0, -40, 60, -70) },
                new Key { T = 0.1f, Yaw = -34, Pitch = 4, L = chamber, R = fold, HipL = 26, KneeL = 56, HipR = 20, KneeR = 58, Ease = 1 },
                new Key { T = 0.21f, Yaw = -64, Pitch = 30, Roll = 5, Z = 0.2f, L = chamber, R = fold, HipL = -38, KneeL = 30, HipR = 60, KneeR = 66, Head = -12, Ease = 2 },
                new Key { T = 0.395f, Yaw = -58, Pitch = 18, Roll = 3, L = new Arm(-46, 12, 34, 126, -82), R = fold, HipL = -22, KneeL = 46, HipR = 46, KneeR = 62, Head = -6 },
                new Key { T = 0.5f, Yaw = 48, Pitch = 24, Roll = -3, L = new Arm(82, 0, -44, 0, -92), R = new Arm(-34, 28, 0, 70, 0), HipL = 66, KneeL = 68, HipR = -40, KneeR = 24, Head = -10, Ease = 2 },
                new Key { T = 0.72f, Yaw = 52, Pitch = 26, Roll = -3, L = new Arm(84, 0, -48, 2, -92), R = new Arm(-36, 30, 0, 70, 0), HipL = 68, KneeL = 72, HipR = -40, KneeR = 26, Head = -10 },
                new Key { T = 1.24f, L = rest }).Blade(0, 1.02f, 0.4f, 0.64f);
            foreach (int q in new[] { 1, -1 }) Add(q > 0 ? "TurnR" : "TurnL", 0.98f, // 낮춘 채 뒤로 돌아서며 벤다. 몸이 도는 것은 Mech가 하고, 여기서는 칼이 몸보다 늦게 따라온다
                new Key { T = 0, L = rest },
                new Key { T = 0.13f, Yaw = -52 * q, Pitch = 20, Roll = -5 * q, L = q > 0 ? new Arm(88, 0, -84, 50, -46) : new Arm(78, 0, 92, 62, -50), R = fold, HipL = q > 0 ? 34 : 44, KneeL = 78, HipR = q > 0 ? 44 : 34, KneeR = 78, Head = -10, Ease = 1 },
                new Key { T = 0.3f, Yaw = 50 * q, Pitch = 22, Roll = 9 * q, L = q > 0 ? new Arm(74, 0, 60, 2, -86) : new Arm(88, 0, -66, 2, -88), R = new Arm(-12, 50, 0, 50, 0), HipL = q > 0 ? 56 : -30, KneeL = q > 0 ? 66 : 38, HipR = q > 0 ? -30 : 56, KneeR = q > 0 ? 38 : 66, Head = -8, Ease = 2 },
                new Key { T = 0.52f, Yaw = 60 * q, Pitch = 22, Roll = 10 * q, L = q > 0 ? new Arm(64, 0, 78, 10, -82) : new Arm(94, 0, -84, 8, -86), R = new Arm(-14, 52, 0, 50, 0), HipL = q > 0 ? 58 : -30, KneeL = q > 0 ? 70 : 40, HipR = q > 0 ? -30 : 58, KneeR = q > 0 ? 40 : 70, Head = -8 },
                new Key { T = 0.98f, L = rest }).Blade(0, 0.78f, 0.14f, 0.46f);
            Arm cocked = new Arm(104, 0, -88, 62, -34); // 첫 베기의 준비 자세를 더 깊게 감는다
            Add("ChargeHold", 9,
                new Key { T = 0, Yaw = -42, Pitch = 4, L = new Arm(96, 0, -78, 48, -40), R = fold, HipL = -14, KneeL = 34, HipR = 30, KneeR = 40 },
                new Key { T = 0.3f, Yaw = -66, Pitch = 14, Roll = -8, L = cocked, R = new Arm(-14, 30, 0, 52, 0), HipL = -20, KneeL = 62, HipR = 50, KneeR = 84, Head = -8, Ease = 1 },
                new Key { T = 9, Yaw = -70, Pitch = 17, Roll = -9, L = cocked, R = new Arm(-14, 30, 0, 52, 0), HipL = -20, KneeL = 66, HipR = 52, KneeR = 90, Head = -8 }).Blade(0, 9, 0, 0);
            Add("ChargeCut", 1.24f,
                new Key { T = 0, Yaw = -70, Pitch = 16, Roll = -9, L = cocked, R = fold, HipL = -20, KneeL = 62, HipR = 50, KneeR = 84 },
                new Key { T = 0.115f, Yaw = -76, Pitch = 19, Roll = -9, L = cocked, R = fold, HipL = -20, KneeL = 62, HipR = 50, KneeR = 90, Ease = 1 }, // 한 번 더 감는다. 칼이 닿을 때와 피해가 들어갈 때가 맞는다
                new Key { T = 0.265f, Yaw = 64, Pitch = 30, Roll = 12, L = new Arm(66, 0, 58, 0, -88), R = new Arm(-34, 44, 0, 50, 0), HipL = 76, KneeL = 80, HipR = -40, KneeR = 28, Head = -14, Ease = 2 },
                new Key { T = 0.6f, Yaw = 78, Pitch = 33, Roll = 14, L = new Arm(54, 0, 84, 10, -80), R = new Arm(-38, 48, 0, 50, 0), HipL = 80, KneeL = 88, HipR = -40, KneeR = 32, Head = -14 },
                new Key { T = 1.24f, L = rest }).Blade(0, 0.98f, 0.05f, 0.46f);
            Add("PlungeHold", 9,
                new Key { T = 0, L = rest },
                new Key { T = 0.16f, Pitch = -14, Free = 1, L = new Arm(176, 0, 10, 60, -40), R = new Arm(140, 10, -20, 80, 0), HipL = 70, KneeL = 100, HipR = 20, KneeR = 90, Ease = 1 },
                new Key { T = 9, Pitch = -14, Free = 1, L = new Arm(176, 0, 10, 60, -40), R = new Arm(140, 10, -20, 80, 0), HipL = 70, KneeL = 100, HipR = 20, KneeR = 90 }).Blade(0, 9, 0, 9);
            Add("Plunge", 1.05f,
                new Key { T = 0, Pitch = -6, L = new Arm(160, 0, 10, 40, -50), R = new Arm(120, 10, -20, 80, 0), HipL = 60, KneeL = 90, HipR = 10, KneeR = 80 },
                new Key { T = 0.07f, Pitch = 50, L = new Arm(36, 0, 16, 0, -72), R = new Arm(24, 24, -10, 50, 0), HipL = 100, KneeL = 112, HipR = -10, KneeR = 92, Head = -24, Ease = 1 },
                new Key { T = 0.42f, Pitch = 50, L = new Arm(34, 0, 18, 2, -70), R = new Arm(22, 26, -10, 50, 0), HipL = 100, KneeL = 114, HipR = -10, KneeR = 94, Head = -24 },
                new Key { T = 1.05f, L = rest }).Blade(0, 0.85f, 0, 0.2f);
            // 총을 든 돌진: 총을 끌어안고 오른 어깨를 앞세워 달려들고(Rush), 닿는 순간 밀어 넣는다(Shoulder)
            Add("Rush", 9,
                new Key { T = 0, Pitch = 14, L = foldL, R = fold },
                new Key { T = 0.16f, Yaw = -44, Pitch = 30, Roll = 5, Z = 0.12f, L = foldL, R = fold, HipL = -30, KneeL = 46, HipR = 48, KneeR = 66, Head = -14, Ease = 1 },
                new Key { T = 9, Yaw = -48, Pitch = 33, Roll = 6, Z = 0.14f, L = foldL, R = fold, HipL = -32, KneeL = 48, HipR = 50, KneeR = 70, Head = -14 }).Port = true;
            Add("Shoulder", 0.75f,
                new Key { T = 0, Yaw = -48, Pitch = 33, Roll = 6, Z = 0.14f, L = foldL, R = fold, HipL = -32, KneeL = 48, HipR = 50, KneeR = 70, Head = -14 }, // 달려오던 자세에서 그대로 밀어 넣는다
                new Key { T = 0.08f, Yaw = -62, Pitch = 34, Roll = 9, Z = 0.24f, L = foldL, R = fold, HipL = -42, KneeL = 32, HipR = 60, KneeR = 64, Head = -14, Ease = 1 },
                new Key { T = 0.3f, Yaw = -54, Pitch = 26, Roll = 6, L = foldL, R = fold, HipL = -36, KneeL = 34, HipR = 52, KneeR = 62, Head = -8 },
                new Key { T = 0.75f }).Port = true;
            // ---------------------------------------------------------------- 두 손으로 쥔 칼. 한 손 베기와 번갈아 나온다. 몸과 다리는 한 손 동작과 때가 같다
            Vector3 H(float x, float y, float z) => new Vector3(x, y, z); void Two(string name) => all[name].Both = true;
            Add("Slash2B", 0.8f, // 오른쪽 뒤로 감았다가 왼쪽으로 크게 가른다
                new Key { T = 0, Yaw = 40, HipL = 30, KneeL = 40, HipR = -20, Hilt = H(0.1f, -0.42f, 0.6f), Point = 30, Rise = 42 },
                new Key { T = 0.2f, Yaw = 56, Pitch = 10, Roll = 4, HipL = 34, KneeL = 50, HipR = -18, KneeR = 40, Hilt = H(0.24f, -0.22f, 0.5f), Point = 104, Rise = 30, Ease = 1 },
                new Key { T = 0.31f, Yaw = -44, Pitch = 16, Roll = -10, HipL = -28, KneeL = 32, HipR = 50, KneeR = 54, Hilt = H(-0.04f, -0.36f, 0.76f), Point = -46, Rise = -6, Ease = 2 },
                new Key { T = 0.49f, Yaw = -58, Pitch = 15, Roll = -12, HipL = -30, KneeL = 34, HipR = 52, KneeR = 58, Hilt = H(-0.14f, -0.38f, 0.66f), Point = -84, Rise = -8 },
                new Key { T = 0.82f }).Blade(0, 0.66f, 0.15f, 0.45f); Two("Slash2B");
            Add("Slash3B", 1.26f, // 두 손으로 머리 위까지 들어 올렸다가 내려찍는다
                new Key { T = 0, Yaw = -20, Hilt = H(-0.04f, -0.3f, 0.6f), Rise = 70 },
                new Key { T = 0.3f, Yaw = -4, Pitch = -20, Up = 0.7f, Free = 1, HipL = 58, KneeL = 88, HipR = -6, KneeR = 60, Head = -12, Hilt = H(0, 0.46f, 0.52f), Point = -4, Rise = 142, Ease = 1 },
                new Key { T = 0.42f, Yaw = 4, Pitch = 46, HipL = 82, KneeL = 88, HipR = -22, KneeR = 62, Head = -20, Hilt = H(0, -0.36f, 0.72f), Point = 0, Rise = 6, Ease = 2 },
                new Key { T = 0.68f, Yaw = 4, Pitch = 49, HipL = 84, KneeL = 94, HipR = -22, KneeR = 66, Head = -20, Hilt = H(0, -0.42f, 0.66f), Point = 0, Rise = 4 },
                new Key { T = 1.26f }).Blade(0, 0.98f, 0.24f, 0.58f); Two("Slash3B");
            Add("Thrust", 1.16f, // 칼을 든 돌진: 허리에 당겨 쥔 칼을 몸째로 밀어 넣는다
                new Key { T = 0, Yaw = 16, Pitch = 18, HipL = 20, KneeL = 50, HipR = -10, KneeR = 50, Hilt = H(-0.12f, -0.46f, 0.54f), Point = -16, Rise = 16 },
                new Key { T = 0.13f, Yaw = -26, Pitch = 20, Roll = -3, HipL = 6, KneeL = 60, HipR = 40, KneeR = 78, Head = -10, Hilt = H(-0.2f, -0.42f, 0.42f), Point = 26, Rise = 18, Ease = 1 },
                new Key { T = 0.24f, Yaw = 30, Pitch = 30, Roll = 3, HipL = 74, KneeL = 74, HipR = -44, KneeR = 24, Head = -16, Hilt = H(0.02f, -0.28f, 0.78f), Point = -30, Rise = 27, Ease = 2 },
                new Key { T = 0.37f, Yaw = 33, Pitch = 33, Roll = 3, HipL = 80, KneeL = 86, HipR = -46, KneeR = 26, Head = -16, Hilt = H(0.02f, -0.31f, 0.72f), Point = -33, Rise = 27 }, // 박힌 칼에 몸이 실리며 팔꿈치가 조금 접히고 앞 무릎이 눌린다
                new Key { T = 0.62f, Yaw = 34, Pitch = 32, Roll = 3, HipL = 78, KneeL = 82, HipR = -44, KneeR = 26, Head = -16, Hilt = H(0.02f, -0.3f, 0.74f), Point = -34, Rise = 28 },
                new Key { T = 1.16f }).Blade(0, 1.0f, 0.1f, 0.52f); Two("Thrust");
            Add("ChargeHoldB", 9, // 모아 베기도 두 손으로 쥐면 더 깊이 감는다
                new Key { T = 0, Yaw = -42, Pitch = 4, HipL = -14, KneeL = 34, HipR = 30, KneeR = 40, Hilt = H(-0.16f, -0.3f, 0.52f), Point = -80, Rise = 40 },
                new Key { T = 0.3f, Yaw = -62, Pitch = 14, Roll = -8, HipL = -20, KneeL = 62, HipR = 50, KneeR = 84, Head = -8, Hilt = H(-0.26f, -0.2f, 0.42f), Point = -112, Rise = 34, Ease = 1 },
                new Key { T = 9, Yaw = -66, Pitch = 17, Roll = -9, HipL = -20, KneeL = 66, HipR = 52, KneeR = 90, Head = -8, Hilt = H(-0.27f, -0.2f, 0.41f), Point = -116, Rise = 34 }).Blade(0, 9, 0, 0); Two("ChargeHoldB");
            Add("ChargeCutB", 1.24f,
                new Key { T = 0, Yaw = -66, Pitch = 16, Roll = -9, HipL = -20, KneeL = 62, HipR = 50, KneeR = 84, Hilt = H(-0.26f, -0.2f, 0.42f), Point = -112, Rise = 30 },
                new Key { T = 0.115f, Yaw = -72, Pitch = 19, Roll = -9, HipL = -20, KneeL = 62, HipR = 50, KneeR = 90, Hilt = H(-0.26f, -0.2f, 0.42f), Point = -112, Rise = 30, Ease = 1 }, // 한 번 더 감는다. 칼이 닿을 때와 피해가 들어갈 때가 맞는다
                new Key { T = 0.265f, Yaw = 60, Pitch = 30, Roll = 12, HipL = 76, KneeL = 80, HipR = -40, KneeR = 28, Head = -14, Hilt = H(0.06f, -0.34f, 0.74f), Point = 50, Rise = -6, Ease = 2 },
                new Key { T = 0.6f, Yaw = 74, Pitch = 33, Roll = 14, HipL = 80, KneeL = 88, HipR = -40, KneeR = 32, Head = -14, Hilt = H(0.16f, -0.38f, 0.62f), Point = 92, Rise = -8 },
                new Key { T = 1.24f }).Blade(0, 0.98f, 0.05f, 0.46f); Two("ChargeCutB");
            // ---------------------------------------------------------------- 맞는 쪽
            Add("HitFront", 0.62f,
                new Key { T = 0 },
                new Key { T = 0.09f, Pitch = -26, Z = -0.3f, L = new Arm(48, 46, 0, 40), R = new Arm(40, 50, 0, 40, 0), HipL = 26, KneeL = 30, HipR = -34, KneeR = 26, Head = -26, Ease = 2 },
                new Key { T = 0.28f, Pitch = -14, Z = -0.4f, L = new Arm(26, 34, 0, 40), R = new Arm(24, 36, 0, 40, 0), HipL = 18, KneeL = 46, HipR = -30, KneeR = 44, Head = 10 },
                new Key { T = 0.62f });
            Add("HitLeft", 0.66f, // 왼쪽에서 맞아 오른쪽으로 꺾인다
                new Key { T = 0 },
                new Key { T = 0.09f, Yaw = 44, Roll = 22, Pitch = 8, X = 0.3f, L = new Arm(30, 60, 20, 30), R = new Arm(-20, 40, 0, 50, 0), HipL = 34, KneeL = 50, HipR = -20, KneeR = 40, Head = 10, Ease = 2 },
                new Key { T = 0.32f, Yaw = 32, Roll = 14, Pitch = 14, X = 0.3f, L = new Arm(24, 40, 10, 40), R = new Arm(-10, 34, 0, 50, 0), HipL = 34, KneeL = 60, HipR = -16, KneeR = 50 },
                new Key { T = 0.66f });
            Add("HitRight", 0.66f,
                new Key { T = 0 },
                new Key { T = 0.09f, Yaw = -44, Roll = -22, Pitch = 8, X = -0.3f, L = new Arm(-20, 40, 0, 50), R = new Arm(30, 60, -20, 30, 0), HipL = -20, KneeL = 40, HipR = 34, KneeR = 50, Head = 10, Ease = 2 },
                new Key { T = 0.32f, Yaw = -32, Roll = -14, Pitch = 14, X = -0.3f, L = new Arm(-10, 34, 0, 50), R = new Arm(24, 40, -10, 40, 0), HipL = -16, KneeL = 50, HipR = 34, KneeR = 60 },
                new Key { T = 0.66f });
            Add("HitDown", 0.8f, // 위에서 맞아 찌그러진다
                new Key { T = 0 },
                new Key { T = 0.08f, Pitch = 44, L = new Arm(40, 40, 0, 30), R = new Arm(40, 40, 0, 30, 0), HipL = 76, KneeL = 96, HipR = 40, KneeR = 96, Head = 34, Ease = 2 },
                new Key { T = 0.4f, Pitch = 36, L = new Arm(34, 34, 0, 40), R = new Arm(34, 34, 0, 40, 0), HipL = 72, KneeL = 94, HipR = 36, KneeR = 92, Head = 24 },
                new Key { T = 0.8f });
            Add("DeadFront", 1.2f, // 등을 맞아 앞으로 고꾸라진다
                new Key { T = 0 },
                new Key { T = 0.14f, Pitch = 34, Free = 1, Up = 0.3f, L = new Arm(-30, 60, 0, 20), R = new Arm(-34, 64, 0, 20, 0), HipL = -10, KneeL = 40, HipR = -24, KneeR = 50, Head = -30, Ease = 1 },
                new Key { T = 0.46f, Pitch = 84, Free = 1, Up = -99, L = new Arm(150, 30, 0, 20), R = new Arm(140, 34, 0, 20, 0), HipL = 0, KneeL = 24, HipR = -8, KneeR = 30, Ease = -1 },
                new Key { T = 1.2f, Pitch = 84, Free = 1, Up = -99, L = new Arm(150, 30, 0, 20), R = new Arm(140, 34, 0, 20, 0), HipL = 0, KneeL = 20, HipR = -8, KneeR = 26 }).Hold = true;
            foreach (int q in new[] { 1, -1 }) Add(q > 0 ? "DeadSpinR" : "DeadSpinL", 1.3f, // 옆을 맞아 팽이처럼 돌며 쓰러진다
                new Key { T = 0 },
                new Key { T = 0.12f, Yaw = 80 * q, Roll = 18 * q, Free = 0.4f, Up = 0.2f, L = new Arm(30, 80, 0, 10), R = new Arm(30, 80, 0, 10, 0), HipL = 30, KneeL = 50, HipR = -24, KneeR = 40, Head = 10, Ease = 1 },
                new Key { T = 0.34f, Yaw = 240 * q, Roll = 26 * q, Pitch = -30, Free = 1, Up = 0.5f, L = new Arm(60, 86, 0, 6), R = new Arm(56, 86, 0, 6, 0), HipL = 46, KneeL = 50, HipR = -6, KneeR = 60, Head = 14 },
                new Key { T = 0.6f, Yaw = 330 * q, Pitch = -86, Free = 1, Up = -99, L = new Arm(-6, 72, 0, 6, -84), R = new Arm(-6, 64, 0, 6, 0), HipL = 30, KneeL = 46, HipR = 2, KneeR = 14, Head = 18, Ease = -1 },
                new Key { T = 1.3f, Yaw = 330 * q, Pitch = -86, Free = 1, Up = -99, L = new Arm(-6, 72, 0, 6, -84), R = new Arm(-6, 64, 0, 6, 0), HipL = 30, KneeL = 46, HipR = 2, KneeR = 14, Head = 18 }).Hold = true;
            Add("DeadSlump", 1.75f, // 젖혀졌다가 비틀거리며 무릎을 꿇고 앞으로 무너진다
                new Key { T = 0 },
                new Key { T = 0.1f, Pitch = -34, Z = -0.4f, L = new Arm(60, 56, 0, 20), R = new Arm(56, 60, 0, 20, 0), HipL = 30, KneeL = 30, HipR = -36, KneeR = 24, Head = -34, Ease = 2 },
                new Key { T = 0.42f, Pitch = 12, Roll = 10, L = new Arm(20, 30, 0, 30), R = new Arm(16, 34, 0, 30, 0), HipL = 44, KneeL = 60, HipR = -10, KneeR = 60, Head = 20 },
                new Key { T = 0.72f, Pitch = 20, Roll = -5, L = new Arm(14, 20, 0, 20), R = new Arm(10, 22, 0, 20, 0), HipL = 80, KneeL = 112, HipR = 4, KneeR = 100, Head = 34, Ease = -1 },
                new Key { T = 0.98f, Pitch = 26, L = new Arm(14, 20, 0, 20), R = new Arm(10, 22, 0, 20, 0), HipL = 82, KneeL = 116, HipR = 6, KneeR = 104, Head = 38 },
                new Key { T = 1.3f, Pitch = 84, Free = 1, Up = -99, L = new Arm(120, 40, 0, 30), R = new Arm(20, 40, 0, 20, 0), HipL = 10, KneeL = 40, HipR = -6, KneeR = 30, Head = 10, Ease = -1 },
                new Key { T = 1.75f, Pitch = 84, Free = 1, Up = -99, L = new Arm(120, 40, 0, 30), R = new Arm(20, 40, 0, 20, 0), HipL = 10, KneeL = 40, HipR = -6, KneeR = 30, Head = 10 }).Hold = true;
            Key lying(float t, float ease = 0) => new Key { T = t, Pitch = -86, Free = 1, Up = -99, Z = -0.4f, L = new Arm(-6, 58, 0, 6, -84), R = new Arm(-6, 50, 0, 6, 0), HipL = 24, KneeL = 38, HipR = 6, KneeR = 16, Head = 18, Ease = ease };
            Add("Fall", 2.35f, // 뒤로 날아가 눕고, 굴러 일어난다
                new Key { T = 0 },
                new Key { T = 0.16f, Pitch = -40, Free = 1, Up = 0.5f, Z = -0.4f, L = new Arm(80, 50, 0, 20), R = new Arm(76, 54, 0, 20, 0), HipL = 60, KneeL = 30, HipR = 40, KneeR = 30, Head = 20, Ease = 1 },
                lying(0.44f, -1), lying(1.25f),
                new Key { T = 1.65f, Pitch = 30, Yaw = 30, HipL = 96, KneeL = 118, HipR = -4, KneeR = 100, L = new Arm(60, 10, 0, 20), R = new Arm(30, 30, 0, 40, 0) },
                new Key { T = 2.35f });
            Add("Dead", 1.2f,
                new Key { T = 0 },
                new Key { T = 0.18f, Pitch = -38, Free = 1, Up = 0.4f, Z = -0.4f, L = new Arm(80, 50, 0, 20), R = new Arm(76, 54, 0, 20, 0), HipL = 50, KneeL = 30, HipR = 34, KneeR = 30, Head = 20, Ease = 1 },
                lying(0.5f, -1), lying(1.2f)).Hold = true;
            // ---------------------------------------------------------------- 적의 새 공격
            Add("Leap", 9,
                new Key { T = 0 },
                new Key { T = 0.4f, Pitch = 30, HipL = 78, KneeL = 100, HipR = 60, KneeR = 100, L = new Arm(-30, 20, 0, 30), R = new Arm(-30, 24, 0, 30, 0), Ease = 1 },
                new Key { T = 0.6f, Pitch = -18, Free = 1, L = new Arm(176, 0, 10, 60, -40), R = new Arm(60, 40, 0, 60, 0), HipL = 80, KneeL = 110, HipR = 20, KneeR = 90, Ease = 1 },
                new Key { T = 9, Pitch = -18, Free = 1, L = new Arm(176, 0, 10, 60, -40), R = new Arm(60, 40, 0, 60, 0), HipL = 80, KneeL = 110, HipR = 20, KneeR = 90 });
            Add("Tackle", 9,
                new Key { T = 0 },
                new Key { T = 0.35f, Yaw = -60, Pitch = 34, L = fold, R = fold, HipL = 70, KneeL = 88, HipR = -30, KneeR = 60, Ease = 1 },
                new Key { T = 9, Yaw = -60, Pitch = 34, L = fold, R = fold, HipL = 70, KneeL = 88, HipR = -30, KneeR = 60 });
            Add("Stomp", 1.5f, // 0.62초에 찍는다
                new Key { T = 0 },
                new Key { T = 0.5f, Pitch = -14, Roll = -9, HipR = 100, KneeR = 96, HipL = 0, KneeL = 10, L = new Arm(20, 40, 0, 40), R = new Arm(20, 44, 0, 40, 0) },
                new Key { T = 0.62f, Pitch = 24, HipR = 58, KneeR = 58, HipL = -26, KneeL = 40, L = new Arm(-10, 40, 0, 40), R = new Arm(-10, 44, 0, 40, 0), Ease = 2 },
                new Key { T = 0.95f, Pitch = 22, HipR = 58, KneeR = 62, HipL = -26, KneeL = 44, L = new Arm(-10, 40, 0, 40), R = new Arm(-10, 44, 0, 40, 0) },
                new Key { T = 1.5f });
            Add("Kick", 1.05f, // 0.42초에 찬다
                new Key { T = 0 },
                new Key { T = 0.3f, Pitch = -6, HipR = 96, KneeR = 108, HipL = 0, KneeL = 14, L = new Arm(20, 40), R = new Arm(10, 40, 0, 50, 0) },
                new Key { T = 0.42f, Pitch = -30, HipR = 104, KneeR = 6, HipL = -20, KneeL = 14, L = new Arm(-10, 50), R = new Arm(-20, 50, 0, 50, 0), Ease = 2 },
                new Key { T = 0.6f, Pitch = -26, HipR = 98, KneeR = 14, HipL = -18, KneeL = 16, L = new Arm(-10, 50), R = new Arm(-20, 50, 0, 50, 0) },
                new Key { T = 1.05f });
            // ---------------------------------------------------------------- 처형. 앞의 X는 하는 쪽, V는 당하는 쪽
            Key stab(float t, float ease = 0) => new Key { T = t, Yaw = 26, Pitch = 16, L = new Arm(86, 0, -14, 0, -90), R = new Arm(-20, 30, 0, 60, 0), HipL = 58, KneeL = 62, HipR = -34, KneeR = 26, Ease = ease };
            Add("X_Pierce", 2.5f, // 찌르고, 밀고, 들어 올리고, 발로 차 뽑는다
                new Key { T = 0 },
                new Key { T = 0.3f, Yaw = -44, Pitch = 12, L = new Arm(40, 0, -30, 118, -80), R = fold, HipL = 20, KneeL = 56, HipR = 20, KneeR = 60, Ease = 1 },
                stab(0.42f, 2), stab(0.85f),
                new Key { T = 1.15f, Yaw = 10, Pitch = -12, L = new Arm(122, 0, -6, 6, -88), R = new Arm(-20, 34, 0, 60, 0), HipL = 30, KneeL = 30, HipR = -18, KneeR = 16 },
                new Key { T = 1.42f, Yaw = 8, Pitch = -12, L = new Arm(124, 0, -6, 6, -88), R = new Arm(-20, 34, 0, 60, 0), HipL = 26, KneeL = 26, HipR = -14, KneeR = 14 },
                new Key { T = 1.56f, Yaw = -10, Pitch = -4, L = new Arm(88, 0, -10, 30, -86), R = new Arm(10, 40, 0, 60, 0), HipL = -4, KneeL = 12, HipR = 98, KneeR = 100, Ease = 1 },
                new Key { T = 1.68f, Yaw = -20, Pitch = -26, L = new Arm(60, 10, -50, 40, -80), R = new Arm(-10, 50, 0, 60, 0), HipL = -14, KneeL = 14, HipR = 98, KneeR = 6, Ease = 2 },
                new Key { T = 2.05f, Yaw = -14, Pitch = 10, L = new Arm(24, 40, -30, 6, -76), R = new Arm(10, 24, 0, 40, 0), HipL = 10, KneeL = 30, HipR = 30, KneeR = 40 },
                new Key { T = 2.5f, L = rest }).Blade(0, 2.3f, 0.3f, 1.95f);
            Key skewered(float t, float up, float pitch) => new Key { T = t, Pitch = pitch, Up = up, Free = up > 0.05f ? 1 : 0, L = new Arm(52, 20, 0, 40), R = new Arm(46, 24, 0, 40, 0), HipL = 20, KneeL = 40, HipR = 6, KneeR = 40, Head = 24 };
            Add("V_Pierce", 3.4f,
                new Key { T = 0, Pitch = 10, HipL = 40, KneeL = 70, HipR = 10, KneeR = 70 }, new Key { T = 0.4f, Pitch = 8, HipL = 40, KneeL = 66, HipR = 10, KneeR = 66 },
                new Key { T = 0.48f, Pitch = 34, Z = -0.5f, L = new Arm(76, 20, 0, 20), R = new Arm(70, 24, 0, 20, 0), HipL = 40, KneeL = 60, HipR = -10, KneeR = 50, Head = 34, Ease = 2 },
                skewered(0.85f, 0, 24), skewered(1.15f, 1.1f, 12), skewered(1.6f, 1.1f, 16),
                new Key { T = 1.76f, Pitch = -46, Free = 1, Up = 0.7f, L = new Arm(90, 40, 0, 20), R = new Arm(90, 44, 0, 20, 0), HipL = 60, KneeL = 20, HipR = 50, KneeR = 30, Ease = 2 },
                lying(2.05f, -1), lying(3.4f));
            Add("X_Cross", 2.7f, // 엇갈려 두 번 베고, 돌며 스쳐 지나가 등을 돌리고 멈춘다
                new Key { T = 0 },
                new Key { T = 0.22f, Yaw = -46, Pitch = 6, L = new Arm(130, 0, -70, 50, -40), R = fold, HipL = -10, KneeL = 34, HipR = 36, KneeR = 44, Ease = 1 },
                new Key { T = 0.34f, Yaw = 50, Pitch = 24, L = new Arm(46, 0, 64, 4, -84), R = new Arm(-20, 34, 0, 60, 0), HipL = 50, KneeL = 54, HipR = -30, KneeR = 30, Ease = 2 },
                new Key { T = 0.56f, Yaw = 60, Pitch = 14, L = new Arm(120, 0, 84, 50, -50), R = fold, HipL = 40, KneeL = 50, HipR = -24, KneeR = 34 },
                new Key { T = 0.68f, Yaw = -50, Pitch = 20, L = new Arm(52, 0, -66, 4, -86), R = new Arm(0, 50, 0, 60, 0), HipL = -28, KneeL = 32, HipR = 52, KneeR = 54, Ease = 2 },
                new Key { T = 0.98f, Yaw = -70, Pitch = 30, L = new Arm(70, 0, -96, 30, -76), R = fold, HipL = 60, KneeL = 92, HipR = 30, KneeR = 88, Ease = 1 },
                new Key { T = 1.14f, Yaw = 66, Pitch = 34, L = new Arm(80, 0, 72, 0, -90), R = new Arm(-20, 60, 0, 40, 0), HipL = 86, KneeL = 92, HipR = -36, KneeR = 50, Ease = 2 },
                new Key { T = 1.95f, Yaw = 60, Pitch = 32, L = new Arm(64, 0, 86, 4, -88), R = new Arm(-24, 60, 0, 40, 0), HipL = 90, KneeL = 100, HipR = -34, KneeR = 58, Head = 14 },
                new Key { T = 2.25f, Yaw = 10, Pitch = 6, L = new Arm(20, 36, -20, 4, -70), R = gun, HipL = 30, KneeL = 44, HipR = -14, KneeR = 34 },
                new Key { T = 2.7f, L = rest }).Blade(0, 2.35f, 0.16f, 1.3f);
            Add("V_Cross", 3.4f,
                new Key { T = 0, Pitch = 10, HipL = 40, KneeL = 70, HipR = 10, KneeR = 70 }, new Key { T = 0.3f, Pitch = 6, HipL = 36, KneeL = 60, HipR = 10, KneeR = 60 },
                new Key { T = 0.4f, Yaw = 40, Roll = 18, Pitch = -6, L = new Arm(30, 60), R = new Arm(-20, 50, 0, 50, 0), HipL = 26, KneeL = 40, HipR = -20, KneeR = 36, Ease = 2 },
                new Key { T = 0.64f, Yaw = 22, Roll = 10, L = new Arm(30, 46), R = new Arm(0, 40, 0, 50, 0), HipL = 26, KneeL = 50, HipR = -12, KneeR = 46 },
                new Key { T = 0.74f, Yaw = -42, Roll = -18, Pitch = -10, L = new Arm(-10, 50), R = new Arm(30, 60, 0, 40, 0), HipL = -20, KneeL = 40, HipR = 28, KneeR = 44, Ease = 2 },
                new Key { T = 1.1f, Yaw = -20, Pitch = 6, L = new Arm(16, 30), R = new Arm(20, 34, 0, 40, 0), HipL = 0, KneeL = 50, HipR = 20, KneeR = 54 },
                new Key { T = 1.2f, Yaw = 24, Pitch = -20, L = new Arm(60, 50), R = new Arm(56, 54, 0, 30, 0), HipL = 20, KneeL = 30, HipR = -20, KneeR = 30, Head = -30, Ease = 2 },
                new Key { T = 1.9f, Yaw = 10, Pitch = 14, L = new Arm(24, 20), R = new Arm(24, 20, 0, 30, 0), HipL = 30, KneeL = 60, HipR = 4, KneeR = 60, Head = 24 },
                new Key { T = 2.1f, Pitch = -40, Free = 1, Up = 0.4f, L = new Arm(90, 50), R = new Arm(90, 54, 0, 20, 0), HipL = 50, KneeL = 30, HipR = 40, KneeR = 30, Ease = 2 },
                lying(2.4f, -1), lying(3.4f));
            Key point(float t, float ease = 0) => new Key { T = t, Yaw = 18, Pitch = 12, L = new Arm(88, 0, 4, 20, 10), R = new Arm(44, 2, -14, 38, 0), HipL = 48, KneeL = 56, HipR = -28, KneeR = 28, Ease = ease };
            Key kicked(float t) => new Key { T = t, Yaw = 6, Pitch = -4, L = new Arm(84, 0, 4, 34, 10), R = new Arm(24, 4, -12, 82, 0), HipL = 44, KneeL = 56, HipR = -26, KneeR = 32, Ease = 2 };
            Key held(float t) => new Key { T = t, Pitch = 12, L = new Arm(40, 26, 0, 50), R = new Arm(36, 30, 0, 50, 0), HipL = 30, KneeL = 60, HipR = 0, KneeR = 58, Head = 12 };
            Add("X_Drop", 2.6f, // 뛰어올라 어깨 위로 내려찍는다. 몸이 오르내리는 것은 Finisher가 맡는다
                new Key { T = 0 },
                new Key { T = 0.3f, Pitch = 30, HipL = 84, KneeL = 108, HipR = 70, KneeR = 108, L = new Arm(-30, 14, 0, 40, -60), R = new Arm(-30, 24, 0, 40, 0), Ease = 1 },
                new Key { T = 0.48f, Pitch = -10, Free = 1, L = new Arm(150, 0, 0, 40, -60), R = new Arm(60, 40, 0, 50, 0), HipL = 20, KneeL = 30, HipR = -20, KneeR = 40, Ease = 1 },
                new Key { T = 0.85f, Pitch = -24, Free = 1, L = new Arm(182, 0, 8, 70, -40), R = new Arm(150, 10, -10, 80, 0), HipL = 84, KneeL = 110, HipR = 60, KneeR = 110 },
                new Key { T = 1.0f, Pitch = 44, L = new Arm(48, 0, 12, 0, -84), R = new Arm(30, 24, -10, 60, 0), HipL = 92, KneeL = 100, HipR = -8, KneeR = 84, Head = -20, Ease = 2 },
                new Key { T = 1.6f, Pitch = 46, L = new Arm(44, 0, 14, 4, -80), R = new Arm(26, 26, -10, 60, 0), HipL = 94, KneeL = 104, HipR = -8, KneeR = 88, Head = -20 },
                new Key { T = 2.0f, Yaw = -30, Pitch = 0, L = new Arm(70, 30, -60, 6, -80), R = gun, HipL = 20, KneeL = 34, HipR = 0, KneeR = 30, Ease = 1 },
                new Key { T = 2.6f, L = rest }).Blade(0.2f, 2.3f, 0.5f, 2);
            Add("V_Drop", 3.4f,
                held(0), new Key { T = 0.95f, Pitch = -18, HipL = 34, KneeL = 60, HipR = 0, KneeR = 58, Head = -40, L = new Arm(30, 40), R = new Arm(60, 30, 0, 60, 0) },
                new Key { T = 1.03f, Pitch = 60, L = new Arm(60, 30), R = new Arm(60, 30, 0, 20, 0), HipL = 104, KneeL = 128, HipR = 60, KneeR = 126, Head = 40, Ease = 2 },
                new Key { T = 1.85f, Pitch = 56, L = new Arm(50, 24), R = new Arm(50, 24, 0, 30, 0), HipL = 100, KneeL = 126, HipR = 58, KneeR = 124, Head = 40 },
                new Key { T = 3.4f, Pitch = 60, L = new Arm(50, 24), R = new Arm(50, 24, 0, 30, 0), HipL = 100, KneeL = 128, HipR = 58, KneeR = 126, Head = 44 });
            Add("X_Back", 2.5f, // 등 뒤에서 어깨를 잡고 꿰뚫어 옆으로 던진다
                new Key { T = 0 },
                new Key { T = 0.26f, Yaw = -40, Pitch = 10, L = new Arm(30, 0, -20, 118, -84), R = new Arm(96, 6, 0, 20, 0), HipL = 16, KneeL = 50, HipR = 34, KneeR = 50, Ease = 1 },
                new Key { T = 0.38f, Yaw = 34, Pitch = 18, L = new Arm(80, 0, -20, 0, -90), R = new Arm(80, 6, -10, 60, 0), HipL = 60, KneeL = 62, HipR = -34, KneeR = 26, Ease = 2 },
                new Key { T = 0.95f, Yaw = 30, Pitch = 10, L = new Arm(92, 0, -20, 0, -90), R = new Arm(84, 6, -10, 60, 0), HipL = 56, KneeL = 60, HipR = -30, KneeR = 28 },
                new Key { T = 1.2f, Yaw = 60, Pitch = 20, L = new Arm(86, 0, 0, 10, -90), R = new Arm(50, 20, 0, 60, 0), HipL = 60, KneeL = 72, HipR = -20, KneeR = 40 },
                new Key { T = 1.36f, Yaw = -70, Pitch = 14, Roll = -10, L = new Arm(80, 0, -90, 0, -90), R = new Arm(0, 50, 0, 50, 0), HipL = -30, KneeL = 36, HipR = 60, KneeR = 64, Ease = 2 },
                new Key { T = 1.8f, Yaw = -70, Pitch = 12, Roll = -10, L = new Arm(74, 0, -96, 4, -88), R = new Arm(0, 50, 0, 50, 0), HipL = -30, KneeL = 40, HipR = 60, KneeR = 68 },
                new Key { T = 2.5f, L = rest }).Blade(0, 2.2f, 0.26f, 1.6f);
            Add("V_Back", 3.4f,
                held(0), held(0.34f), new Key { T = 0.42f, Pitch = -34, Z = 0.4f, L = new Arm(70, 60, 0, 20), R = new Arm(66, 64, 0, 20, 0), HipL = 10, KneeL = 30, HipR = -20, KneeR = 40, Head = -40, Ease = 2 },
                new Key { T = 0.95f, Pitch = -26, L = new Arm(40, 50), R = new Arm(40, 54, 0, 30, 0), HipL = 10, KneeL = 44, HipR = -14, KneeR = 48, Head = -20 },
                new Key { T = 1.3f, Pitch = -20, Yaw = 30, L = new Arm(50, 50), R = new Arm(46, 54, 0, 30, 0), HipL = 20, KneeL = 50, HipR = -10, KneeR = 50 },
                new Key { T = 1.44f, Pitch = 20, Yaw = -60, Roll = -40, Free = 1, Up = 0.3f, L = new Arm(80, 60), R = new Arm(80, 60, 0, 20, 0), HipL = 40, KneeL = 40, HipR = 20, KneeR = 40, Ease = 2 },
                new Key { T = 1.7f, Pitch = 84, Yaw = -60, Free = 1, Up = -99, L = new Arm(150, 30, 0, 20), R = new Arm(140, 34, 0, 20, 0), HipL = 0, KneeL = 20, HipR = -8, KneeR = 26, Ease = -1 },
                new Key { T = 3.4f, Pitch = 84, Yaw = -60, Free = 1, Up = -99, L = new Arm(150, 30, 0, 20), R = new Arm(140, 34, 0, 20, 0), HipL = 0, KneeL = 20, HipR = -8, KneeR = 26 });
            Add("X_Disarm", 1.9f, // 조종사를 살린다: 총 든 팔만 잘라 낸다
                new Key { T = 0 },
                new Key { T = 0.28f, Yaw = -40, Pitch = 0, L = new Arm(168, 0, -40, 50, -40), R = fold, HipL = 10, KneeL = 40, HipR = 30, KneeR = 44, Ease = 1 },
                new Key { T = 0.4f, Yaw = 20, Pitch = 34, L = new Arm(40, 0, -10, 2, -80), R = new Arm(-20, 34, 0, 60, 0), HipL = 66, KneeL = 74, HipR = -26, KneeR = 44, Ease = 2 },
                new Key { T = 0.85f, Yaw = 20, Pitch = 32, L = new Arm(36, 0, -8, 4, -78), R = new Arm(-20, 34, 0, 60, 0), HipL = 66, KneeL = 76, HipR = -26, KneeR = 46 },
                new Key { T = 1.9f, L = rest }).Blade(0, 1.4f, 0.2f, 0.7f);
            Add("V_Disarm", 1.9f, held(0), held(0.36f),
                new Key { T = 0.46f, Yaw = -30, Roll = 16, Pitch = 20, L = new Arm(40, 30), R = new Arm(10, 40, 0, 20, 0), HipL = 60, KneeL = 80, HipR = 20, KneeR = 76, Ease = 2 }, held(1.1f), held(1.9f));
            foreach (var n in new[] { "V_Pierce", "V_Cross", "V_Drop", "V_Back" }) all[n].Hold = true;
            // ---------------------------------------------------------------- 무거운 것을 받친다. 왼손이 먼저 닿고, 총을 등 뒤로 돌린 오른팔이 뒤따라 받친다. 0.6초가 버티는 자세, 1.2초가 눌린 자세다
            Key bear(float t) => new Key { T = t, Pitch = 10, Yaw = -6, L = new Arm(158, 10, 4, 30, 30), R = new Arm(146, 20, -4, 52, -75), HipL = 50, KneeL = 58, HipR = -30, KneeR = 30, Head = -24 };
            Key sag(float t) => new Key { T = t, Pitch = 22, Yaw = -10, L = new Arm(146, 16, 4, 68, 30), R = new Arm(132, 26, -4, 84, -80), HipL = 84, KneeL = 104, HipR = -22, KneeR = 74, Head = -30 };
            Add("Brace", 1.6f,
                new Key { T = 0, L = rest, R = fold },
                new Key { T = 0.2f, Pitch = -6, Yaw = 16, L = new Arm(164, 6, 0, 16, 30), R = new Arm(60, 24, 0, 70, 0), HipL = 44, KneeL = 40, HipR = -26, KneeR = 24, Head = -26, Ease = 1 }, // 왼손이 먼저 나간다
                new Key { T = 0.34f, Pitch = 26, Yaw = -8, L = new Arm(140, 14, 4, 84, 30), R = new Arm(130, 24, -4, 88, -80), HipL = 88, KneeL = 108, HipR = -20, KneeR = 78, Head = -30, Ease = 2 }, // 무게가 실리며 주저앉는다
                bear(0.6f), sag(1.2f), sag(1.6f)).Hold = true;
            // 왼손을 뻗어 높은 손잡이를 잡아 내린다
            Add("Reach", 2.3f, new Key { T = 0, L = rest }, new Key { T = 0.6f, Pitch = 6, Yaw = 14, L = new Arm(112, 4, 6, 14, 20), HipL = 26, KneeL = 26, HipR = -14, KneeR = 24, Head = -12 }, new Key { T = 0.85f, Pitch = 6, Yaw = 14, L = new Arm(112, 4, 6, 14, 20), HipL = 26, KneeL = 26, HipR = -14, KneeR = 24, Head = -12 }, new Key { T = 1.1f, Pitch = 14, Yaw = 10, L = new Arm(62, 4, 6, 40, 10), HipL = 32, KneeL = 40, HipR = -16, KneeR = 34, Head = -4, Ease = 1 }, new Key { T = 1.7f, Pitch = 12, Yaw = 10, L = new Arm(60, 4, 6, 40, 10), HipL = 32, KneeL = 38, HipR = -16, KneeR = 32, Head = -10 }, new Key { T = 2.3f, L = rest }).KeepGun = true;
            // 칼끝을 앉은 상대의 조종석 앞에 겨눈 채 멈춘다
            Key halt(float t, float ease = 0) => new Key { T = t, Yaw = 24, Pitch = 12, L = new Arm(66, 0, -16, 0, -90), R = new Arm(-20, 26, 0, 50, 0), HipL = 44, KneeL = 50, HipR = -28, KneeR = 26, Head = 12, Ease = ease };
            Add("Halt", 1.9f, new Key { T = 0, Yaw = -40, Pitch = 16, L = new Arm(70, 0, -70, 10, -88), R = new Arm(-12, 50, 0, 40, 0), HipL = -20, KneeL = 40, HipR = 50, KneeR = 62 }, new Key { T = 0.55f, Yaw = -10, Pitch = 4, L = new Arm(96, 0, 10, 60, -70), R = new Arm(-20, 30, 0, 50, 0), HipL = 14, KneeL = 30, HipR = 6, KneeR = 30, Head = 4 }, halt(1.0f, 1), halt(1.9f)).Blade(0, 99, 0.6f, 0.95f).Hold = true;
            // 받치던 것을 소리 나지 않게 내려놓는다. 뒷걸음으로 물러나며 팔이 어깨에서 허리까지 내려온다
            Add("SetDown", 4.1f, bear(0),
                new Key { T = 1.3f, Pitch = 12, L = new Arm(128, 12, 4, 40, 20), R = new Arm(118, 20, -4, 58, -70), HipL = 46, KneeL = 60, HipR = -24, KneeR = 40, Head = -14 },
                new Key { T = 2.9f, Pitch = 26, L = new Arm(78, 10, 4, 34, 10), R = new Arm(70, 16, -4, 44, -50), HipL = 60, KneeL = 82, HipR = -16, KneeR = 62, Head = -4 },
                new Key { T = 3.4f, Pitch = 30, L = new Arm(62, 10, 4, 26, 0), R = new Arm(56, 16, -4, 34, -40), HipL = 64, KneeL = 90, HipR = -10, KneeR = 66, Head = 4 },
                new Key { T = 4.1f, L = rest, R = gun });
        }

        /// <summary>t초의 자세. 앞뒤 두 자세와 그 사이의 정도</summary>
        /// <summary>넘어간 각. 자세마다 멈칫거리지 않도록 빠르기를 이어서 돈다</summary>
        public float Spin(float t)
        {
            int n = Keys.Length, i = 0; while (i < n - 2 && Keys[i + 1].T <= t) i++; if (n < 2) return Keys[0].Tumble; float Slope(int q) => q < 0 || q > n - 2 ? 0 : (Keys[q + 1].Tumble - Keys[q].Tumble) / Mathf.Max(0.001f, Keys[q + 1].T - Keys[q].T);
            float Tangent(int q) { float l = Slope(q - 1), r = Slope(q); return l * r <= 0 ? 0 : 2 * l * r / (l + r); }
            float h = Mathf.Max(0.001f, Keys[i + 1].T - Keys[i].T), u = Mathf.Clamp01((t - Keys[i].T) / h), v = u * u, c = v * u; return (2 * c - 3 * v + 1) * Keys[i].Tumble + (c - 2 * v + u) * h * Tangent(i) + (3 * v - 2 * c) * Keys[i + 1].Tumble + (c - v) * h * Tangent(i + 1);
        }
        public void At(float t, out Key a, out Key b, out float k)
        {
            int i = 0; while (i < Keys.Length - 2 && Keys[i + 1].T <= t) i++; a = Keys[i]; b = Keys[Mathf.Min(i + 1, Keys.Length - 1)]; float u = Mathf.Clamp01((t - a.T) / Mathf.Max(0.001f, b.T - a.T));
            k = b.Ease > 0 ? 1 - Mathf.Pow(1 - u, 1 + b.Ease * 0.9f) : b.Ease < 0 ? Mathf.Pow(u, 1 - b.Ease) : u * u * (3 - 2 * u);
        }
    }
}
