using UnityEngine;

namespace CoreBrawl
{
    // Both renderers sample the same local geometry; arena projection only places its origin.
    public static class KainVfxTimeline
    {
        public struct Sample
        {
            public Vector2 offset, size;
            public float angle, alpha;
        }
        public static Sample Dash(float progress)
        {
            float length = Mathf.SmoothStep(1.4f,4.3f,progress/.55f);
            return new Sample
            {
                offset = new Vector2(-length*.5f,.92f),
                size = new Vector2(length,1.42f),
                alpha = .92f * (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,progress)))
            };
        }

        static readonly float[][] poseChanges={
            new[]{.024f,.048f,.084f,.156f}, new[]{.018f,.048f,.12f},
            new[]{.024f,.108f}, new[]{.036f,.12f,.252f}
        };
        static Vector2 Grip(int frame) => frame==14?new Vector2(-.14f,1.67f):frame==15?new Vector2(.56f,1.11f):new Vector2(.28f,.54f);
        static float Angle(int hit,int frame) => hit==0?(frame==15?0:-35):hit==1?(frame==15?20:0):hit==2?(frame==15?-15:15):(frame==15?15:0);
        public static Sample Slash(int hit,float age)
        {
            float start=ArenaSimulation.KainContact(hit);
            float end=hit==0?.24f:hit==1 || hit==2?.204f:hit==3?.252f:hit==4?.33f:hit==5?.46f:.29f;
            if(age<start || age>=end) return default;
            int frame=KainComboFxPreview.AttackFrame(hit,age);
            var grip=Grip(frame); float angle=Angle(hit,frame);
            if(hit<4)
                foreach(float boundary in poseChanges[hit])
                {
                    const float blend=.01f;
                    if(age<boundary-blend || age>boundary+blend) continue;
                    int before=KainComboFxPreview.AttackFrame(hit,boundary-.001f);
                    int after=KainComboFxPreview.AttackFrame(hit,boundary+.001f);
                    float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(boundary-blend,boundary+blend,age));
                    grip=Vector2.Lerp(Grip(before),Grip(after),t); angle=Mathf.Lerp(Angle(hit,before),Angle(hit,after),t);
                    break;
                }
            if(hit==3) grip+=new Vector2(.55f,.35f);
            if(hit>=4) { grip=hit==4?new Vector2(.35f,1.3f):hit==5?new Vector2(.65f,2.05f):new Vector2(0,1.3f); angle=0; }
            float progress=Mathf.InverseLerp(start,end,age);
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,progress));
            return new Sample {
                offset=grip,angle=angle,
                size=new Vector2(hit==6?11:hit==4?8.5f:hit==5?4.2f:hit==3?5.2f:4.6f,hit==6?3.2f:hit==4?3.8f:hit==5?4.8f:hit<2?3.5f:4.2f),
                alpha=fade*Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,start+.012f,age))
            };
        }
        public static Vector2 RushRecoil(float age,int hits,int face)
        {
            if(hits<=0) return Vector2.zero;
            int hit=hits-1;
            float recoil=KainUltimatePreview.RushAlpha(age-(.65f+hit*.19f));
            return new Vector2(face*.3f,hit%4==1?.3f:hit%4==2?-.22f:.06f)*recoil;
        }
        public static Sample Ultimate(int layer,float age,int hits,bool connected,int face)
        {
            if(layer==0)
            {
                if(age<.16f || age>=.4f) return default;
                float t=Mathf.InverseLerp(.16f,.4f,age);
                return new Sample {offset=new Vector2(face*2,1.25f),size=new Vector2(10.2f,4.6f),angle=Mathf.Lerp(-10,8,t)*face,
                    alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,t))};
            }
            if(!connected) return default;
            if(layer==3)
                return age>=2.4f && age<2.75f?new Sample {offset=Vector2.up,size=new Vector2(13.5f,7.5f),alpha=1-Mathf.InverseLerp(2.55f,2.75f,age)}:default;
            if(hits<=0 || age<.65f || age>=2.15f) return default;
            int hit=hits-1; float elapsed=age-(.65f+hit*.19f);
            bool echo=layer==2;
            return new Sample {
                offset=new Vector2(0,1.2f)+RushRecoil(age,hits,face),
                size=echo?new Vector2(8,2.5f):new Vector2(7.5f,2.8f),
                angle=(KainUltimatePreview.RushAngle(hit)-(echo?8:0))*face,
                alpha=KainUltimatePreview.RushAlpha(elapsed-(echo?.025f:0))*(echo?.45f:1)
            };
        }
        public static Vector2 UltimatePosition(Vector2 origin,Vector2 anchor,int face,float age)
        {
            if(age<.6f) return Vector2.Lerp(origin,anchor-new Vector2(face*1.2f,0),Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.6f,age)));
            if(age<2.15f)
            {
                float thrust=1-Mathf.SmoothStep(0,1,Mathf.Repeat(age-.65f,.19f)/.13f);
                return anchor+new Vector2(face*(-1.55f+.28f*thrust),0);
            }
            return Vector2.Lerp(anchor+new Vector2(-face*1.4f,1),origin,Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.5f,2.9f,age)));
        }
        public static Vector2 UltimateFocus(Vector2 origin,Vector2 anchor,int face,float age,bool connected)
        {
            var opening=origin+new Vector2(face*1.6f,1.6f);
            return connected?Vector2.Lerp(opening,anchor+Vector2.up*.8f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.65f,age))):opening;
        }
        public static bool CastingUltimate(Fighter p) =>
            p.job==0 && p.action==ArenaSimulation.UltimateAction ||
            p.job==ArenaSimulation.VesperJob && p.action==ArenaSimulation.CrossSealAction ||
            p.job==ArenaSimulation.OrinJob && p.action==ArenaSimulation.GravityWellAction ||
            p.job==ArenaSimulation.RuanJob && p.action==ArenaSimulation.RuanStompAction ||
            p.job==ArenaSimulation.TaekJob && p.action==ArenaSimulation.TaekDragonAction;
        public static bool KeepsArenaDim(Fighter p) =>
            CastingUltimate(p) || p.ultimate && (p.job==0 || p.job==ArenaSimulation.VesperJob ||
                p.job==ArenaSimulation.OrinJob || p.job==ArenaSimulation.RuanJob || p.job==ArenaSimulation.TaekJob);
        public static float FinishFlash(float age,bool connected) => connected && age>=2.4f && age<2.48f?.22f*(1-Mathf.InverseLerp(2.4f,2.48f,age)):0;
    }
}
