using UnityEngine;

namespace Ceasefire
{
    /// <summary>GLB 하나에서 나온 메시 묶음. 이진 형식으로 저장해 저장소를 작게 유지한다.</summary>
    [PreferBinarySerialization]
    public sealed class MeshLibrary : ScriptableObject { public Mesh[] Meshes; }
}
