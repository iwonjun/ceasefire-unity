using System;
using UnityEngine;
using static Ceasefire.Rbx;

namespace Ceasefire
{
    /// <summary>
    /// 두 손. 평소에는 칼을 왼쪽 허리에 차고 총을 양손으로 든다. 칼을 뽑으면 총은 등에 걸고, 두 손 동작에서는 오른손도 칼자루를 쥔다.
    /// 걷기 자세와 큰 동작(Layer)이 끝난 뒤에 팔을 다시 풀어 손을 총과 칼에 붙인다. 총도 칼도 관절에 매달린 채라 조립된 기체는 바꾸지 않는다.
    /// </summary>
    public sealed partial class MechPose
    {
        const float DrawTime = 0.26f, SheatheTime = 0.5f, SlingTime = 0.44f, UnslingTime = 0.42f;
        const float AimTwist = 44, CarryTwist = 10, GuardTwist = 16; // 도. 총을 겨눌 때 왼 어깨가 앞서도록 상체를 오른쪽으로 튼다
        static readonly Vector3 Fist = Rx(0.42f) * Vector3.forward; // 주먹 안을 지나는 축(손목 기준). 칼자루와 총열 덮개를 이 축에 맞춘다
        const float Pommel = -0.33f; // 칼자루에서 오른손이 쥐는 자리(m, 왼손 기준)

        /// <summary>칼을 들고 싸운다. 총은 등에 건다. 끄면 칼을 허리에 차고 총을 든다</summary>
        [NonSerialized] public bool Sword; /// <summary>총을 한 손으로 든다. 두 손으로 들면 상체를 틀어 오른팔이 몸 뒤로 숨으므로, 그 팔을 떼어 내야 하는 기체에 쓴다</summary>
        [NonSerialized] public bool OneHand;
        /// <summary>칼이 왼손에 있다</summary>
        public bool Drawn => sword && sword.parent == rig["WristL"]; /// <summary>총이 등에 걸려 있다</summary>
        public bool Slung => gun && gun.parent == rig["Back"]; /// <summary>총을 바로 쏠 수 있게 들었다</summary>
        public bool GunReady => gun && InHand && slung <= 0.01f && Whole("R") && (!Whole("L") || holdGun > 0.92f); /// <summary>오른손이 비어 칼을 두 손으로 쥘 수 있다</summary>
        public bool TwoHanded => sword && Whole("L") && Whole("R") && !InHand; /// <summary>왼손이 총을 받친 정도, 오른손이 칼자루를 쥔 정도(0~1)</summary>
        public float Support => gripGun; public float Joined => joinNow; /// <summary>칼자루를 쥔 오른손의 자리와 총열을 받친 왼손의 자리(월드)</summary>
        public Vector3 HiltEnd => sword ? sword.TransformPoint(0, 0, Pommel) : Vector3.zero; public Vector3 Foregrip => gun ? gun.TransformPoint(fore) : Vector3.zero;

        Transform gun, sword, muzzleWas; Vector3 fore, gunAt, swordAt, sheathAt, slingAt, middle; Quaternion gunTurn, swordTurn, sheathTurn, slingTurn; bool belt; float reach = 1.9f, tuck;
        float drawn, slung, holdGun, gripGun, guard, join, joinNow, twist, needUntil = -9; Vector3 slideP; Quaternion slideR; float cutting;
        // 이번 프레임에 섞인 값. Ready가 채우고 Put이 동작의 세기만큼 바꾼다
        float gunR, gunL, port, hilt; Vector3 hiltAt; float hiltYaw, hiltPitch;
        bool InHand => gun && gun.parent == rig["WristR"];
        bool Whole(string side) { var e = rig["Elbow" + side]; return e && e.gameObject.activeSelf; }

