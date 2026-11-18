using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        Texture2D inkBackground, inkStage;
        BattleHudArt battleHud;
        Vector2 cameraCenter = new Vector2(640,360);
        float cameraZoom = 1;
        float cameraZoomTarget = 1, cameraZoomVelocity;
        Vector2 cameraVelocity;
        void UpdateArenaCamera(float dt)
        {
            var players=Simulation.state.players;
            var a=World(players[0].x,players[0].y);
            var b=World(players[1].x,players[1].y);
            cameraZoomTarget=TrainingArenaCamera.TargetZoom(a,b,cameraZoomTarget);
            cameraZoom=TrainingArenaCamera.SmoothZoom(cameraZoom,cameraZoomTarget,ref cameraZoomVelocity,dt);
            var center=TrainingArenaCamera.Center((a+b)*.5f,cameraZoom);
            cameraCenter=Vector2.SmoothDamp(cameraCenter,center,ref cameraVelocity,.6f,Mathf.Infinity,dt);
            cameraCenter=TrainingArenaCamera.Center(cameraCenter,cameraZoom);
        }
        public bool InkAssetsReady => sprite != null && sprite.IsValid && inkBackground != null && inkStage != null;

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
            DrawSwordEchoes();
            foreach(var shot in state.shots) DrawSwordWave(shot);
            for(int i=0;i<2;i++)
            {
                var p=state.players[i]; var pos=World(p.x,p.y); string animation=sprite.Animation(p);
                float elapsed=p.action==ArenaSimulation.SlashAction?ArenaSimulation.SlashFrameTime(p):p.action!=0?p.actionAge:state.time;
                if(p.action==ArenaSimulation.DodgeAction) elapsed=.12f;
                Color tint=i==0?Color.white:new Color(.72f,.78f,.88f);
                if(p.invincible>0 && ((int)(state.time*18)%2)==0) tint.a=.55f;
                sprite.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,p.face,animation,elapsed,tint);
                DrawSwordAction(p,pos);
                Box(pos.x-25,pos.y-82,58,20,ink);
                Text(i==0?"P1 / YOU":BotEnabled?"COM":"DUMMY",pos.x-20,pos.y-81,80,10,i==0?orange:paper,true);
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
            foreach(var pulse in state.pulses) DrawSwordImpact(pulse);
            GUI.matrix=sceneMatrix;
            if(battleHud != null && battleHud.IsReady)
            {
                battleHud.Paper(new Rect(1090,12,174,55));
                battleHud.Number(BattleHudArt.Clock(state.time),new Rect(1100,20,154,40),ink);
                battleHud.Fighter(24,me,false,false);
                battleHud.Fighter(836,target,true,false,BotEnabled);
            }
            if(state.phase==3)
            {
                Box(390,235,500,165,ink);
                Text(state.winner==0 ? "훈련 종료 · P1 승리" : "훈련 종료 · COM 승리",420,260,440,26,paper,true);
                if(Button("R  다시 시작",420,330,205,40)) ResetTraining();
                if(Button("캐릭터 선택",640,330,220,40)) ReturnToSelection();
            }
            if(state.phase==1 || state.time<.65f)
            {
                string message=state.phase==1 ? Mathf.CeilToInt(state.countdown).ToString() : "BRAWL!";
                var countdownStyle=new GUIStyle(label) {fontSize=state.phase==1 ? 104 : 70, fontStyle=FontStyle.Bold, alignment=TextAnchor.MiddleCenter};
                countdownStyle.normal.textColor=paper;
                Box(470,195,340,160,ink); Box(470,349,340,6,orange);
                if(state.phase==1 && battleHud.IsReady) battleHud.Number(message,new Rect(597,224,86,104),paper);
                else GUI.Label(new Rect(470,195,340,154),message,countdownStyle);
            }
            if(paused || !Application.isFocused)
            {
                Box(340,256,600,100,new Color(.045f,.04f,.035f,.9f));
                Text(paused?"PAUSED / P로 계속":"창을 클릭하면 훈련을 계속합니다",364,289,570,25,paper,true);
                if(paused)
                {
                    if(Button(BotEnabled?"T  COM → 허수아비":"T  허수아비 → COM",230,375,230,31)) SetBot(!BotEnabled);
                    if(Button("R  초기화",470,375,145,31)) ResetTraining();
                    if(Button("O  충전",625,375,140,31)) Refill();
                    if(Button("캐릭터 선택",775,375,230,31)) ReturnToSelection();
                    Text("A D 이동 · K 점프 · S+K ↓ · J 공격 · U 돌진 · L 회피 · I 궁극기",250,424,800,16,paper);
                }
            }
        }
    }
}
