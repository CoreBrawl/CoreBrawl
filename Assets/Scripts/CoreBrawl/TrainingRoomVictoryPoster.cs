using System.Collections.Generic;
using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        // Positions follow the 1672 x 941 printed master so the tear and headline stay registered.
        readonly Dictionary<string, Texture2D> posterArt = new Dictionary<string, Texture2D>();
        Texture2D ruanWinner, ruanWinnerName;

        void DrawRuanWinner()
        {
            if (ruanWinner == null) ruanWinner = Resources.Load<Texture2D>("CharacterSelect/Image_RuanIllustration");
            if (ruanWinnerName == null) ruanWinnerName = Resources.Load<Texture2D>("CharacterSelect/Image_RuanName");
            GUI.DrawTexture(new Rect(0,0,1672,941),resultsPaper);
            GUI.DrawTextureWithTexCoords(new Rect(0,0,1302,760),ruanWinner,new Rect(.017f,.061f,.78f,.91f));
            GUI.DrawTexture(new Rect(150,738,420,210),ruanWinnerName,ScaleMode.ScaleToFit);
        }

        Texture2D PosterImage(string key)
        {
            if (!posterArt.TryGetValue(key, out var image))
            {
                image = Resources.Load<Texture2D>("Victory/Poster/Image_" + key);
                posterArt.Add(key, image);
            }
            return image;
        }

        void Print(string key, Rect area, ScaleMode mode = ScaleMode.StretchToFill)
        {
            var image = PosterImage(key);
            if (image != null) GUI.DrawTexture(area, image, mode);
        }

        string PosterPlayer(int slot)
        {
            if (!IsNetwork && !victoryLab && slot == 1) return BotEnabled ? "Com" : "Dummy";
            return "Player" + (slot + 1);
        }

        bool PosterButton(string key, Rect area)
        {
            var hit = area;
            bool hover = area.Contains(Event.current.mousePosition);
            if (hover)
            {
                area.x += 5;
                Box(area.x + 15, area.yMax - 4, area.width - 30, 3, orange);
            }
            Print(key, area, ScaleMode.ScaleToFit);
            return GuiButton(hit, key, hover);
        }

        void DrawVictoryPoster()
        {
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.Scale(new Vector3(1280f/1672,720f/941,1));
            try
            {
                var state = Simulation.state;
                bool draw = state.winner < 0;
                if (draw)
                {
                    GUI.DrawTexture(new Rect(0,0,1672,941), resultsPaper);
                    Print("Draw",new Rect(90,275,815,350),ScaleMode.ScaleToFit);
                }
                else
                {
                    int job = state.players[state.winner].job;
                    if (job == ArenaSimulation.RuanJob) DrawRuanWinner();
                    else if (job == ArenaSimulation.TaekJob)
                    {
                        GUI.DrawTexture(new Rect(0,0,1672,941),resultsPaper);
                        taekSprite.Draw(515,715,970,1,"Idle",0,Color.white);
                        Text("TAEK",135,744,690,102,ink,true);
                    }
                    else
                    {
                        Texture frame = openingPose;
                        if (heldVictoryFrame != null) frame = heldVictoryFrame;
                        else if (startedClip && victoryPlayer != null && victoryPlayer.texture != null)
                            frame = victoryPlayer.texture;
                        if (job == ArenaSimulation.VesperJob || job == ArenaSimulation.OrinJob)
                        {
                            // Both 2:1 clips frame the face between WINNER and the diagonal tear.
                            if (frame != null) GUI.DrawTextureWithTexCoords(new Rect(0,0,1302,941),frame,
                                new Rect(106f/1882,0,1302f/1882,1));
                            float time = heldVictoryFrame != null || victoryPlayer == null ? 3f : (float)victoryPlayer.time;
                            float reveal = Mathf.SmoothStep(0,1,(time-.95f)/.32f);
                            float x = Mathf.Lerp(-660,161,reveal);
                            if (reveal > 0) Print(victoryHero, job == ArenaSimulation.OrinJob
                                ? new Rect(x,692,572,243) : new Rect(x,708,657,219));
                        }
                        else
                        {
                            if (frame != null) GUI.DrawTexture(new Rect(0,0,1302,941),frame,ScaleMode.ScaleAndCrop);
                            Print("Kain",new Rect(136,698,572,243));
                        }
                    }
                    Print("Winner",new Rect(0,0,509,236));
                    string tag = state.winner == 0 ? "HostMark" : "Winner"+PosterPlayer(state.winner);
                    Print(tag,new Rect(25,744,132,128),ScaleMode.ScaleToFit);
                }
                Print("TornResults",new Rect(900,0,772,941));
                int row = 0;
                int count = 0;
                foreach (var player in state.players) if (player.placement > 0) count++;
                float scale = draw && count == 4 ? .75f : 1;
                for (int place = 1; place <= state.players.Length; place++)
                    for (int slot = 0; slot < state.players.Length; slot++)
                    {
                        if (slot == state.winner || state.players[slot].placement != place) continue;
                        float y = 265 + row * 175 * scale;
                        float left = 1170 - row * 30 * scale;
                        Print("Rank"+place,new Rect(left,y+24*scale,150,136*scale),ScaleMode.ScaleToFit);
                        int job = state.players[slot].job;
                        string portraitHero = job switch
                        {
                            ArenaSimulation.RuanJob => "Ruan",
                            ArenaSimulation.TaekJob => "Taek",
                            _ => VictoryHeroName(job)
                        };
                        if (portraitHero.Length > 0 && job != 0)
                            Print(portraitHero+"Portrait"+Mathf.Clamp(place,2,4),
                                new Rect(left+150,y+12*scale,242,160*scale),ScaleMode.ScaleToFit);
                        else
                            Print("Portrait"+(2+row%3),new Rect(left+124,y,266,176*scale),ScaleMode.ScaleToFit);
                        Print(PosterPlayer(slot),new Rect(1560,y+37*scale,96,113*scale),ScaleMode.ScaleToFit);
                        Print("Rule",new Rect(left-24,y+176*scale,1672-left-5,10));
                        row++;
                    }
                if (victoryAge < tearAt + tearDuration) return;
                if (victoryLab)
                {
                    if (Button("R    REPLAY",1094,845,245,64,true)) ReplayVictoryLab();
                    if (Button("ESC    BACK",1351,845,266,64)) ResetVictoryLab();
                }
                else if (IsNetwork)
                {
                    if (PosterButton("Return",new Rect(1094,818,564,107))) networkSession.ReturnToLobby();
                }
                else
                {
                    if (PosterButton("Rematch",new Rect(980,849,225,61))) ResetTraining();
                    if (PosterButton("Select",new Rect(1241,849,379,61))) ReturnToSelection();
                }
            }
            finally { GUI.matrix = matrix; }
        }
    }
}
