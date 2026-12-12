using System.Collections.Generic;
using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        // Kain-style extra pose sheets for the other fighters, built by Tools/Art/build_roster_extra_poses.py:
        // a 3x2 double-jump roll and a 4x1 ultimate-capture hurt sheet, same cell size as each fighter's atlas.
        readonly Dictionary<int,(Texture2D roll,Texture2D hurt)> rosterPoses = new Dictionary<int,(Texture2D,Texture2D)>();

        (Texture2D roll,Texture2D hurt) RosterPoses(int job)
        {
            if (!rosterPoses.TryGetValue(job,out var art))
            {
                string name = job switch
                {
                    ArenaSimulation.OrinJob => "Orin",
                    ArenaSimulation.RuanJob => "Ruan",
                    ArenaSimulation.TaekJob => "Taek",
                    ArenaSimulation.VesperJob => "Vesper",
                    _ => null
                };
                if (name != null)
                    art = (Resources.Load<Texture2D>(name+"/Sprite_"+name+"DoubleJump"),
                           Resources.Load<Texture2D>(name+"/Sprite_"+name+"UltimateHurt"));
                rosterPoses.Add(job,art);
            }
            return art;
        }

        // Mirrors KainCombatArt.DrawSpecialPose: captured fighters recoil with Kain's rush, and an air jump plays the roll.
        bool DrawRosterSpecialPose(Fighter p,MatchState state,Vector2 pos,Color tint)
        {
            var art = RosterPoses(p.job);
            float size = p.job == ArenaSimulation.TaekJob ? 158 : InkArenaLayout.FighterSize;
            var center = new Vector2(pos.x,pos.y+33.8f-size*.4f);
            if (p.capturedBy >= 0)
            {
                if (art.hurt == null) return false;
                var owner = state.players[p.capturedBy]; int hit = Mathf.Max(0,owner.ultimateHits-1);
                var recoil = KainVfxTimeline.RushRecoil(owner.actionAge,owner.ultimateHits,owner.face);
                center += new Vector2(recoil.x,-recoil.y)*(size/3f);
                RosterPose(art.hurt,center,size,-owner.face,tint,new Rect(hit%4*.25f,0,.25f,1));
                return true;
            }
            int frame = KainComboFxPreview.DoubleJumpFrame(p.rollAge);
            if (frame < 0 || p.action != 0 || art.roll == null) return false;
            RosterPose(art.roll,center,size,p.face,tint,new Rect(frame%3/3f,(1-frame/3)/2f,1f/3,.5f));
            return true;
        }

        static void RosterPose(Texture2D texture,Vector2 center,float size,int face,Color tint,Rect uv)
        {
            if (face < 0) { uv.x += uv.width; uv.width = -uv.width; }
            var color = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(new Rect(center.x-size/2,center.y-size/2,size,size),texture,uv,true);
            GUI.color = color;
        }
    }
}
