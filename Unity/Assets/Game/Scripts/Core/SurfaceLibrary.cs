using UnityEngine;

namespace Ceasefire
{
    /// <summary>실사 표면 재질 묶음. 내용이 커서 글자가 아니라 이진으로 저장한다</summary>
    [PreferBinarySerialization]
    public sealed class SurfaceLibrary : ScriptableObject { public Texture2DArray A, B; public string Stamp; }
}
