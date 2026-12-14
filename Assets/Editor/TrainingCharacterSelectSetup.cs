using System;
using System.IO;
using System.Linq;
using CoreBrawl;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class TrainingCharacterSelectSetup
{
    const string folder = "Assets/Resources/CharacterSelect/";
    const string prefabPath = folder + "Canvas_TrainingCharacterSelect.prefab";
    static readonly Color ink = new Color(.055f,.05f,.04f);
    static Font font;
    internal static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode
            || !File.Exists("Temp/CharacterSelect.setup-request")) return;
        File.Delete("Temp/CharacterSelect.setup-request");
        try { Build(); File.WriteAllText("Temp/CharacterSelect.result", "PASS"); }
        catch (Exception e) { File.WriteAllText("Temp/CharacterSelect.result", e.ToString()); Debug.LogException(e); }
    }

    [MenuItem("Core Brawl/Build Training Character Selection")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Exit Play mode before rebuilding.");
        AssetDatabase.Refresh();
        foreach (var path in Directory.GetFiles(folder,"*.png"))
        {
            // The LAN seat badges are atlases maintained by the LAN setup.
            if (Path.GetFileName(path) is "Image_HostBorderBadge.png" or "Image_YouBorderBadge.png") continue;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = Path.GetFileName(path) is "Image_AddCom.png" or "Image_RemoveCom.png" ? 256 : 2048;
            importer.SaveAndReimport();
            ImportSpriteRegions(path.Replace('\\','/'), importer);
        }
        font = Resources.Load<Font>("Training/Font_Training");
        var root = new GameObject("Canvas_TrainingCharacterSelect", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        try
        {
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var page = root.AddComponent<TrainingCharacterSelect>();
            var matte = new GameObject("Image_Letterbox", typeof(RectTransform), typeof(Image));
            matte.transform.SetParent(root.transform, false);
            var matteRect = matte.GetComponent<RectTransform>();
            matteRect.anchorMin = Vector2.zero; matteRect.anchorMax = Vector2.one;
            matteRect.offsetMin = matteRect.offsetMax = Vector2.zero;
            matte.GetComponent<Image>().color = ink;
            matte.GetComponent<Image>().raycastTarget = false;
            var content = Rect("Panel_Content", root.transform, 0,0,1280,720);
            content.anchorMin = content.anchorMax = new Vector2(.5f,.5f);
            content.pivot = new Vector2(.5f,.5f); content.anchoredPosition = Vector2.zero;
            Image("Image_Background",content,"Image_LobbyBackground",0,0,1280,720);
            Image("Image_Title",content,"Image_SelectFighterTitle",400,10,480,91);
            Image("Image_Crown",content,"Image_HostCrown",160,8,65,65);
            Image("Image_TitlePaintLeft",content,"Image_TitlePaintLeft",245,0,145,105);
            Image("Image_TitlePaintRight",content,"Image_TitlePaintRight",900,10,205,90);
            var p1 = Rect("Panel_Player1",content,80,110,555,226);
            var art = Rect("Panel_Artwork",p1,4,4,547,218);
            art.gameObject.AddComponent<RectMask2D>();
            page.kainArtwork = art.gameObject;
            // Cover the panel at the original 2:1 ratio; clip the printed source border.
            Image("Image_Kain",art,"Image_KainIllustration",-16,-24,580,290);
            var vesperArt = Rect("Panel_VesperArtwork",p1,4,4,547,218);
            vesperArt.gameObject.AddComponent<RectMask2D>();
            page.vesperArtwork = vesperArt.gameObject;
            Image("Image_Vesper",vesperArt,"Image_VesperIllustration",-16,-8,580,290);
            var orinArt = Rect("Panel_OrinArtwork",p1,4,4,547,218);
            orinArt.gameObject.AddComponent<RectMask2D>();
            page.orinArtwork = orinArt.gameObject;
            Image("Image_Orin",orinArt,"Image_OrinIllustration",-16,-8,580,290);
            var ruanArt = Rect("Panel_RuanArtwork",p1,4,4,547,218);
            ruanArt.gameObject.AddComponent<RectMask2D>();
            page.ruanArtwork = ruanArt.gameObject;
            Image("Image_Ruan",ruanArt,"Image_RuanIllustration",-16,-8,580,290);
            var taekArt = Rect("Panel_TaekArtwork",p1,4,4,547,218);
            taekArt.gameObject.AddComponent<RectMask2D>();
            page.taekArtwork = taekArt.gameObject;
            Image("Image_Taek",taekArt,"Image_TaekIllustration",-16,-8,580,290);
            Image("Image_Frame",p1,"Image_PlayerSlotFrame",0,0,555,226,false);
            Image("Image_Player",p1,"P1",15,12,55,62);
            page.kainName = Image("Image_Name",p1,"KAIN",373,44,165,91).gameObject;
            page.vesperName = Image("Image_VesperName",p1,"Image_VesperName",350,44,185,91).gameObject;
            page.orinName = Image("Image_OrinName",p1,"Image_OrinName",373,44,165,91).gameObject;
            page.ruanName = Image("Image_RuanName",p1,"Image_RuanName",373,44,165,91).gameObject;
            page.taekName = Image("Image_TaekName",p1,"Image_TaekName",373,52,165,64).gameObject;
            page.selecting = Image("Image_Selecting",p1,"SELECTING",354,151,182,44).gameObject;
            page.readyStamp = Image("Image_Ready",p1,"Image_ReadyStamp",397,143,140,65).gameObject;
            var com = Rect("Panel_COM",content,643,110,555,226);
            Image("Image_Frame",com,"Image_PlayerSlotFrame",0,0,555,226,false);
            Image("Image_Player",com,"P2",15,12,55,62);
            RandomCom(com);
            page.emptySlots = new GameObject[2];
            page.comSlots = new GameObject[2];
            for (int i=0;i<2;i++)
            {
                var slot = Rect("Panel_Unused"+(i+3),content,80+i*563,344,555,210);
                Image("Image_Frame",slot,"Image_PlayerSlotFrame",0,0,555,210,false);
                Image("Image_Player",slot,"P"+(i+3),15,12,55,62);
                var empty = Rect("Panel_Empty",slot,0,0,555,210);
                Image("Image_Dots",empty,"Dots",237,85,81,25);
                Image("Image_Unused",empty,"Unused",192,131,171,36);
                const float size = 64, left = 555 - size - 10;
                Button("Button_AddCom"+(i+3),empty,"Image_AddCom",left,10,size,size,i==0 ? page.AddCom3 : page.AddCom4);
                page.emptySlots[i] = empty.gameObject;
                var bot = Rect("Panel_RandomCom",slot,0,0,555,210);
                RandomCom(bot,80);
                Button("Button_RemoveCom"+(i+3),bot,"Image_RemoveCom",left,10,size,size,i==0 ? page.RemoveCom3 : page.RemoveCom4);
                page.comSlots[i] = bot.gameObject;
                bot.gameObject.SetActive(false);
            }
            page.portraitSelected = FighterPortrait(content,"Kain",325,page.SelectKain,page.PreviewKain,page.EndPreview);
            page.vesperPortraitSelected = FighterPortrait(content,"Vesper",455,page.SelectVesper,page.PreviewVesper,page.EndVesperPreview);
            page.orinPortraitSelected = FighterPortrait(content,"Orin",585,page.SelectOrin,page.PreviewOrin,page.EndOrinPreview);
            page.ruanPortraitSelected = FighterPortrait(content,"Ruan",715,page.SelectRuan,page.PreviewRuan,page.EndRuanPreview);
            page.taekPortraitSelected = FighterPortrait(content,"Taek",845,page.SelectTaek,page.PreviewTaek,page.EndTaekPreview);
            Button("Button_Back",content,"Image_BackButton",18,613,222,74,page.Back);
            page.startButton = Button("Button_Start",content,"Image_StartMatchButton",1010,604,250,80,page.StartTraining);
            page.startEnabled = Sprite("Image_StartMatchButton"); page.startDisabled = Sprite("Image_StartMatchDisabled");
            page.kainName.SetActive(false); page.readyStamp.SetActive(false); page.kainArtwork.SetActive(false); page.portraitSelected.SetActive(false);
            page.vesperArtwork.SetActive(false); page.vesperName.SetActive(false); page.vesperPortraitSelected.SetActive(false);
            page.orinArtwork.SetActive(false); page.orinName.SetActive(false); page.orinPortraitSelected.SetActive(false);
            page.ruanArtwork.SetActive(false); page.ruanName.SetActive(false); page.ruanPortraitSelected.SetActive(false);
            page.taekArtwork.SetActive(false); page.taekName.SetActive(false); page.taekPortraitSelected.SetActive(false);
            page.startButton.interactable=false; page.startButton.image.sprite=page.startDisabled;
            PrefabUtility.SaveAsPrefabAsset(root,prefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        RunChecks();
        AssetDatabase.SaveAssets();
    }
    static void RandomCom(Transform com,float labelY = 48)
    {
        Image("Image_COM",com,"COM",15,79,56,26);
        Image("Image_Question",com,"Question",170,37,108,150);
        Image("Image_Random",com,"RANDOM",335,labelY,200,88);
    }

    static GameObject FighterPortrait(Transform content,string fighter,float x,UnityAction select,UnityAction preview,UnityAction endPreview)
    {
        var portrait = Button("Button_"+fighter,content,"Image_"+fighter+"Portrait",x,570,110,110,select);
        Image("Image_PortraitFrame",portrait.transform,"Image_PortraitFrame",0,0,110,110);
        var border = Image("Image_Selected",portrait.transform,"Image_PortraitSelected",-4,-4,118,134);
        var trigger = portrait.gameObject.AddComponent<EventTrigger>();
        AddTrigger(trigger,EventTriggerType.PointerEnter,preview);
        AddTrigger(trigger,EventTriggerType.PointerExit,endPreview);
        AddTrigger(trigger,EventTriggerType.Select,preview);
        AddTrigger(trigger,EventTriggerType.Deselect,endPreview);
        return border.gameObject;
    }

    static void AddTrigger(EventTrigger trigger, EventTriggerType type, UnityAction action)
    {
        var entry=new EventTrigger.Entry {eventID=type};
        // Persistent callbacks keep the prefab editable and work after reloading the project.
        UnityEventTools.AddVoidPersistentListener(entry.callback,action);
        trigger.triggers.Add(entry);
    }
    static Sprite Sprite(string name)
    {
        var path = File.Exists(folder+name+".png") ? folder+name+".png" : folder+"Image_LabelAtlas.png";
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(s => s.name == name);
    }
    static void ImportSpriteRegions(string path, TextureImporter importer)
    {
        var texture = new Texture2D(2,2);
        try
        {
            texture.LoadImage(File.ReadAllBytes(path));
            var pixels = texture.GetPixels32();
            bool atlas = path.EndsWith("Image_LabelAtlas.png");
            var names = atlas ? new[] {"KAIN","RANDOM","Question","P1","P2","P3","P4","SELECTING","COM","Dots","Unused","TRAINING"}
                : new[] {Path.GetFileNameWithoutExtension(path)};
            var regions = new SpriteMetaData[names.Length];
            int columns = atlas ? 3 : 1, rows = atlas ? 4 : 1;
            for (int i=0;i<names.Length;i++)
            {
                int x0=i%columns*texture.width/columns, x1=(i%columns+1)*texture.width/columns;
                int y0=(rows-1-i/columns)*texture.height/rows, y1=(rows-i/columns)*texture.height/rows;
                int left=x1, right=x0, bottom=y1, top=y0;
                for(int y=y0;y<y1;y++) for(int x=x0;x<x1;x++)
                    if(pixels[y*texture.width+x].a>32) {left=Math.Min(left,x);right=Math.Max(right,x);bottom=Math.Min(bottom,y);top=Math.Max(top,y);}
                if(left>right || bottom>top) throw new Exception("Empty sprite: "+names[i]);
                regions[i]=new SpriteMetaData {name=names[i], rect=new Rect(left,bottom,right-left+1,top-bottom+1), alignment=9, pivot=new Vector2(.5f,.5f)};
            }
            importer.spriteImportMode=SpriteImportMode.Multiple;
#pragma warning disable 0618
            importer.spritesheet=regions;
#pragma warning restore 0618
            importer.SaveAndReimport();
        }
        finally { UnityEngine.Object.DestroyImmediate(texture); }
    }
    static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=new Vector2(0,1); rect.pivot=new Vector2(0,1);
        rect.anchoredPosition=new Vector2(x,-y); rect.sizeDelta=new Vector2(w,h); return rect;
    }
    static Image Image(string name,Transform parent,string asset,float x,float y,float w,float h,bool preserve=true)
    {
        var image=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Image>(); image.sprite=Sprite(asset);
        if(image.sprite==null) throw new Exception("Missing image: "+asset);
        image.preserveAspect=preserve; image.raycastTarget=false; return image;
    }
    static Text Label(string name,Transform parent,string value,float x,float y,float w,float h,int size)
    {
        var text=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Text>(); text.font=font; text.text=value; text.fontSize=size;
        text.color=ink; text.fontStyle=FontStyle.Bold; text.raycastTarget=false; return text;
    }
    static Button Button(string name,Transform parent,string asset,float x,float y,float w,float h,UnityAction action)
    {
        var image=Image(name,parent,asset,x,y,w,h); image.raycastTarget=true;
        var button=image.gameObject.AddComponent<Button>(); button.targetGraphic=image;
        var colors=button.colors; colors.highlightedColor=new Color(1,.83f,.6f); colors.pressedColor=new Color(.8f,.65f,.45f);
        colors.disabledColor=Color.white; button.colors=colors;
        UnityEventTools.AddPersistentListener(button.onClick,action); return button;
    }
    static void CheckNoStartingUltimate(TrainingRoom room)
    {
        if (room.Simulation.unlimitedOrinUltimate || room.Simulation.state.players.Any(p => p.ultimate))
            throw new Exception($"Training job {room.SelectedJob} started with an ultimate.");
    }

    static void CheckComRoster(TrainingRoom room, params int[] expectedSlots)
    {
        var players = room.Simulation.state.players;
        if (!room.InArena || !room.BotEnabled || players[0].job != room.SelectedJob ||
            players.Count(p => p.stocks > 0) != expectedSlots.Length + 1)
            throw new Exception("Training player or COM count changed.");
        foreach (int slot in expectedSlots)
        {
            var fighter = players[slot];
            if (fighter.stocks != 3 || !Enumerable.Range(0, LobbyRules.JobCount).Any(job => LanArenaSession.FighterJob(job) == fighter.job))
                throw new Exception("Missing COM or invalid fighter at P" + (slot+1));
        }
        CheckNoStartingUltimate(room);
    }

    static void CheckComButton(TrainingCharacterSelect page, int index, bool add)
    {
        var empty = page.emptySlots[index];
        var occupied = page.comSlots[index];
        var plus = empty.GetComponentInChildren<Button>(true);
        var minus = occupied.GetComponentInChildren<Button>(true);
        if (!plus || !minus || plus.image.sprite == null || minus.image.sprite == null ||
            plus.image.sprite == minus.image.sprite || plus.image.rectTransform.rect != minus.image.rectTransform.rect ||
            plus.image.rectTransform.anchoredPosition != minus.image.rectTransform.anchoredPosition)
            throw new Exception("COM buttons must use distinct sprites at the same position and size.");
        var button = add ? plus : minus;
        UnityAction action = add
            ? (index == 0 ? page.AddCom3 : page.AddCom4)
            : (index == 0 ? page.RemoveCom3 : page.RemoveCom4);
        if (!button.isActiveAndEnabled || !button.interactable || button.onClick.GetPersistentMethodName(0) != action.Method.Name)
            throw new Exception("Wrong COM button binding or availability.");
        if (Application.isPlaying) button.onClick.Invoke();
        else action();
        if (empty.activeSelf == add || occupied.activeSelf != add)
            throw new Exception("Wrong COM seat state after clicking " + button.name);
    }

    [MenuItem("Core Brawl/Check Training Character Selection")]
    public static void RunChecks()
    {
        if (TrainingRoom.Instance != null) throw new Exception("Close the active training room before running checks.");
        var prefab=AssetDatabase.LoadAssetAtPath<TrainingCharacterSelect>(prefabPath);
        if(prefab==null || prefab.GetComponent<GraphicRaycaster>()==null || prefab.startButton.interactable)
            throw new Exception("Selection prefab or initial input state is invalid.");
        foreach(var button in prefab.GetComponentsInChildren<Button>(true))
            if(button.onClick.GetPersistentEventCount()!=1) throw new Exception("Button callback missing: "+button.name);
        if(prefab.transform.Find("Panel_Content/Text_Help")!=null || prefab.transform.Find("Panel_Content/Text_Name")!=null || prefab.transform.Find("Panel_Content/Text_Job")!=null)
            throw new Exception("Portrait must not have a duplicate name/job label.");
        if(!prefab.transform.Find("Panel_Content/Image_Title").GetComponent<Image>().preserveAspect)
            throw new Exception("Title aspect ratio must be preserved.");
        if(prefab.kainArtwork.activeSelf || prefab.readyStamp.activeSelf || prefab.portraitSelected.activeSelf)
            throw new Exception("Selection must begin unconfirmed.");
        if(prefab.vesperArtwork.activeSelf || prefab.vesperName.activeSelf || prefab.vesperPortraitSelected.activeSelf)
            throw new Exception("Vesper must begin unconfirmed.");
        // Play-mode checks use the real title buttons, so hidden-screen navigation is covered.
        var owner=Application.isPlaying ? UnityEngine.Object.FindFirstObjectByType<ModeSelectionScreen>(FindObjectsInactive.Include) : null;
        GameObject root=null;
        if(owner==null)
        {
            if(Application.isPlaying) throw new Exception("Run Play-mode checks in the Title scene.");
            root=new GameObject("Canvas_SelectionCheck", typeof(Canvas));
            owner=root.AddComponent<ModeSelectionScreen>(); owner.enabled=false;
        }
        var canvas=owner.GetComponentInParent<Canvas>(true).rootCanvas;
        bool canvasEnabled=canvas.enabled;
        float fixedDelta=Time.fixedDeltaTime;
        var title=canvas.GetComponentInChildren<TitleScreen>(true);
        bool titleEnabled=title!=null && title.enabled;
        if(title!=null) title.enabled=false;
        bool modeActive=owner.gameObject.activeSelf;
        var group=owner.GetComponent<CanvasGroup>();
        bool groupInteractable=group!=null && group.interactable;
        owner.gameObject.SetActive(true);
        if(group!=null) group.interactable=true;
        var modeButtons=owner.GetComponentsInChildren<Button>();
        var eventSystem=EventSystem.current;
        var previousFocus=eventSystem != null ? eventSystem.currentSelectedGameObject : null;
        GameObject testEventSystem=null;
        if(Application.isPlaying && eventSystem==null)
        {
            testEventSystem=new GameObject("EventSystem_SelectionCheck", typeof(EventSystem));
            eventSystem=testEventSystem.GetComponent<EventSystem>();
        }
        TrainingRoom room=null;
        try
        {
            room=TrainingRoom.Open(owner);
            if(room==null) throw new Exception("Training entry did not create a room.");
            if (!Application.isPlaying)
                typeof(TrainingRoom).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(room, null);
            var page=room.GetComponentInChildren<TrainingCharacterSelect>();
            if(page==null || !page.gameObject.activeInHierarchy || canvas.enabled)
                throw new Exception("Training entry did not show selection and hide the mode canvas.");
            if(owner.gameObject.activeInHierarchy || modeButtons.Any(button => button.IsActive()))
                throw new Exception("Hidden mode buttons still accept input.");
            page.StartTraining(); if(room.InArena) throw new Exception("Unselected player started training.");
            page.PreviewKain(); if(!page.kainArtwork.activeSelf || !page.kainName.activeSelf || page.readyStamp.activeSelf || page.selecting.activeSelf) throw new Exception("Hover state is invalid.");
            page.EndPreview(); if(page.kainArtwork.activeSelf || page.kainName.activeSelf || !page.selecting.activeSelf) throw new Exception("Preview did not clear.");
            page.PreviewVesper();
            if(!page.vesperArtwork.activeSelf || !page.vesperName.activeSelf || page.kainArtwork.activeSelf
                || page.readyStamp.activeSelf || page.vesperPortraitSelected.activeSelf || page.selecting.activeSelf)
                throw new Exception("Vesper hover must show the poster without confirming.");
            page.EndVesperPreview();
            if(page.vesperArtwork.activeSelf || page.vesperName.activeSelf || !page.selecting.activeSelf)
                throw new Exception("Vesper hover did not clear.");
            page.SelectKain();
            if(!page.startButton.interactable || !page.readyStamp.activeSelf || !page.kainName.activeSelf || page.selecting.activeSelf) throw new Exception("Confirmed selection did not become ready.");
            page.PreviewKain(); page.SelectKain();
            if(room.WarriorSelected || page.readyStamp.activeSelf || page.portraitSelected.activeSelf || page.startButton.interactable)
                throw new Exception("Second click did not cancel readiness.");
            if(!page.kainArtwork.activeSelf || page.selecting.activeSelf)
                throw new Exception("Cancelled selection must keep the hovered preview.");
            page.StartTraining(); room.EnterRoom(); if(room.InArena) throw new Exception("Cancelled player started training.");
            page.EndPreview(); if(page.kainArtwork.activeSelf || !page.selecting.activeSelf) throw new Exception("Cancelled preview did not clear.");
            page.SelectKain();
            if(!room.WarriorSelected || !page.startButton.interactable) throw new Exception("Could not reselect after cancellation.");
            Canvas.ForceUpdateCanvases();
            foreach(var button in page.GetComponentsInChildren<Button>())
                foreach(var direction in new[] {Vector3.up,Vector3.down,Vector3.left,Vector3.right})
                {
                    var next=button.FindSelectable(direction);
                    if(next!=null && !next.transform.IsChildOf(page.transform))
                        throw new Exception("Navigation escaped selection: "+button.name+" -> "+next.name);
                }
            if(Application.isPlaying)
            {
                var portrait=page.transform.Find("Panel_Content/Button_Kain").gameObject;
                var pointer=new PointerEventData(eventSystem) { button=PointerEventData.InputButton.Left };
                // A second mouse click cancels; the next click confirms and moves Submit focus.
                ExecuteEvents.Execute(portrait,pointer,ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(portrait,pointer,ExecuteEvents.pointerClickHandler);
                if(room.WarriorSelected || page.startButton.interactable)
                    throw new Exception("Portrait mouse click did not cancel selection.");
                ExecuteEvents.Execute(portrait,pointer,ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(portrait,pointer,ExecuteEvents.pointerClickHandler);
                if(!room.WarriorSelected || eventSystem.currentSelectedGameObject!=page.startButton.gameObject)
                    throw new Exception("Portrait confirmation did not focus START MATCH.");
                ExecuteEvents.Execute(eventSystem.currentSelectedGameObject,new BaseEventData(eventSystem),ExecuteEvents.submitHandler);
            }
            else page.StartTraining();
            if(!room.InArena || !room.BotEnabled || page.gameObject.activeSelf)
                throw new Exception("Training/COM did not start with selection hidden.");
            CheckNoStartingUltimate(room);
            var combat=room.Simulation.state;
            if(combat.phase!=1 || combat.countdown!=3) throw new Exception("Training must start with a three-second countdown.");
            float startX=combat.players[0].x, enemyX=combat.players[1].x;
            var heldInput=new Controls(1,ArenaSimulation.Attack | ArenaSimulation.Jump);
            for(int tick=0;tick<5;tick++) room.Step(heldInput,.5f);
            if(combat.phase!=1 || combat.players[0].x!=startX || combat.players[1].x!=enemyX
                || combat.players[0].action!=0 || combat.players[1].damage!=0 || combat.time!=0)
                throw new Exception("Countdown allowed player/COM movement or combat.");
            room.Step(heldInput,.5f);
            if(combat.phase!=2 || combat.players[0].x!=startX)
                throw new Exception("Countdown did not unlock at three seconds.");
            room.Step(new Controls(1,0),1f/60);
            if(combat.players[0].x<=startX) throw new Exception("Player remained locked after countdown.");
            room.ReturnToSelection();
            if(room.InArena || !page.gameObject.activeInHierarchy || !room.WarriorSelected
                || !page.readyStamp.activeSelf || !page.portraitSelected.activeSelf || !page.startButton.interactable)
                throw new Exception("Return did not restore the selection screen and readiness.");
            if(Application.isPlaying && eventSystem.currentSelectedGameObject!=page.startButton.gameObject)
                throw new Exception("Return did not restore START MATCH keyboard focus.");
            var vesperTile = page.transform.Find("Panel_Content/Button_Vesper")?.GetComponent<Button>();
            if(vesperTile==null) throw new Exception("Vesper is missing from the training roster.");
            if (vesperTile.onClick.GetPersistentMethodName(0) != nameof(TrainingCharacterSelect.SelectVesper))
                throw new Exception("Vesper portrait is not bound to selection.");
            if (Application.isPlaying) vesperTile.onClick.Invoke();
            else page.SelectVesper();
            if(!room.SelectionReady || room.WarriorSelected || !page.startButton.interactable
                || !page.vesperArtwork.activeSelf || !page.vesperName.activeSelf || !page.vesperPortraitSelected.activeSelf
                || !page.readyStamp.activeSelf || page.kainArtwork.activeSelf || page.portraitSelected.activeSelf)
                throw new Exception("Vesper selection did not replace Kain.");
            page.StartTraining();
            CheckComRoster(room,1);
            room.ReturnToSelection();
            if(room.SelectedJob!=ArenaSimulation.VesperJob || !page.startButton.interactable
                || !page.vesperArtwork.activeSelf || !page.vesperPortraitSelected.activeSelf || !page.readyStamp.activeSelf)
                throw new Exception("Returning from training dropped Vesper selection.");
            var orinTile = page.transform.Find("Panel_Content/Button_Orin")?.GetComponent<Button>();
            if (orinTile == null || orinTile.onClick.GetPersistentMethodName(0) != nameof(TrainingCharacterSelect.SelectOrin))
                throw new Exception("Orin portrait is not bound to selection.");
            if (Application.isPlaying) orinTile.onClick.Invoke();
            else page.SelectOrin();
            if (!room.SelectionReady || !page.orinArtwork.activeSelf || !page.orinName.activeSelf
                || !page.orinPortraitSelected.activeSelf || page.vesperPortraitSelected.activeSelf)
                throw new Exception("Orin did not take the selection slot from Vesper.");
            page.StartTraining();
            if (!room.InArena || room.Simulation.state.players[0].job != ArenaSimulation.OrinJob)
                throw new Exception("Orin did not enter local training.");
            CheckNoStartingUltimate(room);
            // Model a player who earned the core before restarting training.
            room.Simulation.state.players[0].ultimate = true;
            room.ResetTraining();
            CheckNoStartingUltimate(room);
            room.ReturnToSelection();
            page.SelectOrin();
            page.PreviewRuan();
            if(!page.ruanArtwork.activeSelf || page.ruanPortraitSelected.activeSelf || page.startButton.interactable)
                throw new Exception("Ruan hover must preview the portrait without confirming.");
            page.EndRuanPreview();
            var ruanTile = page.transform.Find("Panel_Content/Button_Ruan")?.GetComponent<Button>();
            if (ruanTile == null || ruanTile.onClick.GetPersistentMethodName(0) != nameof(TrainingCharacterSelect.SelectRuan))
                throw new Exception("Ruan portrait is not bound to selection.");
            if (Application.isPlaying) ruanTile.onClick.Invoke();
            else page.SelectRuan();
            if (!room.SelectionReady || !page.ruanArtwork.activeSelf || !page.ruanName.activeSelf
                || !page.ruanPortraitSelected.activeSelf || page.orinPortraitSelected.activeSelf)
                throw new Exception("Ruan selection did not show the poster, title and border.");
            page.StartTraining();
            if (!room.InArena || room.Simulation.state.players[0].job != ArenaSimulation.RuanJob)
                throw new Exception("Ruan did not enter local training.");
            CheckNoStartingUltimate(room);
            room.ReturnToSelection();
            page.SelectRuan();
            page.PreviewTaek();
            if (!page.taekArtwork.activeSelf || !page.taekName.activeSelf || page.taekPortraitSelected.activeSelf || page.startButton.interactable)
                throw new Exception("Taek hover must preview the poster without confirming.");
            page.EndTaekPreview();
            var taekTile = page.transform.Find("Panel_Content/Button_Taek")?.GetComponent<Button>();
            if (taekTile == null || taekTile.onClick.GetPersistentMethodName(0) != nameof(TrainingCharacterSelect.SelectTaek))
                throw new Exception("Taek portrait is not bound to selection.");
            if (Application.isPlaying) taekTile.onClick.Invoke();
            else page.SelectTaek();
            if (!room.SelectionReady || !page.taekArtwork.activeSelf || !page.taekPortraitSelected.activeSelf)
                throw new Exception("Taek selection must confirm the featured artwork and portrait.");
            page.StartTraining();
            if (!room.InArena || room.Simulation.state.players[0].job != ArenaSimulation.TaekJob)
                throw new Exception("Taek did not enter local training.");
            CheckComRoster(room,1);
            room.ReturnToSelection();
            page.SelectTaek();
            CheckComButton(page,1,true);
            CheckComButton(page,1,false);
            CheckComButton(page,1,true);
            page.AddCom4();
            page.StartTraining();
            if (room.InArena || !page.emptySlots[0].activeSelf || page.comSlots[0].activeSelf)
                throw new Exception("P4 must not fill P3 or confirm P1.");
            page.SelectKain();
            page.StartTraining();
            CheckComRoster(room,1,3);
            room.ReturnToSelection();
            CheckComButton(page,0,true);
            page.StartTraining();
            CheckComRoster(room,1,2,3);
            var roster = room.Simulation.state.players.Select(p => p.job).ToArray();
            room.SetBot(false);
            room.SetBot(true);
            if (!room.Simulation.state.players.Select(p => p.job).SequenceEqual(roster))
                throw new Exception("Dummy toggle rerolled the roster.");
            room.ReturnToSelection();
            CheckComButton(page,0,false);
            page.RemoveCom3();
            if (!room.WarriorSelected || !page.readyStamp.activeSelf || !page.startButton.interactable)
                throw new Exception("Removing a COM changed P1 readiness.");
            page.StartTraining();
            CheckComRoster(room,1,3);
            room.ReturnToSelection();
            CheckComButton(page,1,false);
            page.StartTraining();
            CheckComRoster(room,1);
            room.ReturnToSelection();
            CheckComButton(page,0,true);
            page.StartTraining();
            CheckComRoster(room,1,2);
            UnityEngine.Object.DestroyImmediate(room.gameObject); room=null;
            if(Application.isPlaying && (!canvas.enabled || !owner.gameObject.activeSelf || modeButtons.Any(button => !button.IsActive())))
                throw new Exception("Closing training did not restore the mode screen and its buttons.");
        }
        finally
        {
            if(room!=null) UnityEngine.Object.DestroyImmediate(room.gameObject);
            canvas.enabled=canvasEnabled;
            Time.fixedDeltaTime=fixedDelta;
            if(group!=null) group.interactable=groupInteractable;
            owner.gameObject.SetActive(modeActive);
            if(title!=null) title.enabled=titleEnabled;
            if(root!=null) UnityEngine.Object.DestroyImmediate(root);
            if(eventSystem!=null) eventSystem.SetSelectedGameObject(previousFocus);
            if(testEventSystem!=null) UnityEngine.Object.DestroyImmediate(testEventSystem);
        }
        Debug.Log("Character selection checks passed: actual entry, preview, ready, cancellation, reselection, start gate, COM, screen hide, return readiness portrait-click Submit focus, hidden-mode navigation isolation and mode restoration.");
    }
}
