using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        float generatorLift;
        Sprite stadiumCrown;
        // Source rectangles in the 1536 x 1024 stadium sheet, measured from its upper left.
        static readonly Rect canvasStrip = new Rect(15,86,1506,176);
        static readonly Rect leftDeck = new Rect(36,341,693,122);
        static readonly Rect rightDeck = new Rect(808,341,692,122);
        static readonly Rect crownDeck = new Rect(375,533,786,124);
        static readonly Rect truss = new Rect(101,688,174,251);
        static readonly Rect generator = new Rect(377,748,761,253);
        static readonly Rect pennant = new Rect(1161,682,336,328);

        void RingPart(Rect source,Rect target)
        {
            var uv=new Rect(source.x/inkStage.width,1-source.yMax/inkStage.height,
                source.width/inkStage.width,source.height/inkStage.height);
            GUI.DrawTextureWithTexCoords(target,inkStage,uv);
        }

        void DrawStadiumRing()
        {
            var platforms=InkArenaLayout.Surfaces;
            var deck=InkArenaLayout.Deck(platforms[0],106);
            float section=deck.width/3;
            for(int i=0;i<=3;i++)
            {
                float x=deck.x+Mathf.Clamp(i*section,64,deck.width-64);
                // Continue the supports below the stands even at the widest zoom.
                for(float y=deck.y+48;y<InkArenaLayout.CanvasHeight;y+=192)
                    RingPart(truss,new Rect(x-59,y,118,193));
                RingPart(pennant,new Rect(x-69,deck.y+55,138,170));
            }

            // The generator retracts behind the apron so it doesn't cover idle fighters.
            float lift=Mathf.SmoothStep(0,1,generatorLift);
            RingPart(generator,new Rect(deck.center.x-155,deck.y-15-90*lift,310,106));
            for(int i=0;i<3;i++)
                RingPart(canvasStrip,new Rect(deck.x+i*section,deck.y,section+(i<2 ? 1 : 0),deck.height));

            for(int i=1;i<platforms.Count;i++)
            {
                var p=platforms[i];
                Rect art=p.x==0 ? crownDeck : p.x<0 ? leftDeck : rightDeck;
                RingPart(art,InkArenaLayout.Deck(p,p.x==0 ? 47 : 43));
            }
        }

        void DrawStadiumCrowd(Vector2 center,float zoom,float time)
        {
            // The audience recedes much more slowly than the playing surface.
            float near=Mathf.InverseLerp(TrainingArenaCamera.MinZoom,1.12f,zoom);
            float crop=Mathf.Lerp(6,39,near);
            float panX=Mathf.Clamp((center.x-InkArenaLayout.OriginX)*.055f,-crop,crop);
            float panY=Mathf.Clamp((center.y-InkArenaLayout.OriginY)*.055f,-crop*.55f,crop*.55f);
            var stands=new Rect(-crop-panX,-crop*.5625f-panY,1280+2*crop,720+1.125f*crop);
            var old=GUI.color;
            GUI.color=new Color(1,1,1,Mathf.Lerp(.78f,.98f,near));
            GUI.DrawTexture(stands,inkBackground,ScaleMode.StretchToFill);
            GUI.color=old;
            // Share the trimmed three-point brush mark with both character select screens.
            var logo=stadiumCrown.rect;
            var texture=stadiumCrown.texture;
            float h=stands.height*.096f, w=h*logo.width/logo.height;
            var sign=new Rect(stands.center.x-w*.5f,stands.y+stands.height*.145f-h*.5f,w,h);
            GUI.DrawTextureWithTexCoords(sign,texture,new Rect(logo.x/texture.width,logo.y/texture.height,
                logo.width/texture.width,logo.height/texture.height));
            for(int i=0;i<24;i++)
            {
                float phase=time*(.32f+.03f*(i%4))+i*.437f;
                float flash=1-Mathf.Repeat(phase,1)*16;
                if(flash<=0) continue;
                float x=stands.x+stands.width*Mathf.Repeat(i*.619f+.04f,1);
                float y=stands.y+stands.height*(.39f+.34f*Mathf.Repeat(i*.37f,1));
                var color=new Color(1,1,.94f,flash*.92f);
                Box(x-8*flash,y,16*flash,1.5f,color);
                Box(x,y-6*flash,1.5f,12*flash,color);
            }
            for(int i=0;i<32;i++)
            {
                float t=time+i*7.91f;
                float x=Mathf.Repeat(i*317+t*19,1350)-35+28*Mathf.Sin(t*1.9f)-panX*.65f;
                float y=Mathf.Repeat(i*153+time*(31+7*(i%4)),756)-18-panY;
                var a=new Vector2(x,y);
                var b=a+new Vector2(6*Mathf.Cos(t*4),4*Mathf.Sin(t*2.8f));
                Stroke(a,b,2,Fade(i%3==0 ? paper : orange,.53f));
            }
        }
    }
}
