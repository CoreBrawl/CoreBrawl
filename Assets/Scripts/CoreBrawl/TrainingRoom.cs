using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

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
        public bool BotEnabled { get; private set; } = true;
        public string CurrentAnimation => InArena ? sprite.Animation(Simulation.state.players[0]) : "Idle";

        Canvas titleCanvas;
        GameObject modePage, previousFocus;
        bool modeWasActive;
        TrainingCharacterSelect selection;
        TitleScreen titleScreen;
        bool canvasWasEnabled, titleWasEnabled, paused, showHitboxes;
        float oldFixedDelta, ultimateCooldown, lastDamage, comboAge, comboDamage, hitFlash;
        int comboHits, bufferedButtons, lastEvent;
        WarriorSprite sprite;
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
            room.modePage = owner.gameObject;
            room.modeWasActive = room.modePage.activeSelf;
            room.previousFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            room.modePage.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            room.titleCanvas.enabled = false;
            var prefab = Resources.Load<TrainingCharacterSelect>("CharacterSelect/Canvas_TrainingCharacterSelect");
            if (prefab == null) { room.Close(); Debug.LogError("Training character selection prefab missing."); return null; }
            room.selection = Instantiate(prefab, room.transform);
            room.selection.Initialize(room);
            return room;
        }

        void Awake()
        {
            Instance = this;
            sprite = new WarriorSprite();
            battleHud = new BattleHudArt();
            inkBackground = Resources.Load<Texture2D>("TrainingInk/Arena_Background");
            inkStage = Resources.Load<Texture2D>("TrainingInk/Arena_Stage");
            oldFixedDelta = Time.fixedDeltaTime;
            Time.fixedDeltaTime = 1f / 60;
            audioSource = gameObject.AddComponent<AudioSource>();
            impact = AudioClip.Create("SFX_WarriorImpact", 4410, 1, 44100, false);
            var samples = new float[4410];
            for (int i = 0; i < samples.Length; i++) { float t = i / 44100f; samples[i] = Mathf.Sin(t * (170 - t * 700) * Mathf.PI * 2) * Mathf.Exp(-t * 42) * .2f; }
            impact.SetData(samples, 0);
        }

        public void ToggleWarriorSelection()
        {
            WarriorSelected = !WarriorSelected;
            if (selection == null) return;
            selection.Refresh();
            // Submit must target START MATCH after confirmation, not toggle the portrait again.
            if (WarriorSelected) selection.startButton.Select();
        }
        public void EnterRoom()
        {
            if (!WarriorSelected || !InkAssetsReady) return;
            InArena = true; paused = false; ResetTraining();
            if (selection != null) selection.gameObject.SetActive(false);
        }
        public void ResetTraining()
        {
            swordEchoes.Clear(); echoClock = 0;
            Simulation = new ArenaSimulation { training = true };
            Simulation.state.map = InkArenaLayout.MapId;
            Simulation.StartMatch();
            var state = Simulation.state;
            state.coreTimer = 99999; state.notice = "GET READY";
            for (int i = 0; i < 2; i++)
            {
                var p = state.players[i];
                p.x = i == 0 ? -2 : 2; p.y = -1.35f; p.grounded = true; p.invincible = 0;
            }
            cameraCenter = new Vector2(640,360); cameraZoom = 1;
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
        public void ReturnToSelection()
        {
            InArena = false; paused = false; bufferedButtons = 0;
            if (selection != null) { selection.gameObject.SetActive(true); selection.Refresh(); if (WarriorSelected) selection.startButton.Select(); }
        }
        public void Close() { if (Instance == this) Instance = null; Destroy(gameObject); }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null || !Application.isFocused) return;
            if (k.escapeKey.wasPressedThisFrame) { if (InArena) ReturnToSelection(); else Close(); return; }
            if (!InArena)
            {
                if (k.digit1Key.wasPressedThisFrame) ToggleWarriorSelection();
                return;
            }
            if (k.pKey.wasPressedThisFrame) paused = !paused;
            if (k.rKey.wasPressedThisFrame) ResetTraining();
            if (k.tKey.wasPressedThisFrame) SetBot(!BotEnabled);
            if (k.oKey.wasPressedThisFrame) Refill();
            if (k.f2Key.wasPressedThisFrame) showHitboxes = !showHitboxes;
            if (paused || Simulation.state.phase != 2) { bufferedButtons = 0; return; }
            // Keep short key presses between render and physics ticks.
            if (k.kKey.wasPressedThisFrame) bufferedButtons |= (k.sKey.isPressed || k.downArrowKey.isPressed) ? ArenaSimulation.Drop : ArenaSimulation.Jump;
            if (k.jKey.wasPressedThisFrame) bufferedButtons |= ArenaSimulation.Attack;
            if (k.uKey.wasPressedThisFrame) bufferedButtons |= ArenaSimulation.Special;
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
            if (k.kKey.isPressed) buttons |= (k.sKey.isPressed || k.downArrowKey.isPressed) ? ArenaSimulation.Drop : ArenaSimulation.Jump;
            if (k.jKey.isPressed) buttons |= ArenaSimulation.Attack;
            if (k.uKey.isPressed) buttons |= ArenaSimulation.Special;
            if (k.lKey.isPressed) buttons |= ArenaSimulation.Dash;
            if (k.iKey.isPressed) buttons |= ArenaSimulation.Ultimate;
            bufferedButtons = 0;
            Step(new Controls(move, buttons), Time.fixedDeltaTime);
        }

        public void Step(Controls input, float dt)
        {
            UpdateArenaCamera(dt);
            if(Simulation.state.phase == 1)
            {
                Simulation.Tick(dt, default, default);
                bufferedButtons = 0;
                return;
            }
            var p = Simulation.state.players[0];
            bool charged = p.ultimate;
            Simulation.Tick(dt, input, BotEnabled ? Simulation.Bot(1) : default);
            if (charged && !p.ultimate && p.action == ArenaSimulation.UltimateAction) ultimateCooldown = 8;
            if (!p.ultimate)
            {
                ultimateCooldown = Mathf.Max(0, ultimateCooldown - dt);
                if (ultimateCooldown <= 0) p.ultimate = true;
            }
            UpdateSwordEffects(dt);
            var target = Simulation.state.players[1];
            if (target.damage > lastDamage)
            {
                if (comboAge > 1.5f) { comboHits = 0; comboDamage = 0; }
                comboDamage += target.damage - lastDamage; comboHits++; comboAge = 0; hitFlash = .13f;
                audioSource.pitch = p.action == ArenaSimulation.UltimateAction ? .65f : .95f;
                audioSource.PlayOneShot(impact);
            }
            lastDamage = target.damage; comboAge += dt; hitFlash -= dt;
            if (p.action != 0) lastAction = p.action == 1 ? "IRON SLASH "+p.comboStep+" / 3" : p.action == 2 ? "BREACH RUSH" : p.action == 3 ? "EVADE" : "CORE BREAKER";
            if (Simulation.state.eventId != lastEvent) lastEvent = Simulation.state.eventId;
            // The stationary target returns after knockback; no stock limit in the training simulation.
            if (!BotEnabled && target.stun <= 0 && target.grounded && Mathf.Abs(target.vx) < .1f && comboAge > 1.2f)
            { target.x = 2; target.y = -1.35f; target.face = -1; }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (titleCanvas != null) titleCanvas.enabled = canvasWasEnabled;
            if (modePage != null) modePage.SetActive(modeWasActive);
            if (EventSystem.current != null && previousFocus != null && previousFocus.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(previousFocus);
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
            if (!InArena) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { font = Resources.Load<Font>("Training/Font_Training"), wordWrap = true };
            var matrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.depth = -200;
            Box(0,0,Screen.width,Screen.height,ink);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,Vector3.one*scale);
            Box(0,0,1280,720,paper);
            DrawInkArena();
            GUI.matrix = matrix;
        }
        Vector2 World(float x, float y) => InkArenaLayout.World(x,y);
    }
}
