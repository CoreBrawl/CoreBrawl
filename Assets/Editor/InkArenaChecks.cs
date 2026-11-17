using System;
using System.Collections.Generic;
using System.IO;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

public static class InkArenaChecks
{
    [MenuItem("Core Brawl/Check A-B Arena Comparison")]
    public static void RunChecks()
    {
        var passed=new List<string>();
        void Check(bool ok,string message) { if(!ok) throw new Exception("Ink arena: "+message); passed.Add(message); }
        var original=new WarriorSprite(); var ink=new WarriorSprite("TrainingInk/Sprite_InkWarrior");
        Check(original.IsValid,"A original sprites remain loadable");
        Check(ink.IsValid,"B sprites contain 24 frames and 7 tags");
        Check(ink.FrameAt("Slash",.245f,false)==15,"B slash contact uses the same combat timing as A");
        Check(ink.FrameAt("DashSlash",.205f,false)==20,"B rush contact uses the same combat timing as A");
        var backdrop=Resources.Load<Texture2D>("TrainingInk/Arena_Background");
        var stage=Resources.Load<Texture2D>("TrainingInk/Arena_Stage");
        Check(backdrop!=null && stage!=null,"separate background and foreground load");
        Check(stage.width==1671 && stage.height==941,"foreground dimensions match collision measurements");
        var platforms=ArenaSimulation.Platforms(InkArenaLayout.MapId,0);
        Check(platforms.Count==4,"B has four physical platforms");
        Check(Mathf.Abs(platforms[0].y+2)<.001f && Mathf.Abs(platforms[0].w-15)<.001f,"B ground preserves spawn and movement scale");
        float[] expectedTop={519,323,350,255};
        for(int i=0;i<platforms.Count;i++)
        {
            var platform=platforms[i];
            var point=InkArenaLayout.World(platform.x,platform.y);
            Check(Mathf.Abs(point.y-expectedTop[i]*720/941)<.01f,"surface "+i+" aligns with illustration");
            var sim=new ArenaSimulation { training=true }; sim.state.map=InkArenaLayout.MapId; sim.StartMatch(); sim.state.phase=2;
            var p=sim.state.players[0]; p.x=platform.x; p.y=platform.y+1; p.vy=-1; p.invincible=0;
            sim.state.players[1].x=6;
            for(int f=0;f<12;f++) sim.Tick(1f/60,default,default);
            Check(p.grounded && Mathf.Abs(p.y-.65f-platform.y)<.001f,"fighter lands on illustrated surface "+i);
        }
        var a=ArenaSimulation.Platforms(0,0);
        Check(a.Count==4 && a[1].x==-4.8f && a[1].y==.5f && a[3].y==3,"A platform layout remains unchanged");
        var simCombat=new ArenaSimulation {training=true}; simCombat.state.map=InkArenaLayout.MapId; simCombat.StartMatch(); simCombat.state.phase=2;
        for(int i=0;i<2;i++) { var p=simCombat.state.players[i]; p.x=i; p.y=-1.35f; p.grounded=true; p.invincible=0; }
        simCombat.Tick(1f/60,new Controls(0,ArenaSimulation.Attack),default);
        for(int f=0;f<16;f++) simCombat.Tick(1f/60,default,default);
        Check(simCombat.state.players[1].damage==13,"warrior slash deals 13 damage on B map");
        Directory.CreateDirectory("Builds"); File.WriteAllLines("Builds/ink-arena-checks.txt",passed);
        Debug.Log("Ink arena: "+passed.Count+" checks passed.");
    }
    public static void PrepareAndBuild()
    {
        AssetDatabase.Refresh();
        foreach(string name in new[]{"Arena_Background","Arena_Stage","Sprite_InkWarrior"})
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/TrainingInk/"+name+".png");
            importer.textureType=TextureImporterType.Default; importer.npotScale=TextureImporterNPOTScale.None;
            importer.filterMode=FilterMode.Bilinear; importer.wrapMode=TextureWrapMode.Clamp;
            importer.mipmapEnabled=false; importer.alphaIsTransparency=name!="Arena_Background";
            importer.textureCompression=TextureImporterCompression.Uncompressed; importer.maxTextureSize=2048;
            importer.SaveAndReimport();
        }
        AssetDatabase.SaveAssets();
        CoreBrawlBuild.Build();
    }
}
