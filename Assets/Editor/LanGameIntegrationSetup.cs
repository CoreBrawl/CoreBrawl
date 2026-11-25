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
            var content=root.transform.Find("Panel_Content");
            foreach(string name in new[]{"Panel_COM","Panel_Unused3","Panel_Unused4"}) UnityEngine.Object.DestroyImmediate(content.Find(name).gameObject);
            var template=content.Find("Panel_Player1").gameObject;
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
                page.ready[i]=slot.transform.Find("Image_Ready").gameObject;
                var selecting=slot.transform.Find("Image_Selecting"); if(selecting!=null) UnityEngine.Object.DestroyImmediate(selecting.gameObject);
                var dots=new GameObject("Image_Waiting",typeof(RectTransform),typeof(Image)); dots.transform.SetParent(slot.transform,false);
                var dr=(RectTransform)dots.transform; dr.anchorMin=dr.anchorMax=new Vector2(.5f,.5f); dr.sizeDelta=new Vector2(81,25);
                dots.GetComponent<Image>().sprite=labels.First(s=>s.name=="Dots"); dots.GetComponent<Image>().raycastTarget=false;
                page.waiting[i]=dots;
                page.captions[i]=Text(slot.transform,"Text_Connection",new Vector2(120,-180),new Vector2(330,30));
                page.captions[i].fontSize=18;
                page.hostBadges[i]=Badge(slot.transform,"Panel_HostBadge","HOST",new Vector2(82,-14),new Color(.07f,.065f,.055f),new Color(.98f,.91f,.77f));
                page.youBadges[i]=Badge(slot.transform,"Panel_YouBadge","YOU",new Vector2(i==0?185:82,-14),new Color(1,.27f,.025f),new Color(.07f,.065f,.055f));
                page.hostBadges[i].SetActive(false); page.youBadges[i].SetActive(false);
                page.artwork[i].SetActive(false); page.names[i].SetActive(false); page.ready[i].SetActive(false);
            }
            var connection=Plate(content,"Panel_ConnectionCard",new Vector2(260,-584),new Vector2(310,105),new Color(.07f,.065f,.055f));
            Plate(connection,"Image_Accent",Vector2.zero,new Vector2(5,105),new Color(1,.27f,.025f));
            page.addressTitle=Text(connection,"Text_AddressTitle",new Vector2(16,-10),new Vector2(218,22));
            page.addressTitle.text="HOST IP / JOIN ADDRESS"; page.addressTitle.fontSize=14; page.addressTitle.color=new Color(1,.38f,.1f); page.addressTitle.alignment=TextAnchor.MiddleLeft;
            page.playerCount=Text(connection,"Text_PlayerCount",new Vector2(246,-10),new Vector2(51,22)); page.playerCount.fontSize=17; page.playerCount.color=Color.white;
            page.address=Text(connection,"Text_HostAddress",new Vector2(16,-36),new Vector2(282,59));
            page.address.text="192.168.0.100"; page.address.fontSize=26; page.address.color=new Color(.98f,.94f,.85f); page.address.alignment=TextAnchor.MiddleLeft;
            page.address.resizeTextForBestFit=true; page.address.resizeTextMinSize=12; page.address.resizeTextMaxSize=26;
            var portrait=content.Find("Button_Kain").GetComponent<Button>();
            Wire(portrait,page.SelectKain); Wire(content.Find("Button_Back").GetComponent<Button>(),page.Back); Wire(page.startButton,page.StartMatch);
            var trigger=portrait.GetComponent<EventTrigger>(); trigger.triggers.Clear();
            Trigger(trigger,EventTriggerType.PointerEnter,page.PreviewKain); Trigger(trigger,EventTriggerType.PointerExit,page.EndPreview);
            Trigger(trigger,EventTriggerType.Select,page.PreviewKain); Trigger(trigger,EventTriggerType.Deselect,page.EndPreview);
            UnityEngine.Object.DestroyImmediate(old);
            PrefabUtility.SaveAsPrefabAsset(root,folder+"Canvas_LanCharacterSelect.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        RunChecks(); AssetDatabase.SaveAssets();
    }
    static Transform Plate(Transform parent,string name,Vector2 position,Vector2 size,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform; rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1); rect.anchoredPosition=position; rect.sizeDelta=size;
        var image=go.GetComponent<Image>(); image.color=color; image.raycastTarget=false;
        return go.transform;
    }
    static GameObject Badge(Transform parent,string name,string caption,Vector2 position,Color background,Color foreground)
    {
        var plate=Plate(parent,name,position,new Vector2(94,34),background);
        // Use the existing torn frame so the badge belongs to the printed poster artwork.
        var frame=Plate(plate,"Image_InkEdge",Vector2.zero,new Vector2(94,34),foreground).GetComponent<Image>();
        frame.sprite=AssetDatabase.LoadAllAssetsAtPath(folder+"Image_PlayerSlotFrame.png").OfType<Sprite>().First();
        var label=Text(plate,"Text_Role",new Vector2(5,-2),new Vector2(84,29)); label.text=caption; label.fontSize=23; label.color=foreground;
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
