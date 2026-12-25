using System;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>함께 걷는 복구 3반의 보행기. 정해 준 자리를 따라 걷기만 한다.</summary>
    public sealed class WalkerMate : MonoBehaviour
    {
        public Mech Mech { get; private set; } public Func<Vector3> Follow; /// <summary>멈춰 섰을 때 바라볼 곳</summary>
        public Func<Vector3> Look; readonly PathFollower path = new PathFollower(); bool walking;
        public static WalkerMate Make(string label, Vector3 at, Quaternion look, float speed, GameObject lamp)
        {
            var g = Instantiate(GameAssets.Prefab("Walker_Old"), at, look); g.name = label; var m = g.AddComponent<WalkerMate>(); m.Mech = g.AddComponent<Mech>(); m.Mech.Setup(label, false, 900, new System.Collections.Generic.Dictionary<string, float>()); m.Mech.WalkSpeed = speed; m.Mech.TurnRate = 90; m.Mech.TakenScale = 0; m.Mech.Facing = look * Vector3.forward;
            m.Mech.Pose.OnStep = () => { Sound.At("step_" + UnityEngine.Random.Range(1, 4), g.transform.position, 0.55f); Fx.Step(m.Mech.Rig, 0.5f); }; if (lamp) { var l = Instantiate(lamp, g.transform); l.SetActive(true); l.transform.localPosition = lamp.transform.localPosition; l.transform.localRotation = lamp.transform.localRotation; l.transform.SetParent(m.Mech.Rig["Root"], true); } return m;
        }
        void Update()
        {
            if (Time.deltaTime <= 0) return; Mech.Wish = Vector3.zero; var ahead = transform.forward;
            if (Follow != null)
            {
                var to = Follow(); float gap = new Vector2(to.x - transform.position.x, to.z - transform.position.z).magnitude; walking = gap > (walking ? 1.2f : 3.2f); if (walking) { Mech.Wish = path.Direction(transform.position, to, out _) * Mathf.Clamp01(gap / 4); if (Mech.Wish.sqrMagnitude > 0.01f) ahead = Mech.Wish.normalized; }
            }
            if (!walking && Look != null) { var d = Look() - transform.position; d.y = 0; if (d.sqrMagnitude > 1) ahead = d.normalized; }
            Mech.Facing = ahead; Mech.AimPoint = Mech.Center + ahead * 30;
        }
    }
}
