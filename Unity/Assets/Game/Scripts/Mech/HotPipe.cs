using UnityEngine;

namespace Ceasefire
{
    /// <summary>R-7 뒤의 온수 배관. 적은 쏘지 않는다. 카야의 빗나간 빔이 맞으면 터진다</summary>
    public sealed class HotPipe : Ward
    {
        protected override bool Fragile => true; public override Vector3 Aim => transform.position + Vector3.up * 1.5f; protected override void Fall() { var at = Aim; Fx.Explosion(at, 2.4f); Sound.At("explosion", at, 1); }
        void Update() { if (Ratio > 0.98f) return; float k = (1 - Ratio) * Time.deltaTime * 60; for (int i = 0; i < 4; i++) Fx.Steam(LastPoint + UnityEngine.Random.insideUnitSphere * 0.5f, Vector3.up + UnityEngine.Random.insideUnitSphere * 0.4f, k); }
    }
}
