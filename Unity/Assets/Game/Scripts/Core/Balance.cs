using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using System.Linq;
using UnityEngine;

namespace Ceasefire
{
    public sealed class WeaponSpec
    {
        public string Id, Name;
        // 길이는 미터로 바꿔 둔다. 각도(Spread, Arc)는 도, 시간은 초
        public float Damage, Interval, Cooldown, Heat, Range, Spread, BoostSpread, Arc, Speed, Life, Radius, Splash, Turn, Drop, Cooling, LockRange, LockAngle, LockTime;
        public float LungeSpeed, LungeTime, BoostBlock, FalloffStart, FalloffMin, Reload;
        public int Count = 1, Mag, Packs, Locks; // Locks는 한꺼번에 잡는 적의 수
    }
    public sealed class EnemySpec
    {
        public string Id, Name; /// <summary>싸우는 법. 정하지 않으면 이름과 같다</summary>
        public string Kind; /// <summary>기체의 모양</summary>
        public string Body;
        public float HP, Walk, Boost, Keep, React, Error;
        public Dictionary<string, float> Parts;
        public JObject Raw;
        public float this[string key] => (float)Raw[key]; public float Or(string key, float other = 0) => Raw[key] != null ? (float)Raw[key] : other;
    }
    public sealed class DifficultySpec { public string Id, Name; public int Attackers, /* 뒤따라오는 후속기를 이만큼 더하거나 뺀다 */ Extra; public float Taken, EnemyHP, EnemyRest, Generator; }

    /// <summary>수치 파일을 읽어 미터 단위로 바꿔 둔 표. 게임 코드에는 숫자를 직접 쓰지 않는다.</summary>
    public static class Balance
    {
        const float U = Rbx.Unit;
        /// <summary>B1은 표의 기본값 그대로다. B2보다 튼튼하고 느리다</summary>
        public static float B1HP, B1Walk, B1Boost;
        public static float PlayerHP, Armor, Walk, Boost, Jump, RegenDelay, RegenRate;
        public static float DashSpeed, DashTime, DashCost, DashCooldown, DashDamage, DashGuard, DashFov;
        public static float EnMax, EnBoost, EnHover, EnJump, EnRegen, EnDelay, EnReuse, HoverRise;
        public static float HeatMax, HeatCool, HeatDelay, HeatHotCool, Overcharge, OverchargeBonus, BeamPower;
        public static float VentRate, VentHotRate, VentWeak, VentMove, VentOpen, VentHalf;
        public static float AimLead, AimTrack;
        /// <summary>새 게임의 무게감. 가속, 제동, 회전, 착지처럼 원본에 없던 값이다(weight.json)</summary>
        public static class Weight
        {
            public static float WalkAccel, WalkBrake, BoostAccel, BoostBrake, AirAccel, Spool, StepSurge, TurnTime, TurnSpeed, EnemyTurnTime, EnemyTurnSpeed, LegTurn, LegHold, FireAngle;
            public static float Gravity, JumpWind, HoverAccel, LandRest, DashWind, DashRest, HitHeavy, HitMelee, Recoil, StopShot, StopSaber, StopBreak, StopKill, StopHurt;
        }
        /// <summary>정조준과 탄 퍼짐, 돌진 충돌(weight.json의 Gun과 Ram)</summary>
        /// <summary>weight.json의 값. 이름은 "Dodge.Speed", 차례가 있는 값은 "Combo.Power[0]"처럼 쓴다</summary>
        /// <summary>어두운 전장의 밝기 보정. 표에 없는 장면은 0</summary>
        public static float Night(string scene, string key) { Load(); return (float?)whole.SelectToken($"Night.{scene}.{key}") ?? 0; }
        public static float Of(string path) { if (!cached.TryGetValue(path, out var v)) cached[path] = v = (float)whole.SelectToken(path, true); return v; } static readonly Dictionary<string, float> cached = new Dictionary<string, float>(); static JObject whole;
        static JObject gun, ram; public static float Gun(string key) => (float)gun[key]; public static float Ram(string key) => (float)ram[key];
        public static readonly Dictionary<string, WeaponSpec> Weapons = new Dictionary<string, WeaponSpec>();
        public static readonly Dictionary<string, EnemySpec> Enemies = new Dictionary<string, EnemySpec>();
        public static readonly List<DifficultySpec> Difficulties = new List<DifficultySpec>();
        public static Dictionary<string, float> PlayerParts;
        /// <summary>파수 연결기의 수치. 길이는 미터다</summary>
        public static JObject Pasu; public static float PasuOf(string key) => (float)Pasu[key];
        public static float FieldRegenLimit, RepairRate, PartRepairRate, GeneratorHP, BusHP, TruckHP; /// <summary>11번에서 지키는 것들</summary>
        public static JObject Early; public static float EarlyOf(string key) => (float)Early[key];
        public static JObject Relay; public static float RelayOf(string key) => (float)Relay[key]; /// <summary>12번의 요새기. 길이는 미터다</summary>
        public static JObject R7; public static float R7Of(string key) => (float)R7[key];
        public static float AllyDamage, AllyInterval, AllyFocusInterval, AllyFocusTime, AllyFocusCooldown, AllyRange;

