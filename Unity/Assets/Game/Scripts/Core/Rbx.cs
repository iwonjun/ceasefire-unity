using UnityEngine;

namespace Ceasefire
{
    /// <summary>생성기와 Roblox 원본의 좌표(스터드, 앞 = -Z)를 Unity(미터, 앞 = +Z)로 바꾼다. 축 변환은 여기에서만 한다.</summary>
    public static class Rbx
    {
        public const float Unit = 0.5f; // 1스터드 = 0.5m

        public static Vector3 Dir(float x, float y, float z) => new Vector3(x, y, -z);
        public static Vector3 Dir(Vector3 v) => new Vector3(v.x, v.y, -v.z);
        public static Vector3 Point(float x, float y, float z) => new Vector3(x, y, -z) * Unit;
        public static Vector3 Point(Vector3 v) => new Vector3(v.x, v.y, -v.z) * Unit;

        // CFrame.Angles 한 축 회전(라디안). 곱하는 순서는 Roblox와 같게 쓴다
        public static Quaternion Rx(float a) => new Quaternion(-Mathf.Sin(a / 2), 0, 0, Mathf.Cos(a / 2));
        public static Quaternion Ry(float a) => new Quaternion(0, -Mathf.Sin(a / 2), 0, Mathf.Cos(a / 2));
        public static Quaternion Rz(float a) => new Quaternion(0, 0, Mathf.Sin(a / 2), Mathf.Cos(a / 2));
        public static Quaternion Yaw(float degrees) => Ry(degrees * Mathf.Deg2Rad);
    }
}
