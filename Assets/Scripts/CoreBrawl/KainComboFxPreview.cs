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
        [SerializeField] Texture2D doubleJumpAtlas;
        [Header("Playback")]
        [SerializeField] bool autoLoop = false;
        [SerializeField, Range(.1f, 1f)] float playbackSpeed = 1;
        [SerializeField] bool showFighter = true;
        [Header("Interactive preview")]
        [SerializeField] bool manualControl = true;
        [SerializeField] float moveSpeed = 4;
        [SerializeField] float jumpSpeed = 9;
        Sprite[] frames;
        Sprite[] doubleJumpFrames;
        float rollAge = -1;
        const float RollDuration = .18f;
        public static int DoubleJumpFrame(float time) => time<0 || time>=RollDuration ? -1 : Mathf.Min(5,(int)(time/RollDuration*6));
        bool attackPlaying, shielding, upSmashUsed, upSmashLaunched;
        bool airJumpUsed, downSmashAirborne;
        bool downSmashReleased;
        const float WaveLifetime = .55f;
        sealed class SwordWaves
        {
            public Vector3 origin;
            public float age;
            public SpriteRenderer left, right;
        }
        readonly System.Collections.Generic.List<SwordWaves> swordWaves = new();
        SwordWaves previewWaves;
        public static float WaveDistance(float time) => .7f+12*Mathf.Clamp(time,0,WaveLifetime);
        SwordWaves CreateSwordWaves(Vector3 origin)
        {
            var waves=new SwordWaves { origin=origin };
            // Reuse the thick crescent art; its cutting edge faces left in the source.
            if(slashes!=null && slashes.Length>4)
            {
                foreach(int direction in new[]{-1,1})
                {
                    var renderer=new GameObject(direction<0?"VFX_SwordWaveLeft":"VFX_SwordWaveRight").AddComponent<SpriteRenderer>();
                    renderer.transform.SetParent(transform,false);
                    renderer.sprite=slashes[4].sprite; renderer.sharedMaterial=slashes[4].sharedMaterial;
                    renderer.sortingOrder=9; renderer.enabled=false;
                    if(direction<0) waves.left=renderer; else waves.right=renderer;
                }
            }
            return waves;
        }
        void ReleaseDownSmash(Vector3 origin)
        {
            if(downSmashReleased) return;
            downSmashReleased=true;
            swordWaves.Add(CreateSwordWaves(origin));
        }
        void DrawSwordWaves(SwordWaves waves, bool visible)
        {
            foreach(int direction in new[]{-1,1})
            {
                var renderer=direction<0?waves.left:waves.right;
                if(renderer==null) continue;
                renderer.enabled=visible && waves.age>=0 && waves.age<WaveLifetime;
                if(!renderer.enabled) continue;
                renderer.transform.position=waves.origin+new Vector3(direction*WaveDistance(waves.age),1.15f,0);
                var size=renderer.sprite.bounds.size;
                renderer.transform.localScale=new Vector3(-direction*3.8f/size.x,3.1f/size.y,1);
                renderer.color=new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,WaveLifetime,waves.age)));
            }
        }
        Camera previewCamera;
        float cameraVelocity, cameraXVelocity;
        int queuedAttacks;
        float comboGraceRemaining;
        const float ComboGrace = .25f;
        float verticalSpeed, horizontalInput, dashRemaining, lastTapTime = -1, dropTime;
        int lastTapDirection;
        const float Gravity = 22;
        public static float SideSmashTravel(float from, float to)
            => 2.66f*(Mathf.SmoothStep(0,1,Mathf.InverseLerp(.07f,.33f,to))-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.07f,.33f,from)));
        public static int SmashAttack(bool up, bool down = false) => down ? 6 : up ? 5 : 4;
        public static bool CanChain(int hit, bool queued) => queued && hit < 3;
        public static bool IsDoubleTap(int direction, int previous, float interval)
            => direction != 0 && direction == previous && interval >= 0 && interval <= .25f;
        WarriorSprite warriorAnimation;
        float age;
        int selectedHit = -1;
        int facing = 1;
        bool paused;
        public static float HitStart(int hit) => hit == 0 ? 0 : hit == 1 ? .24f : hit == 2 ? .45f : .66f;
        public static float HitDuration(int hit) => hit == 6 ? .38f : hit == 4 ? .38f : hit == 5 ? .65f : hit == 0 ? .24f : hit == 1 ? .21f : hit == 2 ? .21f : .30f;
        public static int ActiveHit(float time) => time < .24f ? 0 : time < .45f ? 1 : time < .66f ? 2 : 3;
        public static int AttackFrame(int hit, float time)
        {
            if(hit == 6) return time < .09f ? 14 : time < .28f ? 16 : 17;
            if(hit == 4) return time < .03f ? 13 : time < .07f ? 14 : time < .16f ? 15 : time < .33f ? 16 : 17;
            if(hit == 5) return time < .12f ? 16 : time < .21f ? 15 : time < .46f ? 14 : 5;
            time/=1.2f;
            // Reuse the sword poses without returning to idle between combo hits.
            if(hit == 0) return time < .02f ? 12 : time < .04f ? 13 : time < .07f ? 14 : time < .13f ? 15 : 16;
            if(hit == 1) return time < .015f ? 16 : time < .04f ? 14 : time < .10f ? 15 : 16;
            if(hit == 2) return time < .02f ? 16 : time < .09f ? 15 : 14;
            return time < .03f ? 14 : time < .10f ? 15 : time < .21f ? 16 : 17;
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
            previewCamera=FindFirstObjectByType<Camera>();
            if(doubleJumpAtlas!=null)
            {
                doubleJumpFrames=new Sprite[6];
                for(int i=0;i<6;i++)
                    doubleJumpFrames[i]=Sprite.Create(doubleJumpAtlas,new Rect(i%3*320,(1-i/3)*320,320,320),new Vector2(.5f,.1f),320f/3);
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
                if(keys.digit5Key.wasPressedThisFrame) Replay(4);
                if(keys.digit6Key.wasPressedThisFrame) Replay(5);
                if(keys.digit7Key.wasPressedThisFrame) Replay(6);
                if(keys.spaceKey.wasPressedThisFrame) paused=!paused;
            }
            if(!paused) age+=Time.deltaTime*playbackSpeed;
            if(autoLoop && age>=LoopDuration) age=Mathf.Repeat(age,LoopDuration);
            Render();
        }
        void Replay(int hit) { manualControl=false; selectedHit=hit; age=0; paused=false; comboGraceRemaining=0; rollAge=-1; downSmashAirborne=false; }
        void QueueAttack(int attack = 0)
        {
            if(!attackPlaying && attack==5 && upSmashUsed) return;
            if(!attackPlaying && attack==5) { upSmashUsed=true; upSmashLaunched=false; }
            if(!attackPlaying)
            {
                selectedHit=attack==0 && comboGraceRemaining>0 && selectedHit>=0 && selectedHit<3?selectedHit+1:attack;
                attackPlaying=true; age=0; dashRemaining=0; queuedAttacks=0; comboGraceRemaining=0;
                rollAge=-1;
                downSmashAirborne=attack==6 && !IsGrounded();
                downSmashReleased=false;
                if(attack==6) dropTime=0;
            }
            else if(selectedHit<4) queuedAttacks=Mathf.Min(queuedAttacks+1,3-selectedHit);
        }
        bool IsGrounded()
        {
            var position=transform.position;
            return verticalSpeed==0 && (position.y<=0 ||
                (dropTime<=0 && Mathf.Abs(position.x)<=2 && Mathf.Abs(position.y-1.4f)<.001f));
        }
        void Jump()
        {
            if(attackPlaying && selectedHit==6) return;
            if(!IsGrounded())
            {
                if(airJumpUsed) return;
                airJumpUsed=true;
                rollAge=attackPlaying?-1:0;
            }
            verticalSpeed=jumpSpeed;
        }
        void StepManual(Keyboard keys,float dt)
        {
            for(int i=swordWaves.Count-1;i>=0;i--)
            {
                var waves=swordWaves[i]; waves.age+=dt;
                if(waves.age<WaveLifetime) continue;
                if(waves.left!=null) Destroy(waves.left.gameObject);
                if(waves.right!=null) Destroy(waves.right.gameObject);
                swordWaves.RemoveAt(i);
            }
            if(rollAge>=0) { rollAge+=dt; if(rollAge>=RollDuration) rollAge=-1; }
            comboGraceRemaining=Mathf.Max(0,comboGraceRemaining-dt);
            bool grounded=IsGrounded();
            shielding=keys!=null && keys.hKey.isPressed && grounded && !attackPlaying;
            horizontalInput=keys==null?0:(keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0);
            int tap=keys==null?0:keys.dKey.wasPressedThisFrame?1:keys.aKey.wasPressedThisFrame?-1:0;
            if(tap!=0)
            {
                if(!attackPlaying && !shielding && IsDoubleTap(tap,lastTapDirection,Time.time-lastTapTime)) dashRemaining=.16f;
                lastTapDirection=tap; lastTapTime=Time.time;
            }
            if(!attackPlaying && !shielding && horizontalInput!=0) facing=(int)horizontalInput;
            if(keys!=null && keys.wKey.wasPressedThisFrame && !keys.kKey.wasPressedThisFrame && !shielding) Jump();
            if(keys!=null && keys.sKey.isPressed && !keys.kKey.wasPressedThisFrame && !(attackPlaying && selectedHit==6) && grounded && transform.position.y>0) dropTime=.25f;
            if(keys!=null && keys.jKey.wasPressedThisFrame && !shielding)
            {
                QueueAttack();
            }
            if(keys!=null && keys.kKey.wasPressedThisFrame && !shielding && !attackPlaying)
                QueueAttack(SmashAttack(keys.wKey.isPressed,keys.sKey.isPressed));
            float smashTravel=attackPlaying && selectedHit==4?SideSmashTravel(age,age+dt)*facing:0;
            if(attackPlaying)
            {
                age+=dt;
                if(selectedHit==6 && !downSmashAirborne && age>=.09f) ReleaseDownSmash(transform.position);
                if(selectedHit==5 && !upSmashLaunched && age>=.12f)
                {
                    verticalSpeed=12; upSmashLaunched=true;
                }
                if(selectedHit==6 && downSmashAirborne && age>=.09f)
                {
                    age=.09f; verticalSpeed=Mathf.Min(verticalSpeed,-18);
                }
                while(attackPlaying && age>=HitDuration(selectedHit))
                {
                    if(CanChain(selectedHit,queuedAttacks>0)) { age-=HitDuration(selectedHit); selectedHit++; queuedAttacks--; }
                    else
                    {
                        // Keep combo input forgiving without extending movement lock or recovery.
                        comboGraceRemaining=selectedHit<3?Mathf.Max(0,ComboGrace-(age-HitDuration(selectedHit))):0;
                        attackPlaying=false; age=LoopDuration; queuedAttacks=0;
                    }
                }
            }
            else age+=dt;
            var position=transform.position;
            float previousY=position.y;
            float speed=attackPlaying && selectedHit==5 && upSmashLaunched?horizontalInput*moveSpeed*.35f:shielding || attackPlaying?0:dashRemaining>0?facing*moveSpeed*2.5f:horizontalInput*moveSpeed;
            position.x=Mathf.Clamp(position.x+speed*dt+smashTravel,-4,4);
            verticalSpeed-=Gravity*dt;
            position.y+=verticalSpeed*dt;
            float floor=dropTime<=0 && Mathf.Abs(position.x)<=2 && previousY>=1.4f && verticalSpeed<=0?1.4f:0;
            if(position.y<=floor) { if(attackPlaying && selectedHit==6 && downSmashAirborne) { downSmashAirborne=false; age=.09f; ReleaseDownSmash(new Vector3(position.x,floor,position.z)); } position.y=floor; verticalSpeed=0; airJumpUsed=false; rollAge=-1; if(!(attackPlaying && selectedHit==5)) upSmashUsed=false; }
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
                    preview.age=HitDuration(hit)-.01f; preview.queuedAttacks=1;
                    preview.StepManual(null,.02f);
                    if(preview.selectedHit!=hit+1 || !preview.attackPlaying) throw new System.Exception("Buffered hit failed: "+hit);
                }
                preview.age=HitDuration(3)-.01f; preview.queuedAttacks=1; preview.StepManual(null,.02f);
                if(preview.attackPlaying) throw new System.Exception("Fourth hit did not finish");
                for(int hit=0;hit<4;hit++)
                {
                    preview.attackPlaying=true; preview.selectedHit=hit; preview.age=HitDuration(hit)-.01f;
                    preview.StepManual(null,.02f);
                    if(preview.attackPlaying) throw new System.Exception("Unbuffered hit chained: "+hit);
                }
                preview.QueueAttack();
                for(int press=0;press<8;press++) preview.QueueAttack();
                if(preview.queuedAttacks!=3) throw new System.Exception("Rapid input was lost or overflowed");
                preview.StepManual(null,HitStart(3)+.01f);
                if(preview.selectedHit!=3 || !preview.attackPlaying || preview.queuedAttacks!=0) throw new System.Exception("Rapid four-hit chain failed");
                preview.StepManual(null,.5f);
                if(preview.attackPlaying) throw new System.Exception("Queued input repeated combo");
                foreach(float interval in new[]{.27f,.30f,.38f})
                {
                    preview.QueueAttack();
                    for(int hit=0;hit<3;hit++)
                    {
                        for(int frame=0;frame<20;frame++) preview.StepManual(null,interval/20);
                        if(preview.attackPlaying) throw new System.Exception("Combo grace extended recovery");
                        preview.QueueAttack();
                        if(preview.selectedHit!=hit+1) throw new System.Exception("Spaced combo input restarted: "+interval);
                    }
                    preview.StepManual(null,.6f);
                }
                preview.QueueAttack(); preview.StepManual(null,.6f); preview.QueueAttack();
                if(preview.selectedHit!=0) throw new System.Exception("Expired combo did not reset");
                preview.StepManual(null,.6f);
                if(SmashAttack(true)!=5 || SmashAttack(false)!=4 || SmashAttack(false,true)!=6 || SmashAttack(true,true)!=6)
                    throw new System.Exception("Directional attack priority failed");
                foreach(int skill in new[]{4,5,6})
                {
                    if(skill==6) { preview.transform.position=Vector3.zero; preview.verticalSpeed=0; }
                    preview.QueueAttack(skill); preview.QueueAttack();
                    if(preview.selectedHit!=skill || preview.queuedAttacks!=0) throw new System.Exception("Directional attack incorrectly chained");
                    preview.StepManual(null,HitDuration(skill)+.01f);
                    if(preview.attackPlaying) throw new System.Exception("Directional attack did not finish");
                }
                if(SideSmashTravel(0,.06f)!=0 || SideSmashTravel(.34f,.7f)!=0 ||
                   Mathf.Abs(SideSmashTravel(0,.7f)-2.66f)>.001f)
                    throw new System.Exception("Side smash movement window failed");
                foreach(float x in new[]{0f,3f})
                {
                    preview.swordWaves.Clear();
                    preview.transform.position=new Vector3(x,5,0); preview.verticalSpeed=0;
                    preview.dropTime=.2f; preview.QueueAttack(6); preview.StepManual(null,.1f);
                    if(!preview.downSmashAirborne || preview.verticalSpeed>=-18 || preview.dropTime!=0)
                        throw new System.Exception("Down smash did not dive / clear drop-through");
                    if(preview.swordWaves.Count!=0) throw new System.Exception("Sword waves released before landing");
                    preview.Jump();
                    if(preview.verticalSpeed>=0) throw new System.Exception("Jump cancelled down smash");
                    int steps=0;
                    while(preview.downSmashAirborne && steps++<120) preview.StepManual(null,1f/60);
                    float expectedFloor=x==0?1.4f:0;
                    if(preview.downSmashAirborne || !preview.attackPlaying || Mathf.Abs(preview.transform.position.y-expectedFloor)>.001f || Mathf.Abs(preview.age-.09f)>.001f)
                        throw new System.Exception("Down smash landing / impact timing failed");
                    if(preview.swordWaves.Count!=1 || preview.swordWaves[0].origin.y!=expectedFloor)
                        throw new System.Exception("Landing sword waves missing or at wrong height");
                    preview.StepManual(null,.4f);
                    if(preview.attackPlaying) throw new System.Exception("Down smash recovery did not finish");
                }
                float edgeTravel=SideSmashTravel(.07f,.09f);
                if(edgeTravel>=SideSmashTravel(.19f,.21f) || Mathf.Abs(edgeTravel-SideSmashTravel(.31f,.33f))>.001f)
                    throw new System.Exception("Side smash easing failed");
                foreach(int direction in new[]{-1,1})
                {
                    preview.transform.position=Vector3.zero; preview.verticalSpeed=0; preview.facing=direction;
                    preview.QueueAttack(4);
                    for(int step=0;step<45;step++) preview.StepManual(null,1f/60);
                    if(Mathf.Abs(preview.transform.position.x-direction*2.66f)>.01f || preview.attackPlaying)
                        throw new System.Exception("Side smash dash direction / distance failed");
                }
                preview.transform.position=new Vector3(0,2,0); preview.upSmashUsed=false;
                preview.QueueAttack(5); preview.StepManual(null,.13f);
                if(preview.verticalSpeed<=0 || preview.transform.position.y<=2) throw new System.Exception("Up smash did not rise");
                preview.attackPlaying=false; preview.QueueAttack(5);
                if(preview.attackPlaying) throw new System.Exception("Air recovery reused without landing");
                for(int i=0;i<180;i++) preview.StepManual(null,1f/60);
                if(preview.upSmashUsed) throw new System.Exception("Landing did not reset recovery");
                preview.transform.position=Vector3.zero; preview.verticalSpeed=0;
                preview.Jump();
                if(preview.airJumpUsed || preview.verticalSpeed!=preview.jumpSpeed) throw new System.Exception("Ground jump failed");
                preview.StepManual(null,.2f); preview.Jump();
                if(!preview.airJumpUsed || preview.verticalSpeed!=preview.jumpSpeed) throw new System.Exception("Second jump failed");
                if(DoubleJumpFrame(preview.rollAge)!=0) throw new System.Exception("Double jump roll did not start");
                preview.StepManual(null,.1f);
                if(DoubleJumpFrame(preview.rollAge)!=3 || DoubleJumpFrame(RollDuration-.001f)!=5) throw new System.Exception("Double jump roll did not advance");
                float beforeThirdJump=preview.verticalSpeed; preview.Jump();
                if(preview.verticalSpeed!=beforeThirdJump) throw new System.Exception("Third jump allowed");
                preview.verticalSpeed=0; preview.Jump();
                if(preview.verticalSpeed!=0) throw new System.Exception("Apex incorrectly reset jump");
                for(int i=0;i<90;i++) preview.StepManual(null,1f/60);
                if(Mathf.Abs(testObject.transform.position.y-1.4f)>.001f || preview.airJumpUsed) throw new System.Exception("Jump / platform landing reset failed");
                preview.dropTime=.25f;
                for(int i=0;i<90;i++) preview.StepManual(null,1f/60);
                if(testObject.transform.position.y!=0 || preview.airJumpUsed) throw new System.Exception("Platform drop / ground reset failed");
                if(preview.rollAge!=-1 || DoubleJumpFrame(RollDuration)!=-1) throw new System.Exception("Roll did not end");
                preview.Jump(); preview.StepManual(null,.15f); preview.Jump(); preview.QueueAttack();
                if(preview.rollAge!=-1 || !preview.attackPlaying) throw new System.Exception("Attack did not interrupt roll");
                preview.attackPlaying=false; preview.rollAge=.1f;
                preview.transform.position=new Vector3(3,.01f,0); preview.verticalSpeed=-1;
                preview.StepManual(null,.05f);
                if(preview.rollAge!=-1) throw new System.Exception("Landing did not interrupt roll");
                preview.swordWaves.Clear(); preview.QueueAttack(6);
                preview.StepManual(null,.08f);
                if(preview.swordWaves.Count!=0) throw new System.Exception("Ground waves released during startup");
                preview.StepManual(null,.02f);
                if(preview.swordWaves.Count!=1) throw new System.Exception("Ground impact did not release waves");
                var waveOrigin=preview.swordWaves[0].origin;
                preview.transform.position+=Vector3.right;
                preview.StepManual(null,.1f);
                if(preview.swordWaves.Count!=1 || preview.swordWaves[0].origin!=waveOrigin || Mathf.Abs(WaveDistance(.1f)-1.9f)>.001f)
                    throw new System.Exception("Sword waves repeated or followed character");
                preview.StepManual(null,.6f);
                if(preview.swordWaves.Count!=0) throw new System.Exception("Sword waves did not expire");
            }
            finally { DestroyImmediate(testObject); }
        }