        /// <summary>오른손의 총과 왼손의 칼을 찾아 걸 자리를 정한다. 칼을 나중에 쥐여 주거나 총을 바꾸면 다시 부른다</summary>
        void Kit()
        {
            var wr = rig["WristR"]; var wl = rig["WristL"]; if (!wr || !wl || !rig["ArmL"] || !rig["Back"]) return; muzzleWas = rig.Muzzle;
            Vector3 l = rest[rig["ArmL"]], r = rest[rig["ArmR"]]; middle = (l + r) / 2; reach = rig["ElbowL"].localPosition.magnitude + wl.localPosition.magnitude + (rig.HandL ? rig.HandL.localPosition.magnitude : 0.4f);
            var m = rig.Muzzle; while (m && m.parent && m.parent != wr) m = m.parent; Transform found = m && m.parent == wr && m != rig.Muzzle && m != rig.HandR ? m : null;
            if (found && found != gun) { gun = found; gunAt = gun.localPosition; gunTurn = gun.localRotation; fore = gun.name.StartsWith("SMG") ? new Vector3(0, -0.27f, 0.88f) : gun.name.StartsWith("BeamRifle") ? new Vector3(0, -0.27f, 0.74f) : new Vector3(0, -0.26f, 0.70f); tuck = gun.name.StartsWith("SMG") ? 0.17f : gun.name.StartsWith("BeamRifle") ? 0.09f : 0; belt = true; Sling(); }
            if (!sword) { var s = wl.Find("BeamSaber"); if (!s) s = wl.Find("Blade"); if (!s) return; sword = s; swordAt = s.localPosition; swordTurn = s.localRotation; if (belt) Sheath(); else drawn = 1; }
            hold = sword.name == "Blade" && Drawn ? BladeWrist : 0;
        }
        // 칼집 자리: 왼쪽 옆 스커트의 바깥. 자루가 앞 위, 날이 뒤 아래로 간다
        void Sheath()
        {
            var side = rig["SkirtSL"]; if (!side) { belt = false; drawn = 1; return; } var b = side.GetComponent<MeshFilter>().sharedMesh.bounds; bool shaft = sword.name == "Blade";
            sheathAt = new Vector3(b.min.x - (shaft ? 0.09f : 0.06f), b.max.y - (shaft ? 0.10f : 0.16f), b.center.z + (shaft ? 0.30f : 0.12f)); sheathTurn = Quaternion.LookRotation(shaft ? new Vector3(-0.05f, -0.52f, -0.85f) : new Vector3(-0.06f, -0.9f, -0.42f), Vector3.left); drawn = 0; Hang(sword, side, sheathAt, sheathTurn);
        }
        // 총을 걸 자리: 등. 개머리가 오른 허리 뒤, 총구가 왼 어깨 위로 간다
        void Sling() { var b = rig["Back"].GetComponent<MeshFilter>().sharedMesh.bounds; bool slim = gun.name.StartsWith("Marksman"); slingAt = new Vector3(0.42f, b.min.y - 0.05f, b.min.z - (slim ? 0.16f : 0.32f)); slingTurn = Quaternion.LookRotation(new Vector3(-0.40f, 0.91f, slim ? 0.08f : -0.06f), Vector3.back); }
        static void Hang(Transform what, Transform on, Vector3 at, Quaternion turn) { what.SetParent(on, false); what.localPosition = at; what.localRotation = turn; }

        /// <summary>총을 쥔 채, 칼은 찬 채로 바로 바꾼다. 장면이 시작할 때 쓴다</summary>
        public void Stow()
        {
            Sword = false; needUntil = -9; if (belt && sword && rig["SkirtSL"]) { drawn = 0; if (Whole("L") || !Drawn) Hang(sword, rig["SkirtSL"], sheathAt, sheathTurn); } if (Slung) Hang(gun, rig["WristR"], gunAt, gunTurn); slung = 0; guard = join = 0; hold = Drawn && sword.name == "Blade" ? BladeWrist : 0;
        }

