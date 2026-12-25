using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Ceasefire
{
    /// <summary>전신 그림 한 장을 대화, 무전, 통신 단말에 맞춰 얼굴 기준으로 놓는다. 표정 그림이 없으면 calm을 쓴다.</summary>
    public static class Portraits
    {
        struct Head { public float X, Top, Chin; }
        static Dictionary<string, Head> heads;
        static Head Of(string id)
        {
            if (heads == null)
            {
                heads = new Dictionary<string, Head>(); var file = Resources.Load<TextAsset>("Data/portraits");
                if (file) foreach (var p in JObject.Parse(file.text).Properties()) if (p.Value is JObject o) heads[p.Name] = new Head { X = (float)o["x"], Top = (float)o["top"], Chin = (float)o["chin"] };
            }
            return heads.TryGetValue(id, out var h) ? h : new Head { X = 0.5f, Top = 0.02f, Chin = 0.165f };
        }
        public static Texture2D Get(string id, string mood) { if (id == null) return null; var a = GameAssets.Portrait(id + "_" + mood); return a ? a : GameAssets.Portrait(id + "_calm"); }
        /// <summary>정수리가 상자의 위치에 오고 머리 높이가 px가 되게 한다</summary>
        public static bool Show(RawImage image, string id, string mood, float px)
        {
            var art = Get(id, mood); image.enabled = art; if (!art) return false; var h = Of(id); float tall = px / (h.Chin - h.Top);
            image.texture = art; image.rectTransform.pivot = new Vector2(h.X, 1 - h.Top); image.rectTransform.sizeDelta = new Vector2(tall * art.width / art.height, tall); return true;
        }
        /// <summary>통신 단말 셰이더의 _Frame: 가운데 x, 가운데 y, 보이는 높이, 그림의 세로/가로</summary>
        public static Vector4 Frame(string id, Texture2D art, float headsTall)
        {
            var h = Of(id); float head = h.Chin - h.Top, tall = head * headsTall; return new Vector4(h.X, 1 - h.Top + head * 0.2f - tall / 2, tall, (float)art.height / art.width);
        }
    }
}