        static bool loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            var b = JObject.Parse(Resources.Load<TextAsset>("Data/balance").text);
            var e = JObject.Parse(Resources.Load<TextAsset>("Data/enemies").text);
            float N(string path) => (float)b.SelectToken(path, true);
            var weight = JObject.Parse(Resources.Load<TextAsset>("Data/weight").text); float G(string path) => (float)weight.SelectToken(path, true);
            whole = weight; gun = (JObject)weight["Gun"]; ram = (JObject)weight["Ram"];
            PlayerHP = N("Mech.MaxHP") * N("B2.HP"); Armor = N("B2.ArmorR08");
            Walk = N("Mech.WalkSpeed") * N("B2.Walk") * U * G("Speed.Walk"); Boost = N("Mech.BoostSpeed") * N("B2.Boost") * U * G("Speed.Boost"); Jump = Mathf.Sqrt(2 * G("Air.Gravity") * G("Air.JumpHeight"));
            B1HP = N("Mech.MaxHP"); B1Walk = N("Mech.WalkSpeed") * U * G("Speed.Walk"); B1Boost = N("Mech.BoostSpeed") * U * G("Speed.Boost");
            RegenDelay = N("Mech.RegenDelay"); RegenRate = N("Mech.RegenRate");
            DashSpeed = G("Dash.Speed"); DashTime = G("Dash.Time"); DashCost = N("Dash.Cost"); DashCooldown = G("Dash.Cooldown");
            DashDamage = N("Dash.DamageMult"); DashGuard = N("Dash.Guard"); DashFov = N("Dash.FOVKick");
            EnMax = N("EN.Max"); EnBoost = N("EN.BoostDrain") * G("Speed.BoostDrain"); EnHover = N("EN.HoverDrain"); EnJump = N("EN.JumpCost");
            EnRegen = N("EN.Regen"); EnDelay = N("EN.RegenDelay"); EnReuse = N("EN.ReuseLine"); HoverRise = N("EN.HoverRise") * U;
            HeatMax = N("B2.HeatMax"); HeatCool = N("Heat.CoolRate") * N("B2.Cool"); HeatDelay = N("Heat.CoolDelay"); HeatHotCool = N("Heat.OverheatCoolRate") * N("B2.Cool");
            Overcharge = N("B2.Overcharge"); OverchargeBonus = N("Vent.Bonus"); BeamPower = N("B2.Beam");
            VentRate = N("Vent.Rate"); VentHotRate = N("Vent.HotRate"); VentWeak = N("Vent.Vulnerability"); VentMove = N("Vent.Move"); VentOpen = N("Vent.Open"); VentHalf = N("Vent.Half");
            AimLead = N("AimBot.Lead"); AimTrack = N("AimBot.Track") * U * G("Speed.AimTrack");
            Weight.WalkAccel = G("Move.WalkAccel"); Weight.WalkBrake = G("Move.WalkBrake"); Weight.BoostAccel = G("Move.BoostAccel"); Weight.BoostBrake = G("Move.BoostBrake"); Weight.AirAccel = G("Move.AirAccel"); Weight.Spool = G("Move.Spool"); Weight.StepSurge = G("Move.StepSurge");
            Weight.TurnTime = G("Turn.Time"); Weight.TurnSpeed = G("Turn.Speed"); Weight.EnemyTurnTime = G("Turn.EnemyTime"); Weight.EnemyTurnSpeed = G("Turn.EnemySpeed"); Weight.LegTurn = G("Turn.Legs"); Weight.LegHold = G("Turn.LegHold"); Weight.FireAngle = G("Turn.FireAngle");
            Weight.Gravity = G("Air.Gravity"); Weight.JumpWind = G("Air.JumpWind"); Weight.HoverAccel = G("Air.HoverAccel"); Weight.LandRest = G("Air.LandRest"); Weight.DashWind = G("Dash.Wind"); Weight.DashRest = G("Dash.Rest");
            Weight.HitHeavy = G("Hit.Heavy"); Weight.HitMelee = G("Hit.Melee"); Weight.Recoil = G("Hit.Recoil"); Weight.StopShot = G("Hit.StopShot"); Weight.StopSaber = G("Hit.StopSaber"); Weight.StopBreak = G("Hit.StopBreak"); Weight.StopKill = G("Hit.StopKill"); Weight.StopHurt = G("Hit.StopHurt");

