using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>지켜야 하는 것. 하나라도 부서지면 임무 실패다. 적은 가까운 것부터 노린다.</summary>
    public abstract class Ward : MonoBehaviour
    {
        public static readonly List<Ward> All = new List<Ward>();
        public string Label = ""; public float MaxHP { get; private set; } = 1; public float HP { get; private set; } = 1; public float LastHurt { get; private set; } = -99;
        /// <summary>노리지 않은 적의 빗나간 탄이 주는 피해의 배율</summary>
        protected virtual float Stray => 1;
        public float Scale = 1; public bool Destroyed => HP <= 0; public float Ratio => HP / MaxHP;
        public event Action OnDestroyed, OnHurt; public event Action<Damage, float> OnTake;
        /// <summary>적이 겨누는 곳</summary>
        public virtual Vector3 Aim => transform.position;
        /// <summary>베거나 터뜨린 곳에서 가장 가까운 자리와 그 자리까지 더해 주는 여유(m)</summary>
        public virtual Vector3 Touch(Vector3 from) => transform.position;
        public virtual float SlashReach => 4; public virtual float BlastReach => 5;

        public void Setup(float hp) { MaxHP = HP = hp; }
        /// <summary>저장해 둔 만큼만 남긴다</summary>
        public void Set(float ratio) => HP = Mathf.Clamp01(ratio) * MaxHP;
        public void Restore(float ratio) => HP = Mathf.Max(HP, MaxHP * ratio);
        public void Hurt(Damage d)
        {
            if (Destroyed || d.From && !d.From.Hostile) return;
            float hurt = d.Amount * Scale; if (d.From && d.From.TryGetComponent<EnemyPilot>(out var pilot) && !pilot.Hunts) hurt *= Stray; HP = Mathf.Max(0, HP - hurt); LastHurt = Time.time; OnHurt?.Invoke(); OnTake?.Invoke(d, hurt);
            if (Destroyed) { Fall(); OnDestroyed?.Invoke(); }
        }
        protected abstract void Fall();
        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);
        public static Ward Closest(Vector3 from)
        {
            Ward best = null; float near = float.MaxValue; foreach (var w in All) { if (w.Destroyed) continue; float d = (w.Aim - from).sqrMagnitude; if (d < near) { near = d; best = w; } } return best;
        }
    }

    /// <summary>기지 발전기</summary>
    public sealed class Generator : Ward
    {
        protected override void Fall() { Fx.Explosion(transform.position, 2.2f); Sound.At("explosion", transform.position, 1); }
    }
}
