using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ceasefire
{
    /// <summary>실행할 때 이름으로 찾아 쓰는 자산 목록. 편집기의 「모두 다시 만들기」가 채운다.</summary>
    public sealed class GameAssets : ScriptableObject
    {
        [Serializable] public struct Named<T> { public string Name; public T Asset; }
        [Serializable] public struct NamedPrefab { public string Name; public GameObject Asset; }
        [Serializable] public struct NamedClip { public string Name; public AudioClip Asset; }
        [Serializable] public struct NamedTexture { public string Name; public Texture2D Asset; }
        [Serializable] public struct NamedMaterial { public string Name; public Material Asset; }
        public NamedPrefab[] Prefabs; public NamedClip[] Clips; public NamedTexture[] Portraits; public NamedMaterial[] Materials;
        public VolumeProfile BattleLook, HangarLook;

        static GameAssets instance;
        public static GameAssets I => instance ? instance : instance = Resources.Load<GameAssets>("GameAssets");
        Dictionary<string, UnityEngine.Object> map;
        T Find<T>(string key) where T : UnityEngine.Object
        {
            if (map == null)
            {
                map = new Dictionary<string, UnityEngine.Object>();
                foreach (var p in Prefabs) map["p/" + p.Name] = p.Asset;
                foreach (var p in Clips) map["c/" + p.Name] = p.Asset;
                foreach (var p in Portraits) map["i/" + p.Name] = p.Asset;
                foreach (var p in Materials) map["m/" + p.Name] = p.Asset;
            }
            return map.TryGetValue(key, out var o) ? (T)o : null;
        }
        public static GameObject Prefab(string n) => I.Find<GameObject>("p/" + n) ?? throw new Exception("프리팹이 없다: " + n);
        public static AudioClip Clip(string n) => I.Find<AudioClip>("c/" + n);
        public static Texture2D Portrait(string n) => I.Find<Texture2D>("i/" + n);
        public static Material Mat(string n) => I.Find<Material>("m/" + n) ?? throw new Exception("재질이 없다: " + n);
    }
}
