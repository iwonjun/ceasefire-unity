using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>카야의 구르기와 칼: 연속 베기, 돌진 베기, 내리꽂기, 발차기. 끝낼 만한 적에게 닿으면 Finisher가 이어받는다.</summary>
    public sealed partial class PlayerPilot
    {
        // ---------------------------------------------------------------- 구르기
        public int Rolls { get; private set; } /// <summary>구르며 스쳐 피한 수</summary>
        public int Evades { get; private set; } public event Action<bool> OnRoll; float rollAt, counterUntil, rolledAt = -9; bool evaded;
        /// <summary>스쳐 피한 뒤 되받아칠 수 있는 시간</summary>
        public bool Countering => Time.time < counterUntil; public float CounterLeft => Mathf.Clamp01((counterUntil - Time.time) / Balance.Of("Dodge.CounterTime"));
        bool Roll(GameInput.State s, Quaternion basis)
        {
            if (!s.Roll || Drained || EN < Balance.Of("Dodge.Cost") * 0.5f || Time.time < rollAt) return false; var dir = s.Move.sqrMagnitude > 0.05f ? Mech.Wish : -(basis * Vector3.forward); // 가만히 있으면 뒤로 구른다
            float time = Balance.Of("Dodge.Time"); if (!Mech.Roll(dir, Balance.Of("Dodge.Speed"), time, Balance.Of("Dodge.Safe"))) return false; Quit(); Spend(Balance.Of("Dodge.Cost")); rollAt = Time.time + time + Balance.Of("Dodge.Cooldown"); rolledAt = Time.time + time; evaded = false; Rolls++;
            if (Mech.Heat.Venting) Mech.Heat.Vent(false); foreach (var f in feet) Fx.Ignite(f.position, -dir); CameraRig.I?.DashKick(); CameraRig.I?.Dip(0.35f); CameraRig.Bump(0.2f); OnRoll?.Invoke(false); return true;
        }
        // 구르는 동안 공격이 몸을 스쳤다. 잠깐 느려지고 전기가 돌아오고, 다음 공격이 세진다
        void Evade(Damage d)
        {
            if (evaded || !Mech.Rolling || Mech.Held) return; evaded = true; Evades++; counterUntil = Time.time + Balance.Of("Dodge.CounterTime"); EN = Mathf.Min(Balance.EnMax, EN + Balance.Of("Dodge.Refund")); Drained = false; HitStop.Drag(Balance.Of("Dodge.Slow"), Balance.Of("Dodge.SlowTime")); Sound.Ui("ready", 0.9f); Fx.Evade(Mech.Center); Hud.I?.Cheer("완벽 회피", "반격이 세진다"); OnRoll?.Invoke(true);
        }

        // ---------------------------------------------------------------- 칼
        struct Cut { public string Move, Sweep; public float Hit, Link, Power, Shake, Speed, Range, Arc, Freeze; public bool Knock; }
        static Cut[] cuts; static Cut dashCut, plungeCut; int combo; float linkAt, comboUntil, wantUntil, cutPower; readonly List<(float at, Cut cut)> due = new List<(float, Cut)>(); bool plunging; Mech prey; float preyUntil;
        /// <summary>연속 베기의 몇 번째인지(0이면 아님)</summary>
        public int Combo => Time.time < comboUntil ? combo : 0; public bool Cutting => Time.time < linkAt || due.Count > 0 || plunging;
        static void Learn()
        {
            if (cuts != null) return; float P(int i) => Balance.Of($"Combo.Power[{i}]"); float S(int i) => Balance.Of($"Combo.Shake[{i}]"); float cut = Balance.Of("Feel.StopCut"), last = Balance.Of("Feel.StopLast");
            cuts = new[]
            {
                new Cut { Move = "Slash1", Sweep = "right", Hit = 0.25f, Link = 0.42f, Power = P(0), Shake = S(0), Speed = 19, Range = 0, Arc = 75, Freeze = cut },
                new Cut { Move = "Slash2", Sweep = "left", Hit = 0.22f, Link = 0.42f, Power = P(1), Shake = S(1), Speed = 17, Range = 0, Arc = 75, Freeze = cut },
                new Cut { Move = "Spin", Sweep = "round", Hit = 0.44f, Link = 0.78f, Power = P(2), Shake = S(2), Speed = 13, Range = 0.7f, Arc = 180, Freeze = cut },
                new Cut { Move = "Slash3", Sweep = "down", Hit = 0.39f, Link = 0.8f, Power = P(3), Shake = S(3), Speed = 20, Range = 0.4f, Arc = 60, Freeze = last, Knock = true },
            };
            dashCut = new Cut { Move = "DashSlash", Sweep = "left", Hit = 0.24f, Link = 0.5f, Power = Balance.Of("Combo.DashPower"), Shake = 45, Speed = 34, Range = 0.8f, Arc = 80, Freeze = last }; plungeCut = new Cut { Move = "Plunge", Sweep = "down", Power = Balance.Of("Combo.PlungePower"), Shake = 90, Arc = 180, Freeze = last, Knock = true };
        }
        /// <summary>처형을 마쳤다. 전기가 차고 라이플과 칼을 바로 쓸 수 있다</summary>
        public void Reward() { EN = Balance.EnMax; Drained = false; saberAt = rifleAt = 0; if (B1) { Rounds = rifle.Mag; reloadAt = 0; } }
        internal void Quit() { due.Clear(); plunging = false; wantUntil = 0; linkAt = 0; }
        // 몸을 돌려 덤빌 상대: 겨눈 적, 아니면 앞쪽에서 가장 가까운 적
        Mech Prey(float reach)
        {
            var a = CameraRig.I ? CameraRig.I.AimAt : null; if (a && a.Owner.Hostile && !a.Owner.Stopped && Gap(a.Owner) < reach) return a.Owner; Mech best = null; float least = reach; var ahead = CameraRig.I ? Quaternion.Euler(0, CameraRig.I.Yaw, 0) * Vector3.forward : transform.forward;
            foreach (var m in Mech.All) { if (!m.Hostile || m.Stopped) continue; var to = m.transform.position - transform.position; if (Mathf.Abs(to.y) > 4) continue; to.y = 0; float d = to.magnitude * (Vector3.Angle(ahead, to) > 70 ? 2.5f : 1); if (d < least) { least = d; best = m; } } return best;
        }
        float Gap(Mech m) { var d = m.transform.position - transform.position; d.y = 0; return d.magnitude; }
        void Melee(GameInput.State s, bool armed)
        {
            Learn(); if (s.Saber) wantUntil = Time.time + 0.35f; bool can = armed && !Mech.Down && !Mech.Stunned && !(Mech.Rolling && Time.time < rolledAt - 0.12f);
            if (plunging) { if (!armed) plunging = false; else if (Mech.Grounded) { plunging = false; Land(); } return; }
            for (int i = due.Count - 1; i >= 0; i--) if (i < due.Count && Time.time >= due[i].at) { var c = due[i].cut; due.RemoveAt(i); if (armed) Strike(c); }
            if (prey && Time.time < preyUntil && !prey.Stopped && armed) { var d = prey.transform.position - transform.position; d.y = 0; if (d.sqrMagnitude > 1) Mech.Facing = d; } // 베는 동안은 상대를 본다
            if (Time.time > wantUntil || !can || Time.time < linkAt) return;
            if (Finisher.Target is Mech low && Finisher.Begin(this, low)) return; // 끝낼 적이 코앞이면 헛손질 없이 바로 들어간다
            if (Time.time < saberAt || !Mech.Heat.CanFire) return; wantUntil = 0;
            if (Mech.Broken(Zone.ArmL)) { Kick(); return; } if (Mech.Kneeling) { StartSlash(); return; }
            if (!Mech.Grounded && !Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, 2.1f, Layers.WorldMask)) { Dive(); return; }
            bool rush = Mech.Boosting || Mech.DashLeft > 0 || Time.time < rolledAt + 0.25f && rolledAt > 0 && Time.time > rolledAt - 0.12f; if (Time.time > comboUntil) combo = 0;
            if (rush && combo == 0) { Swing(dashCut); combo = 1; return; }
            Swing(cuts[combo]); if (++combo >= cuts.Length) { combo = 0; saberAt = Time.time + cuts[cuts.Length - 1].Link + Balance.Of("Combo.Rest"); }
        }
        void Swing(Cut c)
        {
            cutPower = B1 ? 1 : Mech.Heat.Fire(Balance.Of("Combo.Heat")); prey = Prey(Balance.Of("Combo.Reach")); preyUntil = Time.time + c.Link; linkAt = Time.time + c.Link; comboUntil = linkAt + Balance.Of("Combo.Window"); due.Add((Time.time + c.Hit, c)); if (c.Sweep == "round") due.Add((Time.time + c.Hit + 0.18f, c));
            var to = prey ? prey.transform.position - transform.position : CameraRig.I ? Quaternion.Euler(0, CameraRig.I.Yaw, 0) * Vector3.forward : transform.forward; float gap = prey ? Mathf.Max(0, Gap(prey) - 3) : 2.4f, time = Mathf.Max(0.16f, c.Hit - 0.05f); Mech.Lunge(to, Mathf.Min(c.Speed, gap / time / 0.725f), time, 0.05f);
            Mech.Pose.Play(c.Move); Sound.At("saber_swing", Mech.Center, 1, c.Knock ? 0.78f : c.Sweep == "round" ? 0.88f : UnityEngine.Random.Range(0.96f, 1.12f)); CameraRig.I?.Push(-0.4f); CameraRig.I?.Tilt(c.Sweep == "right" ? -2.2f : c.Sweep == "left" ? 2.2f : 0); OnShot?.Invoke(Mech.Heat.Percent, cutPower);
        }
        void Strike(Cut c)
        {
            Fx.Sweep(Mech, c.Sweep, saber.Range + c.Range, B1 ? new Color(1.7f, 1.5f, 1.2f) : new Color(2.4f, 0.7f, 1.1f)); bool hit = Shots.Slash(Mech, saber.Range + c.Range, c.Arc, saber.Damage * c.Power * (B1 ? 1 : Balance.BeamPower * cutPower), c.Shake, c.Freeze, c.Knock);
            CameraRig.Bump(hit ? c.Knock ? 0.62f : 0.36f : 0.12f); if (hit) { CameraRig.I?.Push(c.Knock ? 0.9f : 0.35f); CameraRig.I?.Dip(c.Knock ? 0.45f : 0.12f); } if (c.Knock && !Finisher.On) { Fx.Slam(transform.position + transform.forward * 3, 1.1f); Sound.At("land", transform.position, 0.8f, 0.9f); }
        }
        // 공중에서 내리꽂는다. 떨어진 자리 둘레를 모두 친다
        void Dive()
        {
            cutPower = B1 ? 1 : Mech.Heat.Fire(Balance.Of("Combo.Heat") * 2); prey = Prey(16); preyUntil = Time.time + 1; plunging = true; var to = prey ? prey.transform.position - transform.position : transform.forward * 4; to.y = 0; float high = Physics.Raycast(transform.position, Vector3.down, out var h, 60, Layers.WorldMask) ? h.distance : 6, time = Mathf.Max(0.12f, high / 30);
            Mech.Plunge(Vector3.ClampMagnitude(to.normalized * Mathf.Max(0, to.magnitude - 2.2f) / time, 26), 30); Mech.Pose.Play("PlungeHold"); Sound.At("saber_swing", Mech.Center, 1, 0.7f); CameraRig.I?.Push(-0.8f); OnShot?.Invoke(Mech.Heat.Percent, cutPower);
        }
        void Land()
        {
            Mech.Pose.Play("Plunge"); linkAt = Time.time + 0.55f; saberAt = Time.time + 0.7f; combo = 0; comboUntil = 0; preyUntil = 0; float r = Balance.Of("Combo.PlungeRadius"); bool hit = Shots.Slash(Mech, r, 180, saber.Damage * plungeCut.Power * (B1 ? 1 : Balance.BeamPower * cutPower), plungeCut.Shake, plungeCut.Freeze, true);
            Fx.Slam(transform.position, 2.2f); Fx.Ram(transform.position + transform.forward * 2 + Vector3.up * 0.4f, Vector3.up); Sound.At("explosion", transform.position, 0.55f, 1.2f); Sound.At("ram_hit", transform.position, 0.8f, 0.8f); CameraRig.I?.Dip(0.9f); CameraRig.Bump(hit ? 0.8f : 0.55f);
        }
        // 왼팔이 없으면 발로 찬다
        void Kick()
        {
            prey = Prey(8); preyUntil = Time.time + 0.6f; saberAt = Time.time + 1; linkAt = Time.time + 0.8f; due.Add((Time.time + 0.38f, new Cut { Sweep = "", Power = Balance.Of("Combo.Kick") / Mathf.Max(1, saber.Damage), Shake = 45, Range = -0.6f, Arc = 55, Freeze = Balance.Of("Feel.StopLast"), Knock = true })); cutPower = 1; var to = prey ? prey.transform.position - transform.position : transform.forward; Mech.Lunge(to, prey ? Mathf.Clamp((Gap(prey) - 3) / 0.24f, 0, 16) : 6, 0.3f, 0.04f); Mech.Pose.Play("Kick", 1.1f); Sound.At("servo_loop", Mech.Center, 0.4f, 1.4f); Sound.At("dash", Mech.Center, 0.5f, 1.2f);
        }
    }
}
