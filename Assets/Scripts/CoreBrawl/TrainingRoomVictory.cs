using System.Collections;
using UnityEngine;
using UnityEngine.Video;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        const float stampAt = .22f, tearAt = 1.35f, tearDuration = .88f;
        float victoryAge;
        Texture2D gameSet, openingPose, resultsPaper, capturedArena;
        VideoPlayer victoryPlayer;
        RenderTexture heldVictoryFrame;
        internal bool HoldingVictoryFrame => heldVictoryFrame != null && heldVictoryFrame.IsCreated();
        Material victoryTear;
        Coroutine capture;
        bool attemptedCapture, startedClip;

        void UpdateVictory()
        {
            if (gameSet == null)
            {
                gameSet = Resources.Load<Texture2D>("Victory/Image_GameSet");
                openingPose = Resources.Load<Texture2D>("Victory/Image_KainOpening");
                resultsPaper = Resources.Load<Texture2D>("CharacterSelect/Image_LobbyBackground");
            }
            if (Simulation.state.winner >= 0 && Simulation.state.players[Simulation.state.winner].job != ArenaSimulation.VesperJob && victoryPlayer == null)
            {
                victoryPlayer = gameObject.AddComponent<VideoPlayer>();
                victoryPlayer.playOnAwake = false;
                victoryPlayer.audioOutputMode = VideoAudioOutputMode.None;
                victoryPlayer.renderMode = VideoRenderMode.APIOnly;
                victoryPlayer.clip = Resources.Load<VideoClip>("Victory/Clip_KainVictory");
                victoryPlayer.skipOnDrop = false;
                victoryPlayer.sendFrameReadyEvents = true;
                victoryPlayer.frameReady += HoldFinalVictoryFrame;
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

        void HoldFinalVictoryFrame(VideoPlayer player, long frame)
        {
            if (player.frameCount == 0 || frame < (long)player.frameCount - 1 || heldVictoryFrame != null) return;
            var source = player.texture;
            if (source == null) return;
            heldVictoryFrame = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(source, heldVictoryFrame);
            player.Pause();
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
            if (victoryPlayer != null)
            {
                victoryPlayer.frameReady -= HoldFinalVictoryFrame;
                victoryPlayer.Stop();
                Destroy(victoryPlayer);
            }
            if (heldVictoryFrame != null)
            {
                heldVictoryFrame.Release();
                Destroy(heldVictoryFrame);
                heldVictoryFrame = null;
            }
            victoryPlayer = null;
            victoryAge = 0;
            startedClip = attemptedCapture = false;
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
            DrawVictoryPoster();
            if (victoryAge < tearAt + tearDuration && victoryTear != null && Event.current.type == EventType.Repaint)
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
