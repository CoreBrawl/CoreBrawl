using UnityEngine;

namespace CoreBrawl
{
    public static class InkEffectGeometry
    {
        // Endpoints share the sprites' 1280x720 arena space. Rotate locally first,
        // then inherit viewport scaling, letterboxing and camera shake.
        public static Matrix4x4 StrokeMatrix(Matrix4x4 parent, Vector2 from, Vector2 to)
        {
            var delta = to-from;
            var rotation = Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            return parent * Matrix4x4.TRS(new Vector3(from.x,from.y,0),rotation,Vector3.one);
        }
    }
}
