using System;

namespace Ceasefire
{
    /// <summary>B2의 열. 화면과 대사가 함께 읽는 유일한 값이다. Unity에 기대지 않아 따로 시험할 수 있다.</summary>
    public sealed class HeatGauge
    {
        public float Value { get; private set; }
        public bool Overheated { get; private set; }
        public bool Venting { get; private set; }
        public float Ratio => Value / Balance.HeatMax;
        public int Percent => (int)Math.Round(Ratio * 100f);
        public event Action OnOverheat, OnRecovered, OnVentStart, OnVentEnd;
        /// <summary>방열 빠르기 배율. 볼렌의 빔 기체는 더 오래 열려 있다</summary>
        public float Quick = 1; float idle;

        public bool CanFire => !Overheated && !Venting;

        /// <summary>사격 한 번의 열을 더하고, 그 한 발의 위력 배율을 돌려준다.</summary>
        public float Fire(float heat)
        {
            Value = Math.Min(Balance.HeatMax, Value + heat);
            idle = 0;
            float power = Ratio >= Balance.Overcharge ? Balance.OverchargeBonus : 1f;
            if (Value >= Balance.HeatMax - 0.001f) { Overheated = true; OnOverheat?.Invoke(); }
            return power;
        }
        public void Vent(bool on)
        {
            if (on && !Venting && Value > 1f) { Venting = true; OnVentStart?.Invoke(); }
            else if (!on && Venting) { Venting = false; OnVentEnd?.Invoke(); }
        }
        /// <summary>장면이 정한 만큼으로 맞춘다. 12번의 긴 방열에서만 쓴다</summary>
        public void Force(float ratio) { Value = Balance.HeatMax * ratio; idle = 0; }
        public void Cool(float amount)
        {
            Value = Math.Max(0, Value - amount);
            if (Overheated) { Overheated = false; OnRecovered?.Invoke(); }
        }
        public void Step(float dt)
        {
            idle += dt;
            float rate = 0;
            if (Venting) rate = (Overheated ? Balance.VentHotRate : Balance.VentRate) * Quick;
            else if (Overheated) rate = Balance.HeatHotCool;
            else if (idle > Balance.HeatDelay)
            {
                rate = Balance.HeatCool;
                dt = Math.Min(dt, idle - Balance.HeatDelay); // 냉각이 시작된 뒤의 시간만 식힌다
            }
            Value = Math.Max(0, Value - rate * dt);
            if (Value > 0) return;
            if (Overheated) { Overheated = false; OnRecovered?.Invoke(); }
            if (Venting) { Venting = false; OnVentEnd?.Invoke(); }
        }
        public void Reset() { Value = 0; Overheated = false; if (Venting) { Venting = false; OnVentEnd?.Invoke(); } }
    }
}
