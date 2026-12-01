using System.Collections;
using UnityEngine;
using UnityEngine.Video;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        const float stampAt = .22f, tearAt = 1.35f, tearDuration = .88f;
        float victoryAge;
        Texture2D gameSet, openingPose, finalPose, rankPortrait, resultsPaper, capturedArena;
        VideoPlayer victoryPlayer;
        Material victoryTear;
        Coroutine capture;
        bool attemptedCapture, startedClip;

        void UpdateVictory()
        {
            if (gameSet == null)
            {
                gameSet = Resources.Load<Texture2D>("Victory/Image_GameSet");
                openingPose = Resources.Load<Texture2D>("Victory/Image_KainOpening");
                finalPose = Resources.Load<Texture2D>("Victory/Image_KainFinal");
                resultsPaper = Resources.Load<Texture2D>("CharacterSelect/Image_LobbyBackground");
                rankPortrait = Resources.Load<Texture2D>("CharacterSelect/Image_KainPortrait");
            }
            if (Simulation.state.winner >= 0 && victoryPlayer == null)
            {
                victoryPlayer = gameObject.AddComponent<VideoPlayer>();
                victoryPlayer.playOnAwake = false;
                victoryPlayer.audioOutputMode = VideoAudioOutputMode.None;
                victoryPlayer.renderMode = VideoRenderMode.APIOnly;
                victoryPlayer.clip = Resources.Load<VideoClip>("Victory/Clip_KainVictory");
                victoryPlayer.Prepare();
            }
            victoryAge += Time.unscaledDeltaTime;
            if (!attemptedCapture && victoryAge >= tearAt - .12f)
            {
                attemptedCapture = true;
                capture = StartCoroutine(CaptureArena());
            }
            if (!startedClip && victoryAge >= tearAt + tearDuration && victoryPlayer != null && victoryPlayer.isPrepared)
            {
                startedClip = true;
                victoryPlayer.Play();
            }
            if (capturedArena != null && victoryAge >= tearAt + tearDuration) ReleaseTear();
        }

        IEnumerator CaptureArena()
        {
            yield return new WaitForEndOfFrame();
            if (victoryAge >= tearAt) yield break;
            var shader = Shader.Find("CoreBrawl/UI/PaperTear");
            if (shader == null || !shader.isSupported) yield break;
            capturedArena = ScreenCapture.CaptureScreenshotAsTexture();
            if (capturedArena == null) yield break;
            capturedArena.wrapMode = TextureWrapMode.Clamp;
            victoryTear = new Material(shader);
            victoryTear.SetFloat("_Aspect", (float)capturedArena.width / capturedArena.height);
        }

        void ReleaseTear()
        {
            if (capturedArena != null) Destroy(capturedArena);
            if (victoryTear != null) Destroy(victoryTear);
            capturedArena = null;
            victoryTear = null;
        }

        void ResetVictory()
        {
            if (capture != null) StopCoroutine(capture);
            capture = null;
            ReleaseTear();
            if (victoryPlayer != null) { victoryPlayer.Stop(); Destroy(victoryPlayer); }
            victoryPlayer = null;
            victoryAge = 0;
            startedClip = attemptedCapture = false;
        }

        string FighterLabel(int slot)
        {
            if (!IsNetwork && slot == 1) return BotEnabled ? "COM" : "DUMMY";
            return "P" + (slot + 1);
        }

        void DrawVictory()
        {
            if (victoryAge < tearAt)
            {
                if (victoryAge < stampAt || gameSet == null) return;
                float t = Mathf.Clamp01((victoryAge - stampAt) / .16f);
                float scale = 1 + .36f * (1-t) * (1-t);
                Box(0,0,1280,720,new Color(0,0,0,.25f*t));
                GUI.DrawTexture(new Rect(640-470*scale,344-160*scale,940*scale,320*scale),gameSet,ScaleMode.ScaleToFit);
                return;
            }
            var state = Simulation.state;
            bool draw = state.winner < 0;
            Box(0,0,1280,720,ink);
            if (resultsPaper != null) GUI.DrawTexture(new Rect(0,0,1280,720),resultsPaper);
            else Box(16,16,1248,688,paper);
            Box(36,42,9,60,orange);
            Text(draw ? "DRAW" : "WINNER",60,34,760,54,ink,true);
            Text("MATCH RESULTS",925,62,310,24,ink,true);
            Box(36,114,1206,4,ink);
            var hero = new Rect(36,145,850,425);
            Box(hero.x,hero.y,hero.width,hero.height,ink);
            if (!draw)
            {
                Texture pose = victoryPlayer != null && victoryPlayer.isPlaying && victoryPlayer.texture != null
                    ? victoryPlayer.texture : startedClip || victoryAge > tearAt+tearDuration+1 ? finalPose : openingPose;
                if (pose != null) GUI.DrawTexture(hero,pose,ScaleMode.ScaleToFit);
                Box(36,570,850,74,ink);
                Text("01   /   " + FighterLabel(state.winner) + "   KAIN",58,577,795,42,paper,true);
            }
            else Text("DRAW GAME",150,295,690,70,paper,true);

            int row = 0;
            for (int place = 1; place <= state.players.Length; place++)
                for (int slot = 0; slot < state.players.Length; slot++)
                {
                    if (slot == state.winner || state.players[slot].placement != place) continue;
                    float y = 145 + row++ * 103;
                    Box(910,y,333,92,ink);
                    if (rankPortrait != null) GUI.DrawTexture(new Rect(914,y+4,84,84),rankPortrait,ScaleMode.ScaleAndCrop);
                    Text(place==1?"1ST":place==2?"2ND":place==3?"3RD":"4TH",1015,y+3,210,34,orange,true);
                    Text(FighterLabel(slot)+"   /   KAIN",1016,y+53,215,21,paper,true);
                }
            if (victoryAge >= tearAt + tearDuration)
            {
                if (IsNetwork)
                {
                    if(Button("RETURN TO LOBBY",915,646,327,45,true)) networkSession.ReturnToLobby();
                }
                else
                {
                    if(Button("REMATCH",914,646,145,45,true)) ResetTraining();
                    if(Button("FIGHTER SELECT",1064,646,178,45)) ReturnToSelection();
                }
            }
            else if (victoryTear != null && Event.current.type == EventType.Repaint)
            {
                victoryTear.SetFloat("_Progress", Mathf.Clamp01((victoryAge-tearAt)/tearDuration));
                var matrix = GUI.matrix;
                GUI.matrix = Matrix4x4.identity;
                Graphics.DrawTexture(new Rect(0,0,Screen.width,Screen.height),capturedArena,victoryTear);
                GUI.matrix = matrix;
            }
        }
    }
}
