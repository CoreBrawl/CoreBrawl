using System;
using System.IO;
using CoreBrawl;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using System.Linq;
using UnityEngine;

public sealed class BattleHudNumberImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/BattleHud/")) return;
        var importer=(TextureImporter)assetImporter;
        bool atlas=assetPath.EndsWith("Image_FighterMarkers.png") || assetPath.EndsWith("Image_StockOrbs.png");
        // These sheets are sampled by UV, so avoid slicing each ink speck into a separate sprite.
        importer.textureType=atlas ? TextureImporterType.Default : TextureImporterType.Sprite;
        importer.mipmapEnabled=atlas; importer.alphaIsTransparency=true;
        if (atlas)
        {
            importer.filterMode=FilterMode.Trilinear;
            importer.mipMapBias=-.65f;
        }
        importer.npotScale=TextureImporterNPOTScale.None;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.maxTextureSize=atlas ? 512 : 4096;
        importer.isReadable=assetPath.EndsWith("Image_Numbers.png");
    }
    void OnPostprocessTexture(Texture2D texture)
    {
        if(!assetPath.EndsWith("BattleHud/Image_Numbers.png")) return;
        // Preserve the generated glyph alpha; white RGB allows damage-color tinting.
        var pixels=texture.GetPixels32();
        for(int i=0;i<pixels.Length;i++) pixels[i]=new Color32(255,255,255,pixels[i].a);
        texture.SetPixels32(pixels); texture.Apply(false);
    }
}

