using System.Collections.Generic;
using UnityEngine;

namespace CoreBrawl
{
    // Contact edges measured on the separate 1671 x 941 foreground illustration.
    // The same projection defines physics platforms and actor drawing at every window size.
    public static class InkArenaLayout
    {
        public const int MapId = 3;
        public const float Width = 42, FighterSize = 144;
        public const float CanvasWidth = 1920, CanvasHeight = 1080;
        public const float SourceWidth = 1671, SourceHeight = 941, ScaleY = 52;
        public const float ScaleX = (1578f - 95) * CanvasWidth / SourceWidth / Width;
        public const float OriginX = (1578f + 95) * .5f * CanvasWidth / SourceWidth;
        public const float OriginY = 519f * CanvasHeight / SourceHeight - 2 * ScaleY;
        public static Vector2 World(float x, float y) => new Vector2(OriginX + x * ScaleX, OriginY - y * ScaleY);
        static Platform Surface(float left, float right, float top)
        {
            float x = ((left + right) * .5f * CanvasWidth / SourceWidth - OriginX) / ScaleX;
            float y = (OriginY - top * CanvasHeight / SourceHeight) / ScaleY;
            return new Platform(x, y, (right - left) * CanvasWidth / SourceWidth / ScaleX);
        }
        public static List<Platform> Platforms() => new List<Platform>
        {
            Surface(95,1578,519), Surface(349,626,323), Surface(1121,1388,350), Surface(724,1010,255)
        };
    }
}
