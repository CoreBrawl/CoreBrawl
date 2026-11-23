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
        if(importer.textureType!=TextureImporterType.Sprite) importer.textureType=TextureImporterType.Sprite;
        importer.mipmapEnabled=false; importer.alphaIsTransparency=true;
        importer.npotScale=TextureImporterNPOTScale.None;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.maxTextureSize=4096;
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

[InitializeOnLoad]
public static class BattleHudSetup
{
    const string path="Assets/Resources/BattleHud/Image_Numbers.png";
    static BattleHudSetup() { EditorApplication.update+=Poll; }
    static void Poll()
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
        Check(BattleHudArt.Lives(12,false)=="×12" && BattleHudArt.Lives(-1,false)=="×0" && BattleHudArt.Lives(3,true)=="∞","Variable and unlimited stocks");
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
}
