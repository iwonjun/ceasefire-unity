using UnityEditor;
using UnityEditor.SceneManagement;

namespace Ceasefire.EditorTools
{
    /// <summary>
    /// 게임 창을 띄우지 않고 편집기 안에서 처음부터 끝까지 돌려 본다. 소리도 내지 않는다.
    /// ./unity.sh play06 -executeMethod Ceasefire.EditorTools.PlayCheck.Run -autoplay -mission 06 -battle -shots 폴더
    /// </summary>
    public static class PlayCheck
    {
        public static void Run() { EditorSceneManager.OpenScene("Assets/Game/Scenes/Hangar.unity"); EditorApplication.EnterPlaymode(); }
    }
}
