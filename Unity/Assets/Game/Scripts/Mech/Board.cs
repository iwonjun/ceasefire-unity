using UnityEngine;

namespace Ceasefire
{
    /// <summary>훈련장의 나무 표적. 한 번 맞으면 뒤로 넘어간다</summary>
    public sealed class Board : Ward
    {
        protected override bool Fragile => true; public override Vector3 Aim => transform.position + transform.up * 2.9f; float fall;
        void Awake() { Label = "표적"; Setup(1); }
        protected override void Fall() { Sound.At("part_break", Aim, 0.7f, 1.3f); Fx.Dust(transform.position, 3); }
        void Update() { if (!Destroyed || fall >= 1) return; fall = Mathf.Min(1, fall + Time.deltaTime * (0.6f + fall * 3)); transform.GetChild(0).localRotation = Quaternion.Euler(84 * fall * fall, 0, 0); if (fall >= 1) { Fx.Slam(transform.position, 0.5f); Sound.At("fall", transform.position, 0.5f, 1.4f); } }
    }
}
