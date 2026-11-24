using UnityEngine;

namespace CoreBrawl
{
    // Local test-scene choreography only; not the network combat implementation.
    public sealed class KainUltimatePreview : MonoBehaviour
    {
        [Header("Test targets and effects")]
        [SerializeField] SpriteRenderer[] dummies;
        [SerializeField] SpriteRenderer[] effects;
        sealed class Target
        {
            public Vector3 home, position, captureStart;
            public Vector2 velocity;
            public float percent;
            public bool captured;
        }
        Target[] targets;
        SpriteRenderer fighter;
        Sprite[] frames;
        Vector3 origin, anchor;
        int facing, hits;
        float time, hitStop;
        bool checkedHit, connected, finished;
        public bool Active { get; private set; }
        public bool Ready { get; private set; } = true;
        public string Status { get; private set; } = "READY";
        public float CameraZoom => !Active?1:finished?.9f:.76f;
        public Vector3 CameraFocus
        {
            get
            {
                var opening=origin+new Vector3(facing*1.6f,1.6f,0);
                var focus=connected?Vector3.Lerp(opening,anchor+Vector3.up*.8f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.65f,time))):opening;
                return focus+(hitStop>0?new Vector3(Mathf.Sin(Time.unscaledTime*95),Mathf.Cos(Time.unscaledTime*83),0)*(finished?.12f:.035f):Vector3.zero);
            }
        }
        public static float RushAlpha(float elapsed) => elapsed<0 || elapsed>=.12f?0:1-Mathf.SmoothStep(0,1,elapsed/.12f);
        public static float RushAngle(int hit) => hit%4==0?30:hit%4==1?-30:hit%4==2?65:-65;
        public static bool InOpeningRange(Vector3 source, int direction, Vector3 target)
        {
            float forward=(target.x-source.x)*direction;
            return forward>=-.2f && forward<=4.6f && Mathf.Abs(target.y-source.y)<=1.5f;
        }
        public static Vector2 FinishVelocity(float percent, int direction)
            => new Vector2(direction*(14+percent*.1f),10+percent*.04f);

        public void Initialize(SpriteRenderer actor, Sprite[] animationFrames)
        {
            fighter=actor; frames=animationFrames;
            targets=new Target[dummies.Length];
            for(int i=0;i<targets.Length;i++)
                targets[i]=new Target { home=dummies[i].transform.position, position=dummies[i].transform.position };
            ResetLab();
        }
        public void ResetLab()
        {
            if(Active) transform.position=origin;
            Active=false; Ready=true; Status="READY"; time=0; hitStop=0;
            if(targets!=null) foreach(var target in targets)
            {
                target.position=target.home; target.velocity=Vector2.zero; target.percent=0; target.captured=false;
            }
            HideEffects();
            if(fighter!=null) { fighter.color=Color.white; fighter.transform.localRotation=Quaternion.identity; }
        }
        public bool Begin(int direction)
        {
            if(Active || !Ready) return false;
            Ready=false; Active=true; facing=direction; time=0; hitStop=0;
            checkedHit=false; connected=false; finished=false; hits=0;
            origin=transform.position; anchor=origin+new Vector3(facing*2.3f,3,0);
            Status="OPENING";
            return true;
        }
        public void Tick(float dt)
        {
            if(targets==null) return;
            if(hitStop>0) { hitStop=Mathf.Max(0,hitStop-dt); return; }
            foreach(var target in targets)
            {
                if(target.captured || target.velocity==Vector2.zero) continue;
                target.velocity.y-=22*dt;
                target.position+=(Vector3)(target.velocity*dt);
                if(target.position.y<0) { target.position.y=0; target.velocity=Vector2.zero; }
            }
            if(!Active) return;
            time+=dt;
            if(!checkedHit && time>=.18f)
            {
                checkedHit=true;
                foreach(var target in targets)
                {
                    if(!InOpeningRange(origin,facing,target.position)) continue;
                    target.captured=true; target.captureStart=target.position; target.velocity=Vector2.zero;
                    target.percent+=12; connected=true;
                }
                Status=connected?"CAPTURE":"MISS";
                if(connected) hitStop=.055f;
            }
            if(!connected)
            {
                if(time>=.5f) End();
                return;
            }
            if(!finished)
            {
                int capturedIndex=0;
                foreach(var target in targets)
                {
                    if(!target.captured) continue;
                    target.position=Vector3.Lerp(target.captureStart,anchor+Vector3.right*(capturedIndex++*.45f),Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,.6f,time)));
                }
                if(time<.6f) transform.position=Vector3.Lerp(origin,anchor-new Vector3(facing*1.2f,0,0),Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.6f,time)));
                else if(time<1.95f)
                {
                    float phase=(time-.6f)/.16f;
                    int pass=Mathf.FloorToInt(phase);
                    float side=pass%2==0?-1:1;
                    float x=Mathf.Lerp(side,-side,Mathf.SmoothStep(0,1,phase-pass));
                    transform.position=anchor+new Vector3(facing*x*1.5f,Mathf.Sin(phase*Mathf.PI)*.45f,0);
                    Status="RUSH";
                }
                else
                {
                    transform.position=anchor+new Vector3(-facing*1.4f,1,0);
                    Status="FINISH WINDUP";
                }
                while(hits<8 && time>=.65f+hits*.16f)
                {
                    foreach(var target in targets) if(target.captured) target.percent+=4;
                    hits++; hitStop=.025f;
                }
                if(time>=2.2f)
                {
                    foreach(var target in targets)
                    {
                        if(!target.captured) continue;
                        target.percent+=24; target.captured=false; target.velocity=FinishVelocity(target.percent,facing);
                    }
                    finished=true; Status="FINISH"; hitStop=.11f;
                }
            }
            else transform.position=Vector3.Lerp(anchor+new Vector3(-facing*1.4f,1,0),origin,Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.3f,2.7f,time)));
            if(time>=2.7f) End();
        }
        void End()
        {
            Active=false; transform.position=origin;
            foreach(var target in targets) target.captured=false;
            HideEffects();
        }
        void HideEffects()
        {
            if(effects!=null) foreach(var effect in effects) if(effect!=null) effect.enabled=false;
        }
        void ShowEffect(int index,Vector3 position,float width,float height,float angle,float alpha=1)
        {
            if(effects==null || index>=effects.Length || effects[index]==null) return;
            var effect=effects[index]; effect.enabled=true; effect.transform.position=position;
            effect.transform.rotation=Quaternion.Euler(0,0,angle);
            var size=effect.sprite.bounds.size;
            effect.transform.localScale=new Vector3((index<3?facing:1)*width/size.x,height/size.y,1);
            effect.color=new Color(1,1,1,alpha);
        }
        public void Render()
        {
            if(targets==null) return;
            for(int i=0;i<targets.Length;i++)
            {
                var target=targets[i]; var renderer=dummies[i];
                renderer.transform.position=target.position; renderer.flipX=true;
                renderer.sprite=frames[target.captured?22:target.velocity!=Vector2.zero?23:0];
                renderer.color=target.captured?new Color(1,.55f,.2f):new Color(.55f,.7f,.8f);
            }
            HideEffects();
            if(!Active) return;
            fighter.flipX=facing<0;
            fighter.sprite=frames[time<.18f?14:!connected?15:time<.6f?15:time<1.95f?(hits%2==0?15:16):time<2.2f?14:16];
            if(time>=.16f && time<.4f)
            {
                float sweep=Mathf.InverseLerp(.16f,.4f,time);
                ShowEffect(0,origin+new Vector3(facing*2,1.25f,0),8.5f,3.8f,Mathf.Lerp(-10,8,sweep)*facing,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,sweep)));
            }
            if(connected && hits>0 && time>=.65f && time<1.95f)
            {
                int hit=hits-1;
                float elapsed=time-(.65f+hit*.16f);
                float alpha=RushAlpha(elapsed);
                float angle=RushAngle(hit)*facing;
                var center=anchor+new Vector3(.2f,.9f+(hit%2==0?.12f:-.12f),0);
                if(alpha>0) ShowEffect(1,center,6.4f,2.2f,angle,alpha);
                float echo=RushAlpha(elapsed-.025f)*.32f;
                if(elapsed>=.025f && echo>0) ShowEffect(2,center+Vector3.up*.15f,5.6f,1.6f,angle-8*facing,echo);
            }
            if(finished && time<2.55f) ShowEffect(3,anchor+Vector3.up,11,6,0,1-Mathf.InverseLerp(2.35f,2.55f,time));
        }
        void OnGUI()
        {
            if(targets==null) return;
            GUI.Box(new Rect(16,385,620,90),"ULTIMATE LAB / I: ultimate | R: reset dummy + recharge");
            GUI.enabled=Ready && !Active;
            if(GUI.Button(new Rect(455,410,165,25),"Use ultimate [I]")) GetComponent<KainComboFxPreview>().StartUltimate();
            GUI.enabled=true;
            GUI.Label(new Rect(30,410,410,24),$"{Status} | {(Ready?"READY":"SPENT")} | RUSH {hits}/8");
            string damage="";
            for(int i=0;i<targets.Length;i++) damage+=$"DUMMY {i+1}: {targets[i].percent:0}%   ";
            GUI.Label(new Rect(30,438,560,24),damage);
            if(Active && finished && time<2.26f)
            {
                var old=GUI.color; GUI.color=new Color(1,.88f,.7f,.18f);
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture); GUI.color=old;
            }
        }
        void OnDisable() { if(targets!=null) ResetLab(); }
