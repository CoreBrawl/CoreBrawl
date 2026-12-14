using System.Collections.Generic;
using UnityEngine;

namespace CoreBrawl
{
    // Position the championship ring and its ledges directly on the collision surfaces.
    public static class InkArenaLayout
    {
        public const int MapId = 3;
        public const float Width = 66, RingoutX = Width * .5f + 4, FighterSize = 144;
        public const float RingoutTop = 14f;
        public const float CanvasWidth = 3072, CanvasHeight = 1728;
        public const float ScaleX = 40.57f, ScaleY = 52;
        public const float OriginX = CanvasWidth * .5f, OriginY = CanvasHeight * .5f;
        public static Vector2 World(float x, float y) => new Vector2(OriginX + x * ScaleX, OriginY - y * ScaleY);

        // Alternating gaps leave a clear vertical lane between each pair of ledges.
        static readonly Platform[] surfaces =
        {
            new Platform(0,-2,Width),
            new Platform(-23.5f,.15f,10.5f), new Platform(23.5f,.15f,10.5f),
            new Platform(-11.5f,1.45f,8.75f), new Platform(11.5f,1.45f,8.75f),
            new Platform(0,2.55f,8.5f)
        };
        internal static IReadOnlyList<Platform> Surfaces => surfaces;
        public static List<Platform> Platforms() => new List<Platform>(surfaces);
        public static Rect Deck(Platform p,float height) =>
            new Rect(World(p.x-p.w*.5f,p.y),new Vector2(p.w*ScaleX,height));
    }
}
