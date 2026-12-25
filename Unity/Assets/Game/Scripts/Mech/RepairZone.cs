using UnityEngine;

namespace Ceasefire
{
    public sealed class RepairZone : MonoBehaviour
    {
        public static RepairZone I { get; private set; }
        public float Radius = 8.5f; void OnEnable() => I = this; void OnDisable() { if (I == this) I = null; }
        public bool Contains(Vector3 p) { var d = p - transform.position; return new Vector2(d.x, d.z).magnitude < Radius && Mathf.Abs(d.y) < 5; }
    }
}