#endif
        void LateUpdate()
        {
            if(previewCamera==null || paused) return;
            var position=previewCamera.transform.position;
            position.x=Mathf.SmoothDamp(position.x,transform.position.x+facing*.5f,ref cameraXVelocity,.12f);
            position.y=Mathf.SmoothDamp(position.y,Mathf.Max(2,transform.position.y+1),ref cameraVelocity,.15f);
            previewCamera.transform.position=position;
        }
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
            int rollFrame=DoubleJumpFrame(rollAge);
            if(manualControl && !attacking && rollFrame>=0 && doubleJumpFrames!=null)
                fighter.sprite=doubleJumpFrames[rollFrame];
            for(int i=0;i<slashes.Length;i++)
            {
                int effect=i<2?0:i-1;
                float start=i==6?.09f:i==4?.07f:i==5?.12f:i==0?.07f:i==1?.04f:i==2?.02f:.03f;
                float end=i==6?.29f:i==4?.33f:i==5?.46f:i==0?.20f:i==1?.17f:i==2?.17f:.21f;
                if(i<4) { start*=1.2f; end*=1.2f; }
                var slash=slashes[i];
                slash.enabled=attacking && i==active && local>=start && local<end && !(i==6 && downSmashAirborne);
                if(!slash.enabled) continue;
                float progress=Mathf.InverseLerp(start,end,local);
                // A slash is an instantaneous sword trail, not a projectile drifting between poses.
                var grip=frameIndex==14?new Vector2(-.14f,1.67f):frameIndex==15?new Vector2(.56f,1.11f):new Vector2(.28f,.54f);
                float angle=i==0?(frameIndex==15?0:-35):i==1?(frameIndex==15?20:0):i==2?(frameIndex==15?-15:15):(frameIndex==15?15:0);
                if(i==3) { grip.x+=.55f; grip.y+=.35f; }
                if(i==4) { grip=new Vector2(.35f,1.3f); angle=0; }
                if(i==5) { grip=new Vector2(.65f,2.05f); angle=0; }
                if(i==6) { grip=new Vector2(0,1.55f); angle=0; }
                slash.transform.localPosition=new Vector3(facing*grip.x,grip.y,0);
                slash.transform.localRotation=Quaternion.Euler(0,0,angle*facing);
                var bounds=slash.sprite.bounds.size;
                float width=i==6?13f:i==4?8.5f:i==5?4.2f:effect==2?5.2f:4.6f;
                float height=i==6?3.8f:i==4?3.8f:i==5?4.8f:effect==0?3.5f:4.2f;
                slash.transform.localScale=new Vector3((i==4?-facing:facing)*width/bounds.x,height/bounds.y,1);
                float opacity=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,progress));
                if(i==4) opacity*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.10f,progress));
                slash.color=new Color(1,1,1,opacity);
            }
            foreach(var waves in swordWaves) DrawSwordWaves(waves,manualControl);
            if(!manualControl && selectedHit==6)
            {
                previewWaves ??= CreateSwordWaves(transform.position);
                previewWaves.origin=transform.position; previewWaves.age=age-.09f;
                DrawSwordWaves(previewWaves,true);
            }
            else if(previewWaves!=null) DrawSwordWaves(previewWaves,false);
        }

        void OnGUI()
        {
            GUI.Box(new Rect(16,16,620,360),"KAIN / COMBO FX LAB");
            GUI.Label(new Rect(30,45,540,24),manualControl?"A/D: move  W: double jump  S: drop   J x4: combo   H: guard":"J: full combo    1 / 2 / 3 / 4: single hit    Space: pause");
            if(GUI.Button(new Rect(30,250,180,28),manualControl?"Manual control: ON":"Switch to manual"))
            {
                manualControl=true; autoLoop=false; paused=false; attackPlaying=false;
                queuedAttacks=0; comboGraceRemaining=0; shielding=false; age=LoopDuration; rollAge=-1;
            }
            GUI.Label(new Rect(225,250,340,24),"Double-tap A/D: dash | Space: pause");
            GUI.Label(new Rect(30,280,540,24),"K or A/D+K: side smash   W+K: rising recovery   S+K: down smash");
            GUI.Label(new Rect(30,306,570,24),"Up smash: once per airtime; landing resets it. J: basic combo.");
            if(GUI.Button(new Rect(30,332,160,24),"Side smash FX [5]")) Replay(4);
            if(GUI.Button(new Rect(200,332,160,24),"Up smash FX [6]")) Replay(5);
            if(GUI.Button(new Rect(370,332,160,24),"Down smash FX [7]")) Replay(6);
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
            if(Mathf.Abs(scrub-Mathf.Min(age,LoopDuration))>.001f) {manualControl=false; if(selectedHit<4) selectedHit=-1; age=scrub; paused=true; Render();}
        }
        void OnDestroy()
        {
            if(frames!=null) foreach(var frame in frames) if(frame!=null) Destroy(frame);
            if(doubleJumpFrames!=null) foreach(var frame in doubleJumpFrames) if(frame!=null) Destroy(frame);
        }
    }
}
