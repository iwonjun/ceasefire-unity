using System.Collections;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>두 손이 필요할 때 총을 길에 놓고 뛰어들었다가 다시 집는다. 왼손의 칼은 그동안 거둔다</summary>
    public sealed class LaidGun : MonoBehaviour
    {
        Transform gun, hand; Vector3 place; Quaternion turn; GameObject knife; bool down;

        /// <param name="at">총이 놓일 자리. 높이는 바닥에 맞춘다</param>
        /// <param name="toward">총구가 향할 쪽</param>
        public static LaidGun Drop(Mech m, Vector3 at, Vector3 toward)
        {
            var g = m.gameObject.AddComponent<LaidGun>(); var rig = m.Rig; HitFlash.Clear(m); if (PlayerPilot.I && PlayerPilot.I.Mech == m) PlayerPilot.I.Holster(); else if (m.Pose) m.Pose.Stow(); /* 두 손이 비어야 한다: 칼은 허리에 찬다 */ var k = rig["WristL"] ? rig["WristL"].Find("Blade") : null; if (k && k.gameObject.activeSelf) { g.knife = k.gameObject; g.knife.SetActive(false); }
            g.hand = rig["WristR"]; var t = rig.Muzzle; if (!t || !g.hand || t == rig.HandR) return g; while (t.parent && t.parent != g.hand) t = t.parent; if (t.parent != g.hand || t == rig.HandR) return g; // 이미 총을 버렸으면 칼만 거둔다
            g.gun = t; g.place = t.localPosition; g.turn = t.localRotation; g.StartCoroutine(g.Fall(rig.Muzzle, at, toward)); return g;
        }
        IEnumerator Fall(Transform muzzle, Vector3 at, Vector3 toward)
        {
            gun.SetParent(World.Debris, true); Vector3 p0 = gun.position; var r0 = gun.rotation; var barrel = muzzle.position - gun.position; toward.y = 0; float floor = Physics.Raycast(at + Vector3.up * 3, Vector3.down, out var hit, 12, Layers.WorldMask) ? hit.point.y : at.y;
            // 총열을 눕히고 옆으로 뉘었을 때의 자리를 먼저 구한다
            var r1 = Quaternion.LookRotation(toward, Vector3.up) * Quaternion.Euler(0, 0, 84) * Quaternion.Inverse(Quaternion.LookRotation(barrel, Vector3.up)) * r0; gun.rotation = r1; var b = new Bounds(); bool any = false; foreach (var r in gun.GetComponentsInChildren<Renderer>()) { if (!any) b = r.bounds; else b.Encapsulate(r.bounds); any = true; }
            var p1 = gun.position + new Vector3(at.x - b.center.x, floor + 0.02f - b.min.y, at.z - b.center.z); for (float t = 0; t < 1; t += Time.deltaTime / 0.42f) { gun.SetPositionAndRotation(new Vector3(Mathf.Lerp(p0.x, p1.x, t), Mathf.Lerp(p0.y, p1.y, t * t), Mathf.Lerp(p0.z, p1.z, t)), Quaternion.Slerp(r0, r1, t)); yield return null; }
            gun.SetPositionAndRotation(p1, r1); down = true; Sound.At("smg_drop", p1, 0.8f, 0.8f); Fx.Dust(p1, 2);
        }
        public void Pick() => StartCoroutine(Lift());
        IEnumerator Lift()
        {
            if (gun && hand) { while (!down) yield return null; gun.SetParent(hand, true); Vector3 p = gun.localPosition; var r = gun.localRotation; for (float t = 0; t < 1; t += Time.deltaTime / 0.3f) { float k = Mathf.SmoothStep(0, 1, t); gun.localPosition = Vector3.Lerp(p, place, k); gun.localRotation = Quaternion.Slerp(r, turn, k); yield return null; } gun.localPosition = place; gun.localRotation = turn; Sound.At("plug", hand.position, 0.5f, 0.8f); }
            if (knife) knife.SetActive(true); Destroy(this);
        }
    }
}