public static class BattleHudSetup
{
    const string path="Assets/Resources/BattleHud/Image_Numbers.png";
    internal static void Poll()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists("Temp/BattleHud.request")) return;
        File.Delete("Temp/BattleHud.request");
        try { Build(); File.WriteAllText("Temp/BattleHud.result","PASS"); }
        catch(Exception e) { File.WriteAllText("Temp/BattleHud.result",e.ToString()); Debug.LogException(e); }
    }
    [MenuItem("Core Brawl/Build Battle HUD Glyphs")]
    public static void Build()
    {
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var regions=new SpriteRect[BattleHudArt.characters.Length];
        var pixels=texture.GetPixels32();
        int cellWidth=texture.width/4, cellHeight=texture.height/4;
        for(int i=0;i<regions.Length;i++)
        {
            int x0=i%4*cellWidth,y0=(3-i/4)*cellHeight;
            int left=x0+cellWidth,right=x0,bottom=y0+cellHeight,top=y0;
            for(int y=y0;y<y0+cellHeight;y++)
            for(int x=x0;x<x0+cellWidth;x++)
            {
                if(pixels[y*texture.width+x].a<128) continue;
                left=Math.Min(left,x); right=Math.Max(right,x); bottom=Math.Min(bottom,y); top=Math.Max(top,y);
            }
            if(right<=left || top<=bottom) throw new Exception("Empty glyph "+i);
            regions[i]=new SpriteRect {name="Glyph_"+i,spriteID=GUID.Generate(),rect=new Rect(left,bottom,right-left+1,top-bottom+1),pivot=new Vector2(.5f,.5f)};
        }
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.spriteImportMode=SpriteImportMode.Multiple;
var factories=new SpriteDataProviderFactories(); factories.Init();
        var provider=factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        provider.SetSpriteRects(regions);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(regions.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
        RunChecks();
    }
    [MenuItem("Core Brawl/Check Battle HUD")]
    public static void RunChecks()
    {
        void Check(bool value,string message) { if(!value) throw new Exception(message); }
        Check(new BattleHudArt().IsReady,"HUD assets load");
        Check(BattleHudArt.Damage(42.6f)=="42.6%","Damage decimal is invariant");
        Check(BattleHudArt.Damage(-1)=="0.0%","Negative damage is clamped");
        Check(BattleHudArt.Clock(59.9f)=="00:59" && BattleHudArt.Clock(60)=="01:00" && BattleHudArt.Clock(6000)=="100:00","Timer rollover");
        Check(Resources.Load<Shader>("BattleHud/Shader_PanelBreak") != null,"Panel fracture shader");
        for (int slot=0; slot<4; slot++)
        {
            Check(BattleHudArt.MarkerIndex(slot,true,false)==slot,"LAN player stamp");
            Check(BattleHudArt.MarkerIndex(slot,false,true)==(slot==0 ? 0 : slot+3),"Training stamp by slot");
            Check(BattleHudArt.MarkerIndex(slot,false,false)==(slot==0 ? 0 : 7),"Dummy stamp");
        }
        int[] jobs = { 0,ArenaSimulation.VesperJob,ArenaSimulation.OrinJob,ArenaSimulation.RuanJob,ArenaSimulation.TaekJob };
        for (int i=0; i<jobs.Length; i++) Check(BattleHudArt.OrbIndex(jobs[i])==i,"Stock palette");
        foreach (int count in new[]{1,2,3,12})
        for (int i=0; i<count; i++)
        {
            var orb = BattleHudArt.OrbRect(i,count);
            Check(orb.xMin>=264 && orb.xMax<=360 && orb.yMin>=644 && orb.yMax<=670,"Stock layout");
            if (i>0) Check(!orb.Overlaps(BattleHudArt.OrbRect(i-1,count)),"Stock spacing");
        }
        CheckEliminations();
        Check(Mathf.Approximately(BattleHudArt.Width("11.1%",40),BattleHudArt.Width("88.8%",40)),"Stable digit advances");
        foreach(var value in new[]{"0.0%","9999.9%","100:00","×12","∞"})
            foreach(char c in value) Check(BattleHudArt.characters.Contains(c.ToString()),"Supported glyph: "+c);
        Check(BattleHudArt.CountdownPose(0,1).y==0 && BattleHudArt.CountdownPose(1,1).y==0,"Countdown fades at beat boundaries");
        Check(BattleHudArt.CountdownPose(.2f,1)==Vector2.one,"Countdown settles without overshoot");
        Check(BattleHudArt.CountdownPose(.65f,.65f).y==0,"Brawl banner clears at combat start");
        InkArenaChecks.RunChecks();
        WarriorTrainingChecks.RunChecks();
        Debug.Log("Battle HUD checks PASS");
    }

    static void CheckEliminations()
    {
        var sim = new ArenaSimulation();
        sim.state.map = InkArenaLayout.MapId;
        sim.StartMatch(4);
        sim.state.phase = 2;
        var players = sim.state.players;
        players[1].x = InkArenaLayout.RingoutX+1;
        players[2].stocks = players[3].stocks = 1;
        players[2].x = players[3].x = InkArenaLayout.RingoutX+1;
        sim.Tick(1f/60,new Controls[4]);
        var snapshot = LanArenaSession.DecodeSnapshot(LanArenaSession.EncodeSnapshot(sim.state));
        if (snapshot.phase!=2 || snapshot.players[1].stocks!=2 || snapshot.players[2].stocks!=0 ||
            snapshot.players[3].stocks!=0 || !snapshot.ringouts.Select(r=>r.eliminatedSeat).SequenceEqual(new[]{0,3,4}))
            throw new Exception("Only final ring-outs should break panels, including simultaneous LAN eliminations");
        sim.StartMatch();
        sim.state.phase = 2;
        sim.Eliminate(1);
        sim.Tick(1f/60,default,default);
        if (sim.state.ringouts.Count!=0) throw new Exception("Reset and disconnect must not break panels");
        sim.StartMatch();
        sim.state.phase = 2;
        sim.state.players[0].stocks = 1;
        sim.state.players[0].y = sim.RingoutTop+1;
        sim.Tick(1f/60,default,default);
        if (sim.state.phase!=3 || sim.state.ringouts.Single().eliminatedSeat!=1)
            throw new Exception("GAME SET and the losing panel must share the last ring-out");
    }
}
