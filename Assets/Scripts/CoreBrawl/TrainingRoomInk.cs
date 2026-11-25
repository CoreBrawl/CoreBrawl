using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        Texture2D inkBackground, inkStage;
        BattleHudArt battleHud;
        Vector2 cameraCenter = new Vector2(640,360);
        float cameraZoom = 1;
        float ultimateDim;
        float cameraZoomTarget = 1, cameraZoomVelocity;
        Vector2 cameraVelocity;
        void UpdateArenaCamera(float dt)
        {
            var players=Simulation.state.players;
            var a=World(players[0].x,players[0].y);
            var b=World(players[1].x,players[1].y);
            if(IsNetwork)
            {
                bool first=true;
                foreach(var player in players) if(player.stocks>0)
                {
                    var point=World(player.x,player.y);
                    if(first) { a=b=point; first=false; } else { a=Vector2.Min(a,point); b=Vector2.Max(b,point); }
                }
            }
            Fighter ultimate=null;
            foreach(var p in players) if(p.action==ArenaSimulation.UltimateAction) { ultimate=p; break; }
            if(ultimate!=null)
            {
                cameraZoomTarget=ultimate.actionAge>=2.4f?1/.9f:1/.76f;
                cameraZoom=Mathf.SmoothDamp(cameraZoom,cameraZoomTarget,ref cameraZoomVelocity,.18f,Mathf.Infinity,dt);
                var worldFocus=KainVfxTimeline.UltimateFocus(new Vector2(ultimate.originX,ultimate.originY),new Vector2(ultimate.ultimateX,ultimate.ultimateY),ultimate.face,ultimate.actionAge,ultimate.ultimateConnected);
                var focus=World(worldFocus.x,worldFocus.y);
                cameraCenter=Vector2.SmoothDamp(cameraCenter,TrainingArenaCamera.Center(focus,cameraZoom),ref cameraVelocity,.18f,Mathf.Infinity,dt);
                cameraCenter=TrainingArenaCamera.Center(cameraCenter,cameraZoom);
                return;
            }
            cameraZoomTarget=TrainingArenaCamera.TargetZoom(a,b,cameraZoomTarget);
            cameraZoom=TrainingArenaCamera.SmoothZoom(cameraZoom,cameraZoomTarget,ref cameraZoomVelocity,dt);
            var center=TrainingArenaCamera.Center((a+b)*.5f,cameraZoom);
            cameraCenter=Vector2.SmoothDamp(cameraCenter,center,ref cameraVelocity,.6f,Mathf.Infinity,dt);
            cameraCenter=TrainingArenaCamera.Center(cameraCenter,cameraZoom);
        }
        public bool InkAssetsReady => sprite != null && sprite.IsValid && inkBackground != null && inkStage != null && kainArt != null && kainArt.IsReady;

        void DrawInkFighter(int i)
        {
            var state=Simulation.state; var p=state.players[i]; if(p.stocks<=0) return; var pos=World(p.x,p.y); string animation=sprite.Animation(p);
            float elapsed=p.action==ArenaSimulation.SlashAction?ArenaSimulation.SlashFrameTime(p):p.action!=0?p.actionAge:state.time;
            if(p.action==ArenaSimulation.DodgeAction) elapsed=.12f;
            Color tint=i==0?Color.white:new Color(.72f,.78f,.88f);
            if(p.invincible>0 && p.action!=ArenaSimulation.UltimateAction && ((int)(state.time*18)%2)==0) tint.a=.55f;
            if(p.respawning) DrawRespawnPlatform(pos);
            DrawUltimateOutline(p,pos,animation,elapsed);
            if(p.shielding) tint=new Color(.5f,.8f,1);
            if(!kainArt.DrawSpecialPose(p,state,pos))
                sprite.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,p.face,animation,elapsed,tint,null,KainCombatArt.Pose(p));
            if(p.shielding) Crescent(pos,p.face,38,60,-180,180,2,.75f);
            Box(pos.x-25,pos.y-82,58,20,ink);
            Text(IsNetwork?"P"+(i+1)+(i==LocalPlayer?" / YOU":""):i==0?"P1 / YOU":BotEnabled?"COM":"DUMMY",pos.x-20,pos.y-81,80,10,i==0?orange:paper,true);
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

        void DrawInkArena()
        {
            var state=Simulation.state;
            var me=state.players[0]; var target=state.players[1];
            var sceneMatrix=GUI.matrix;
            GUI.matrix=sceneMatrix*TrainingArenaCamera.Matrix(cameraCenter,cameraZoom);
            if(hitFlash>0)
            {
                float shake=hitFlash/.13f;
                GUI.matrix=GUI.matrix*Matrix4x4.Translate(new Vector3(Mathf.Sin(state.time*125)*3*shake,Mathf.Cos(state.time*91)*2*shake,0));
            }
            GUI.DrawTexture(new Rect(0,0,InkArenaLayout.CanvasWidth,InkArenaLayout.CanvasHeight),inkBackground,ScaleMode.StretchToFill);
            GUI.DrawTexture(new Rect(0,0,InkArenaLayout.CanvasWidth,InkArenaLayout.CanvasHeight),inkStage,ScaleMode.StretchToFill,true);
            // Subtle embers move independently of the printed environment.
            for(int i=0;i<18;i++)
            {
                float t=state.time*.23f+i*.71f;
                float x=(180+i*54+Mathf.Sin(t*3)*22)*1.5f;
                float y=(540-Mathf.Repeat(t*54,370))*1.5f;
                Box(x,y,2,3,new Color(1,.27f,.02f,.28f+.2f*Mathf.Sin(t)));
            }
            // Dim the complete map before drawing combat objects, fighters and HUD.
            Box(0,0,InkArenaLayout.CanvasWidth,InkArenaLayout.CanvasHeight,new Color(.025f,.02f,.015f,ultimateDim));
            DrawCore();
            DrawSwordEchoes();
            foreach(var shot in state.shots) DrawSwordWave(shot);
            for(int i=0;i<state.players.Length;i++) DrawInkFighter(i);
            // Attack trails sit above both actors, matching the preview renderer sorting order.
            foreach(var p in state.players) kainArt.DrawEffects(p,state);
            foreach(var pulse in state.pulses) DrawSwordImpact(pulse);
            GUI.matrix=sceneMatrix;
            DrawRingouts();
            foreach(var p in state.players)
                if(p.action==ArenaSimulation.UltimateAction)
                    Box(0,0,1280,720,new Color(1,.88f,.7f,KainVfxTimeline.FinishFlash(p.actionAge,p.ultimateConnected)));
            if(battleHud != null && battleHud.IsReady)
            {
                battleHud.Paper(new Rect(1090,12,174,55));
                battleHud.Number(BattleHudArt.Clock(state.time),new Rect(1100,20,154,40),ink);
                if(IsNetwork)
                {
                    for(int i=0;i<state.players.Length;i++)
                    {
                        bool filled=false; foreach(var seat in LobbyManager.Instance.Slots) if(seat.Slot==i) filled=true;
                        if(!filled) continue;
                        var hudMatrix=GUI.matrix;
                        GUI.matrix=hudMatrix*Matrix4x4.TRS(new Vector3(14+i*316,185,0),Quaternion.identity,new Vector3(.73f,.73f,1));
                        DrawUltimatePanel(0,state.players[i],false);
                        battleHud.Fighter(0,state.players[i],false,false);
                        battleHud.Paper(new Rect(128,545,140,34));
                        Text("P"+(i+1)+(i==LocalPlayer?" / YOU":""),140,547,130,20,ink,true);
                        GUI.matrix=hudMatrix;
                    }
                }
                else
                {
                DrawUltimatePanel(24,me,false);
                DrawUltimatePanel(836,target,true);
                battleHud.Fighter(24,me,false,false);
                battleHud.Fighter(836,target,true,false,BotEnabled);
                }
            }
            if(state.phase==3)
            {
                Box(390,235,500,165,ink);
                Text(IsNetwork?(state.winner<0?"DRAW":"P"+(state.winner+1)+" WINS"):state.winner==0 ? "훈련 종료 · P1 승리" : "훈련 종료 · COM 승리",420,260,440,26,paper,true);
                if(IsNetwork)
                { if(Button("RETURN TO LOBBY",420,330,440,40)) networkSession.ReturnToLobby(); }
                else
                {
                    if(Button("R  다시 시작",420,330,205,40)) ResetTraining();
                    if(Button("캐릭터 선택",640,330,220,40)) ReturnToSelection();
                }
            }
            battleHud?.Countdown(state.phase,state.countdown,state.time);
            if(!IsNetwork && (paused || !Application.isFocused))
            {
                Box(340,256,600,100,new Color(.045f,.04f,.035f,.9f));
                Text(paused?"PAUSED / P로 계속":"창을 클릭하면 훈련을 계속합니다",364,289,570,25,paper,true);
                if(paused)
                {
                    if(Button(BotEnabled?"T  COM → 허수아비":"T  허수아비 → COM",230,375,230,31)) SetBot(!BotEnabled);
                    if(Button("R  초기화",470,375,145,31)) ResetTraining();
                    if(Button("O  스킬 초기화",625,375,140,31)) Refill();
                    if(Button("캐릭터 선택",775,375,230,31)) ReturnToSelection();
                    Text("A D 이동/두번 대시 · W 점프 · S 하강 · J 4타 · K 스매시 · W/S+K 상/하 · H 실드 · I 궁극기",250,424,800,16,paper);
                }
            }
        }
    }
}
