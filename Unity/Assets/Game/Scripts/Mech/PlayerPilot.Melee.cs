using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>카야의 구르기와 칼: 연속 베기(베기, 베기, 어깨로 밀치고 찌르기, 내려찍기), 돌아서며 베기, 모아 베기, 돌진 베기, 내리꽂기, 발차기. 끝낼 만한 적에게 닿으면 Finisher가 이어받는다.</summary>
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
        struct Cut { public string Move, Sweep; public float Hit, Link, Power, Shake, Speed, Range, Arc, Freeze, Dash, Early; public bool Knock, Charge; public int Blow; } // Charge는 누르고 있으면 모으기로 넘어갈 수 있는 베기
        static Cut[] cuts; static Cut dashCut, plungeCut, shove, turnCut; int combo; float linkAt, comboUntil, wantUntil, cutPower; readonly List<(float at, Cut cut)> due = new List<(float, Cut)>(); bool plunging; Mech prey; float preyUntil;
        // ---- 공격의 번호. 피해가 어느 공격의 무엇에서 나왔는지 남겨, 헛손질에 피해가 들어가거나 한 번 닿고 두 번 다치는 일을 시험이 찾아낸다
        /// <summary>들어간 피해 하나: 몇 번째 공격의 어느 동작이, 무엇으로, 누구를, 언제 쳤는지</summary>
        public readonly struct Mark { public readonly int Blow, Count; public readonly string Move, By; public readonly Mech To; public readonly float At, Amount; public Mark(int blow, int count, string move, string by, Mech to, float amount) { Blow = blow; Count = count; Move = move; By = by; To = to; At = Time.time; Amount = amount; } }
        /// <summary>지금까지 한 공격의 수. 가장 최근 공격의 번호이기도 하다</summary>
        public int Blow { get; private set; } public readonly List<Mark> Marks = new List<Mark>(); readonly Dictionary<int, string> named = new Dictionary<int, string>();
        int Begin(string move) { named[++Blow] = move; named.Remove(Blow - 24); return Blow; }
        void Note(Mech m, Damage d) { if (d.Blow <= 0) return; int n = 1; foreach (var k in Marks) if (k.Blow == d.Blow && k.To == m && k.By == d.By) n++; if (Marks.Count > 60) Marks.RemoveAt(0); Marks.Add(new Mark(d.Blow, n, named.TryGetValue(d.Blow, out var s) ? s : "?", d.By, m, d.Amount)); }
        /// <summary>연속 베기의 몇 번째인지(0이면 아님)</summary>
        public int Combo => Time.time < comboUntil ? combo : 0; public bool Cutting => Time.time < linkAt || due.Count > 0 || plunging || Charging;
        static void Learn()
        {
            if (cuts != null) return; float P(int i) => Balance.Of($"Combo.Power[{i}]"); float S(int i) => Balance.Of($"Combo.Shake[{i}]"); float cut = Balance.Of("Feel.StopCut"), last = Balance.Of("Feel.StopLast");
            cuts = new[]
            {
                new Cut { Move = "Slash1", Sweep = "right", Hit = 0.25f, Link = 0.42f, Power = P(0), Shake = S(0), Speed = 23, /* 6.5m 밖에서 벨 때 날이 닿을 만큼 디딘다 */ Range = 0, Arc = 75, Freeze = cut, Charge = true },
                new Cut { Move = "Slash2", Sweep = "left", Hit = 0.22f, Link = 0.42f, Power = P(1), Shake = S(1), Speed = 17, Range = 0, Arc = 75, Freeze = cut, Charge = true },
                new Cut { Move = "Lance", Sweep = "thrust", Hit = 0.5f, Link = 0.82f, Power = P(2) * 1.25f, Shake = S(2), Speed = 16, Early = 0.09f, Range = 1.6f, Arc = 32, Freeze = cut * 1.3f },
                new Cut { Move = "Slash3", Sweep = "down", Hit = 0.39f, Link = 0.8f, Power = P(3), Shake = S(3), Speed = 20, Range = 0.4f, Arc = 60, Freeze = last, Knock = true },
            };
            dashCut = new Cut { Move = "DashSlash", Sweep = "left", Hit = 0.24f, Link = 0.5f, Power = Balance.Of("Combo.DashPower"), Shake = 45, Speed = 34, Range = 0.8f, Arc = 80, Freeze = last, Charge = true }; thrustCut = new Cut { Move = "Thrust", Sweep = "thrust", Hit = 0.21f, Link = 0.62f, Power = Balance.Of("Rush.StabPower"), Shake = Balance.Of("Rush.StabShake"), Speed = 38, Range = 1.8f, Arc = 38, Freeze = last }; shove = new Cut { Sweep = "", Hit = 0.25f, Early = 0.16f, /* 어깨가 먼저 닿으면 그때 받는다 */ Power = P(2) * 0.75f, Shake = S(2), Range = -0.4f, Arc = 60, Freeze = cut }; turnCut = new Cut { Hit = 0.3f, Link = 0.52f, Power = Balance.Of("Combo.TurnPower"), Shake = 36, Speed = 15, Range = 0.4f, Arc = 95, Freeze = cut }; plungeCut = new Cut { Move = "Plunge", Sweep = "down", Power = Balance.Of("Combo.PlungePower"), Shake = 90, Arc = 180, Freeze = last, Knock = true };
        }
        /// <summary>처형을 마쳤다. 전기가 차고 라이플과 칼을 바로 쓸 수 있다</summary>
        public void Reward() { EN = Balance.EnMax; Drained = false; saberAt = rifleAt = 0; if (B1) { Rounds = rifle.Mag; reloadAt = 0; } }
        internal void Quit() { due.Clear(); if (Mech.Pose.Playing is "ChargeHold" or "ChargeHoldB" or "PlungeHold" or "Rush") Mech.Pose.Cut(); rushUntil = 0; plunging = Charging = false; wantUntil = 0; linkAt = 0; }
        // 넘어지거나 스턴에 걸리거나 칼 든 팔을 잃으면 하던 공격은 거기서 끝난다. 아직 들어가지 않은 피해도 함께 버린다
        void Broke() { Quit(); preyUntil = 0; combo = 0; comboUntil = 0; if (Mech.Pose.Busy && Mech.Pose.Playing != "Fall" && Mech.Pose.Playing != "Roll" && Mech.Pose.Playing != "RollR") Mech.Pose.Cut(0.15f); }
        // ---------------------------------------------------------------- 모아 베기: 첫 베기의 준비 자세에서 누르고 있으면 멈춰서 모은다. 짧게 누르면 기다림 없이 그대로 베어진다
        /// <summary>칼에 힘을 모으는 중</summary>
        public bool Charging { get; private set; } /// <summary>모은 정도(0~1)</summary>
        public float Charged => Charging ? Mathf.Clamp01((Time.time - gatherAt) / Balance.Of("Charge.Full")) : 0; /// <summary>모아 벤 수</summary>
        public int Heavies { get; private set; } public int Turns { get; private set; } bool gripped, chargeable, full, sure; float swungAt, gatherAt, pivotUntil; bool turned; Cut paused, swung;
        void Gather() { due.Clear(); paused = swung; Charging = true; full = sure = false; gatherAt = Time.time; linkAt = 0; preyUntil = 0; Mech.Lunge(transform.forward, 0, 0); Mech.Pose.Play(Hands("ChargeHold")); }
        // 조금 길게 눌렀을 뿐 모으려던 것이 아니다. 멈췄던 베기를 마저 하고 연속 베기를 잇는다
        void Resume()
        {
            const float Left = 0.1f; Charging = false; var c = paused; prey = turned && prey && !prey.Stopped ? prey : Prey(Balance.Of("Combo.Reach")); swungAt = Time.time; linkAt = Time.time + Left + c.Link - c.Hit; comboUntil = linkAt + Balance.Of("Combo.Window"); preyUntil = turned ? comboUntil : linkAt; due.Add((Time.time + Left, c)); Step(c, Left); Mech.Pose.Play(c.Move, 1, null, 1, c.Hit - Left);
        }
        void Gathering()
        {
            if (!sure) { if (!gripped) { Resume(); return; } if (Time.time < gatherAt + Balance.Of("Charge.Sure")) return; sure = true; Sound.At("vent_open", Mech.Center, 0.5f, 1.5f); }
            float k = Charged; Mech.MoveScale *= Balance.Of("Charge.Move"); Mech.WantBoost = false; var cam = Camera.main; var hand = Mech.Rig.HandL.position; var glow = B1 ? new Color(1, 0.8f, 0.5f) : new Color(1, 0.35f, 0.5f); if (cam) { Glare.Draw(cam, hand, glow * (0.4f + 1.1f * k), 0.2f + 0.22f * k); Glare.Draw(cam, hand, glow * (0.05f * k), 1.9f * k); }
            if (UnityEngine.Random.value < Time.deltaTime * (6 + 22 * k)) Fx.Steam(hand, Vector3.up, 1); if (k >= 1 && !full) { full = true; Sound.Ui("ready", 0.7f); Fx.Jolt(hand); CameraRig.Bump(0.14f); }
            if (gripped && Time.time < gatherAt + Balance.Of("Charge.Max")) return; Charging = false; Heavies++; float R(string key) => Mathf.Lerp(Balance.Of($"Charge.{key}[0]"), Balance.Of($"Charge.{key}[1]"), k * k);
            Swing(new Cut { Move = Hands("ChargeCut"), Sweep = "right", Hit = 0.14f, Link = 0.7f, Power = R("Power"), Shake = R("Shake"), Speed = 30, Range = 0.4f + 1.2f * k, Arc = 100, Freeze = Mathf.Lerp(Balance.Of("Feel.StopCut"), Balance.Of("Feel.StopLast"), k) }, null, R("Heat")); combo = 0; comboUntil = 0; saberAt = Time.time + 0.7f + Balance.Of("Combo.Rest"); if (k >= 1) { Sound.At("dash", Mech.Center, 0.7f, 0.8f); CameraRig.I?.Push(-0.8f); }
        }
        // 뒤에 붙은 적. 앞에 칼이 닿을 적이 없거나, 뒤쪽 적이 지금 덤비거나, 그쪽으로 몸을 밀고 있으면 돌아서며 벤다
        Mech Behind()
        {
            float reach = Balance.Of("Combo.Turn"); Mech back = null; float least = reach; bool front = false, busy = false; bool Slashing(Mech m) => m.TryGetComponent<EnemyPilot>(out var e) && e.Slashing;
            foreach (var m in Mech.All) { if (!m.Hostile || m.Stopped || Mathf.Abs(m.transform.position.y - transform.position.y) > 4) continue; float gap = Gap(m), angle = Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(m.transform.position - transform.position, Vector3.up)); if (angle < 85 && gap < reach + 1) { front = true; busy |= Slashing(m); } else if (angle > 115 && gap < least && !Physics.Linecast(Mech.Center, m.Center, Layers.WorldMask)) { least = gap; back = m; } }
            if (!back) return null; return !front || Slashing(back) && !busy || Vector3.Dot(Mech.Wish.normalized, (back.transform.position - transform.position).normalized) > 0.6f ? back : null;
        }
        void TurnOn(Mech back) { bool right = Vector3.SignedAngle(transform.forward, back.transform.position - transform.position, Vector3.up) > 0; var c = turnCut; c.Move = right ? "TurnR" : "TurnL"; c.Sweep = right ? "right" : "left"; turned = true; Turns++; pivotUntil = Time.time + 0.34f; Swing(c, back); combo = 1; Sound.At("servo_loop", Mech.Center, 0.4f, 1.5f); }
        // 몸을 돌려 덤빌 상대: 겨눈 적, 아니면 앞쪽에서 가장 가까운 적
        Mech Prey(float reach)
        {
            var a = CameraRig.I ? CameraRig.I.AimAt : null; if (a && a.Owner.Hostile && !a.Owner.Stopped && Gap(a.Owner) < reach) return a.Owner; Mech best = null; float least = reach; var ahead = CameraRig.I ? Quaternion.Euler(0, CameraRig.I.Yaw, 0) * Vector3.forward : transform.forward;
            foreach (var m in Mech.All) { if (!m.Hostile || m.Stopped) continue; var to = m.transform.position - transform.position; if (Mathf.Abs(to.y) > 4) continue; to.y = 0; float d = to.magnitude * (Vector3.Angle(ahead, to) > 70 ? 2.5f : 1); if (d < least) { least = d; best = m; } } return best;
        }
        float Gap(Mech m) { var d = m.transform.position - transform.position; d.y = 0; return d.magnitude; }
        void Melee(GameInput.State s, bool armed)
        {
            Learn(); if (s.Saber) { wantUntil = Time.time + 0.35f; gripped = true; chargeable = false; } /* 베는 도중에 다시 누른 것은 연타다. 모으기는 그 베기를 시작한 누름을 놓지 않았을 때만 된다 */ gripped &= s.SaberHeld; if (Time.time < pivotUntil) { Mech.TurnRate = 1100; Mech.TurnTime = 0.06f; } else if (pivotUntil > 0) { pivotUntil = 0; Mech.TurnTime = Balance.Weight.TurnTime; } bool can = armed && !Mech.Down && !Mech.Stunned && !(Mech.Rolling && Time.time < rolledAt - 0.12f);
            if (Charging) { if (!can || Mech.Rolling || Mech.Broken(Zone.ArmL)) Quit(); else { wantUntil = 0; Gathering(); } return; } // 넘어지거나 스턴에 걸리면 모은 것이 풀린다
            if (chargeable && gripped && can && due.Count > 0 && Time.time >= swungAt + Balance.Of("Charge.Hold")) { chargeable = false; Gather(); return; }
            if (plunging) { if (!armed) Quit(); else if (Mech.Grounded) { plunging = false; Land(); } return; }
            for (int i = due.Count - 1; i >= 0; i--) if (i < due.Count && (Time.time >= due[i].at + (due[i].cut.Early > 0 && prey && !prey.Stopped && !(due[i].cut.Sweep == "" ? Bumps(prey) : Nicks(prey)) ? due[i].cut.Sweep == "" ? 0.1f : 0.07f : 0) /* 어깨나 칼끝이 조금 모자라면 닿을 때까지 잠깐 기다린다 */ || due[i].cut.Early > 0 && Time.time >= due[i].at - due[i].cut.Early && prey && !prey.Stopped && (due[i].cut.Sweep == "" ? Bumps(prey) : Nicks(prey)))) { var c = due[i].cut; due.RemoveAt(i); if (armed) Strike(c); }
            if (prey && Time.time < preyUntil && !prey.Stopped && armed) { var d = prey.transform.position - transform.position; d.y = 0; if (B1 && due.Count == 1 && due[0].cut.Move == "Lance") d = Quaternion.Euler(0, 10, 0) * d; /* 칼은 왼손에 있다. 찌르는 동안 조금 틀어야 칼끝이 상대의 가운데로 간다 */ if (d.sqrMagnitude > 1) Mech.Facing = d; } // 베는 동안은 상대를 본다
            if (Time.time > wantUntil || !can || Time.time < linkAt) return;
            if (Finisher.Target is Mech low && Finisher.Begin(this, low)) return; // 끝낼 적이 코앞이면 헛손질 없이 바로 들어간다
            if (Time.time < saberAt || !Mech.Heat.CanFire) return; wantUntil = 0;
            if (Mech.Broken(Zone.ArmL)) { Kick(); return; } if (Mech.Kneeling) { StartSlash(); return; }
            if (!Mech.Grounded && !Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, 2.1f, Layers.WorldMask)) { Dive(); return; }
            bool going = Mech.Boosting || Mech.WantBoost || Mech.DashLeft > 0, rush = going || Time.time < rolledAt + 0.25f && rolledAt > 0 && Time.time > rolledAt - 0.12f; if (Time.time > comboUntil) { combo = 0; turned = false; }
            if (going && combo == 0 && Blade) { Thrust(); return; } // 가속 공격: 칼이면 두 손으로 찌르고, 총이면 어깨로 달려든다. 방금 들이받았거나 이미 멈춘 적에게는 칼을 뽑으며 벤다
            if (going && combo == 0 && Time.time >= ramAt && !(Prey(Balance.Of("Rush.Reach")) is Mech held && held.Stunned)) { Rush(); return; }
            if (rush && combo == 0) { Swing(dashCut); combo = 1; return; }
            if (!rush && Behind() is Mech back) { TurnOn(back); return; }
            Swing(cuts[combo]); if (++combo >= cuts.Length) { combo = 0; saberAt = Time.time + cuts[cuts.Length - 1].Link + Balance.Of("Combo.Rest"); }
        }
        /// <summary>오른손이 비었으면 두 손으로 쥐는 동작을 쓴다. 연속 베기는 한 손, 두 손, 한 손, 두 손의 차례가 된다</summary>
        string Hands(string move) => Blade && Mech.Pose.TwoHanded && Move.Of(move + "B") != null ? move + "B" : move;
        void Swing(Cut c, Mech at = null, float heat = -1)
        {
            Change(true, pinned && Blade); c.Move = Hands(c.Move); c.Blow = Begin(c.Move); /* 총을 들고 베면 칼을 뽑으며 벤다. 그동안 오른손은 총을 등에 건다 */
            cutPower = B1 ? 1 : Mech.Heat.Fire(heat >= 0 ? heat : Balance.Of("Combo.Heat")); prey = at ? at : turned && prey && !prey.Stopped && Gap(prey) < 9 ? prey : Prey(Balance.Of("Combo.Reach")); linkAt = Time.time + c.Link; comboUntil = linkAt + Balance.Of("Combo.Window"); preyUntil = turned ? comboUntil : linkAt; swungAt = Time.time; if (!B1 && c.Move == "Lance") c.Hit -= 0.025f; /* 빔 날이 길어 먼저 닿는다 */ swung = c; chargeable = c.Charge && gripped; due.Add((Time.time + c.Hit, c)); if (c.Move == "Lance") { var push = shove; push.Blow = c.Blow; due.Add((Time.time + shove.Hit, push)); }
            Step(c, c.Move == "Lance" ? 0.21f : c.Hit);
            Mech.Pose.Play(c.Move); Sound.At("saber_swing", Mech.Center, 1, c.Knock || c.Move.StartsWith("ChargeCut") || c.Move == "Thrust" ? 0.78f : UnityEngine.Random.Range(0.96f, 1.12f)); CameraRig.I?.Push(-0.4f); CameraRig.I?.Tilt(c.Sweep == "right" ? -2.2f : c.Sweep == "left" ? 2.2f : 0); OnShot?.Invoke(Mech.Heat.Percent, cutPower);
        }
        // 닿을 때까지 상대 앞으로 디딘다
        void Step(Cut c, float hit)
        {
            var to = prey ? prey.transform.position - transform.position : CameraRig.I ? Quaternion.Euler(0, CameraRig.I.Yaw, 0) * Vector3.forward : transform.forward; float gap = prey ? Mathf.Max(0, Gap(prey) - (c.Move != "Lance" ? 3 : due.Count > 1 ? B1 ? 1.9f : 2.6f : B1 ? 1.95f : 2.9f)) : 2.4f, /* 어깨로 밀칠 때는 장갑이 닿을 만큼 더 붙고, 밀려난 상대는 칼이 닿을 만큼 따라간다 */ time = c.Dash > 0 ? c.Dash : Mathf.Max(0.13f, hit - 0.05f); if (prey && c.Move == "Lance" && due.Count == 1) gap += Mathf.Clamp(Vector3.Dot(prey.Velocity, to.normalized) * time * 0.5f, 0, 0.9f); /* 밀려나는 만큼 더 디딘다 */ Mech.Lunge(to, Mathf.Min(c.Speed, gap / time / 0.725f), time, c.Dash > 0 ? 0.04f : 0.05f);
        }
        void Strike(Cut c)
        {
            Fx.Sweep(Mech, c.Sweep, saber.Range + c.Range, B1 ? new Color(1.7f, 1.5f, 1.2f) : new Color(2.4f, 0.7f, 1.1f)); bool hit = Shots.Slash(Mech, saber.Range + c.Range, c.Arc, saber.Damage * c.Power * (B1 ? 1 : Balance.BeamPower * cutPower), c.Shake, c.Freeze, c.Knock, c.Blow, c.Sweep != "" ? "칼" : c.Move == "Kick" ? "발" : "어깨");
            if (!Finisher.On) Mech.Pose.Result(c.Sweep == "right" ? 1 : c.Sweep == "left" ? -1 : 0, hit, Shots.Blocked); CameraRig.Bump(hit ? c.Knock ? 0.62f : 0.36f : 0.12f); if (c.Sweep == "" && c.Move == null && due.Count > 0) { Step(cuts[2], due[0].at - Time.time); Sound.At("saber_swing", Mech.Center, 0.8f, 1.2f); if (hit) { Fx.Ram(Mech.Center + transform.forward * 1.8f, transform.forward); Sound.At("ram_hit", Mech.Center, 0.6f, 1.1f); } } if (hit) { CameraRig.I?.Push(c.Knock ? 0.9f : 0.35f); CameraRig.I?.Dip(c.Knock ? 0.45f : 0.12f); } if (c.Knock && !Finisher.On) { Fx.Slam(transform.position + transform.forward * 3, 1.1f); Sound.At("land", transform.position, 0.8f, 0.9f); }
        }
        // 공중에서 내리꽂는다. 떨어진 자리 둘레를 모두 친다
        void Dive()
        {
            cutPower = B1 ? 1 : Mech.Heat.Fire(Balance.Of("Combo.Heat") * 2); prey = Prey(16); preyUntil = Time.time + 1; plunging = true; var to = prey ? prey.transform.position - transform.position : transform.forward * 4; to.y = 0; float high = Physics.Raycast(transform.position, Vector3.down, out var h, 60, Layers.WorldMask) ? h.distance : 6, time = Mathf.Max(0.12f, high / 30);
            Change(true, pinned && Blade); Mech.Plunge(Vector3.ClampMagnitude(to.normalized * Mathf.Max(0, to.magnitude - 2.2f) / time, 26), 30); Mech.Pose.Play("PlungeHold"); Sound.At("saber_swing", Mech.Center, 1, 0.7f); CameraRig.I?.Push(-0.8f); OnShot?.Invoke(Mech.Heat.Percent, cutPower);
        }
        void Land()
        {
            Mech.Pose.Play("Plunge"); Begin("Plunge"); linkAt = Time.time + 0.55f; saberAt = Time.time + 0.7f; combo = 0; comboUntil = 0; preyUntil = 0; float r = Balance.Of("Combo.PlungeRadius"); bool hit = Shots.Slash(Mech, r, 180, saber.Damage * plungeCut.Power * (B1 ? 1 : Balance.BeamPower * cutPower), plungeCut.Shake, plungeCut.Freeze, true, Blow, "내리꽂기");
            Fx.Slam(transform.position, 2.2f); Fx.Ram(transform.position + transform.forward * 2 + Vector3.up * 0.4f, Vector3.up); Sound.At("explosion", transform.position, 0.55f, 1.2f); Sound.At("ram_hit", transform.position, 0.8f, 0.8f); CameraRig.I?.Dip(0.9f); CameraRig.Bump(hit ? 0.8f : 0.55f);
        }
        // 왼팔이 없으면 발로 찬다
        void Kick()
        {
            prey = Prey(8); preyUntil = Time.time + 0.6f; saberAt = Time.time + 1; linkAt = Time.time + 0.8f; due.Add((Time.time + 0.38f, new Cut { Move = "Kick", Blow = Begin("Kick"), Sweep = "", Power = Balance.Of("Combo.Kick") / Mathf.Max(1, saber.Damage), Shake = 45, Range = -0.6f, Arc = 55, Freeze = Balance.Of("Feel.StopLast"), Knock = true })); cutPower = 1; var to = prey ? prey.transform.position - transform.position : transform.forward; Mech.Lunge(to, prey ? Mathf.Clamp((Gap(prey) - 3) / 0.24f, 0, 16) : 6, 0.3f, 0.04f); Mech.Pose.Play("Kick", 1.1f); Sound.At("servo_loop", Mech.Center, 0.4f, 1.4f); Sound.At("dash", Mech.Center, 0.5f, 1.2f);
        }
    }
}
