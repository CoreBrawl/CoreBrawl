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
        public static float HitStart(int hit) => hit == 0 ? 0 : hit == 1 ? .38f : .68f;
        public static float HitDuration(int hit) => hit == 0 ? .38f : hit == 1 ? .30f : .52f;
        public static int ActiveHit(float time) => time < .38f ? 0 : time < .68f ? 1 : 2;
        public static int AttackFrame(int hit, float time)
        {
            // Reuse the sword poses without returning to idle between combo hits.
            if(hit == 0) return time < .06f ? 12 : time < .15f ? 13 : time < .24f ? 14 : time < .30f ? 15 : 16;
            if(hit == 1) return time < .06f ? 16 : time < .17f ? 15 : 14;
            return time < .10f ? 14 : time < .19f ? 15 : time < .34f ? 16 : 17;
        }
        public const float LoopDuration = 2.4f;

        public static float HitAge(float time, int hit, int selected)
            => selected < 0 ? time - HitStart(hit) : hit == selected ? time : -1;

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
            int active=selectedHit<0?ActiveHit(age):selectedHit;
            float local=HitAge(age,active,selectedHit);
            bool attacking=local>=0 && local<HitDuration(active);
            fighter.enabled=showFighter;
            fighter.flipX=facing<0;
            int frameIndex=attacking?AttackFrame(active,local):animation.FrameAt("Idle",age,true);
            fighter.sprite=frames[frameIndex];
            for(int i=0;i<slashes.Length;i++)
            {
                float start=i==0?.24f:i==1?.06f:.10f;
                float end=i==0?.38f:i==1?.29f:.34f;
                var slash=slashes[i];
                slash.enabled=attacking && i==active && local>=start && local<end;
                if(!slash.enabled) continue;
                float progress=Mathf.InverseLerp(start,end,local);
                var grip=frameIndex==14?new Vector2(-.14f,1.67f):frameIndex==15?new Vector2(.56f,1.11f):new Vector2(.28f,.54f);
                // Each sprite is attached at the sword grip; rotation follows the current sword pose.
                float angle=i==0?(frameIndex==15?0:-35):i==1?(frameIndex==15?-15:15):(frameIndex==15?15:0);
                slash.transform.localPosition=new Vector3(facing*grip.x,grip.y,0);
                slash.transform.localRotation=Quaternion.Euler(0,0,angle*facing);
                var bounds=slash.sprite.bounds.size;
                float width=i==2?5.2f:4.6f;
                float height=i==0?3.5f:4.2f;
                slash.transform.localScale=new Vector3(facing*width/bounds.x,height/bounds.y,1);
                slash.color=new Color(1,1,1,1-Mathf.InverseLerp(.65f,1,progress));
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