        // ---------------------------------------------------------------- 자세를 셈하기 전에: 무엇을 어느 손에 들었는지
        void Ready(float dt, bool swinging)
        {
            if (rig.Muzzle != muzzleWas) Kit(); float t = Now; bool l = Whole("L"), r = Whole("R"), own = move != null && move.BladeOn >= 0 && MoveLeft > 0.12f; if (own || swinging || Sword) needUntil = t + 0.35f;
            // 칼: 손이 허리로 가서 잡고(앞 절반), 뽑아 든다(뒤 절반)
            if (belt && sword)
            {
                bool want = t < needUntil && l && !Stopped; float was = drawn; if (l || !Drawn) drawn = Mathf.MoveTowards(drawn, want ? 1 : 0, dt / (want ? DrawTime : SheatheTime)); var hand = rig["WristL"]; var side = rig["SkirtSL"];
                if (drawn >= 0.5f != Drawn && l) { sword.SetParent(Drawn ? side : hand, true); slideP = sword.localPosition; slideR = sword.localRotation; hold = Drawn && sword.name == "Blade" ? BladeWrist : 0; }
                if (was != drawn && (l || !Drawn)) { float k = Mathf.SmoothStep(0, 1, Drawn ? drawn * 2 - 1 : 1 - drawn * 2); sword.localPosition = Vector3.Lerp(slideP, Drawn ? swordAt : sheathAt, k); sword.localRotation = Quaternion.Slerp(slideR, Drawn ? swordTurn : sheathTurn, k); }
            }
            // 총: 등으로 돌려 걸거나 도로 꺼낸다. 땅에 내려놓은 총(LaidGun)은 건드리지 않는다
            if (gun && r && (InHand || Slung))
            {
                bool away = Sword && !Stopped; float was = slung; slung = Mathf.MoveTowards(slung, away ? 1 : 0, dt / (away ? SlingTime : UnslingTime));
                if (slung >= 0.5f != Slung) { gun.SetParent(Slung ? rig["WristR"] : rig["Back"], true); slideGP = gun.localPosition; slideGR = gun.localRotation; }
                if (was != slung) { float k = Mathf.SmoothStep(0, 1, Slung ? slung * 2 - 1 : 1 - slung * 2); gun.localPosition = Vector3.Lerp(slideGP, Slung ? slingAt : gunAt, k); gun.localRotation = Quaternion.Slerp(slideGR, Slung ? slingTurn : gunTurn, k); }
            }
            bool two = InHand && !OneHand && slung <= 0.35f && l && r && !Stopped;
            holdGun = Mathf.MoveTowards(holdGun, two ? 1 : 0, dt / 0.2f); gripGun = Mathf.MoveTowards(gripGun, two && drawn <= 0.02f || two && !belt ? 1 : 0, dt / 0.24f);
            guard = Mathf.MoveTowards(guard, Sword && Drawn && l && !Stopped ? 1 : 0, dt / 0.18f); join = Mathf.MoveTowards(join, Drawn && l && r && !Stopped && !InHand && (!gun || slung > 0.98f || !Slung) ? 1 : 0, dt / 0.14f);
            // 상체를 튼다. 겨눌 때는 몸이 덜 돈 만큼도 상체가 메운다
            float face = Mathf.Lerp(CarryTwist, Mathf.Clamp(AimTwist + yaw * Mathf.Rad2Deg, -5, 72), aim), to = Ease(holdGun) * face * (1 - guard) + guard * GuardTwist; twist = Mathf.Lerp(twist, to, 1 - Mathf.Exp(-9 * dt));
            // 두 손이 앞에서 만나도록 어깨를 앞으로 내민다
            float fl = Mathf.Max(Ease(gripGun), Ease(guard)), fr = Ease(guard); Slide("ArmL", new Vector3(0.05f, 0, 0.17f) * fl); Slide("ShoulderL", new Vector3(0.03f, 0, 0.13f) * fl); Slide("ArmR", new Vector3(-0.05f, 0, 0.17f) * fr); Slide("ShoulderR", new Vector3(-0.03f, 0, 0.13f) * fr);
            cutting = Mathf.MoveTowards(cutting, swinging ? 1 : 0, dt / 0.12f); gunR = Ease(holdGun); gunL = Ease(gripGun) * (1 - cutting); port = 0; hilt = Ease(guard) * (1 - cutting); /* 무릎을 꿇은 채 베는 옛 동작은 왼팔만 쓴다 */ float run = glide * (1 - air), bob = 0.012f * Mathf.Sin(phase * 2) * (1 - run);
            // 칼을 든 자세: 자루를 배 앞에 두고 칼끝을 앞 위로. 부스트로 달리면 자루를 허리로 당기고 칼끝을 눕혀 앞을 겨눈다
            hiltAt = Vector3.Lerp(new Vector3(-0.05f, -0.44f + bob, 0.62f), new Vector3(-0.12f, -0.46f, 0.54f), run); hiltYaw = Mathf.Lerp(-10, -GuardTwist, run); hiltPitch = Mathf.Lerp(50, 7, run);
        }
        Vector3 slideGP, letGo, letAxis; Quaternion slideGR;
        static float Ease(float t) => t * t * (3 - 2 * t);
        void Slide(string name, Vector3 by) { var j = rig[name]; if (j) j.localPosition = rest[j] + by; }
        /// <summary>큰 동작이 손을 얼마나 가져가는지. 자세를 겹칠 때마다 부른다</summary>
        void Take(Move m, Move.Key a, Move.Key b, float k, float w)
        {
            gunR = Mathf.Lerp(gunR, m.KeepGun || m.Port ? gunR : 0, w); gunL = Mathf.Lerp(gunL, m.Port ? gunL : 0, w); port = Mathf.Lerp(port, m.Port ? 1 : 0, w); hilt = Mathf.Lerp(hilt, m.Both ? 1 : 0, w); if (!m.Both) return;
            hiltAt = Vector3.Lerp(hiltAt, Vector3.Lerp(a.Hilt, b.Hilt, k), w); hiltYaw = Mathf.Lerp(hiltYaw, Mathf.Lerp(a.Point, b.Point, k), w); hiltPitch = Mathf.Lerp(hiltPitch, Mathf.Lerp(a.Rise, b.Rise, k), w);
        }

