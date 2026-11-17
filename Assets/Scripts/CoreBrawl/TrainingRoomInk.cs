using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        Texture2D inkBackground, inkStage;
        Vector2 cameraCenter = new Vector2(640,360);
        float cameraZoom = 1;
        void UpdateArenaCamera(float dt)
        {
            var players=Simulation.state.players;
            var a=World(players[0].x,players[0].y);
            var b=World(players[1].x,players[1].y);
            float zoom=TrainingArenaCamera.Zoom(a,b);
            cameraZoom=Mathf.Lerp(cameraZoom,zoom,1-Mathf.Exp(-dt*(zoom<cameraZoom ? 8 : 3)));
            var center=TrainingArenaCamera.Center((a+b)*.5f,cameraZoom);
            cameraCenter=Vector2.Lerp(cameraCenter,center,1-Mathf.Exp(-dt*5));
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
            GUI.DrawTexture(new Rect(0,0,1280,720),inkBackground,ScaleMode.StretchToFill);
            GUI.DrawTexture(new Rect(0,0,1280,720),inkStage,ScaleMode.StretchToFill,true);
            // Subtle embers move independently of the printed environment.
            for(int i=0;i<18;i++)
            {
                float t=state.time*.23f+i*.71f;
                float x=180+i*54+Mathf.Sin(t*3)*22;
                float y=540-Mathf.Repeat(t*54,370);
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
            // Compact corner HUD keeps the illustrated stage and its playable tops visible.
            Box(22,18,370,85,new Color(.055f,.05f,.04f,.91f));
            Box(22,18,4,85,orange);
            Text("IRON COLOSSEUM",38,27,355,23,paper,true);
            Text("WARRIOR  ·  "+(me.action==ArenaSimulation.SlashAction ? "SLASH "+me.comboStep+" / 3" : CurrentAnimation.ToUpperInvariant())+"  ·  "+me.damage.ToString("0")+"%",40,64,345,13,orange,true);
            Box(1000,18,258,85,new Color(.055f,.05f,.04f,.91f));
            Text(BotEnabled?"COM / ACTIVE":"TRAINING / DUMMY",1016,28,230,12,paper,true);
            Text(target.damage.ToString("0")+"%",1016,47,210,38,orange,true);
            if(comboHits>0 && comboAge<2.5f)
            {
                Box(34,119,270,61,new Color(.94f,.88f,.75f,.9f));
                Text(comboHits+" HIT / "+comboDamage.ToString("0")+" DAMAGE",46,127,264,20,orange,true);
                Text(lastAction,46,154,264,13,ink,true);
            }
            Box(18,610,1244,94,new Color(.045f,.04f,.035f,.94f));
            SkillBadge("J  IRON SLASH",me.attackCD,.5f,36);
            SkillBadge("U  BREACH RUSH",me.specialCD,3.5f,344);
            SkillBadge("L  EVADE",me.dashCD,1.2f,652);
            SkillBadge("I  CORE BREAKER",me.ultimate?0:ultimateCooldown,8,960);
            if(Button(BotEnabled?"T  COM → 허수아비":"T  허수아비 → COM",35,662,230,31)) SetBot(!BotEnabled);
            if(Button("R  초기화",280,662,145,31)) ResetTraining();
            if(Button("O  충전",440,662,140,31)) Refill();
            if(Button(paused?"P  계속":"P  일시정지",595,662,170,31)) paused=!paused;
            Text("A D 이동 · K 점프 · S+K ↓",782,671,235,12,paper);
            if(Button("캐릭터 선택",1040,662,198,31)) ReturnToSelection();
            if(state.phase==1 || state.time<.65f)
            {
                string message=state.phase==1 ? Mathf.CeilToInt(state.countdown).ToString() : "BRAWL!";
                var countdownStyle=new GUIStyle(label) {fontSize=state.phase==1 ? 104 : 70, fontStyle=FontStyle.Bold, alignment=TextAnchor.MiddleCenter};
                countdownStyle.normal.textColor=paper;
                Box(470,195,340,160,ink); Box(470,349,340,6,orange);
                GUI.Label(new Rect(470,195,340,154),message,countdownStyle);
            }
            if(paused || !Application.isFocused)
            {
                Box(340,256,600,100,new Color(.045f,.04f,.035f,.9f));
                Text(paused?"PAUSED / P로 계속":"창을 클릭하면 훈련을 계속합니다",364,289,570,25,paper,true);
            }
        }
        void SkillBadge(string name,float remaining,float total,float x)
        {
            Text(name,x,620,245,14,paper,true);
            Text(remaining<=0?"READY":remaining.ToString("0.0")+"s",x+218,622,76,11,orange,true);
            Box(x,645,276,3,subdued);
            Box(x,645,276*(1-Mathf.Clamp01(remaining/total)),3,orange);
        }
    }
}
