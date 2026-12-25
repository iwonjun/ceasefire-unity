using UnityEngine;

namespace Ceasefire
{
    /// <summary>맵의 눈과 물기를 표면 셰이더에 넣고, 실행 중에는 비나 눈을 내린다. 지붕 아래는 Top(가장 높은 면의 높이)으로 가린다.</summary>
    [ExecuteAlways] public sealed class MapWeather : MonoBehaviour
    {
        public enum Kind { None, Rain, Snow }
        public Kind Falling; [Range(0, 1)] public float Snow, Wet; public Texture2D Top; public Rect Area;
        static readonly int snow = Shader.PropertyToID("_MapSnow"), wet = Shader.PropertyToID("_MapWet"), cover = Shader.PropertyToID("_MapCover"), area = Shader.PropertyToID("_MapArea"), top = Shader.PropertyToID("_MapTop");
        void OnEnable() => Apply();
        void OnValidate() { if (isActiveAndEnabled) Apply(); }
        void OnDisable() { Shader.SetGlobalFloat(snow, 0); Shader.SetGlobalFloat(wet, 0); Shader.SetGlobalFloat(cover, 0); }
        public void Apply()
        {
            Shader.SetGlobalFloat(snow, Snow); Shader.SetGlobalFloat(wet, Wet); Shader.SetGlobalFloat(cover, Top ? 1 : 0); if (!Top) return;
            Shader.SetGlobalTexture(top, Top); Shader.SetGlobalVector(area, new Vector4(Area.xMin, Area.yMin, 1 / Area.width, 1 / Area.height));
        }
        void Start()
        {
            if (!Application.isPlaying || !Camera.main) return;
            if (Falling == Kind.Rain) Rain.Begin(Camera.main.transform); else if (Falling == Kind.Snow) Snowfall.Begin(Camera.main.transform);
        }
    }
}
