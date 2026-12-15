using System;
using System.Collections.Generic;
using System.IO;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

public static class InkArenaChecks
{
    [MenuItem("Core Brawl/Check Ink Arena")]
    public static void RunChecks()
    {
        var passed=new List<string>();
        void Check(bool ok,string message) { if(!ok) throw new Exception("Ink arena: "+message); passed.Add(message); }
        var ink=new WarriorSprite();
        Check(ink.IsValid,"Default warrior sprites contain 24 frames and 7 tags");
        CheckUltimateBackdrops(Check);
        Check(ink.FrameAt("Slash",.245f,false)==15,"Slash contact matches combat timing");
        Check(ink.FrameAt("DashSlash",.205f,false)==20,"Rush contact matches combat timing");
        var backdrop=Resources.Load<Texture2D>("TrainingInk/Arena_Background");
        var stage=Resources.Load<Texture2D>("TrainingInk/Arena_Stage");
        Check(backdrop!=null && stage!=null,"separate background and foreground load");
        var crown=Resources.Load<Sprite>("CharacterSelect/Image_HostCrown");
        var selection=Resources.Load<GameObject>("CharacterSelect/Canvas_TrainingCharacterSelect");
        Check(crown!=null && crown==selection.transform.Find("Panel_Content/Image_Crown").GetComponent<UnityEngine.UI.Image>().sprite,
            "stadium jumbotron uses the character selection crown");
        Check(stage.width==1536 && stage.height==1024 && UnityEngine.Experimental.Rendering.GraphicsFormatUtility.HasAlphaChannel(stage.graphicsFormat),
            "stadium sheet is imported at source size with transparent gaps");
        var platforms=ArenaSimulation.Platforms(InkArenaLayout.MapId,0);
        Check(platforms.Count==6,"championship ring and five floating decks");
        Check(platforms[0].y==-2 && platforms[0].w==66,"main ring extends 33 units each side at the original height");
        for(int i=0;i<platforms.Count;i++)
        {
            var platform=platforms[i];
            var rect=InkArenaLayout.Deck(platform,45);
            var feet=InkArenaLayout.World(platform.x,platform.y+.65f)+Vector2.up*33.8f;
            Check(Mathf.Abs(rect.center.x-feet.x)<.01f && Mathf.Abs(rect.yMin-feet.y)<.01f &&
                Mathf.Abs(rect.xMax-InkArenaLayout.World(platform.x+platform.w*.5f,platform.y).x)<.01f,"feet and outer edge align on deck "+i);
            var sim=new ArenaSimulation { training=true }; sim.state.map=InkArenaLayout.MapId; sim.StartMatch(); sim.state.phase=2;
            var p=sim.state.players[0]; p.x=platform.x; p.y=platform.y+1; p.vy=-1; p.invincible=0;
            sim.state.players[1].x=6;
            for(int f=0;f<12;f++) sim.Tick(1f/60,default,default);
            Check(p.grounded && Mathf.Abs(p.y-.65f-platform.y)<.001f,"fighter lands on illustrated surface "+i);
        }
        foreach(int job in new[]{0,ArenaSimulation.VesperJob,ArenaSimulation.OrinJob,ArenaSimulation.RuanJob,ArenaSimulation.TaekJob})
        {
            // Real horizontal gaps, from the inner edge of one deck to the next, starting at rest.
            foreach(int side in new[]{-1,1})
            {
                int outer=side<0 ? 1 : 2;
                Cross(0,outer,-side);
                Cross(outer,outer+2,-side);
                Cross(outer+2,5,-side);
            }
            Cross(0,5,0);
            void Cross(int start,int end,int direction)
            {
                var sim=new ArenaSimulation {training=true,kainCombat=true};
                sim.state.map=InkArenaLayout.MapId; sim.StartMatch(); sim.state.phase=2;
                var from=platforms[start]; var to=platforms[end];
                var p=sim.state.players[0]; p.job=job;
                p.x=start==0 ? to.x : from.x+direction*(from.w*.5f-.15f);
                p.y=from.y+.65f; p.grounded=true;
                for(int f=0;f<100;f++)
                {
                    int buttons=f==0 || (direction==0 && f==25) ? ArenaSimulation.Jump : 0;
                    sim.Tick(1f/60,new Controls(start==0 ? 0 : direction,buttons),default);
                    if(p.grounded) break;
                }
                Check(p.grounded && Mathf.Abs(p.y-to.y-.65f)<.001f && Mathf.Abs(p.x-to.x)<to.w*.5f,
                    "job "+job+" jumps from deck "+start+" to "+end);
            }
        }
        foreach(bool climb in new[]{true,false})
        {
            var sim=new ArenaSimulation {training=true,kainCombat=true};
            sim.state.map=InkArenaLayout.MapId; sim.StartMatch(); sim.state.phase=2;
            var bot=sim.state.players[1]; var player=sim.state.players[0];
            bot.x=0; player.x=1; bot.grounded=player.grounded=true;
            bot.y=platforms[climb?0:5].y+.65f; player.y=platforms[climb?5:0].y+.65f;
            for(int f=0;f<120;f++) sim.Tick(1f/60,default,sim.Bot(1));
            Check(Mathf.Abs(bot.y-player.y)<.1f && bot.grounded,"training bot follows vertically, climb="+climb);
        }
        var simCombat=new ArenaSimulation {training=true,kainCombat=true}; simCombat.state.map=InkArenaLayout.MapId; simCombat.StartMatch(); simCombat.state.phase=2;
        for(int i=0;i<2;i++) { var p=simCombat.state.players[i]; p.x=i; p.y=-1.35f; p.grounded=true; p.invincible=0; }
        simCombat.Tick(1f/60,new Controls(0,ArenaSimulation.Attack),default);
        for(int f=0;f<16;f++) simCombat.Tick(1f/60,default,default);
        Check(simCombat.state.players[1].damage==8,"kain slash deals 8 damage in ink arena");
        // Regression: a rotated segment must keep both endpoints attached to the arena
        // under any Game-view size, letterbox offset or hit-shake translation.
        var viewports=new[]{new Vector2(1280,720),new Vector2(960,540),new Vector2(1920,1080),
            new Vector2(2560,1440),new Vector2(1024,768),new Vector2(2560,1080),new Vector2(800,1000)};
        foreach(var viewport in viewports)
        {
            float scale=Mathf.Min(viewport.x/1280,viewport.y/720);
            var parent=Matrix4x4.TRS(new Vector3((viewport.x-1280*scale)/2,(viewport.y-720*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
            foreach(int face in new[]{-1,1})
            foreach(float shake in new[]{0f,3f})
            {
                var transformed=parent*Matrix4x4.Translate(new Vector3(shake,-shake*.5f,0));
                bool aligned=true;
                foreach(var offset in new[]{new Vector2(80,0),new Vector2(0,60),new Vector2(60,-40),new Vector2(-25,70)})
                {
                    var from=new Vector2(624,348); var to=from+new Vector2(offset.x*face,offset.y);
                    var stroke=InkEffectGeometry.StrokeMatrix(transformed,from,to);
                    var start=stroke.MultiplyPoint3x4(Vector3.zero);
                    var end=stroke.MultiplyPoint3x4(new Vector3((to-from).magnitude,0,0));
                    var upper=stroke.MultiplyPoint3x4(new Vector3(0,5,0));
                    var lower=stroke.MultiplyPoint3x4(new Vector3(0,-5,0));
                    aligned &= Vector3.Distance(start,transformed.MultiplyPoint3x4(from))<.01f
                        && Vector3.Distance(end,transformed.MultiplyPoint3x4(to))<.01f
                        && Mathf.Abs(Vector3.Distance(upper,lower)-10*scale)<.01f;
                }
                Check(aligned,"effect endpoints and thickness align at "+viewport+", facing "+face+", shake "+shake);
            }
        }
        var closeA=InkArenaLayout.World(-2,-1.35f); var closeB=InkArenaLayout.World(2,-1.35f);
        float closeZoom=TrainingArenaCamera.Zoom(closeA,closeB);
        float farZoom=TrainingArenaCamera.Zoom(InkArenaLayout.World(-33,-1.35f),InkArenaLayout.World(33,-1.35f));
        Check(closeZoom>farZoom && closeZoom<=TrainingArenaCamera.MaxZoom && Mathf.Approximately(farZoom,TrainingArenaCamera.MinZoom),"distance zooms in nearby and out at opposite arena edges");
        Check(TrainingArenaCamera.Zoom(new Vector2(600,10),new Vector2(600,1500))==TrainingArenaCamera.MinZoom,"vertical separation also zooms out");
        foreach(int side in new[]{-1,1})
        {
            var left=InkArenaLayout.World(side*32,2.1f);
            var right=InkArenaLayout.World(-side*25,-1.35f);
            float fit=TrainingArenaCamera.FitZoom(left,right,TrainingArenaCamera.MaxZoom);
            var center=TrainingArenaCamera.Frame(left,right,closeA,fit);
            var matrix=TrainingArenaCamera.Matrix(center,fit);
            foreach(var pos in new[]{left,right})
            {
                var screen=matrix.MultiplyPoint3x4(pos);
                Check(screen.x>=39 && screen.x<=1241 && screen.y>=94 && screen.y<=626,"sprint and launch stay on screen");
            }
        }
        var respawn=InkArenaLayout.World(-10,8.5f);
        var ground=InkArenaLayout.World(10,-1.35f);
        float respawnZoom=TrainingArenaCamera.FitZoom(respawn,ground,TrainingArenaCamera.MaxZoom);
        foreach(var focus in new[]{ground,respawn})
        {
            var frame=TrainingArenaCamera.Frame(respawn,ground,focus,respawnZoom);
            var projection=TrainingArenaCamera.Matrix(frame,respawnZoom);
            Check(projection.MultiplyPoint3x4(ground+Vector2.up*33.8f).y<545 &&
                projection.MultiplyPoint3x4(respawn).y>90,"respawn and floor player both clear the HUD");
        }
        var ceiling=InkArenaLayout.World(0,InkArenaLayout.RingoutTop);
        var head=ceiling+Vector2.up*(33.8f-InkArenaLayout.FighterSize);
        foreach(float zoom in new[]{TrainingArenaCamera.MinZoom,TrainingArenaCamera.FitZoom(ceiling,ground,TrainingArenaCamera.MaxZoom)})
        {
            var frame=TrainingArenaCamera.Frame(ceiling,ground,ground,zoom);
            var matrix=TrainingArenaCamera.Matrix(frame,zoom);
            Check(matrix.MultiplyPoint3x4(head).y>=0 && matrix.MultiplyPoint3x4(ground+Vector2.up*33.8f).y<545,
                "top launch stays visible above the floor fighter and HUD");
        }
        float stable=TrainingArenaCamera.Zoom(Vector2.zero,new Vector2(900,0));
        Check(TrainingArenaCamera.TargetZoom(Vector2.zero,new Vector2(905,0),stable)==stable,"minor spacing changes keep the zoom target stable");
        Check(TrainingArenaCamera.Zoom(Vector2.zero,new Vector2(200,200))==TrainingArenaCamera.MaxZoom,"ordinary jumps do not trigger zoom-out");
        foreach(float dt in new[]{1f/30,1f/60,1f/120})
        foreach(float target in new[]{TrainingArenaCamera.MinZoom,TrainingArenaCamera.MaxZoom})
        {
            float zoom=1,velocity=0; bool bounded=true,monotonic=true;
            for(int frame=0;frame<Mathf.RoundToInt(8/dt);frame++)
            {
                float next=TrainingArenaCamera.SmoothZoom(zoom,target,ref velocity,dt);
                bounded &= Mathf.Abs(next-zoom)<=.22f*dt+.0001f;
                monotonic &= next>=Mathf.Min(zoom,target)-.0001f && next<=Mathf.Max(zoom,target)+.0001f;
                zoom=next;
            }
            Check(bounded && monotonic && Mathf.Abs(zoom-target)<.005f,"zoom is speed-limited, monotonic and settles at "+dt+" / "+target);
        }
        foreach(float zoom in new[]{TrainingArenaCamera.MinZoom,1f,TrainingArenaCamera.MaxZoom})
        foreach(var point in new[]{Vector2.zero,new Vector2(640,360),new Vector2(InkArenaLayout.CanvasWidth,InkArenaLayout.CanvasHeight),new Vector2(-400,1500)})
        {
            var center=TrainingArenaCamera.Center(point,zoom);
            var matrix=TrainingArenaCamera.Matrix(center,zoom);
            var left=matrix.MultiplyPoint3x4(Vector3.zero);
            var right=matrix.MultiplyPoint3x4(new Vector3(InkArenaLayout.CanvasWidth,InkArenaLayout.CanvasHeight,0));
            Check(left.x<=.01f && left.y<=.01f && right.x>=1279.99f && right.y>=719.99f,"camera stays inside arena at "+point+" / "+zoom);
        }
        Directory.CreateDirectory("Builds"); File.WriteAllLines("Builds/ink-arena-checks.txt",passed);
        Debug.Log("Ink arena: "+passed.Count+" checks passed.");
    }

    static void CheckUltimateBackdrops(Action<bool,string> check)
    {
        foreach (var (job,action) in new[]
        {
            (0,ArenaSimulation.UltimateAction),
            (ArenaSimulation.VesperJob,ArenaSimulation.CrossSealAction),
            (ArenaSimulation.OrinJob,ArenaSimulation.GravityWellAction),
            (ArenaSimulation.RuanJob,ArenaSimulation.RuanStompAction),
            (ArenaSimulation.TaekJob,ArenaSimulation.TaekDragonAction)
        })
        {
            var caster = new Fighter { job=job, action=action, ultimateConnected=true };
            var match = new MatchState { phase=2, players=new[]{ new Fighter(),new Fighter(),new Fighter(),caster } };
            string label = "Ultimate backdrop job "+job+" ";
            check(KainVfxTimeline.BackdropCaster(match)==caster && !KainVfxTimeline.IsDuel(match) &&
                KainVfxTimeline.DuelCaster(match)==null,label+"uses the wide camera with four fighters");
            match.players[2].stocks=0;
            match.players[1].respawning=true;
            var remote = LanArenaSession.DecodeSnapshot(LanArenaSession.EncodeSnapshot(match));
            check(KainVfxTimeline.BackdropCaster(remote)==remote.players[3] && !KainVfxTimeline.IsDuel(remote),
                label+"keeps the background in a sparse LAN match during respawn");
            match.players[1].stocks=0;
            check(KainVfxTimeline.IsDuel(match) && KainVfxTimeline.BackdropCaster(match)==caster,
                label+"retains the cinematic for the last two");
            match.phase=3;
            check(KainVfxTimeline.BackdropCaster(match)==null,label+"clears on game set");
            match.phase=2;
            caster.respawning=true;
            check(KainVfxTimeline.BackdropCaster(match)==null,label+"ignores a respawning caster");
            caster.respawning=false;
            caster.stocks=0;
            check(KainVfxTimeline.BackdropCaster(match)==null,label+"ignores eliminated fighters");
            caster.stocks=3;
            caster.ultimateConnected=false;
            bool blade=job==0 || job==ArenaSimulation.VesperJob;
            check(KainVfxTimeline.BackdropCaster(match)==(blade ? null : caster),label+"preserves miss timing");
            caster.action=0;
            check(KainVfxTimeline.BackdropCaster(match)==null,label+"clears at action end");
        }
    }
    public static void PrepareAndBuild()
    {
        PrepareTextures();
        CoreBrawlBuild.Build();
    }
    public static void PrepareTextures()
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
    }
}