        // ---------------------------------------------------------------- 자세를 다 셈한 뒤: 손을 붙인다
        void Hands(float armKick, float elbowKick)
        {
            var core = rig["Core"]; if (!core || !rig.HandL || !rig.HandR) return; joinNow = 0;
            if (gun && InHand && gunR > 0.001f)
            {
                // 겨눌 때는 총열이 정확히 조준 쪽을, 들고 다닐 때는 왼쪽 앞 아래를 본다
                var way = Vector3.Slerp(Aim(-34 * Mathf.Deg2Rad, -24 * Mathf.Deg2Rad), Aim(yaw, pitch), aim); var line = transform.rotation * way; float up = armKick * 13; var turn = Quaternion.LookRotation(line, Vector3.up) * Quaternion.Euler(-up, 0, 0);
                Vector3 right = rest[rig["ArmR"]], at = right + new Vector3(-0.055f, -0.335f, 0.42f) * reach; float lift = Mathf.Asin(Mathf.Clamp(way.y, -1, 1)) * Mathf.Rad2Deg; var flat = core.InverseTransformDirection(line); flat.y = 0; if (flat.sqrMagnitude > 0.01f) at = middle + Quaternion.AngleAxis(-lift * 0.5f, Vector3.Cross(Vector3.up, flat.normalized)) * (at - middle);
                var grip = core.TransformPoint(at) - line * (tuck + elbowKick * 0.42f + armKick * 0.08f);
                if (port > 0.001f) { grip = Vector3.Lerp(grip, core.TransformPoint(right + new Vector3(-0.26f, -0.44f, 0.60f) * reach), port); turn = Quaternion.Slerp(turn, core.rotation * Quaternion.LookRotation(new Vector3(-0.58f, 0.76f, 0.28f), new Vector3(0.1f, -0.2f, 1)), port); }
                Reach("R", grip, Vector3.zero, Vector3.zero, core.TransformDirection(new Vector3(0.55f, -1, -0.45f)), gunR, turn * Quaternion.Inverse(gunTurn));
            }
            // 칼을 겨눈다. 왼손이 날 쪽, 오른손이 자루 끝이다
            if (Drawn && hilt > 0.001f) { var dir = core.rotation * (Quaternion.Euler(-hiltPitch, hiltYaw, 0) * Vector3.forward); Reach("L", core.TransformPoint(middle + hiltAt * reach), swordTurn * Vector3.forward, dir, core.TransformDirection(new Vector3(-0.8f, -1, -0.2f)), hilt, null, 110); }
            joinNow = Drawn ? Ease(join) * hilt : 0; if (Drawn && (join >= 1 || Sword)) { letGo = core.InverseTransformPoint(HiltEnd); letAxis = core.InverseTransformDirection(sword.forward); } // 놓을 때는 허리로 가는 칼을 따라가지 않고 쥐던 자리에서 놓는다
            if (joinNow > 0.001f) Reach("R", core.TransformPoint(letGo), Fist, core.TransformDirection(letAxis), core.TransformDirection(new Vector3(0.8f, -1, -0.2f)), joinNow, null, 85, true);
            if (gun && InHand && gunL > 0.001f) Reach("L", Foregrip, Fist, gun.forward, core.TransformDirection(new Vector3(-0.7f, -1, 0.05f)), gunL, null, 70, true);
            // 허리로 가서 칼을 잡거나 꽂는 손, 등으로 총을 돌리는 손
            float dip = belt && sword && Whole("L") && drawn > 0 && drawn < 1 ? Ease(1 - Mathf.Abs(drawn * 2 - 1)) : 0; if (dip > 0.001f && rig["SkirtSL"]) Reach("L", rig["SkirtSL"].TransformPoint(sheathAt), swordTurn * Vector3.forward, rig["SkirtSL"].rotation * sheathTurn * Vector3.forward, core.TransformDirection(new Vector3(-1, 0.2f, -0.7f)), dip, null, 80, true);
            if (gun && (InHand || Slung) && Whole("R") && slung > 0 && slung < 1)
            {
                // 총열이 몸을 뚫지 않게 오른쪽 옆으로 빼서 세운 다음 등 뒤로 넘긴다. 돌아오는 길도 같다
                float u = 1 - Mathf.Abs(slung * 2 - 1), v = Ease(u); var palm = rig["Back"].rotation * Quaternion.LookRotation(new Vector3(0.10f, 1, -0.16f), Vector3.back) * Quaternion.Inverse(gunTurn);
                Vector3 p0 = rig.HandR.position, p1 = core.TransformPoint(rest[rig["ArmR"]] + new Vector3(0.40f, -0.52f, 0.12f) * reach), p2 = rig["Back"].TransformPoint(slingAt + new Vector3(0.34f, 0.02f, -0.06f)) + palm * (rig.HandR.localPosition - gunAt);
                Reach("R", Vector3.Lerp(Vector3.Lerp(p0, p1, v), Vector3.Lerp(p1, p2, v), v), Vector3.zero, Vector3.zero, core.TransformDirection(new Vector3(1, -0.2f, -0.6f)), Ease(Mathf.Min(1, u * 1.7f)), Quaternion.Slerp(rig["WristR"].rotation, palm, Ease(Mathf.Min(1, u * 1.1f))));
            }
        }
        static Vector3 Aim(float yaw, float pitch) => new Vector3(Mathf.Cos(pitch) * Mathf.Sin(yaw), Mathf.Sin(pitch), Mathf.Cos(pitch) * Mathf.Cos(yaw));

