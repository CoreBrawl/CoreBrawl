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
        const float LeaveConfirmSeconds = 2;
        float leaveConfirmUntil = -1;
        public bool WarriorSelected => SelectedJob == 0;
        public int SelectedJob { get; private set; } = -1;
        public bool SelectionReady => InkAssetsReady && (WarriorSelected || SelectedJob == ArenaSimulation.VesperJob && VesperReady || SelectedJob == ArenaSimulation.OrinJob && OrinReady || SelectedJob == ArenaSimulation.RuanJob && RuanReady || SelectedJob == ArenaSimulation.TaekJob && TaekReady);
        public bool BotEnabled { get; private set; } = true;
        public string CurrentAnimation => InArena ? FighterAnimation(Simulation.state.players[0]) : "Idle";
        bool MeleeLab => ruanLab || taekComboLab;
        bool ComboLab => orinLab || MeleeLab;
        float DummyOffset => taekComboLab ? 1.55f : ruanLab ? ruanLabOffset : 2;
        bool CombatLab => vesperLab || ComboLab;

        LanArenaSession networkSession;
        bool IsNetwork => networkSession!=null;
        int LocalPlayer => IsNetwork?networkSession.LocalSlot:0;
        Canvas titleCanvas;
        GameObject modePage, previousFocus;
        bool modeWasActive;
        TrainingCharacterSelect selection;
        int[] comJobs = { 0 };
        Controls[] trainingInputs;
        TitleScreen titleScreen;
        bool canvasWasEnabled, titleWasEnabled, paused, showHitboxes;
        float oldFixedDelta, lastDamage, comboAge, hitFlash;
        int bufferedButtons, lastEvent;
        WarriorSprite sprite;
        KainCombatArt kainArt;
        GUIStyle label;
        AudioSource audioSource;
        AudioClip impact;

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

        public static TrainingRoom OpenNetwork(LanArenaSession session)
        {
            var room=new GameObject("Controller_LanArenaView").AddComponent<TrainingRoom>();
            room.networkSession=session; room.Simulation=session.Simulation;
            room.cameraCenter=TrainingArenaCamera.Center(room.World(0,room.Simulation.state.players[0].y),room.cameraZoom);
            foreach (var p in room.Simulation.state.players)
                if (p.stocks>0) room.PrepareFighterArt(p.job);
            room.BotEnabled=false; room.InArena=true;
            GameMusic.Play(GameMusic.Battle);
            return room;
        }
        void ObserveNetwork(float dt)
        {
            networkSession.Interpolate();
            Simulation=networkSession.Simulation;
            bool ultimate=false;
            float damage=0;
            foreach(var p in Simulation.state.players) { ultimate|=KainVfxTimeline.KeepsArenaDim(p); damage+=p.damage; }
            ultimateDim=Mathf.MoveTowards(ultimateDim,Simulation.state.phase==2 && ultimate?.24f:0,dt*(ultimate?.8f:.6f));
            if(damage>lastDamage) hitFlash=.13f;
            lastDamage=damage; hitFlash-=dt;
            UpdateArenaCamera(dt); UpdateSwordEffects(dt);
        }

        void Awake()
        {
            Instance = this;
            sprite = new WarriorSprite();
            vesperArt = Resources.Load<VesperCombatArt>("Vesper/Art_VesperCombat");
            vesperSprite = new WarriorSprite("Vesper/Sprite_Vesper");
            vesperRoll = Resources.Load<Texture2D>("Vesper/Sprite_VesperDoubleJump");
            orinArt = Resources.Load<OrinCombatArt>("Orin/Art_OrinCombat");
            orinSprite = new WarriorSprite("Orin/Sprite_Orin");
            orinDash = Resources.Load<Texture2D>("TrainingInk/Sprite_OrinDash");
            orinRoll = Resources.Load<Texture2D>("Orin/Sprite_OrinDoubleJump");
            orinHurt = Resources.Load<Texture2D>("Orin/Sprite_OrinUltimateHurt");
            ruanArt = Resources.Load<RuanCombatArt>("Ruan/Art_RuanCombat");
            ruanSprite = new WarriorSprite("Ruan/Sprite_Ruan");
            ruanRoll = Resources.Load<Texture2D>("Ruan/Sprite_RuanDoubleJump");
            ruanHurt = Resources.Load<Texture2D>("Ruan/Sprite_RuanUltimateHurt");
            taekArt = Resources.Load<TaekCombatArt>("Taek/Art_TaekCombat");
            taekSprite = new WarriorSprite("Taek/Sprite_Taek");
            taekRoll = Resources.Load<Texture2D>("Taek/Sprite_TaekDoubleJump");
            taekHurt = Resources.Load<Texture2D>("Taek/Sprite_TaekUltimateHurt");
            kainArt = Resources.Load<KainCombatArt>("KainCombat/Art_KainCombat");
            battleHud = new BattleHudArt();
            coreArt = new UltimateCoreArt();
            inkBackground = Resources.Load<Texture2D>("TrainingInk/Arena_Background");
            inkStage = Resources.Load<Texture2D>("TrainingInk/Arena_Stage");
            stadiumCrown = Resources.Load<Sprite>("CharacterSelect/Image_HostCrown");
            oldFixedDelta = Time.fixedDeltaTime;
            Time.fixedDeltaTime = 1f / 60;
            audioSource = gameObject.AddComponent<AudioSource>();
            impact = AudioClip.Create("SFX_WarriorImpact", 4410, 1, 44100, false);
            var samples = new float[4410];
            for (int i = 0; i < samples.Length; i++) { float t = i / 44100f; samples[i] = Mathf.Sin(t * (170 - t * 700) * Mathf.PI * 2) * Mathf.Exp(-t * 42) * .2f; }
            impact.SetData(samples, 0);
        }

        void Start()
        {
            if (!CombatLab) return;
            SelectedJob = taekComboLab ? ArenaSimulation.TaekJob : ruanLab ? ArenaSimulation.RuanJob :
                orinLab ? ArenaSimulation.OrinJob : ArenaSimulation.VesperJob;
            BotEnabled = false;
            EnterRoom();
        }

        public void ToggleWarriorSelection() => ToggleSelection(0);
        public void ToggleVesperSelection() { if (VesperReady) ToggleSelection(ArenaSimulation.VesperJob); }
        public void ToggleOrinSelection() { if (OrinReady) ToggleSelection(ArenaSimulation.OrinJob); }
        public void ToggleRuanSelection() { if (RuanReady) ToggleSelection(ArenaSimulation.RuanJob); }
        public void ToggleTaekSelection() { if (TaekReady) ToggleSelection(ArenaSimulation.TaekJob); }
        void ToggleSelection(int job)
        {
            SelectedJob = SelectedJob == job ? -1 : job;
            if (selection == null) return;
            selection.Refresh();
            // Submit must target START MATCH after confirmation, not toggle the portrait again.
            if (SelectionReady) selection.startButton.Select();
        }
        void PrepareFighterArt(int job)
        {
            if (job==ArenaSimulation.RuanJob) coreArt.PrepareRuan(ruanArt);
            else if (job==ArenaSimulation.TaekJob) coreArt.PrepareTaek(taekArt);
        }
        public void EnterRoom()
        {
            if (!SelectionReady) return;
            if (selection != null)
            {
                if (!InArena) BotEnabled = true;
                if (BotEnabled) RollComJobs();
            }
            InArena = true; paused = false; ResetTraining();
            if (selection != null) selection.gameObject.SetActive(false);
        }
        void RollComJobs()
        {
            var available = new System.Collections.Generic.List<int> { 0 };
            if (VesperReady) available.Add(ArenaSimulation.VesperJob);
            if (OrinReady) available.Add(ArenaSimulation.OrinJob);
            if (RuanReady) available.Add(ArenaSimulation.RuanJob);
            if (TaekReady) available.Add(ArenaSimulation.TaekJob);

            // Keep P4 in its own seat even when P3 is empty, as in a sparse LAN match.
            var slots = selection.comSlots;
            comJobs = new int[slots[1].activeSelf ? 3 : slots[0].activeSelf ? 2 : 1];
            for (int i = 0; i < comJobs.Length; i++)
                comJobs[i] = i == 0 || slots[i-1].activeSelf ? available[Random.Range(0, available.Count)] : -1;
        }

        float TrainingStartX(int slot)
        {
            if (comJobs.Length == 1)
                return slot == 0 ? (SelectedJob == ArenaSimulation.OrinJob ? -4 : -2) : DummyOffset;
            return slot switch { 0 => -6, 1 => 6, 2 => -2, _ => 2 };
        }

        public void ResetTraining()
        {
            StopBattleSounds();
            ResetVictory();
            if (InArena) GameMusic.Play(GameMusic.Battle);
            swordEchoes.Clear(); echoClock = 0;
            Simulation = new ArenaSimulation { training = true, floatingCore = true, kainCombat = true,
                unlimitedOrinUltimate = orinLab, ruanComboLab = ruanLab, taekComboLab = this.taekComboLab };
            Simulation.state.map = CombatLab ? ArenaSimulation.VesperLabMap : InkArenaLayout.MapId;
            Simulation.state.players[0].job = SelectedJob < 0 ? 0 : SelectedJob;
            Simulation.StartMatch(1 + comJobs.Length);
            trainingInputs = new Controls[Simulation.state.players.Length];
            var state = Simulation.state;
            state.notice = "GET READY";
            if (CombatLab)
            {
                state.phase = 2;
                state.coreTimer = float.PositiveInfinity;
            }
            for (int i = 0; i < state.players.Length; i++)
            {
                var p = state.players[i];
                if (i > 0)
                {
                    if (comJobs[i-1] < 0) { p.stocks = 0; continue; }
                    p.job = comJobs[i-1];
                }
                PrepareFighterArt(p.job);
                p.x = TrainingStartX(i); p.y = -1.35f; p.grounded = true; p.invincible = 0;
            }
            if (vesperLab)
            {
                state.players[0].x = -.6f;
                state.players[0].ultimate = true;
            }
            if (MeleeLab)
            {
                state.players[0].x = -DummyOffset;
                state.players[1].x = DummyOffset;
            }
            fighterSfx.Reset(state);
            heardRingouts.Clear();
            ultimateDim=0;
            generatorLift=0;
            cameraZoom = cameraZoomTarget = 1;
            cameraZoomVelocity = 0; cameraVelocity = Vector2.zero;
            cameraCenter = TrainingArenaCamera.Center(World(0,-1.35f),cameraZoom);
            comboAge = lastDamage = hitFlash = 0;
            lastEvent = bufferedButtons = 0;
        }
        public void SetBot(bool enabled) { BotEnabled = enabled; ResetTraining(); }
        public void ReturnToSelection()
        {
            StopBattleSounds();
            ResetVictory();
            InArena = false; paused = false; bufferedButtons = 0;
            GameMusic.Play(GameMusic.Title);
            if (selection != null) { selection.gameObject.SetActive(true); selection.Refresh(); if (SelectionReady) selection.startButton.Select(); }
        }
        public void Close()
        {
            if (Instance == this) Instance = null;
            GameMusic.Play(GameMusic.Title);
            Destroy(gameObject);
        }

        void Update()
        {
            if (victoryLab) { UpdateVictoryLab(); return; }
            if(IsNetwork) ObserveNetwork(Time.deltaTime);
            if (CombatLab && InArena && Simulation.state.phase == 3) ResetTraining();
            else if(InArena && Simulation.state.phase==3) UpdateVictory();
            var k = Keyboard.current;
            if (k == null || !Application.isFocused) return;
            if(IsNetwork && k.escapeKey.wasPressedThisFrame)
            {
                // One stray ESC must not end the match for everyone: ask for a second press.
                if(Time.unscaledTime<=leaveConfirmUntil) { UiSounds.Play(UiSound.Back); ConnectionManager.Instance.Leave(); }
                else { leaveConfirmUntil=Time.unscaledTime+LeaveConfirmSeconds; UiSounds.Play(UiSound.Click); }
                return;
            }
            if (vesperLab && UpdateVesperLab(k)) return;
            if (ComboLab && UpdateComboLab(k)) return;
            if (!IsNetwork && k.escapeKey.wasPressedThisFrame) { UiSounds.Play(UiSound.Back); if (InArena) ReturnToSelection(); else Close(); return; }
            if (!InArena)
            {
                if (k.digit1Key.wasPressedThisFrame) ToggleWarriorSelection();
                if (k.digit2Key.wasPressedThisFrame) ToggleVesperSelection();
                if (k.digit3Key.wasPressedThisFrame) ToggleOrinSelection();
                if (k.digit4Key.wasPressedThisFrame) ToggleRuanSelection();
                if (k.digit5Key.wasPressedThisFrame) ToggleTaekSelection();
                return;
            }
            if (!IsNetwork && k.pKey.wasPressedThisFrame) paused = !paused;
            if (!IsNetwork && !ComboLab)
            {
                if (k.rKey.wasPressedThisFrame) ResetTraining();
                if (k.tKey.wasPressedThisFrame) SetBot(!BotEnabled);
                if (k.f2Key.wasPressedThisFrame) showHitboxes = !showHitboxes;
            }
            if (paused || Simulation.state.phase != 2) { bufferedButtons = 0; return; }
            // Keep short key presses between render and physics ticks.
            bool up=k.wKey.isPressed || k.upArrowKey.isPressed;
            bool down=k.sKey.isPressed || k.downArrowKey.isPressed;
            bool smash = k.kKey.wasPressedThisFrame;
            if((k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) && !smash) bufferedButtons|=ArenaSimulation.Jump;
            if(k.lKey.wasPressedThisFrame) bufferedButtons|=ArenaSimulation.Dash;
            if(k.jKey.wasPressedThisFrame) bufferedButtons|=ArenaSimulation.Attack;
            if(smash) bufferedButtons|=down?ArenaSimulation.DownSmash:up?ArenaSimulation.UpSmash:ArenaSimulation.Special;
            if(k.iKey.wasPressedThisFrame) bufferedButtons|=ArenaSimulation.Ultimate;
        }

        void FixedUpdate()
        {
            if (!InArena || victoryLab || labReplay || paused || IsNetwork && LanSmokeRunner.Active) return;
            if (ComboLab && !Application.isFocused) { bufferedButtons=0; Step(default,Time.fixedDeltaTime * labSpeed); return; }
            if(IsNetwork && !Application.isFocused) { bufferedButtons=0; networkSession.Submit(default); return; }
            if(!Application.isFocused) return;
            var k = Keyboard.current;
            if (k == null) return;
            float move = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
            int buttons = bufferedButtons;
            if(k.sKey.isPressed || k.downArrowKey.isPressed) buttons|=ArenaSimulation.Drop;
            if(k.hKey.isPressed) buttons|=ArenaSimulation.Shield;
            if(IsNetwork)
            { networkSession.Submit(new Controls(move,buttons)); bufferedButtons=0; return; }
            var player = Simulation.state.players[0];
            if(Simulation.state.hitStop<=0) bufferedButtons=0;
            else if (ArenaSimulation.IsMeleeCombo(player))
                bufferedButtons &= ~ArenaSimulation.Attack;
            Step(new Controls(move, buttons), Time.fixedDeltaTime * labSpeed);
        }

        public void Step(Controls input, float dt)
        {
            var players = Simulation.state.players;
            bool hasUltimate = false;
            if (Simulation.state.phase == 2)
                foreach (var fighter in players) hasUltimate |= KainVfxTimeline.KeepsArenaDim(fighter);
            ultimateDim=Mathf.MoveTowards(ultimateDim,hasUltimate?.24f:0,dt*(hasUltimate?.8f:.6f));
            if(Simulation.state.phase==3) { Simulation.Tick(dt,trainingInputs); PlayFighterSfx(); return; }
            UpdateArenaCamera(dt);
            if(Simulation.state.phase == 1)
            {
                Simulation.Tick(dt, trainingInputs);
                PlayFighterSfx();
                bufferedButtons = 0;
                return;
            }
            var p = players[0];
            trainingInputs[0] = input;
            for (int i = 1; i < players.Length; i++)
                trainingInputs[i] = BotEnabled && players[i].stocks > 0 ? Simulation.Bot(i) : default;
            Simulation.Tick(dt, trainingInputs);
            if (ComboLab && (p.respawning || Simulation.state.players[1].respawning)) { ResetTraining(); return; }
            bool fighterHit = PlayFighterSfx();
            if(Simulation.state.phase==3) return;
            UpdateSwordEffects(dt);
            float damage = 0;
            for (int i = 1; i < players.Length; i++) damage += players[i].damage;
            if (damage > lastDamage)
            {
                comboAge = 0; hitFlash = .13f;
                if (!fighterHit)
                {
                    audioSource.pitch = p.action == ArenaSimulation.UltimateAction ? .65f : .95f;
                    audioSource.PlayOneShot(impact);
                }
            }
            lastDamage = damage; comboAge += dt; hitFlash -= dt;
            if (Simulation.state.eventId != lastEvent) lastEvent = Simulation.state.eventId;
            if (BotEnabled || comboAge <= 1.2f) return;
            for (int i = 1; i < players.Length; i++)
            {
                var target = players[i];
                if (target.stocks <= 0 || target.respawning || target.capturedBy >= 0 || target.stun > 0
                    || !target.grounded || Mathf.Abs(target.vx) >= .1f) continue;
                target.x = TrainingStartX(i);
                target.y = -1.35f;
                target.face = p.x > target.x ? 1 : -1;
            }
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
            ResetVictory();
            coreArt?.Dispose();
            if (panelBreakMaterial != null) Destroy(panelBreakMaterial);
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
            return GuiButton(r, text, hover);
        }
        // IMGUI buttons: tick when the pointer moves onto a new button, and the button's sound on click.
        string guiHover, guiHoverLast;
        bool GuiButton(Rect area, string label, bool hover)
        {
            if (hover && Event.current.type == EventType.Repaint) guiHover = label;
            bool clicked = GUI.Button(area, GUIContent.none, GUIStyle.none);
            if (clicked) UiSounds.Play(UiSounds.Classify(label));
            return clicked;
        }
        void FinishGuiHover()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (guiHover != null && guiHover != guiHoverLast) UiSounds.Play(UiSound.Hover);
            guiHoverLast = guiHover;
            guiHover = null;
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
            if (vesperLab) DrawVesperLab();
            else if (ComboLab) DrawComboLab();
            else { Box(0,0,1280,720,paper); DrawInkArena(); }
            if (IsNetwork && Time.unscaledTime <= leaveConfirmUntil) DrawLeavePrompt();
            GUI.matrix = matrix;
            FinishGuiHover();
        }
        void DrawLeavePrompt()
        {
            Box(440,330,400,54,ink);
            var align = label.alignment; label.alignment = TextAnchor.UpperCenter;
            Text("PRESS ESC AGAIN TO LEAVE",440,345,400,20,paper,true);
            label.alignment = align;
        }
        Vector2 World(float x, float y) => InkArenaLayout.World(x,y);
    }
}
