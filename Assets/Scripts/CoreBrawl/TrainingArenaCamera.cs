using UnityEngine;

namespace CoreBrawl
{
    // Shared projection for the current drawn arena; HUD stays outside this transform.
    public static class TrainingArenaCamera
    {
        public const float MinZoom = 1280 / InkArenaLayout.CanvasWidth;
        public static float Zoom(Vector2 a, Vector2 b)
        {
            float horizontal=1000/(Mathf.Abs(a.x-b.x)+240);
            float vertical=440/(Mathf.Abs(a.y-b.y)+200);
            return Mathf.Clamp(Mathf.Min(horizontal,vertical),MinZoom,1.22f);
        }
        public static Vector2 Center(Vector2 midpoint,float zoom)
        {
            // Clamp the viewport to the illustrated arena, including its recovery margin.
            var half=new Vector2(640,360)/zoom;
            return new Vector2(Mathf.Clamp(midpoint.x,half.x,InkArenaLayout.CanvasWidth-half.x),Mathf.Clamp(midpoint.y,half.y,InkArenaLayout.CanvasHeight-half.y));
        }
        public static Matrix4x4 Matrix(Vector2 center,float zoom) =>
            Matrix4x4.Translate(new Vector3(640,360,0))*Matrix4x4.Scale(new Vector3(zoom,zoom,1))*Matrix4x4.Translate(-center);
    }
}
