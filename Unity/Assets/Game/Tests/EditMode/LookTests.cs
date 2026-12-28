using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ceasefire.Tests
{
    /// <summary>화면 개선에 쓰는 표와 설정이 서로 맞는지 본다</summary>
    public class LookTests
    {
        [Test] public void 공기_표의_장면은_모두_있다()
        {
            var have = Directory.GetFiles("Assets/Game/Scenes", "*.unity", SearchOption.AllDirectories).Select(Path.GetFileNameWithoutExtension).ToHashSet();
            foreach (var p in JObject.Parse(File.ReadAllText("Assets/Game/Resources/Data/air.json")).Properties().Where(p => p.Value is JObject)) { Assert.IsTrue(have.Contains(p.Name), p.Name); Assert.That((float)p.Value["Density"], Is.InRange(0.001f, 0.03f), p.Name); Assert.That((float?)p.Value["Most"] ?? 0.8f, Is.LessThan(0.75f), p.Name + ": 적이 안개에 묻힌다"); }
        }
        [Test] public void 안개_단계와_반사용_그리기가_연결돼_있다()
        {
            var main = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset"); var air = main.rendererFeatures.OfType<AirFeature>().Single(); Assert.IsTrue(air.Shader); Assert.IsFalse(ShaderUtil.ShaderHasError(air.Shader)); Assert.IsFalse(ShaderUtil.ShaderHasError(Shader.Find("Ceasefire/Surface")));
            var list = new SerializedObject(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset")).FindProperty("m_RendererDataList"); Assert.AreEqual(2, list.arraySize); var bare = (UniversalRendererData)list.GetArrayElementAtIndex(1).objectReferenceValue; Assert.AreEqual("Mirror_Renderer", bare.name); Assert.IsEmpty(bare.rendererFeatures);
        }
    }
}
