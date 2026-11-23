using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    // Isolated art preview: no combat, input bindings or scene flow are changed.
    public sealed class KainComboFxPreview : MonoBehaviour
    {
        [Header("Preview renderers")]
        [SerializeField] SpriteRenderer fighter;
        [SerializeField] SpriteRenderer[] slashes;
        [SerializeField] Texture2D fighterAtlas;
        [SerializeField] TextAsset fighterData;
        [Header("Playback")]
        [SerializeField] bool autoLoop = false;
        [SerializeField, Range(.1f, 1f)] float playbackSpeed = 1;
        [SerializeField] bool showFighter = true;
        [Header("Interactive preview")]
        [SerializeField] bool manualControl = true;
        [SerializeField] float moveSpeed = 4;
        [SerializeField] float jumpSpeed = 9;
        Sprite[] frames;
        bool attackPlaying, queuedAttack, shielding;
        float verticalSpeed, horizontalInput, dashRemaining, lastTapTime = -1, dropTime;
        int lastTapDirection;
        const float Gravity = 22;
        public static bool CanChain(int hit, bool queued) => queued && hit < 3;
        public static bool IsDoubleTap(int direction, int previous, float interval)
            => direction != 0 && direction == previous && interval >= 0 && interval <= .25f;
        WarriorSprite warriorAnimation;
        float age;
        int selectedHit = -1;
        int facing = 1;
        bool paused;
        public static float HitStart(int hit) => hit == 0 ? 0 : hit == 1 ? .38f : hit == 2 ? .76f : 1.06f;
        public static float HitDuration(int hit) => hit < 2 ? .38f : hit == 2 ? .30f : .52f;
        public static int ActiveHit(float time) => time < .38f ? 0 : time < .76f ? 1 : time < 1.06f ? 2 : 3;
        public static int AttackFrame(int hit, float time)
        {
            // Reuse the sword poses without returning to idle between combo hits.
            if(hit < 2) return time < .06f ? (hit == 0 ? 12 : 16) : time < .15f ? 13 : time < .24f ? 14 : time < .30f ? 15 : 16;
            if(hit == 2) return time < .06f ? 16 : time < .17f ? 15 : 14;
            return time < .10f ? 14 : time < .19f ? 15 : time < .34f ? 16 : 17;
        }
        public const float LoopDuration = 2.4f;

        public static float HitAge(float time, int hit, int selected)
            => selected < 0 ? time - HitStart(hit) : hit == selected ? time : -1;

        void Awake()
        {
            warriorAnimation = new WarriorSprite();
            var data = JsonUtility.FromJson<WarriorSprite.Sheet>(fighterData.text);
            frames = new Sprite[data.frames.Length];
            for(int i=0;i<frames.Length;i++)
            {
                var r=data.frames[i].frame;
                frames[i]=Sprite.Create(fighterAtlas,new Rect(r.x,fighterAtlas.height-r.y-r.h,r.w,r.h),new Vector2(.5f,.1f),r.h/3f);
            }
            age=LoopDuration;
            CreateFloor("Line_TestGround",-6,6,-.04f);
            CreateFloor("Line_TestPlatform",-2,2,1.4f);
            Render();
        }
        void CreateFloor(string objectName,float left,float right,float height)
        {
            var line=new GameObject(objectName).AddComponent<LineRenderer>();
            line.sharedMaterial=fighter.sharedMaterial;
            line.startColor=line.endColor=new Color(.7f,.35f,.15f);
            line.startWidth=line.endWidth=.035f;
            line.positionCount=2;
            line.SetPosition(0,new Vector3(left,height,0));
            line.SetPosition(1,new Vector3(right,height,0));
        }
        void Update()
        {
            var keys=Application.isFocused?Keyboard.current:null;
            if(manualControl)
            {
                if(keys!=null && keys.spaceKey.wasPressedThisFrame) paused=!paused;
                if(!paused) StepManual(keys,Time.deltaTime*playbackSpeed);
                Render();
                return;
            }
            if(keys!=null)
            {
                if(keys.jKey.wasPressedThisFrame) Replay(-1);
                if(keys.digit1Key.wasPressedThisFrame) Replay(0);
                if(keys.digit2Key.wasPressedThisFrame) Replay(1);
                if(keys.digit3Key.wasPressedThisFrame) Replay(2);
                if(keys.digit4Key.wasPressedThisFrame) Replay(3);
                if(keys.spaceKey.wasPressedThisFrame) paused=!paused;
            }
            if(!paused) age+=Time.deltaTime*playbackSpeed;
            if(autoLoop && age>=LoopDuration) age=Mathf.Repeat(age,LoopDuration);
            Render();
        }
        void Replay(int hit) { manualControl=false; selectedHit=hit; age=0; paused=false; }
        void StepManual(Keyboard keys,float dt)
        {
            bool grounded=verticalSpeed==0;
            shielding=keys!=null && keys.hKey.isPressed && grounded && !attackPlaying;
            horizontalInput=keys==null?0:(keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0);
            int tap=keys==null?0:keys.dKey.wasPressedThisFrame?1:keys.aKey.wasPressedThisFrame?-1:0;
            if(tap!=0)
            {
                if(!attackPlaying && !shielding && IsDoubleTap(tap,lastTapDirection,Time.time-lastTapTime)) dashRemaining=.16f;
                lastTapDirection=tap; lastTapTime=Time.time;
            }
            if(!attackPlaying && !shielding && horizontalInput!=0) facing=(int)horizontalInput;
            if(keys!=null && keys.wKey.wasPressedThisFrame && grounded && !shielding) verticalSpeed=jumpSpeed;
            if(keys!=null && keys.sKey.isPressed && grounded && transform.position.y>0) dropTime=.25f;
            if(keys!=null && keys.jKey.wasPressedThisFrame && !shielding)
            {
                if(!attackPlaying) { attackPlaying=true; selectedHit=0; age=0; dashRemaining=0; }
                else queuedAttack=true;
            }
            if(attackPlaying)
            {
                age+=dt;
                if(age>=HitDuration(selectedHit))
                {
                    if(CanChain(selectedHit,queuedAttack)) { age-=HitDuration(selectedHit); selectedHit++; }
                    else { attackPlaying=false; age=LoopDuration; }
                    queuedAttack=false;
                }
            }
            else age+=dt;
            var position=transform.position;
            float previousY=position.y;
            float speed=shielding || attackPlaying?0:dashRemaining>0?facing*moveSpeed*2.5f:horizontalInput*moveSpeed;
            position.x=Mathf.Clamp(position.x+speed*dt,-4,4);
            verticalSpeed-=Gravity*dt;
            position.y+=verticalSpeed*dt;
            float floor=dropTime<=0 && Mathf.Abs(position.x)<=2 && previousY>=1.4f && verticalSpeed<=0?1.4f:0;
            if(position.y<=floor) { position.y=floor; verticalSpeed=0; }
            transform.position=position;
            dashRemaining=Mathf.Max(0,dashRemaining-dt);
            dropTime=Mathf.Max(0,dropTime-dt);
        }
#if UNITY_EDITOR
        public static void CheckManualSimulation()
        {
            var testObject=new GameObject("Controller_ManualCheck");
            try
            {
                var preview=testObject.AddComponent<KainComboFxPreview>();
                preview.attackPlaying=true; preview.selectedHit=0;
                for(int hit=0;hit<3;hit++)
                {
                    preview.age=HitDuration(hit)-.01f; preview.queuedAttack=true;
                    preview.StepManual(null,.02f);
                    if(preview.selectedHit!=hit+1 || !preview.attackPlaying) throw new System.Exception("Buffered hit failed: "+hit);
                }
                preview.age=HitDuration(3)-.01f; preview.queuedAttack=true; preview.StepManual(null,.02f);
                if(preview.attackPlaying) throw new System.Exception("Fourth hit did not finish");
                for(int hit=0;hit<4;hit++)
                {
                    preview.attackPlaying=true; preview.selectedHit=hit; preview.age=HitDuration(hit)-.01f;
                    preview.StepManual(null,.02f);
                    if(preview.attackPlaying) throw new System.Exception("Unbuffered hit chained: "+hit);
                }
                preview.verticalSpeed=preview.jumpSpeed;
                for(int i=0;i<90;i++) preview.StepManual(null,1f/60);
                if(Mathf.Abs(testObject.transform.position.y-1.4f)>.001f) throw new System.Exception("Jump / platform landing failed");
                preview.dropTime=.25f;
                for(int i=0;i<90;i++) preview.StepManual(null,1f/60);
                if(testObject.transform.position.y!=0) throw new System.Exception("Platform drop failed");
            }
            finally { DestroyImmediate(testObject); }
        }
#endif
        void Render()
        {
            int active=selectedHit<0?ActiveHit(age):selectedHit;
            float local=HitAge(age,active,selectedHit);
            bool attacking=(!manualControl || attackPlaying) && local>=0 && local<HitDuration(active);
            fighter.enabled=showFighter;
            fighter.flipX=facing<0;
            string idleAnimation=manualControl && verticalSpeed!=0?(verticalSpeed>0?"Jump":"Fall"):manualControl && horizontalInput!=0 && !shielding?"Run":"Idle";
            int frameIndex=attacking?AttackFrame(active,local):warriorAnimation.FrameAt(idleAnimation,age,true);
            fighter.color=shielding?new Color(.5f,.8f,1):Color.white;
            fighter.sprite=frames[frameIndex];
            for(int i=0;i<slashes.Length;i++)
            {
                int effect=i<2?0:i-1;
                float start=effect==0?.24f:effect==1?.06f:.10f;
                float end=effect==0?.38f:effect==1?.29f:.34f;
                var slash=slashes[i];
                slash.enabled=attacking && i==active && local>=start && local<end;
                if(!slash.enabled) continue;
                float progress=Mathf.InverseLerp(start,end,local);
                var grip=frameIndex==14?new Vector2(-.14f,1.67f):frameIndex==15?new Vector2(.56f,1.11f):new Vector2(.28f,.54f);
                // Each sprite is attached at the sword grip; rotation follows the current sword pose.
                float angle=effect==0?(frameIndex==15?0:-35):effect==1?(frameIndex==15?-15:15):(frameIndex==15?15:0);
                if(effect==2) grip+=new Vector2(.8f,.55f);
                slash.transform.localPosition=new Vector3(facing*grip.x,grip.y,0);
                slash.transform.localRotation=Quaternion.Euler(0,0,angle*facing);
                var bounds=slash.sprite.bounds.size;
                float width=effect==2?3.3f:4.6f;
                float height=effect==0?3.5f:4.2f;
                slash.transform.localScale=new Vector3(facing*width/bounds.x,height/bounds.y,1);
                slash.color=new Color(1,1,1,1-Mathf.InverseLerp(.65f,1,progress));
            }
        }

        void OnGUI()
        {
            GUI.Box(new Rect(16,16,570,295),"KAIN / COMBO FX LAB");
            GUI.Label(new Rect(30,45,540,24),manualControl?"A/D: move  W: jump  S: drop   J x4: combo   H: guard":"J: full combo    1 / 2 / 3 / 4: single hit    Space: pause");
            if(GUI.Button(new Rect(30,250,180,28),manualControl?"Manual control: ON":"Switch to manual"))
            {
                manualControl=true; autoLoop=false; paused=false; attackPlaying=false;
                queuedAttack=false; shielding=false; age=LoopDuration;
            }
            GUI.Label(new Rect(225,250,340,24),"Double-tap A/D: dash | Space: pause");
            GUI.Label(new Rect(30,280,540,24),"K smash / I ultimate: not included in this combo test");
            if(GUI.Button(new Rect(30,75,115,28),"Replay combo")) Replay(-1);
            if(GUI.Button(new Rect(155,75,115,28),paused?"Resume":"Pause")) paused=!paused;
            if(GUI.Button(new Rect(280,75,125,28),"Flip direction")) facing=-facing;
            GUI.enabled=!manualControl;
            autoLoop=GUI.Toggle(new Rect(30,115,170,24),autoLoop,"Auto loop");
            GUI.enabled=true;
            showFighter=GUI.Toggle(new Rect(210,115,180,24),showFighter,"Show Kain");
            GUI.Label(new Rect(30,146,130,24),$"Speed: {playbackSpeed:0.00}x");
            playbackSpeed=GUI.HorizontalSlider(new Rect(170,155,230,20),playbackSpeed,.1f,1);
            GUI.Label(new Rect(30,178,370,24),"Scrub timeline (pauses playback)");
            float scrub=GUI.HorizontalSlider(new Rect(30,214,370,20),Mathf.Min(age,LoopDuration),0,LoopDuration);
            if(Mathf.Abs(scrub-Mathf.Min(age,LoopDuration))>.001f) {manualControl=false; selectedHit=-1; age=scrub; paused=true; Render();}
        }
        void OnDestroy()
        {
            if(frames!=null) foreach(var frame in frames) if(frame!=null) Destroy(frame);
        }
    }
}
