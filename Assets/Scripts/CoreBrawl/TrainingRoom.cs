using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    // Local training reuses the deterministic combat simulation, without starting an NGO session.
    public sealed partial class TrainingRoom : MonoBehaviour
    {
        static readonly Color ink = new Color(.09f, .085f, .075f);
        static readonly Color paper = new Color(.94f, .88f, .75f);
        static readonly Color orange = new Color(1, .27f, .025f);
        static readonly Color subdued = new Color(.43f, .39f, .33f);
        public static TrainingRoom Instance { get; private set; }
        public ArenaSimulation Simulation { get; private set; }
        public bool InArena { get; private set; }
        public bool WarriorSelected { get; private set; }
        public bool BotEnabled { get; private set; }
        public string CurrentAnimation => InArena ? sprite.Animation(Simulation.state.players[0]) : "Idle";

        Canvas titleCanvas;
        TitleScreen titleScreen;
        bool canvasWasEnabled, titleWasEnabled, paused, showHitboxes;
        float oldFixedDelta, ultimateCooldown, lastDamage, comboAge, comboDamage, hitFlash;
        int comboHits, bufferedButtons, lastEvent;
        Texture2D background;
        WarriorSprite pixelSprite, inkSprite;
        WarriorSprite sprite => InkStyle ? inkSprite : pixelSprite;
        GUIStyle label;
        AudioSource audioSource;
        AudioClip impact;
        string lastAction = "READY";

        public static TrainingRoom Open(ModeSelectionScreen owner)
        {
            if (Instance != null) return Instance;
            var room = new GameObject("Controller_TrainingRoom").AddComponent<TrainingRoom>();
            room.titleCanvas = owner.GetComponentInParent<Canvas>().rootCanvas;
            room.titleScreen = room.titleCanvas.GetComponentInChildren<TitleScreen>(true);
            room.canvasWasEnabled = room.titleCanvas.enabled;
            room.titleWasEnabled = room.titleScreen != null && room.titleScreen.enabled;
            room.titleCanvas.enabled = false;
            return room;
        }

        void Awake()
        {
            Instance = this;
            pixelSprite = new WarriorSprite();
            inkSprite = new WarriorSprite("TrainingInk/Sprite_InkWarrior");
            inkBackground = Resources.Load<Texture2D>("TrainingInk/Arena_Background");
            inkStage = Resources.Load<Texture2D>("TrainingInk/Arena_Stage");
            background = Resources.Load<Texture2D>("Training/Texture_TrainingPaper");
            oldFixedDelta = Time.fixedDeltaTime;
            Time.fixedDeltaTime = 1f / 60;
            audioSource = gameObject.AddComponent<AudioSource>();
            impact = AudioClip.Create("SFX_WarriorImpact", 4410, 1, 44100, false);
            var samples = new float[4410];
            for (int i = 0; i < samples.Length; i++) { float t = i / 44100f; samples[i] = Mathf.Sin(t * (170 - t * 700) * Mathf.PI * 2) * Mathf.Exp(-t * 42) * .2f; }
            impact.SetData(samples, 0);
        }

        public void SelectWarrior() { WarriorSelected = true; }
        public void EnterRoom()
        {
            if (!WarriorSelected || !sprite.IsValid) return;
            InArena = true; paused = false; ResetTraining();
        }
        public void ResetTraining()
        {
            Simulation = new ArenaSimulation { training = true };
            Simulation.state.map = InkStyle ? InkArenaLayout.MapId : 0;
            Simulation.StartMatch();
            var state = Simulation.state;
            state.phase = 2; state.coreTimer = 99999; state.notice = "TRAINING";
            for (int i = 0; i < 2; i++)
            {
                var p = state.players[i];
                p.x = i == 0 ? -2 : 2; p.y = -1.35f; p.grounded = true; p.invincible = 0;
            }
            state.players[0].ultimate = true;
            ultimateCooldown = comboAge = comboDamage = lastDamage = hitFlash = 0;
            comboHits = lastEvent = bufferedButtons = 0; lastAction = "READY";
        }
        public void SetBot(bool enabled) { BotEnabled = enabled; ResetTraining(); }
        public void Refill()
        {
            if (!InArena) return;
            var p = Simulation.state.players[0];
            p.attackCD = p.specialCD = p.dashCD = 0; p.ultimate = true; ultimateCooldown = 0;
        }
        public void ReturnToSelection() { InArena = false; paused = false; bufferedButtons = 0; }
        public void Close() { if (Instance == this) Instance = null; Destroy(gameObject); }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null || !Application.isFocused) return;
            if (k.escapeKey.wasPressedThisFrame) { if (InArena) ReturnToSelection(); else Close(); return; }
            if (k.tabKey.wasPressedThisFrame) SelectStyle(!InkStyle);
            if (!InArena)
            {
                if (k.digit1Key.wasPressedThisFrame) SelectWarrior();
                if (k.enterKey.wasPressedThisFrame) EnterRoom();
                return;
            }
            if (k.pKey.wasPressedThisFrame) paused = !paused;
            if (k.rKey.wasPressedThisFrame) ResetTraining();
            if (k.tKey.wasPressedThisFrame) SetBot(!BotEnabled);
            if (k.uKey.wasPressedThisFrame) Refill();
            if (k.f2Key.wasPressedThisFrame) showHitboxes = !showHitboxes;
            if (paused) { bufferedButtons = 0; return; }
            // Keep short key presses between render and physics ticks.
            if (k.spaceKey.wasPressedThisFrame) bufferedButtons |= ArenaSimulation.Jump;
            if (k.jKey.wasPressedThisFrame) bufferedButtons |= ArenaSimulation.Attack;
            if (k.kKey.wasPressedThisFrame) bufferedButtons |= ArenaSimulation.Special;
            if (k.lKey.wasPressedThisFrame) bufferedButtons |= ArenaSimulation.Dash;
            if (k.iKey.wasPressedThisFrame) bufferedButtons |= ArenaSimulation.Ultimate;
        }

        void FixedUpdate()
        {
            if (!InArena || paused || !Application.isFocused) return;
            var k = Keyboard.current;
            if (k == null) return;
            float move = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
            int buttons = bufferedButtons;
            if (k.spaceKey.isPressed) buttons |= ArenaSimulation.Jump;
            if (k.jKey.isPressed) buttons |= ArenaSimulation.Attack;
            if (k.kKey.isPressed) buttons |= ArenaSimulation.Special;
            if (k.lKey.isPressed) buttons |= ArenaSimulation.Dash;
            if (k.iKey.isPressed) buttons |= ArenaSimulation.Ultimate;
            bufferedButtons = 0;
            Step(new Controls(move, buttons), Time.fixedDeltaTime);
        }

        public void Step(Controls input, float dt)
        {
            var p = Simulation.state.players[0];
            bool charged = p.ultimate;
            Simulation.Tick(dt, input, BotEnabled ? Simulation.Bot(1) : default);
            if (charged && !p.ultimate && p.action == ArenaSimulation.UltimateAction) ultimateCooldown = 8;
            if (!p.ultimate)
            {
                ultimateCooldown = Mathf.Max(0, ultimateCooldown - dt);
                if (ultimateCooldown <= 0) p.ultimate = true;
            }
            var target = Simulation.state.players[1];
            if (target.damage > lastDamage)
            {
                if (comboAge > 1.5f) { comboHits = 0; comboDamage = 0; }
                comboDamage += target.damage - lastDamage; comboHits++; comboAge = 0; hitFlash = .13f;
                audioSource.pitch = p.action == ArenaSimulation.UltimateAction ? .65f : .95f;
                audioSource.PlayOneShot(impact);
            }
            lastDamage = target.damage; comboAge += dt; hitFlash -= dt;
            if (p.action != 0) lastAction = p.action == 1 ? "IRON SLASH" : p.action == 2 ? "BREACH RUSH" : p.action == 3 ? "EVADE" : "CORE BREAKER";
            if (Simulation.state.eventId != lastEvent) lastEvent = Simulation.state.eventId;
            // The stationary target returns after knockback; no stock limit in the training simulation.
            if (!BotEnabled && target.stun <= 0 && target.grounded && Mathf.Abs(target.vx) < .1f && comboAge > 1.2f)
            { target.x = 2; target.y = -1.35f; target.face = -1; }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (titleCanvas != null) titleCanvas.enabled = canvasWasEnabled;
            Time.fixedDeltaTime = oldFixedDelta;
            if (impact != null) Destroy(impact);
        }

        void Box(float x, float y, float w, float h, Color color)
        { var old = GUI.color; GUI.color = color; GUI.DrawTexture(new Rect(x,y,w,h), Texture2D.whiteTexture); GUI.color = old; }
        void Text(string text, float x, float y, float w, int size, Color color, bool bold = false)
        {
            label.fontSize = size; label.normal.textColor = color; label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            GUI.Label(new Rect(x,y,w,140), text, label);
        }
        bool Button(string text, float x, float y, float w, float h, bool accent = false)
        {
            var r = new Rect(x,y,w,h); bool hover = r.Contains(Event.current.mousePosition);
            Box(x,y,w,h,accent || hover ? orange : ink);
            Text(text,x+14,y+(h-21)/2,w-20,16,paper,true);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }
        void OnGUI()
        {
            if (label == null) label = new GUIStyle(GUI.skin.label) { font = Resources.Load<Font>("Training/Font_Training"), wordWrap = true };
            var matrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.depth = -200;
            Box(0,0,Screen.width,Screen.height,ink);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,Vector3.one*scale);
            Box(0,0,1280,720,paper);
            if (background != null) GUI.DrawTexture(new Rect(0,0,1280,720),background,ScaleMode.StretchToFill);
            if (InArena) { if (InkStyle) DrawInkArena(); else DrawArena(); }
            else DrawSelection();
            GUI.matrix = matrix;
        }
        void DrawSelection()
        {
            Text("CORE BRAWL  /  SOLO LAB",46,32,800,16,orange,true);
            Text("CHOOSE YOUR WARRIOR",44,65,1100,49,ink,true);
            Text("전사를 선택하세요. TAB으로 A/B 비교 · 기존 A안 보존",48,136,710,17,subdued);
            DrawStyleButtons();
            Color cardText = InkStyle ? ink : paper;
            Box(48,181,420,427,InkStyle ? new Color(.85f,.77f,.62f) : ink); Box(48,181,420,5,orange);
            Text("01  /  THE VANGUARD",72,203,360,16,cardText,true);
            sprite.Draw(258,496,InkStyle ? 380 : 300,1,"Idle",Time.unscaledTime,Color.white);
            Text("WARRIOR",74,505,360,36,cardText,true);
            if (Button(WarriorSelected ? "선택됨  /  WARRIOR" : "전사 선택  /  [1]",72,558,372,38,WarriorSelected)) SelectWarrior();
            Text(InkStyle ? "B / 잉크 전사 · 철골 경기장" : "A / 픽셀 전사 · 오리지널",516,192,660,30,ink,true);
            Text("육중한 검으로 적을 밀어내는 근접 전사.\n공격 전 준비 동작과 타격 순간을 익혀보세요.",518,243,650,18,subdued);
            SkillRow("J", "IRON SLASH", "기본 베기 · 13 피해 · 준비 후 전방 타격",324);
            SkillRow("K", "BREACH RUSH", "돌진 베기 · 22 피해 · 재사용 3.5초",382);
            SkillRow("L", "EVADE", "회피 · 짧은 무적 · 재사용 1.2초",440);
            SkillRow("I", "CORE BREAKER", "검기 궁극기 · 42 피해 · 훈련장 충전 8초",498);
            Text("A / D 이동    SPACE 이단 점프    ESC 돌아가기",520,565,660,15,subdued);
            if (Button("← 모드 선택",48,641,210,46)) Close();
            GUI.enabled = WarriorSelected && sprite.IsValid;
            if (Button("트레이닝 시작  /  ENTER  →",820,633,412,54,true)) EnterRoom();
            GUI.enabled = true;
            if (!sprite.IsValid) Text("전사 애니메이션을 불러오지 못했습니다.",500,625,600,20,orange,true);
        }
        void SkillRow(string key, string title, string detail, float y)
        {
            Box(520,y,38,38,ink); Text(key,531,y+5,30,22,paper,true);
            Text(title,576,y-3,600,18,ink,true); Text(detail,576,y+23,630,15,subdued);
        }
        Vector2 World(float x, float y) => InkStyle ? InkArenaLayout.World(x,y) : new Vector2(640+x*52,406-y*52);
        void DrawArena()
        {
            var state = Simulation.state; var me = state.players[0]; var target = state.players[1];
            Box(0,0,1280,151,ink);
            Text("TRAINING ROOM",32,18,560,30,paper,true);
            if (Button("TAB  B안 비교",570,27,230,36)) SelectStyle(true);
            Text("WARRIOR  /  "+CurrentAnimation.ToUpperInvariant(),34,62,520,15,orange,true);
            Text("A D 이동   SPACE 점프   J 베기   K 돌진   L 회피   I 궁극기",34,99,870,16,paper);
            Text(BotEnabled ? "COM / ACTIVE" : "TARGET / DUMMY",900,22,340,18,orange,true);
            Text(target.damage.ToString("0")+"%",900,46,260,48,paper,true);
            Text("받은 피해  "+me.damage.ToString("0")+"%",1110,107,150,15,paper);
            // Faint measurements and dark platforms keep the sprite silhouettes legible.
            for (int x=68;x<1240;x+=52) Box(x,179,1,405,new Color(.15f,.12f,.1f,.10f));
            for (int y=198;y<590;y+=52) Box(38,y,1204,1,new Color(.15f,.12f,.1f,.08f));
            foreach (var platform in ArenaSimulation.Platforms(0,state.time))
            {
                var pos=World(platform.x-platform.w/2,platform.y);
                Box(pos.x,pos.y,platform.w*52,17,ink); Box(pos.x,pos.y,platform.w*52,3,orange);
                for (int n=0;n<platform.w*52;n+=26) Box(pos.x+n,pos.y+18,13,4,new Color(.1f,.09f,.08f,.2f));
            }
            foreach (var shot in state.shots)
            {
                var pos=World(shot.x,shot.y);
                for (int n=0;n<5;n++) Box(pos.x-shot.vx*n*.5f,pos.y-30+n*3,7,60-n*6,new Color(1,.27f,.025f,1-n*.17f));
            }
            for (int i=0;i<2;i++)
            {
                var p=state.players[i]; var pos=World(p.x,p.y); string anim=sprite.Animation(p);
                float elapsed=p.action!=0 ? p.actionAge : state.time;
                if (p.action==ArenaSimulation.DodgeAction) elapsed=.12f;
                var tint=i==1 ? new Color(.72f,.73f,.76f) : Color.white;
                if (p.invincible>0 && ((int)(state.time*18)%2)==0) tint.a=.55f;
                if (p.action==ArenaSimulation.RushAction || p.action==ArenaSimulation.DodgeAction)
                    sprite.Draw(pos.x-p.face*21,pos.y+34,128,p.face,anim,elapsed,new Color(1,.4f,.1f,.22f));
                sprite.Draw(pos.x,pos.y+34,128,p.face,anim,elapsed,tint);
                Text(i==0 ? "YOU" : BotEnabled ? "COM" : "DUMMY",pos.x-30,pos.y-83,110,12,i==0?orange:ink,true);
                if (showHitboxes)
                {
                    Box(pos.x-26,pos.y-34,52,68,new Color(.2f,.7f,1,.15f));
                    if (p.action==1 || p.action==2)
                    {
                        float range=p.action==1?2.1f:3.4f;
                        Box(p.face>0?pos.x:pos.x-range*52,pos.y-78,range*52,156,new Color(1,.2f,0,p.actionHit?.22f:.07f));
                    }
                }
            }
            foreach (var pulse in state.pulses)
            {
                var pos=World(pulse.x,pulse.y);
                for (int j=0;j<8;j++)
                {
                    float angle=j*Mathf.PI/4, radius=(.3f-pulse.life)*140;
                    Box(pos.x+Mathf.Cos(angle)*radius,pos.y+Mathf.Sin(angle)*radius,4,4,new Color(1,.27f,0,pulse.life*3));
                }
            }
            if (comboHits>0 && comboAge<2.5f) { Text(comboHits+" HIT  /  "+comboDamage.ToString("0")+" DAMAGE",47,179,560,22,orange,true); }
            Text(lastAction,46,213,440,15,ink,true);
            Box(0,589,1280,131,ink);
            Cooldown("J  IRON SLASH",me.attackCD,.5f,32,262);
            Cooldown("K  BREACH RUSH",me.specialCD,3.5f,316,288);
            Cooldown("L  EVADE",me.dashCD,1.2f,628,254);
            Cooldown("I  CORE BREAKER",me.ultimate?0:ultimateCooldown,8,906,342);
            if (Button(BotEnabled?"T  COM → 허수아비":"T  허수아비 → COM",32,656,249,37)) SetBot(!BotEnabled);
            if (Button("R  초기화",294,656,153,37)) ResetTraining();
            if (Button("U  스킬 충전",461,656,180,37)) Refill();
            if (Button(paused?"P  계속":"P  일시정지",655,656,183,37)) paused=!paused;
            if (Button("ESC  캐릭터 선택",958,656,290,37)) ReturnToSelection();
            if (paused || !Application.isFocused)
            {
                Box(0,151,1280,438,new Color(.08f,.07f,.06f,.72f));
                Text(paused?"PAUSED  /  P로 계속":"창을 클릭하면 훈련을 계속합니다",390,322,700,30,paper,true);
            }
            if (hitFlash>0) Box(0,151,1280,4,new Color(1,.3f,0,hitFlash*6));
        }
        void Cooldown(string name,float remaining,float total,float x,float width)
        {
            Text(name,x,604,width,16,paper,true);
            Text(remaining<=0?"READY":remaining.ToString("0.0")+"s",x+width-62,627,75,12,orange,true);
            Box(x,635,width-75,4,subdued);
            Box(x,635,(width-75)*(1-Mathf.Clamp01(remaining/total)),4,orange);
        }
    }
}
