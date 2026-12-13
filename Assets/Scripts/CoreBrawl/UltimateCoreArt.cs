using System;
using UnityEngine;

namespace CoreBrawl
{
    public sealed class UltimateCoreArt : IDisposable
    {
        public readonly Texture2D normal=Resources.Load<Texture2D>("UltimateCore/Sprite_UltimateCore");
        public readonly Texture2D damaged=Resources.Load<Texture2D>("UltimateCore/Sprite_UltimateCore_Damaged");
        public readonly Texture2D critical=Resources.Load<Texture2D>("UltimateCore/Sprite_UltimateCore_Critical");
        public readonly RenderTexture warrior, panel, opponentPanel, vesper, vesperPanel, vesperRoll, orin, orinPanel, orinRoll;
        internal RenderTexture ruan, ruanPanel, ruanRoll, ruanCombo, ruanSmash, ruanTiger;
        internal RenderTexture taek, taekPanel, taekRoll, taekCombo, taekSmash, taekDragon;
        public bool IsReady => normal!=null && damaged!=null && critical!=null && warrior!=null && panel!=null && opponentPanel!=null;
        public UltimateCoreArt()
        {
            var shader=Resources.Load<Shader>("UltimateCore/Shader_Silhouette");
            if(shader==null || !shader.isSupported) return;
            var material=new Material(shader);
            warrior=Silhouette("TrainingInk/Sprite_InkWarrior",material);
            vesper=Silhouette("Vesper/Sprite_Vesper",material);
            vesperRoll=Silhouette("Vesper/Sprite_VesperDoubleJump",material);
            vesperPanel=Silhouette("BattleHud/Image_VesperHud",material);
            orin=Silhouette("Orin/Sprite_Orin",material);
            orinRoll=Silhouette("Orin/Sprite_OrinDoubleJump",material);
            orinPanel=Silhouette("BattleHud/Image_OrinHud",material);
            panel=Silhouette("BattleHud/Image_KainHud",material);
            opponentPanel=Silhouette("BattleHud/Image_KainHudCOM",material);
            UnityEngine.Object.DestroyImmediate(material);
        }
        // Only matches with Ruan need the additional pose masks.
        internal void PrepareRuan(RuanCombatArt ruanArt)
        {
            if(ruan!=null || ruanArt==null || !ruanArt.IsReady) return;
            var shader=Resources.Load<Shader>("UltimateCore/Shader_Silhouette");
            if(shader==null || !shader.isSupported) return;
            var material=new Material(shader);
            try
            {
                ruan=Silhouette("Ruan/Sprite_Ruan",material);
                ruanRoll=Silhouette("Ruan/Sprite_RuanDoubleJump",material);
                ruanPanel=Silhouette("BattleHud/Image_RuanHud",material);
                ruanCombo=Silhouette(ruanArt.comboPoses,material);
                ruanSmash=Silhouette(ruanArt.smashPoses,material);
                ruanTiger=Silhouette(ruanArt.tigerPoses,material);
            }
            finally { UnityEngine.Object.DestroyImmediate(material); }
        }
        // Allocate the full-size masks only once, including matches with multiple Taek players.
        internal void PrepareTaek(TaekCombatArt art)
        {
            if(taek!=null || art==null || !art.IsReady) return;
            var shader=Resources.Load<Shader>("UltimateCore/Shader_Silhouette");
            if(shader==null || !shader.isSupported) return;
            var material=new Material(shader);
            try
            {
                taek=Silhouette("Taek/Sprite_Taek",material);
                taekRoll=Silhouette("Taek/Sprite_TaekDoubleJump",material);
                taekPanel=Silhouette("BattleHud/Image_TaekHud",material);
                taekCombo=Silhouette(art.comboPoses,material);
                taekSmash=Silhouette(art.smashPoses,material);
                taekDragon=Silhouette(art.dragonPoses,material);
            }
            finally { UnityEngine.Object.DestroyImmediate(material); }
        }
        static RenderTexture Silhouette(string path,Material material)
            => Silhouette(Resources.Load<Texture2D>(path),material);
        static RenderTexture Silhouette(Texture2D source,Material material)
        {
            if(source==null) return null;
            var result=new RenderTexture(source.width,source.height,0,RenderTextureFormat.ARGB32);
            result.name="Texture_UltimateSilhouette"; result.Create();
            var previous=RenderTexture.active;
            Graphics.Blit(source,result,material);
            RenderTexture.active=previous;
            return result;
        }
        public static int DamageStage(float health) => health>65 ? 0 : health>30 ? 1 : 2;
        public Texture2D Core(float health) => DamageStage(health)==0 ? normal : DamageStage(health)==1 ? damaged : critical;
        public void Dispose()
        {
            foreach(var texture in new[]{warrior,panel,opponentPanel,vesper,vesperPanel,vesperRoll,orin,orinPanel,orinRoll,
                ruan,ruanPanel,ruanRoll,ruanCombo,ruanSmash,ruanTiger,taek,taekPanel,taekRoll,taekCombo,taekSmash,taekDragon})
                if(texture!=null) { texture.Release(); UnityEngine.Object.DestroyImmediate(texture); }
        }
    }
}
