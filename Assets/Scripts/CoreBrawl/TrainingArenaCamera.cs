using UnityEngine;

namespace CoreBrawl
{
    // Shared projection for the current drawn arena; HUD stays outside this transform.
    public static class TrainingArenaCamera
    {
        public const float MinZoom = 1280 / InkArenaLayout.CanvasWidth;
        public const float MaxZoom = 1.08f;
        // The lower HUD begins near y=545. Reserve room for the feet and nameplate.
        const float headLimit = 265, footLimit = 146;
        public static float Zoom(Vector2 a, Vector2 b)
        {
            float horizontal=1100/(Mathf.Abs(a.x-b.x)+280);
            float vertical=560/(Mathf.Abs(a.y-b.y)+200);
            return Mathf.Clamp(Mathf.Min(horizontal,vertical),MinZoom,MaxZoom);
        }
        public static float TargetZoom(Vector2 a,Vector2 b,float previous)
        {
            float desired=Zoom(a,b);
            // Ignore small spacing changes rather than continuously breathing with every step.
            return Mathf.Abs(desired-previous)>.06f ? desired : previous;
        }
        public static float SmoothZoom(float current,float target,ref float velocity,float dt) =>
            Mathf.SmoothDamp(current,target,ref velocity,target<current ? .95f : 1.35f,.22f,dt);

        // The damped camera normally has room to catch up. Only constrain it if a fighter
        // would leave the viewport during a fast launch or a sprint in opposite directions.
        public static float FitZoom(Vector2 a, Vector2 b, float zoom)
        {
            float width=Mathf.Max(1,Mathf.Abs(b.x-a.x)), height=Mathf.Max(1,Mathf.Abs(b.y-a.y));
            return Mathf.Max(MinZoom,Mathf.Min(zoom,Mathf.Min(1180/width,(headLimit+footLimit)/height)));
        }
        public static Vector2 Frame(Vector2 a,Vector2 b,Vector2 center,float zoom)
        {
            var middle=(a+b)*.5f;
            float x=Mathf.Max(0,600/zoom-.5f*Mathf.Abs(b.x-a.x));
            center.x=Mathf.Clamp(center.x,middle.x-x,middle.x+x);
            float top=Mathf.Max(a.y,b.y)-footLimit/zoom;
            float bottom=Mathf.Min(a.y,b.y)+headLimit/zoom;
            center.y=Mathf.Clamp(center.y,top,Mathf.Max(top,bottom));
            return Center(center,zoom);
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
