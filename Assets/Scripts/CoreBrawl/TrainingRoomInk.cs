using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        public bool InkStyle { get; private set; }
        Texture2D inkBackground, inkStage;
        public bool InkAssetsReady => inkSprite != null && inkSprite.IsValid && inkBackground != null && inkStage != null;

        public void SelectStyle(bool useInk)
        {
            if (InkStyle == useInk || useInk && !InkAssetsReady) return;
            InkStyle = useInk;
            if (InArena) ResetTraining();
        }
        void DrawStyleButtons()
        {
            if (Button("A  픽셀 원본",782,127,208,39,!InkStyle)) SelectStyle(false);
            GUI.enabled = InkAssetsReady;
            if (Button("B  잉크 경기장",1002,127,230,39,InkStyle)) SelectStyle(true);
            GUI.enabled = true;
            if (!InkAssetsReady) Text("B안 리소스를 불러오지 못했습니다.",785,168,445,12,orange);
        }

        void DrawInkArena()
        {
            var state=Simulation.state;
            var me=state.players[0]; var target=state.players[1];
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
            foreach(var shot in state.shots)
            {
                var pos=World(shot.x,shot.y);
                for(int j=0;j<9;j++)
                {
                    float angle=-1.3f+j*.325f;
                    float xx=Mathf.Cos(angle)*27*(shot.vx<0?-1:1);
                    Box(pos.x+xx,pos.y+Mathf.Sin(angle)*45,5,12,orange);
                    Box(pos.x+xx-10*Mathf.Sign(shot.vx),pos.y+Mathf.Sin(angle)*38,3,7,paper);
                }
            }
            foreach(var pulse in state.pulses)
            {
                var pos=World(pulse.x,pulse.y);
                for(int j=0;j<9;j++)
                {
                    float a=j*Mathf.PI*2/9, r=(.3f-pulse.life)*160;
                    Box(pos.x+Mathf.Cos(a)*r,pos.y+Mathf.Sin(a)*r,3,6,new Color(1,.28f,.02f,pulse.life*3));
                }
            }
            for(int i=0;i<2;i++)
            {
                var p=state.players[i]; var pos=World(p.x,p.y); string animation=sprite.Animation(p);
                float elapsed=p.action!=0?p.actionAge:state.time;
                if(p.action==ArenaSimulation.DodgeAction) elapsed=.12f;
                Color tint=i==0?Color.white:new Color(.72f,.78f,.88f);
                if(p.invincible>0 && ((int)(state.time*18)%2)==0) tint.a=.55f;
                if(p.action==ArenaSimulation.RushAction || p.action==ArenaSimulation.DodgeAction)
                    sprite.Draw(pos.x-p.face*24,pos.y+33.8f,160,p.face,animation,elapsed,new Color(1,.35f,.02f,.25f));
                sprite.Draw(pos.x,pos.y+33.8f,160,p.face,animation,elapsed,tint);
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
            // Compact corner HUD keeps the illustrated stage and its playable tops visible.
            Box(22,18,370,85,new Color(.055f,.05f,.04f,.91f));
            Box(22,18,4,85,orange);
            Text("B / IRON COLOSSEUM",38,27,355,23,paper,true);
            Text("WARRIOR  ·  "+CurrentAnimation.ToUpperInvariant()+"  ·  "+me.damage.ToString("0")+"%",40,64,345,13,orange,true);
            Box(1000,18,258,85,new Color(.055f,.05f,.04f,.91f));
            Text(BotEnabled?"COM / ACTIVE":"TRAINING / DUMMY",1016,28,230,12,paper,true);
            Text(target.damage.ToString("0")+"%",1016,47,210,38,orange,true);
            if(Button("TAB  A안 비교",520,22,228,35)) SelectStyle(false);
            Text("전환하면 훈련 초기화",528,60,220,12,ink,true);
            if(comboHits>0 && comboAge<2.5f)
            {
                Box(34,119,270,61,new Color(.94f,.88f,.75f,.9f));
                Text(comboHits+" HIT / "+comboDamage.ToString("0")+" DAMAGE",46,127,264,20,orange,true);
                Text(lastAction,46,154,264,13,ink,true);
            }
            Box(18,610,1244,94,new Color(.045f,.04f,.035f,.94f));
            SkillBadge("J  IRON SLASH",me.attackCD,.5f,36);
            SkillBadge("K  BREACH RUSH",me.specialCD,3.5f,344);
            SkillBadge("L  EVADE",me.dashCD,1.2f,652);
            SkillBadge("I  CORE BREAKER",me.ultimate?0:ultimateCooldown,8,960);
            if(Button(BotEnabled?"T  COM → 허수아비":"T  허수아비 → COM",35,662,230,31)) SetBot(!BotEnabled);
            if(Button("R  초기화",280,662,145,31)) ResetTraining();
            if(Button("U  충전",440,662,140,31)) Refill();
            if(Button(paused?"P  계속":"P  일시정지",595,662,170,31)) paused=!paused;
            Text("A D 이동 · SPACE 점프",782,671,235,12,paper);
            if(Button("캐릭터 선택",1040,662,198,31)) ReturnToSelection();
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
