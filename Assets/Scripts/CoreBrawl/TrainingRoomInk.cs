using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        Texture2D inkBackground, inkStage;
        BattleHudArt battleHud;
        Vector2 cameraCenter = new Vector2(InkArenaLayout.OriginX,InkArenaLayout.OriginY);
        float cameraZoom = 1;
        float ultimateDim;
        float cameraZoomTarget = 1, cameraZoomVelocity;
        Vector2 cameraVelocity;
        void UpdateArenaCamera(float dt)
        {
            generatorLift=Mathf.MoveTowards(generatorLift,Simulation.state.coreWindup>0 ? 1 : 0,3.5f*dt);
            var players=Simulation.state.players;
            var a=World(players[0].x,players[0].y);
            var b=World(players[1].x,players[1].y);
            if(IsNetwork || players.Length > 2 && !victoryLab)
            {
                bool first=true;
                foreach(var player in players) if(player.stocks>0)
                {
                    var point=World(player.x,player.y);
                    if(first) { a=b=point; first=false; } else { a=Vector2.Min(a,point); b=Vector2.Max(b,point); }
                }
            }
            var ultimate=KainVfxTimeline.DuelCaster(Simulation.state);
            if(ultimate!=null)
            {
                bool eclipse=ultimate.job==ArenaSimulation.VesperJob;
                float finish=eclipse ? ArenaSimulation.EclipseFinish : 2.4f;
                float t=ultimate.actionAge-finish;
                float locked=ultimate.ultimateConnected ? BladeInk.Cover(ultimate.actionAge,eclipse) : 0;
                float brace=Ramp(-.3f,-.09f,t)*(1-Ramp(-.09f,.06f,t));
                cameraZoomTarget=1.32f+locked*((eclipse ? .61f : .68f)+brace*.21f)-.37f*Ramp(0,.26f,t);
                cameraZoom=Mathf.SmoothDamp(cameraZoom,cameraZoomTarget,ref cameraZoomVelocity,.18f,Mathf.Infinity,dt);
                Vector2 focus;
                if (eclipse)
                {
                    float bladeX = ArenaSimulation.EclipseBladeX(ultimate,ultimate.actionAge);
                    focus = ultimate.ultimateConnected ? EclipseCenter(ultimate.ultimateX,ultimate.ultimateY)
                        : World((ultimate.originX+bladeX)*.5f,ultimate.originY+.8f);
                }
                else
                {
                    var worldFocus=KainVfxTimeline.UltimateFocus(new Vector2(ultimate.originX,ultimate.originY),new Vector2(ultimate.ultimateX,ultimate.ultimateY),ultimate.face,ultimate.actionAge,ultimate.ultimateConnected);
                    focus=World(worldFocus.x,worldFocus.y);
                }
                cameraCenter=Vector2.SmoothDamp(cameraCenter,TrainingArenaCamera.Center(focus,cameraZoom),ref cameraVelocity,.18f,Mathf.Infinity,dt);
                cameraCenter=TrainingArenaCamera.Center(cameraCenter,cameraZoom);
                return;
            }
            cameraZoomTarget=TrainingArenaCamera.TargetZoom(a,b,cameraZoomTarget);
            var smooth=TrainingArenaCamera.SmoothZoom(cameraZoom,cameraZoomTarget,ref cameraZoomVelocity,dt);
            cameraZoom=TrainingArenaCamera.FitZoom(a,b,smooth);
            if (cameraZoom<smooth) cameraZoomVelocity=0;
            var center=TrainingArenaCamera.Center((a+b)*.5f-Vector2.up*36,cameraZoom);
            cameraCenter=Vector2.SmoothDamp(cameraCenter,center,ref cameraVelocity,.6f,Mathf.Infinity,dt);
            cameraCenter=TrainingArenaCamera.Frame(a,b,cameraCenter,cameraZoom);
        }
        public bool InkAssetsReady => sprite != null && sprite.IsValid && inkBackground != null && inkStage != null && stadiumCrown != null && kainArt != null && kainArt.IsReady;

        void DrawInkFighter(int i,bool hideName=false)
        {
            var state=Simulation.state; var p=state.players[i]; if(p.stocks<=0) return; var pos=World(p.x,p.y);
            bool vesper=p.job==ArenaSimulation.VesperJob;
            bool orin=p.job==ArenaSimulation.OrinJob;
            bool ruan=p.job==ArenaSimulation.RuanJob;
            bool taek=p.job==ArenaSimulation.TaekJob;
            string animation=sprite.Animation(p);
            float elapsed=p.action!=0?p.actionAge:state.time;
            if(p.action==ArenaSimulation.DodgeAction) elapsed=.12f;
            Color tint=i==LocalPlayer?Color.white:new Color(.72f,.78f,.88f);
            bool casting = KainVfxTimeline.CastingUltimate(p);
            if(!casting && !((p.job==0 || vesper || ruan || taek) && p.action==ArenaSimulation.DodgeAction) && p.invincible>0 && ((int)(state.time*18)%2)==0) tint.a=.55f;
            if(p.respawning) DrawRespawnPlatform(pos);
            if (!vesper && !orin && !ruan && !taek) DrawUltimateOutline(p,pos,animation,elapsed);
            if(p.shielding) tint=new Color(.5f,.8f,1);
            if ((vesper || p.job == 0) && p.action == ArenaSimulation.DodgeAction) DrawDashTrail(p,pos);
            if (vesper) DrawVesperFighter(p,pos,tint);
            else if (orin) DrawOrinFighter(p,pos,tint);
            else if (ruan) DrawRuanFighter(p,pos,tint);
            else if (taek) DrawTaekFighter(p,pos,tint);
            else if(!kainArt.DrawSpecialPose(p,state,pos))
                sprite.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,p.face,animation,elapsed,tint,null,KainCombatArt.Pose(p));
            if(p.shielding) Crescent(pos,p.face,38,60,-180,180,2,.75f);
            if (ComboLab || hideName) return;
            if (casting && p.ultimateConnected && p.job!=0 && !vesper) return;
            if (CombatLab) DrawMarker(i,pos,1);
            if(showHitboxes)
            {
                Box(pos.x-InkArenaLayout.ScaleX*.5f,pos.y-33.8f,InkArenaLayout.ScaleX,67.6f,new Color(.1f,.8f,1,.18f));
                foreach(var platform in InkArenaLayout.Platforms())
                {
                    var edge=World(platform.x-platform.w/2,platform.y);
                    Box(edge.x,edge.y,platform.w*InkArenaLayout.ScaleX,2,Color.cyan);
                }
            }
        }

        int MarkerIndex(int slot) => BattleHudArt.MarkerIndex(slot,IsNetwork,BotEnabled);

        void DrawMarker(int slot,Vector2 position,float zoom)
        {
            bool local = slot == LocalPlayer;
            float width = (local ? 57 : MarkerIndex(slot) < 4 ? 50 : 62) / Mathf.Max(.3f,zoom);
            float height = width * .5f;
            battleHud.Marker(new Rect(position.x-width/2,position.y-68-height,width,height),MarkerIndex(slot),local);
        }

        void DrawPlayerHud(float x,int slot,bool hideHud,bool opponent = false)
        {
            var state = Simulation.state;
            var player = state.players[slot];
            if (player.stocks <= 0)
            {
                foreach (var burst in state.ringouts)
                {
                    if (burst.eliminatedSeat != slot+1) continue;
                    // GAME SET slows the pillar to 32%. The broken card must clear before the paper tear.
                    float age = burst.age + (state.phase == 3 ? victoryAge * .68f : 0);
                    DrawBrokenPanel(x,player,opponent,age);
                    break;
                }
                return;
            }
            if (hideHud) return;
            DrawUltimatePanel(x,player,opponent);
            battleHud.Fighter(x,player,opponent);
            battleHud.Marker(new Rect(x+129,548,78,39),MarkerIndex(slot),slot == LocalPlayer,true);
        }


        void DrawUltimateBackdrop(Fighter caster,bool wide)
        {
            switch (caster.job)
            {
                case ArenaSimulation.OrinJob: DrawOrinSky(caster,wide); break;
                case ArenaSimulation.RuanJob: DrawTigerBackdrop(caster); break;
                case ArenaSimulation.TaekJob: DrawDragonBackdrop(caster); break;
                default: DrawBladeBackdrop(caster); break;
            }
        }

        void DrawFighterEffects(Fighter fighter,MatchState state)
        {
            if (fighter.job == ArenaSimulation.VesperJob) DrawVesperEffects(fighter);
            else if (fighter.job == ArenaSimulation.OrinJob) DrawOrinHighlights(fighter);
            else if (fighter.job==0) kainArt.DrawEffects(fighter,state);
        }

        void DrawInkArena()
        {
            var state=Simulation.state;
            var me=state.players[0];
            var sceneMatrix=GUI.matrix;
            var backdrop = KainVfxTimeline.BackdropCaster(state);
            bool duel = backdrop!=null && KainVfxTimeline.IsDuel(state);
            bool wide = backdrop!=null && !duel;
            var caster = duel && backdrop.job==ArenaSimulation.OrinJob ? backdrop : null;
            var summon = backdrop!=null && (backdrop.job==ArenaSimulation.RuanJob || backdrop.job==ArenaSimulation.TaekJob) ? backdrop : null;
            var blade = duel && caster==null && summon==null ? backdrop : null;
            bool bladeCut = blade!=null;
            bool summonCut = duel && summon!=null;
            bool dragon = summon!=null && summon.job==ArenaSimulation.TaekJob;
            int summonVictim = summon==null ? -1 : summon.actionHit ? summon.ruanLaunchTarget : summon.ultimateTarget;
            if (summonVictim>=0)
            {
                var victim = state.players[summonVictim];
                if (victim.stocks<=0 || victim.respawning || summon.actionHit && victim.stun<=0) summonVictim=-1;
            }
            var center = cameraCenter;
            float zoom = cameraZoom;
            if (caster != null)
            {
                OrinWellCamera(caster,ref center,ref zoom);
                center = TrainingArenaCamera.Center(center,zoom);
            }
            else if (summonCut)
            {
                if (dragon) TaekDragonCamera(summon,ref center,ref zoom);
                else RuanTigerCamera(summon,ref center,ref zoom);
                center = TrainingArenaCamera.Center(center,zoom);
            }
            DrawStadiumCrowd(center,zoom,state.time);
            // Replace the stands only. The platforms, core and all active fighters stay in view.
            if (wide) DrawUltimateBackdrop(backdrop,wide:true);
            GUI.matrix=sceneMatrix*TrainingArenaCamera.Matrix(center,zoom);
            if(hitFlash>0)
            {
                float shake=hitFlash/.13f;
                GUI.matrix=GUI.matrix*Matrix4x4.Translate(new Vector3(Mathf.Sin(state.time*125)*3*shake,Mathf.Cos(state.time*91)*2*shake,0));
            }
            DrawStadiumRing();
            // Dim the complete map before drawing combat objects, fighters and HUD.
            Box(0,0,InkArenaLayout.CanvasWidth,InkArenaLayout.CanvasHeight,new Color(.025f,.02f,.015f,ultimateDim));
            DrawCore();
            if (duel)
            {
                var arena = GUI.matrix;
                GUI.matrix = sceneMatrix;
                DrawUltimateBackdrop(backdrop,wide:false);
                GUI.matrix = arena;
            }
            DrawSwordEchoes();
            foreach(var shot in state.shots) DrawSwordWave(shot);
            foreach(var p in state.players)
                if (p.action == ArenaSimulation.CrossSealAction && p.ultimateConnected) DrawEclipseSeal(p);
                else if (p.job==0 && p.action==ArenaSimulation.UltimateAction && p.ultimateConnected) kainArt.DrawFinisher(p);
                else if (p.job == ArenaSimulation.OrinJob && p.stocks > 0)
                {
                    if (p.action == ArenaSimulation.GravityWellAction) DrawOrinWell(p);
                    else DrawOrinSmash(p);
                }
            int visibleMarkers = 0;
            void DrawSummon()
            {
                var victim = summonVictim>=0 ? state.players[summonVictim] : null;
                if (dragon) DrawTaekDragon(summon,victim);
                else DrawRuanTiger(summon,victim);
            }

            // In a wide shot, finish drawing the ultimate pair and its effects before
            // drawing anyone still free to move. Each fighter is drawn only once.
            int paired = 0;
            if (wide && summon!=null) DrawSummon();
            else if (wide)
            {
                for (int i=0;i<state.players.Length;i++)
                {
                    var fighter = state.players[i];
                    if (fighter.stocks<=0) continue;
                    if (fighter!=backdrop && (i!=backdrop.ultimateTarget || fighter.capturedBy<0)) continue;
                    DrawInkFighter(i);
                    paired |= 1 << i;
                }
                visibleMarkers = paired;
                DrawFighterEffects(backdrop,state);
            }

            // The staff trail and Taek's pose share a pivot. Draw them over the target, as in the lab.
            for(int pass=0;pass<2;pass++)
            for(int i=0;i<state.players.Length;i++)
            {
                // Each summon draws its own captive and caster once, independent of slot order.
                var fighter = state.players[i];
                if (fighter==summon || summonVictim==i || (paired & (1<<i))!=0) continue;
                bool staff = fighter.job==ArenaSimulation.TaekJob &&
                    (fighter.action==ArenaSimulation.TaekThrustAction || LabSmashPreview(fighter)!=0);
                if (pass!=(staff ? 1 : 0)) continue;
                if (caster != null && caster.ultimateTarget == i) DrawOrinCaptive(caster,fighter);
                else
                {
                    DrawInkFighter(i,bladeCut);
                    if (fighter.stocks > 0 && !bladeCut) visibleMarkers |= 1 << i;
                }
            }
            if (summonCut) DrawSummon();
            foreach(var p in state.players)
                if (!wide || p!=backdrop) DrawFighterEffects(p,state);
            DrawOrinSpells();
            foreach(var pulse in state.pulses)
            {
                if (pulse.style == ArenaSimulation.ShadeTrailStyle) DrawShadeBurst(pulse);
                else DrawSwordImpact(pulse);
            }
            // Marks stay above ink effects, including other players' summons.
            for (int i=0; i<state.players.Length; i++)
                if ((visibleMarkers & (1<<i)) != 0)
                {
                    var fighter = state.players[i];
                    DrawMarker(i,World(fighter.x,fighter.y),zoom);
                }
            GUI.matrix=sceneMatrix;
            DrawRingouts();
            if (bladeCut)
            {
                if (blade.job==0) Box(0,0,1280,720,new Color(1,.88f,.7f,KainVfxTimeline.FinishFlash(blade.actionAge,true)));
                else DrawEclipseFlash(blade);
                BladeInk.Bars(blade.actionAge,blade.job==ArenaSimulation.VesperJob);
            }
            if (caster != null && caster.ultimateConnected) DrawOrinBars(caster);
            if (summonCut)
            {
                if (dragon) DrawDragonBars(summon);
                else DrawTigerBars(summon);
            }
            if(battleHud != null && battleHud.IsReady)
            {
                bool hideHud = bladeCut || (summonCut && summon.ultimateConnected);
                if (!hideHud)
                {
                    battleHud.Paper(new Rect(1090,12,174,55));
                    battleHud.Number(BattleHudArt.Clock(state.time),new Rect(1100,20,154,40),ink);
                }
                if(IsNetwork || comJobs.Length > 1)
                {
                    int cards = 0;
                    int startX = !IsNetwork && (comJobs.Length == 2 || comJobs[1] < 0) ? 172 : 14;
                    for(int i=0;i<state.players.Length;i++)
                    {
                        if(IsNetwork ? !LobbyManager.Instance.HasSlot(i) : i > 0 && comJobs[i-1] < 0) continue;
                        var hudMatrix=GUI.matrix;
                        int x = startX + (IsNetwork ? i : cards++) * 316;
                        GUI.matrix=hudMatrix*Matrix4x4.TRS(new Vector3(x,185,0),Quaternion.identity,new Vector3(.73f,.73f,1));
                        DrawPlayerHud(0,i,hideHud);
                        GUI.matrix=hudMatrix;
                    }
                }
                else
                {
                    DrawPlayerHud(24,0,hideHud);
                    DrawPlayerHud(836,1,hideHud,true);
                }
            }
            if(state.phase==3) { DrawVictory(); return; }
            if (victoryLab) { DrawVictoryLabButtons(); return; }
            battleHud?.Countdown(state.phase,state.countdown,state.time);
            if(!IsNetwork && (paused || !Application.isFocused))
            {
                Box(340,256,600,100,new Color(.045f,.04f,.035f,.9f));
                Text(paused?"PAUSED / P로 계속":"창을 클릭하면 훈련을 계속합니다",364,289,570,25,paper,true);
                if(paused)
                {
                    if(Button(BotEnabled?"T  COM → 허수아비":"T  허수아비 → COM",330,375,225,31)) SetBot(!BotEnabled);
                    if(Button("R  초기화",565,375,150,31)) ResetTraining();
                    if(Button("캐릭터 선택",725,375,225,31)) ReturnToSelection();
                    string attacks = me.job switch
                    {
                        ArenaSimulation.TaekJob => "J 장봉 4타 · K 옆 · W/S+K 상/하 스매시 · I 청룡 (지상)",
                        ArenaSimulation.RuanJob => "J 4타 · K 옆 · W/S+K 상/하 스매시 · I 먹호랑이 (지상)",
                        ArenaSimulation.OrinJob => "J 마법 4타 · K 옆 · W/S+K 상/하 스매시 · I 별 붕괴",
                        ArenaSimulation.VesperJob => "J 4타 · K 스매시 · W/S+K 상/하 · I 이클립스 브레이크",
                        _ => "J 4타 · K 스매시 · W/S+K 상/하 · I 궁극기"
                    };
                    Text("A D 이동 · L 대시 · W 점프 · S 하강 · H 실드 "+attacks,250,424,800,16,paper);
                }
            }
        }
    }
}
