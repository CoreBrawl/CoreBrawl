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
        internal static float Cover(float age,bool eclipse)
        {
            float start=eclipse ? 0 : .18f;
            float end=eclipse ? ArenaSimulation.EclipseEnd : 2.9f;
            return Mathf.SmoothStep(0,1,(age-start)/.24f)*(1-Mathf.SmoothStep(0,1,(age-end+.34f)/.34f));
        }

        internal static float Bleed(float age,bool eclipse)
        {
            float t=age-(eclipse ? ArenaSimulation.EclipseFinish : 2.4f);
            return 12+64*(1-Mathf.SmoothStep(0,1,age/.65f))+22*Mathf.SmoothStep(0,1,(t+.27f)/.26f)
                +34*Mathf.SmoothStep(0,1,t/.32f);
        }

        internal static void Bars(float age,bool eclipse)
        {
            float cover=Cover(age,eclipse);
            if (cover<=0) return;
            float height=40*cover;
            var old=GUI.color;
            GUI.color=new Color(.039f,.034f,.03f);
            GUI.DrawTexture(new Rect(0,0,1280,height),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0,720-height,1280,height),Texture2D.whiteTexture);
            GUI.color=eclipse ? new Color(.1f,.64f,.41f,cover) : new Color(1,.24f,.04f,cover);
            GUI.DrawTexture(new Rect(0,height,1280,2),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0,718-height,1280,2),Texture2D.whiteTexture);
            GUI.color=old;
        }
    }
}