        /// <summary>어깨와 팔꿈치를 풀어 손이 그 자리를 쥐게 한다. 팔꿈치는 원래대로 한 축으로만 굽는다</summary>
        /// <param name="along">손목 기준으로 쥔 물건의 축</param><param name="axis">그 축이 향할 쪽(월드)</param><param name="pole">팔꿈치가 나갈 쪽(월드)</param>
        /// <param name="hand">손의 방향을 딱 정할 때</param><param name="limit">손목이 꺾이는 한계(도)</param><param name="slack">팔이 모자라면 억지로 뻗지 않고 놓는다</param>
        void Reach(string side, Vector3 at, Vector3 along, Vector3 axis, Vector3 pole, float w, Quaternion? hand = null, float limit = 70, bool slack = false)
        {
            Transform arm = rig["Arm" + side], elbow = rig["Elbow" + side], wrist = rig["Wrist" + side], palm = side == "L" ? rig.HandL : rig.HandR; if (!elbow.gameObject.activeInHierarchy) return; float size = Mathf.Max(0.01f, arm.lossyScale.x); Vector3 e = elbow.localPosition, f = wrist.localPosition, h = palm.localPosition, from = arm.position;
            if (slack) w *= 1 - Mathf.InverseLerp(1.03f, 1.2f, Vector3.Distance(at, from) / size / reach); if (w <= 0.001f) return;
            Quaternion upper = Quaternion.identity; float bend = 0;
            void Solve2(Vector3 to, Vector3 r)
            {
                to /= size; float d = to.magnitude, lo = 0.12f, hi = 2.45f; for (int i = 0; i < 16; i++) { float mid = (lo + hi) / 2; if ((e + Rx(mid) * r).magnitude > d) lo = mid; else hi = mid; } bend = (lo + hi) / 2;
                var p = e + Rx(bend) * r; upper = Quaternion.LookRotation(to, pole) * Quaternion.Inverse(Quaternion.LookRotation(p, e - Vector3.Project(e, p)));
            }
            Quaternion world;
            if (hand is Quaternion fixed_) world = fixed_;
            else
            {
                var turn = Quaternion.identity; for (int i = 0; i < 4; i++) { Solve2(at - from, f + turn * h); var low = upper * Rx(bend); turn = Quaternion.RotateTowards(Quaternion.identity, Quaternion.Inverse(low) * Quaternion.FromToRotation(low * along, axis) * low, limit); } world = upper * Rx(bend) * turn;
            }
            Solve2(at - world * h * size - from, f); var fore_ = upper * Rx(bend);
            arm.localRotation = Quaternion.Slerp(arm.localRotation, Quaternion.Inverse(arm.parent.rotation) * upper, w); elbow.localRotation = Quaternion.Slerp(elbow.localRotation, Rx(bend), w); wrist.localRotation = Quaternion.Slerp(wrist.localRotation, Quaternion.Inverse(fore_) * world, w);
        }
    }
}
