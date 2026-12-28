using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ceasefire
{
    /// <summary>
    /// 전장마다 다른 공기: 바닥에 깔리는 안개와 빛줄기, 젖은 바닥의 반사(Resources/Data/air.json). 표에 없는 장면은 아무것도 바꾸지 않는다.
    /// 장면을 다시 만들지 않고 불러올 때 덧씌운다. 편집기 사진은 Snapshot이 Use를 불러 같은 값을 쓴다
    /// </summary>
    public static class Air
    {
        /// <summary>안개의 진하기(1m마다), 바닥 높이, 옅어지는 높이, 빛줄기의 세기, 가장 짙을 때 가리는 정도</summary>
        public static float Density, Floor, Height, Rays, Most;
        /// <summary>젖은 바닥이 실제 장면을 비추는 정도. 0이면 미리 구운 반사만 쓴다</summary>
        public static float Mirror;
        public static bool Foggy => Density > 0;
        static JObject table;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single); }
        static void Loaded(Scene scene, LoadSceneMode mode) { if (mode != LoadSceneMode.Single) return; Use(scene.name); if (Mirror > 0 && Camera.main) WetMirror.Give(Camera.main); }

        public static float Of(string scene, string key, float or = 0) { table ??= JObject.Parse(Resources.Load<TextAsset>("Data/air").text); return (float?)table[scene]?[key] ?? or; }
        /// <summary>그 장면의 값을 쓴다. 장면을 연 뒤 한 번만 부른다</summary>
        public static void Use(string scene)
        {
            Density = Of(scene, "Density"); Floor = Of(scene, "Floor"); Height = Of(scene, "Height", 6); Rays = Of(scene, "Rays"); Most = Of(scene, "Most", 0.8f); Mirror = Of(scene, "Mirror");
            RenderSettings.fogDensity *= Of(scene, "Far", 1); // 바닥 안개를 더한 만큼 먼 안개를 덜어 낸다
        }
    }
}
