using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    public enum Zone { Core, Head, ArmL, ArmR, Legs }

    /// <summary>편집기가 GLB에서 조립해 둔 기체. 관절 이름으로 찾아 쓴다.</summary>
    public sealed class MechRig : MonoBehaviour
    {
        [Serializable] public struct Joint { public string Name; public Transform At; }
        [Serializable] public struct Area { public Zone Zone; public Collider Box; }
        public Joint[] Joints;
        public Area[] Areas;
        public Transform Muzzle, HandR, HandL;
        public Transform[] PodMuzzles = Array.Empty<Transform>();
        public Vector3 BarrelAxis;   // 팔을 내렸을 때 총열이 향하는 쪽 (팔 기준)
        public bool IsB2;
        public GameObject SaberBlade; /// <summary>카야의 B2만: 빔 라이플과, 같은 손에 숨겨 둔 기관단총. 출격할 때 하나만 남긴다</summary>
        public GameObject Rifle, Smg; public Transform RifleMuzzle, SmgMuzzle;
        public void Hold(bool live) { if (!Smg || !Rifle) return; Rifle.SetActive(!live); Smg.SetActive(live); Muzzle = live ? SmgMuzzle : RifleMuzzle; }

        Dictionary<string, Transform> map;
        public Transform this[string name]
        {
            get
            {
                if (map == null) { map = new Dictionary<string, Transform>(); foreach (var j in Joints) map[j.Name] = j.At; }
                return map.TryGetValue(name, out var t) ? t : null;
            }
        }
        /// <summary>부서진 부위를 감춘다. 다리는 모양을 남기고 주저앉기만 한다.</summary>
        public void Break(Zone zone, Transform debrisRoot)
        {
            Transform part = zone == Zone.ArmL ? this["ElbowL"] : zone == Zone.ArmR ? this["ElbowR"] : zone == Zone.Head ? this["HeadLight"] : null;
            if (part == null) return;
            if (zone == Zone.Head) { part.gameObject.SetActive(false); return; }
            HitFlash.Clear(this); // 번쩍인 채로 떼면 그 색이 남는다
            // 팔꿈치 아래를 떼어 바닥에 떨어뜨린다. 끝난 뒤 회수하는 부품이라 사라지지 않는다
            var copy = Instantiate(part.gameObject, part.position, part.rotation, debrisRoot);
            foreach (var c in copy.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var l in copy.GetComponentsInChildren<Light>()) Destroy(l);
            copy.transform.localScale = part.lossyScale;
            var box = copy.AddComponent<BoxCollider>(); box.center = new Vector3(0, -0.4f, 0.1f); box.size = new Vector3(0.6f, 1.2f, 0.7f);
            copy.layer = 2;
            var body = copy.AddComponent<Rigidbody>(); body.mass = 900; body.angularDamping = 1.2f;
            body.linearVelocity = part.right * (zone == Zone.ArmR ? 5f : -5f) + Vector3.up * 3.6f; body.angularVelocity = UnityEngine.Random.insideUnitSphere * 2.5f;
            part.gameObject.SetActive(false);
            var pod = this[zone == Zone.ArmL ? "PodL" : "PodR"];
            if (pod != null) pod.gameObject.SetActive(false);
        }
        public void Restore(Zone zone)
        {
            Transform part = zone == Zone.ArmL ? this["ElbowL"] : zone == Zone.ArmR ? this["ElbowR"] : zone == Zone.Head ? this["HeadLight"] : null;
            if (part != null) part.gameObject.SetActive(true);
            var pod = zone == Zone.ArmL ? this["PodL"] : zone == Zone.ArmR ? this["PodR"] : null;
            if (pod != null) pod.gameObject.SetActive(true);
        }
    }

    /// <summary>광선에 맞은 상자가 누구의 어느 부위인지 알려 준다.</summary>
    public sealed class HitArea : MonoBehaviour { public Mech Owner; public Zone Zone; }
}