#if UNITY_EDITOR
        public static void CheckSimulation()
        {
            var root=new GameObject("Controller_UltimateCheck");
            try
            {
                var lab=root.AddComponent<KainUltimatePreview>();
                lab.targets=new[]{new Target { home=new Vector3(2,0,0),position=new Vector3(2,0,0) },new Target { home=new Vector3(3,0,0),position=new Vector3(3,0,0) },new Target { home=new Vector3(-2,0,0),position=new Vector3(-2,0,0) }};
                lab.Begin(1);
                if(lab.CameraZoom>=1 || Mathf.Abs(lab.CameraFocus.x-1.6f)>.001f) throw new System.Exception("Opening camera did not focus before hit");
                lab.Tick(.19f);
                if(!lab.targets[0].captured || !lab.targets[1].captured || lab.targets[2].captured || lab.Ready) throw new System.Exception("Ultimate forward capture failed");
                if(lab.Begin(1)) throw new System.Exception("Ultimate retriggered while active");
                for(int i=0;i<600 && !lab.finished;i++) lab.Tick(1f/120);
                if(!lab.finished || lab.targets[0].captured || lab.targets[0].percent!=68 || lab.targets[0].velocity.x<=20 || lab.targets[2].percent!=0) throw new System.Exception("Ultimate damage/release failed");
                for(int i=0;i<120;i++) lab.Tick(1f/120);
                if(lab.Active || lab.Begin(1)) throw new System.Exception("Ultimate end/consumption failed");
                lab.ResetLab(); lab.Begin(-1); lab.Tick(.19f);
                if(!lab.targets[2].captured || lab.targets[0].captured) throw new System.Exception("Left capture failed");
                lab.ResetLab();
                if(lab.Active || lab.targets[2].captured || lab.targets[2].percent!=0 || !lab.Ready) throw new System.Exception("Capture reset failed");
                root.transform.position=new Vector3(0,8,0); lab.Begin(1);
                lab.Tick(.25f);
                if(lab.connected || lab.CameraZoom>=1 || lab.CameraFocus.y<9) throw new System.Exception("Miss camera did not retain focus");
                for(int i=0;i<60;i++) lab.Tick(1f/60);
                if(lab.Active || lab.connected || lab.Ready || lab.targets[0].percent!=0) throw new System.Exception("Miss incorrectly continued");
                if(lab.CameraZoom!=1 || RushAlpha(-.01f)!=0 || RushAlpha(.13f)!=0 || RushAlpha(0)!=1 || RushAngle(0)==RushAngle(1)) throw new System.Exception("Camera restore / rush pulse failed");
                lab.ResetLab();
                if(!lab.Ready || lab.targets[0].captured || FinishVelocity(100,1).x<=FinishVelocity(0,1).x) throw new System.Exception("Reset / percent knockback failed");
            }
            finally { DestroyImmediate(root); }
        }
#endif
    }
}