            foreach (var table in new[] { b, e }) foreach (var p in ((JObject)table["Weapons"]).Properties())
            {
                if (!(p.Value is JObject)) continue;
                float W(string key, float other = 0) => p.Value[key] != null ? (float)p.Value[key] : other;
                Weapons[p.Name] = new WeaponSpec
                {
                    Id = p.Name, Name = (string)p.Value["Name"], Damage = W("Damage"), Interval = W("Interval"), Cooldown = W("Cooldown"), Heat = W("Heat"),
                    Range = W("Range") * U, Spread = W("Spread"), BoostSpread = W("BoostSpread"), Arc = W("Arc"), Speed = W("Speed") * U, Life = W("Life"), Radius = W("Radius") * U,
                    Splash = W("Splash"), Turn = W("Turn"), Drop = W("Drop") * U, Cooling = W("Cooling"), LockRange = W("LockRange") * U, LockAngle = W("LockAngle"), LockTime = W("LockTime"), Locks = (int)W("Locks", 1), LungeSpeed = W("LungeSpeed") * U, LungeTime = W("LungeTime"),
                    BoostBlock = W("BoostBlock"), FalloffStart = W("FalloffStart") * U, FalloffMin = W("FalloffMin", 1), Count = Mathf.Max(1, (int)W("Count", W("Pellets", 1))), Mag = (int)W("Mag"), Packs = (int)W("Packs"), Reload = W("Reload"),
                };
            }
            Pasu = (JObject)e["Pasu"];
            foreach (var id in e.Properties().Where(p => p.Value is JObject x && x["Keep"] != null).Select(p => p.Name))
            {
                var o = (JObject)e[id];
                Enemies[id] = new EnemySpec
                {
                    Id = id, Kind = (string)o["Kind"] ?? id, Body = (string)o["Body"] ?? id, Name = (string)o["Name"], HP = (float)o["HP"], Walk = (float)o["Walk"] * U * G("Speed.EnemyWalk"), Boost = (float)o["Boost"] * U * G("Speed.EnemyBoost"), Keep = (float)o["Keep"] * U,
                    React = (float)o["React"], Error = (float)o["Error"], Parts = o["Parts"].ToObject<Dictionary<string, float>>(), Raw = o,
                };
            }
            foreach (var p in ((JObject)e["Difficulty"]).Properties())
                Difficulties.Add(new DifficultySpec { Id = p.Name, Name = (string)p.Value["Name"], Taken = (float)p.Value["Taken"], EnemyHP = (float)p.Value["EnemyHP"], EnemyRest = (float)p.Value["EnemyRest"], Generator = (float)p.Value["Generator"], Attackers = (int)p.Value["Attackers"], Extra = (int)p.Value["Extra"] });
            PlayerParts = e["Player"]["Parts"].ToObject<Dictionary<string, float>>();
            FieldRegenLimit = (float)e["Player"]["FieldRegenLimit"]; RepairRate = (float)e["Player"]["RepairRate"]; PartRepairRate = (float)e["Player"]["PartRepairRate"];
            GeneratorHP = (float)e["Generator"]["HP"]; BusHP = (float)e["Bus"]["HP"]; TruckHP = (float)e["Truck"]["HP"]; Relay = (JObject)e["Relay"]; Early = (JObject)e["Early"]; R7 = (JObject)e["R7"];
            var a = e["Ally"];
            AllyDamage = (float)a["Damage"]; AllyInterval = (float)a["Interval"]; AllyFocusInterval = (float)a["FocusInterval"]; AllyFocusTime = (float)a["FocusTime"]; AllyFocusCooldown = (float)a["FocusCooldown"]; AllyRange = (float)a["Range"] * U;
        }
    }
}
