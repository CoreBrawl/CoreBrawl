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
using UnityEngine.InputSystem.UI;

[InitializeOnLoad]
public static class LanGameIntegrationSetup
{
    const string folder="Assets/Resources/CharacterSelect/";
    static LanGameIntegrationSetup() { EditorApplication.update+=Poll; }
    static void Poll()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists("Temp/LanGame.request")) return;
        string command=File.ReadAllText("Temp/LanGame.request").Trim();
        File.Delete("Temp/LanGame.request");
        try { Build(); if(command=="player") CoreBrawlBuild.Build(); File.WriteAllText("Temp/LanGame.result","PASS"); }
        catch(Exception e) { File.WriteAllText("Temp/LanGame.result",e.ToString()); Debug.LogException(e); }
    }
    [MenuItem("Core Brawl/Build LAN Character Selection")]
    public static void Build()
    {
        BuildPrefab();
        RunCombatChecks();
    }
    // Keep the roster-only path independent of combat setup, which saves unrelated art assets.
    [MenuItem("Core Brawl/Build LAN Selection Prefab Only")]
    public static void BuildPrefab()
    {
        ImportBadge("Image_HostBorderBadge.png"); ImportBadge("Image_YouBorderBadge.png");
        var source=AssetDatabase.LoadAssetAtPath<TrainingCharacterSelect>(folder+"Canvas_TrainingCharacterSelect.prefab");
        var root=UnityEngine.Object.Instantiate(source.gameObject);
        try
        {
            root.name="Canvas_LanCharacterSelect";
            var events=new GameObject("EventSystem_Lan",typeof(EventSystem),typeof(InputSystemUIInputModule));
            events.transform.SetParent(root.transform,false);
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            var old=root.GetComponent<TrainingCharacterSelect>();
            var page=root.AddComponent<LanCharacterSelect>();
            page.startButton=old.startButton; page.startEnabled=old.startEnabled; page.startDisabled=old.startDisabled; page.selected=old.portraitSelected;
            page.vesperSelected=old.vesperPortraitSelected;
            page.orinSelected=old.orinPortraitSelected;
            page.ruanSelected=old.ruanPortraitSelected;
            page.taekSelected=old.taekPortraitSelected;
            var content=root.transform.Find("Panel_Content");
            foreach(string name in new[]{"Panel_COM","Panel_Unused3","Panel_Unused4"}) UnityEngine.Object.DestroyImmediate(content.Find(name).gameObject);
            var template=content.Find("Panel_Player1").gameObject;
            page.vesperArtwork=new GameObject[4]; page.vesperNames=new GameObject[4];
            page.orinArtwork=new GameObject[4]; page.orinNames=new GameObject[4];
            page.ruanArtwork=new GameObject[4]; page.ruanNames=new GameObject[4];
            page.taekArtwork=new GameObject[4]; page.taekNames=new GameObject[4];
            page.artwork=new GameObject[4]; page.names=new GameObject[4]; page.ready=new GameObject[4]; page.waiting=new GameObject[4]; page.captions=new Text[4];
            page.hostBadges=new GameObject[4]; page.youBadges=new GameObject[4];
            var labels=AssetDatabase.LoadAllAssetsAtPath(folder+"Image_LabelAtlas.png").OfType<Sprite>().ToArray();
            var panels=new GameObject[4]; panels[0]=template;
            for(int i=1;i<4;i++) panels[i]=UnityEngine.Object.Instantiate(template,content);
            for(int i=0;i<4;i++)
            {
                var slot=panels[i];
                slot.name="Panel_Player"+(i+1);
                var rect=(RectTransform)slot.transform; rect.anchoredPosition=new Vector2(80+i%2*563,-110-i/2*234);
                slot.transform.Find("Image_Player").GetComponent<Image>().sprite=labels.First(s=>s.name=="P"+(i+1));
                page.artwork[i]=slot.transform.Find("Panel_Artwork").gameObject;
                page.names[i]=slot.transform.Find("Image_Name").gameObject;
                page.vesperArtwork[i]=slot.transform.Find("Panel_VesperArtwork").gameObject;
                page.vesperNames[i]=slot.transform.Find("Image_VesperName").gameObject;
                page.orinArtwork[i]=slot.transform.Find("Panel_OrinArtwork").gameObject;
                page.orinNames[i]=slot.transform.Find("Image_OrinName").gameObject;
                page.ruanArtwork[i]=slot.transform.Find("Panel_RuanArtwork").gameObject;
                page.ruanNames[i]=slot.transform.Find("Image_RuanName").gameObject;
                page.taekArtwork[i]=slot.transform.Find("Panel_TaekArtwork").gameObject;
                page.taekNames[i]=slot.transform.Find("Image_TaekName").gameObject;
                page.ready[i]=slot.transform.Find("Image_Ready").gameObject;
                var selecting=slot.transform.Find("Image_Selecting"); if(selecting!=null) UnityEngine.Object.DestroyImmediate(selecting.gameObject);
                var dots=new GameObject("Image_Waiting",typeof(RectTransform),typeof(Image)); dots.transform.SetParent(slot.transform,false);
                var dr=(RectTransform)dots.transform; dr.anchorMin=dr.anchorMax=new Vector2(.5f,.5f); dr.sizeDelta=new Vector2(81,25);
                dots.GetComponent<Image>().sprite=labels.First(s=>s.name=="Dots"); dots.GetComponent<Image>().raycastTarget=false;
                page.waiting[i]=dots;
                page.captions[i]=Text(slot.transform,"Text_Connection",new Vector2(120,-180),new Vector2(330,30));
                page.captions[i].fontSize=18;
                page.hostBadges[i]=Badge(slot.transform,"Image_HostBadge","Image_HostBorderBadge.png",new Vector2(8,-74));
                page.youBadges[i]=Badge(slot.transform,"Image_YouBadge","Image_YouBorderBadge.png",new Vector2(8,i==0?-116:-74));
                page.hostBadges[i].SetActive(false); page.youBadges[i].SetActive(false);
                page.artwork[i].SetActive(false); page.names[i].SetActive(false); page.ready[i].SetActive(false);
            }
            var address=new GameObject("Panel_HostAddress",typeof(RectTransform)); address.transform.SetParent(content,false);
            page.address=(RectTransform)address.transform;
            page.address.anchorMin=page.address.anchorMax=page.address.pivot=new Vector2(0,1);
            page.address.anchoredPosition=new Vector2(87,-76); page.address.sizeDelta=new Vector2(211,22);
            Wire(content.Find("Button_Back").GetComponent<Button>(),page.Back);
            Wire(page.startButton,page.StartMatch);
            BindPortrait(content,"Kain",page.SelectKain,page.PreviewKain,page.EndPreview);
            BindPortrait(content,"Vesper",page.SelectVesper,page.PreviewVesper,page.EndVesperPreview);
            BindPortrait(content,"Orin",page.SelectOrin,page.PreviewOrin,page.EndOrinPreview);
            BindPortrait(content,"Ruan",page.SelectRuan,page.PreviewRuan,page.EndRuanPreview);
            BindPortrait(content,"Taek",page.SelectTaek,page.PreviewTaek,page.EndTaekPreview);
            UnityEngine.Object.DestroyImmediate(old);
            PrefabUtility.SaveAsPrefabAsset(root,folder+"Canvas_LanCharacterSelect.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        CheckSelection();
    }
    static void BindPortrait(Transform content,string fighter,UnityAction select,UnityAction preview,UnityAction endPreview)
    {
        var portrait=content.Find("Button_"+fighter).GetComponent<Button>();
        Wire(portrait,select);
        var trigger=portrait.GetComponent<EventTrigger>();
        trigger.triggers.Clear();
        Trigger(trigger,EventTriggerType.PointerEnter,preview); Trigger(trigger,EventTriggerType.PointerExit,endPreview);
        Trigger(trigger,EventTriggerType.Select,preview); Trigger(trigger,EventTriggerType.Deselect,endPreview);
    }
    static Transform Plate(Transform parent,string name,Vector2 position,Vector2 size,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform; rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1); rect.anchoredPosition=position; rect.sizeDelta=size;
        var image=go.GetComponent<Image>(); image.color=color; image.raycastTarget=false;
        return go.transform;
    }
    static void ImportBadge(string name)
    {
        string path=folder+name;
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        if(importer.textureType==TextureImporterType.Sprite && importer.spriteImportMode==SpriteImportMode.Single
            && importer.alphaIsTransparency && !importer.mipmapEnabled && importer.textureCompression==TextureImporterCompression.Uncompressed) return;
        importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
        importer.alphaIsTransparency=true; importer.mipmapEnabled=false;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }
    static GameObject Badge(Transform parent,string name,string asset,Vector2 position)
    {
        var plate=Plate(parent,name,position,new Vector2(150,50),Color.white);
        var image=plate.GetComponent<Image>();
        image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(folder+asset);
        image.preserveAspect=false;
        return plate.gameObject;
    }
    static Text Text(Transform parent,string name,Vector2 position,Vector2 size)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform; rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1); rect.anchoredPosition=position; rect.sizeDelta=size;
        var text=go.GetComponent<Text>(); text.font=Resources.Load<Font>("Training/Font_Training"); text.color=new Color(.08f,.07f,.06f); text.fontStyle=FontStyle.Bold; text.alignment=TextAnchor.MiddleCenter; text.raycastTarget=false;
        return text;
    }
    static void Wire(Button button,UnityAction action)
    { while(button.onClick.GetPersistentEventCount()>0) UnityEventTools.RemovePersistentListener(button.onClick,0); UnityEventTools.AddPersistentListener(button.onClick,action); }
    static void Trigger(EventTrigger trigger,EventTriggerType type,UnityAction action)
    { var entry=new EventTrigger.Entry {eventID=type}; UnityEventTools.AddVoidPersistentListener(entry.callback,action); trigger.triggers.Add(entry); }
    public static void RunChecks()
    {
        CheckSelection();
        CheckRuanNetwork();
        CheckTaekNetwork();
        RunCombatChecks();
    }
    [MenuItem("Core Brawl/Check LAN Character Selection")]
    public static void CheckSelection()
    {
        var page=AssetDatabase.LoadAssetAtPath<LanCharacterSelect>(folder+"Canvas_LanCharacterSelect.prefab");
        Require(page.vesperSelected!=null && page.vesperArtwork.Length==4 && page.vesperNames.Length==4
            && page.vesperArtwork.All(a=>a!=null) && page.vesperNames.All(a=>a!=null),"Vesper in every seat");
        Require(page.orinSelected!=null && !page.orinSelected.activeSelf && page.orinArtwork.Length==4 && page.orinNames.Length==4,
            "Orin selection and four seats");
        Require(page.ruanSelected!=null && !page.ruanSelected.activeSelf && page.ruanArtwork.Length==4 && page.ruanNames.Length==4,
            "Ruan selection and four seats");
        Require(page.taekSelected!=null && !page.taekSelected.activeSelf && page.taekArtwork.Length==4 && page.taekNames.Length==4,
            "Taek selection and four seats");
        for(int i=0;i<4;i++)
        {
            var seat=page.transform.Find("Panel_Content/Panel_Player"+(i+1));
            Require(page.orinArtwork[i].transform.parent==seat && !page.orinArtwork[i].activeSelf
                && page.orinArtwork[i].GetComponentInChildren<Image>(true).sprite!=null
                && page.orinNames[i].transform.parent==seat && !page.orinNames[i].activeSelf && page.orinNames[i].GetComponent<Image>().sprite!=null,
                "Orin artwork and name in seat "+(i+1));
            Require(page.ruanArtwork[i].transform.parent==seat && !page.ruanArtwork[i].activeSelf
                && page.ruanArtwork[i].GetComponentInChildren<Image>(true).sprite!=null
                && page.ruanNames[i].transform.parent==seat && !page.ruanNames[i].activeSelf && page.ruanNames[i].GetComponent<Image>().sprite!=null,
                "Ruan artwork and name in seat "+(i+1));
            Require(page.taekArtwork[i].transform.parent==seat && !page.taekArtwork[i].activeSelf
                && page.taekArtwork[i].GetComponentInChildren<Image>(true).sprite.name=="Image_TaekIllustration"
                && page.taekNames[i].transform.parent==seat && !page.taekNames[i].activeSelf
                && page.taekNames[i].GetComponent<Image>().sprite.name=="Image_TaekName",
                "Taek artwork and name in seat "+(i+1));
        }
        Require(page.address.anchoredPosition==new Vector2(87,-76) && page.address.sizeDelta==new Vector2(211,22),"Host IP under crown");
        float x=325;
        string[] fighters={"Kain","Vesper","Orin","Ruan","Taek"};
        Require(fighters.Length==LobbyRules.JobCount,"LAN portrait count");
        foreach(string fighter in fighters)
        {
            var button=page.transform.Find("Panel_Content/Button_"+fighter).GetComponent<Button>();
            Require(button.image.sprite!=null && button.image.sprite.name=="Image_"+fighter+"Portrait"
                && ((RectTransform)button.transform).anchoredPosition==new Vector2(x,-570)
                && button.onClick.GetPersistentEventCount()==1 && button.onClick.GetPersistentTarget(0)==page && button.onClick.GetPersistentMethodName(0)=="Select"+fighter,
                "LAN portrait "+fighter);
            x+=130;
            var events=button.GetComponent<EventTrigger>().triggers;
            foreach(var type in new[]{EventTriggerType.PointerEnter,EventTriggerType.PointerExit,EventTriggerType.Select,EventTriggerType.Deselect})
            {
                var entry=events.Single(e=>e.eventID==type);
                bool begin=type==EventTriggerType.PointerEnter || type==EventTriggerType.Select;
                string method=begin ? "Preview"+fighter : fighter=="Kain" ? "EndPreview" : "End"+fighter+"Preview";
                Require(entry.callback.GetPersistentTarget(0)==page && entry.callback.GetPersistentMethodName(0)==method,
                    "LAN portrait "+fighter+" "+type);
            }
        }
        Require(LanArenaSession.FighterJob(LobbyRules.Kain)==0 && LanArenaSession.FighterJob(LobbyRules.Vesper)==ArenaSimulation.VesperJob
            && LanArenaSession.FighterJob(LobbyRules.Orin)==ArenaSimulation.OrinJob
            && LanArenaSession.FighterJob(LobbyRules.Ruan)==ArenaSimulation.RuanJob
            && LanArenaSession.FighterJob(LobbyRules.Taek)==ArenaSimulation.TaekJob,"LAN lobby to arena mapping");
        Debug.Log("LAN character selection checks PASS");
    }
    [MenuItem("Core Brawl/Check LAN Ruan Authority")]
    public static void CheckRuanNetwork() => CheckMeleeNetwork(LobbyRules.Ruan);
    [MenuItem("Core Brawl/Check LAN Taek Authority")]
    public static void CheckTaekNetwork() => CheckMeleeNetwork(LobbyRules.Taek);
    static void CheckMeleeNetwork(int job)
    {
        const float dt=1f/60;
        const int guest=3;
        var seats=new LobbyRules();
        seats.Join(0); seats.Join(guest);
        bool taek=job==LobbyRules.Taek;
        string name=taek ? "Taek" : "Ruan";
        Require(seats.SetJob(guest,job) && seats.SetReady(guest,true) && seats.SetReady(0,true)
            && seats.AllReady && !seats.SetJob(guest,LobbyRules.JobCount),"guest can select "+name+" and ready up");
        var sim=new ArenaSimulation {training=true,kainCombat=true,floatingCore=true,ownerMovement=new bool[4]};
        sim.state.map=InkArenaLayout.MapId;
        sim.StartMatch(4); sim.state.phase=2;
        sim.ownerMovement[guest]=true;
        var actor=sim.state.players[guest];
        actor.job=LanArenaSession.FighterJob(seats.Jobs[guest]);
        actor.x=5; actor.y=-1.35f; actor.grounded=true; actor.invincible=0;
        var previous=LanArenaSession.DecodeSnapshot(LanArenaSession.EncodeSnapshot(sim.state));
        var inputs=new Controls[4];
        var sounds=new FighterSfx(); sounds.Reset(sim.state);
        void Tick()
        {
            bool frozen=sim.state.hitStop>0;
            actor.previous&=ArenaSimulation.Shield|ArenaSimulation.Drop;
            sim.Tick(dt,inputs);
            inputs[guest]=LanArenaSession.RemainingInput(inputs[guest],actor,frozen);
            sounds.Observe(sim.state,sim.state.fighterSounds);
        }

        inputs[guest]=LanArenaSession.Sanitize(-1,ArenaSimulation.Dash,0);
        sim.StepOwnerMovement(guest,inputs[guest],dt);
        Require(actor.action==0 && actor.face==-1,"guest sends facing without a second local dash");
        float start=actor.x;
        Tick();
        Require(actor.action==ArenaSimulation.DodgeAction && !OwnerMotion.CanMove(actor)
            && !OwnerMotion.Preserve(previous,sim.state,guest),"dash cannot be rewound by the owner");
        for(int i=0;i<20 && actor.action!=0;i++) Tick();
        float dashTravel=taek ? ArenaSimulation.TaekDashTravel : ArenaSimulation.RuanDashTravel;
        Require(Mathf.Abs(start-actor.x-dashTravel)<.01f && OwnerMotion.CanMove(actor),
            "one host dash restores movement");

        inputs[guest]=LanArenaSession.Sanitize(0,ArenaSimulation.Attack,0);
        Tick();
        sim.state.hitStop=.045f;
        inputs[guest]=LanArenaSession.Sanitize(0,ArenaSimulation.Attack,ArenaSimulation.Shield);
        for(int i=0;i<4;i++) Tick();
        Require(actor.queuedHits==1 && inputs[guest].buttons==ArenaSimulation.Shield,
            "one frozen tap queues one follow-up and preserves held buttons");
        inputs[guest]=default;
        for(int i=0;i<50 && actor.action!=0;i++) Tick();
        Require(actor.action==0 && actor.comboStep==2,"no repeated third strike");

        var victim=sim.state.players[0];
        victim.x=actor.x-2; victim.y=actor.y; victim.invincible=0;
        actor.ultimate=true; sim.state.coreOwner=guest;
        inputs[guest]=LanArenaSession.Sanitize(0,ArenaSimulation.Ultimate,0);
        for(int i=0;i<180 && actor.ultimateHits<8;i++) Tick();
        var encoded=LanArenaSession.EncodeSnapshot(sim.state);
        string encodedText=System.Text.Encoding.UTF8.GetString(encoded);
        Require(!encodedText.Contains("\"notice\"") && !encodedText.Contains("\"previous\"") && !encodedText.Contains("\"comboWindow\""),
            "LAN snapshot omits host-only fields");
        var snapshot=LanArenaSession.DecodeSnapshot(encoded);
        var caster=snapshot.players[guest];
        int summon=taek ? ArenaSimulation.TaekDragonAction : ArenaSimulation.RuanStompAction;
        Require(caster.action==summon && caster.ultimateHits==8 && caster.ultimateTarget==0 && snapshot.players[0].capturedBy==guest
            && snapshot.players[0].damage==32 && !OwnerMotion.CanMove(snapshot.players[0]) && !OwnerMotion.CanMove(caster)
            && Mathf.Abs(caster.ultimateX-snapshot.players[0].x)<.01f && Mathf.Abs(caster.ultimateY-snapshot.players[0].y)<.01f,
            name+" guest summon and host captive survive the LAN snapshot");
        var kit=FighterSfx.KitFor(actor.job);
        var clips=snapshot.fighterSounds.Select(c=>c.clip).ToArray();
        Require(clips.Count(c=>c==kit.Clip(FighterSfx.Dash))==1 &&
            clips.Count(c=>c==kit.Clip("Combo1"))==1 && clips.Count(c=>c==kit.Clip("Combo2"))==1,
            name+" dash and two buffered swings arrive once");
        var cuts=new[]{"UltimateCut","UltimateCut_2","UltimateCut_3","UltimateCut_4"};
        var expected=new[]{"UltimateStart","UltimateGrab","UltimateSpirit"}.Concat(cuts).Concat(cuts).Select(kit.Clip);
        Require(clips.Where(c=>c.StartsWith(kit.Clip("Ultimate"),StringComparison.Ordinal)).SequenceEqual(expected),
            name+" grab, summon and two flurries in order");
        sim.state.fighterSounds.Clear();
        Tick();
        Require(sim.state.fighterSounds.Count==0,name+" frozen tick after packet flush does not repeat a strike");
        Debug.Log("LAN "+name+" movement, one-tap buffering, capture and audio checks PASS");
    }
    static void RunCombatChecks()
    {
        VesperTrainingChecks.RunChecks();
        KainCombatIntegrationChecks.Run();
        var sim=new ArenaSimulation {training=true,kainCombat=true,floatingCore=true};
        sim.state.map=InkArenaLayout.MapId; sim.StartMatch(4); sim.state.phase=2;
        for(int i=0;i<4;i++) { var p=sim.state.players[i]; p.x=i==0?0:1+i*.4f; p.y=-1.35f; p.grounded=true; p.invincible=0; }
        var inputs=new Controls[4]; inputs[0]=new Controls(0,ArenaSimulation.Attack);
        sim.Tick(1f/60,inputs); inputs[0]=default;
        for(int n=0;n<15;n++) sim.Tick(1f/60,inputs);
        Require(sim.state.players.Skip(1).All(p=>p.damage==8),"Melee reaches all three opponents");
        sim.state.hitStop=0; sim.state.players[1].stocks=1; sim.state.players[1].y=-10;
        sim.Tick(1f/60,inputs); Require(sim.state.phase==2 && sim.state.players[1].stocks==0,"Elimination does not end a four-player match early");
        sim.state.players[2].stocks=1; sim.state.players[2].y=-10; sim.state.players[3].stocks=1; sim.state.players[3].y=-10;
        sim.Tick(1f/60,inputs); Require(sim.state.phase==3 && sim.state.winner==0,"Last survivor wins");
        var safe=LanArenaSession.Sanitize(float.NaN,-1,-1);
        Require(safe.move==0 && (safe.buttons&~511)==0,"Network input mask and nonfinite movement");
        var lobby=new LobbyRules(); lobby.Join(0); lobby.Join(2); lobby.SetReady(0,true);
        Require(!lobby.AllReady,"Unready guest blocks start"); lobby.SetReady(2,true); Require(lobby.AllReady,"Non-contiguous seats can start");
        Debug.Log("LAN integration checks PASS");
    }
    static void Require(bool condition,string message) { if(!condition) throw new Exception(message); }
}
