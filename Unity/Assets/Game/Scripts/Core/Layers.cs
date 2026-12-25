using UnityEngine;

namespace Ceasefire
{
    public static class Layers
    {
        public const int World = 8, Mech = 9, HitZone = 10, PlayerWall = 11, Sight = 12; // Sight: 충돌은 없고 카메라만 가려지는지 보는 구조물의 겉모양
        public const int WorldMask = 1 << World, HitMask = 1 << HitZone, ShotMask = WorldMask | HitMask;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Setup()
        {
            for (int i = 0; i < 32; i++) { Physics.IgnoreLayerCollision(HitZone, i, true); Physics.IgnoreLayerCollision(Sight, i, true); } // 맞는 자리는 광선 판정에만 쓴다
            Physics.IgnoreLayerCollision(2, Mech, true); // 떨어진 부품이 길을 막지 않는다
            Physics.IgnoreLayerCollision(PlayerWall, Mech, false);
        }
    }
}
