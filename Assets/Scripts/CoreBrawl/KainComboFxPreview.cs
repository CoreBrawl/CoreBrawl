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
        [SerializeField] bool autoLoop = true;
        [SerializeField, Range(.1f, 1f)] float playbackSpeed = 1;
        [SerializeField] bool showFighter = true;
        Sprite[] frames;
        WarriorSprite animation;
        float age;
        int selectedHit = -1;
        int facing = 1;
        bool paused;
        public const float HitSpacing = .48f;
        public const float LoopDuration = 2.4f;

        public static float HitAge(float time, int hit, int selected)
            => selected < 0 ? time - hit * HitSpacing : hit == selected ? time : -1;

        void Awake()
        {
            animation = new WarriorSprite();
            var data = JsonUtility.FromJson<WarriorSprite.Sheet>(fighterData.text);
            frames = new Sprite[data.frames.Length];
            for(int i=0;i<frames.Length;i++)
            {
                var r=data.frames[i].frame;
                frames[i]=Sprite.Create(fighterAtlas,new Rect(r.x,fighterAtlas.height-r.y-r.h,r.w,r.h),new Vector2(.5f,.1f),r.h/3f);
            }
            Render();
        }
        void Update()
        {
            var keys=Keyboard.current;
            if(keys!=null)
            {
                if(keys.jKey.wasPressedThisFrame) Replay(-1);
                if(keys.digit1Key.wasPressedThisFrame) Replay(0);
                if(keys.digit2Key.wasPressedThisFrame) Replay(1);
                if(keys.digit3Key.wasPressedThisFrame) Replay(2);
                if(keys.spaceKey.wasPressedThisFrame) paused=!paused;
            }
            if(!paused) age+=Time.deltaTime*playbackSpeed;
            if(autoLoop && age>=LoopDuration) age=Mathf.Repeat(age,LoopDuration);
            Render();
        }
        void Replay(int hit) { selectedHit=hit; age=0; paused=false; }
        void Render()
        {
            int active=selectedHit<0?Mathf.Clamp((int)(age/HitSpacing),0,2):selectedHit;
            float local=HitAge(age,active,selectedHit);
            bool attacking=local>=0 && local<HitSpacing;
            fighter.enabled=showFighter;
            fighter.flipX=facing<0;
            float frameTime=local*.5f/HitSpacing;
            int frameIndex=animation.FrameAt(attacking?"Slash":"Idle",attacking?frameTime:age,!attacking);
            fighter.sprite=frames[frameIndex];
            for(int i=0;i<slashes.Length;i++)
            {
                // The atlas holds wind-up through frame 14, contact at 15 and follow-through at 16.
                // Anchor to those painted sword grips; never slide an independent effect across the actor.
                bool visible=attacking && i==active && (frameIndex==15 || frameIndex==16);
                var slash=slashes[i]; slash.enabled=visible;
                if(!visible) continue;
                bool contact=frameIndex==15;
                float size=i==2?1.12f:1;
                var grip=contact?new Vector2(.56f,1.11f):new Vector2(.28f,.54f);
                slash.transform.localPosition=new Vector3(facing*grip.x,grip.y,0);
                slash.transform.localRotation=Quaternion.Euler(0,0,(contact?0:-35)*facing);
                var bounds=slash.sprite.bounds.size;
                slash.transform.localScale=new Vector3(facing*1.95f*size/bounds.x,2.15f*size/bounds.y,1);
                float fade=contact?1:1-Mathf.Clamp01((frameTime-.29f)/.08f);
                slash.color=new Color(1,1,1,fade);
            }
        }
        void OnGUI()
        {
            GUI.Box(new Rect(16,16,410,235),"KAIN / COMBO FX LAB");
            GUI.Label(new Rect(30,45,380,24),"J: full combo    1 / 2 / 3: single hit    Space: pause");
            if(GUI.Button(new Rect(30,75,115,28),"Replay combo")) Replay(-1);
            if(GUI.Button(new Rect(155,75,115,28),paused?"Resume":"Pause")) paused=!paused;
            if(GUI.Button(new Rect(280,75,125,28),"Flip direction")) facing=-facing;
            autoLoop=GUI.Toggle(new Rect(30,115,170,24),autoLoop,"Auto loop");
            showFighter=GUI.Toggle(new Rect(210,115,180,24),showFighter,"Show Kain");
            GUI.Label(new Rect(30,146,130,24),$"Speed: {playbackSpeed:0.00}x");
            playbackSpeed=GUI.HorizontalSlider(new Rect(170,155,230,20),playbackSpeed,.1f,1);
            GUI.Label(new Rect(30,178,370,24),"Scrub timeline (pauses playback)");
            float scrub=GUI.HorizontalSlider(new Rect(30,214,370,20),Mathf.Min(age,LoopDuration),0,LoopDuration);
            if(Mathf.Abs(scrub-Mathf.Min(age,LoopDuration))>.001f) {age=scrub; paused=true; Render();}
        }
        void OnDestroy()
        {
            if(frames!=null) foreach(var frame in frames) if(frame!=null) Destroy(frame);
        }
    }
}
