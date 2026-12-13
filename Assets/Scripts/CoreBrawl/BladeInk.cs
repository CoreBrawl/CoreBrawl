using UnityEngine;

namespace CoreBrawl
{
    // Both ink sheets use a 2x2 grid: wake, contact, fragments, ring.
    internal static class BladeInk
    {
        internal static void Stamp(Texture2D atlas,int cell,Vector2 center,float width,float height,int face,float angle,float alpha)
        {
            if (alpha<=0 || width<=0 || height<=0 || atlas==null) return;
            var uv = new Rect((cell%2)*.5f,cell<2 ? .5f : 0,.5f,.5f);
            KainCombatArt.Texture(atlas,center,width,height,face,angle,Mathf.Clamp01(alpha),uv);
        }
    }
}
