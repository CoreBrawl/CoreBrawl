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
        string victoryHero;
        bool playedVictoryMusic, playedTear;

        static string VictoryHeroName(int job) => job switch
        {
            0 => "Kain",
            ArenaSimulation.VesperJob => "Vesper",
            ArenaSimulation.OrinJob => "Orin",
            ArenaSimulation.RuanJob => "Ruan",
            ArenaSimulation.TaekJob => "Taek",
            _ => string.Empty
        };

        void UpdateVictory()
        {
            if (gameSet == null)
            {
                gameSet = Resources.Load<Texture2D>("Victory/Image_GameSet");
                resultsPaper = Resources.Load<Texture2D>("CharacterSelect/Image_LobbyBackground");
            }
            var state = Simulation.state;
            if (!playedVictoryMusic) { playedVictoryMusic = true; GameMusic.Play(GameMusic.Victory, false, .3f, GameMusic.Results); }
            if (state.winner >= 0 && victoryHero == null)
            {
                int job = state.players[state.winner].job;
                victoryHero = VictoryHeroName(job);
                // Taek currently has an illustrated victory pose only.
                if (job == ArenaSimulation.TaekJob) openingPose = Resources.Load<Texture2D>("Victory/Image_TaekFinal");
                else if (victoryHero.Length > 0) PrepareVictoryClip();
            }
            victoryAge += Time.unscaledDeltaTime;
            if (!playedTear && victoryTear != null && victoryAge >= tearAt)
            {
                playedTear = true;
                PlaySfx("Audio/SFX/SFX_PaperTearShort", 1, 1.4f);
            }
            if (!attemptedCapture && victoryAge >= tearAt - .12f)
            {
                attemptedCapture = true;
                capture = StartCoroutine(CaptureArena());
            }
            if (!startedClip && victoryAge >= tearAt + tearDuration && victoryPlayer != null && victoryPlayer.isPrepared)
            {
                startedClip = true;
                victoryPlayer.Play();
                var winnerKit = Simulation.state.winner >= 0 ? FighterSfx.KitFor(Simulation.state.players[Simulation.state.winner].job) : null;
                if (winnerKit != null) PlaySfx(winnerKit.Clip(FighterSfx.Draw), .95f);
            }
            if (capturedArena != null && victoryAge >= tearAt + tearDuration) ReleaseTear();
        }

        void PrepareVictoryClip()
        {
            openingPose = Resources.Load<Texture2D>($"Victory/Image_{victoryHero}Opening");
            var clip = Resources.Load<VideoClip>($"Victory/Clip_{victoryHero}Victory");
            if (clip == null)
            {
                VictoryClipFailed(null, "Missing victory clip");
                return;
            }
            victoryPlayer = gameObject.AddComponent<VideoPlayer>();
            victoryPlayer.playOnAwake = false;
            victoryPlayer.audioOutputMode = VideoAudioOutputMode.None;
            victoryPlayer.renderMode = VideoRenderMode.APIOnly;
            victoryPlayer.clip = clip;
            victoryPlayer.skipOnDrop = false;
            victoryPlayer.sendFrameReadyEvents = true;
            victoryPlayer.frameReady += HoldFinalVictoryFrame;
            victoryPlayer.errorReceived += VictoryClipFailed;
            victoryPlayer.Prepare();
        }

        void VictoryClipFailed(VideoPlayer player, string message)
        {
            Debug.LogWarning($"{victoryHero} victory video: {message}");
            openingPose = Resources.Load<Texture2D>($"Victory/Image_{victoryHero}Final");
            ReleaseVictoryPlayer();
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

        void ReleaseVictoryPlayer()
        {
            if (victoryPlayer == null) return;
            victoryPlayer.frameReady -= HoldFinalVictoryFrame;
            victoryPlayer.errorReceived -= VictoryClipFailed;
            victoryPlayer.Stop();
            Destroy(victoryPlayer);
            victoryPlayer = null;
        }

        void ResetVictory()
        {
            if (capture != null) StopCoroutine(capture);
            capture = null;
            ReleaseTear();
            ReleaseVictoryPlayer();
            if (heldVictoryFrame != null)
            {
                heldVictoryFrame.Release();
                Destroy(heldVictoryFrame);
                heldVictoryFrame = null;
            }
            victoryHero = null;
            playedVictoryMusic = playedTear = false;
            openingPose = null;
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
