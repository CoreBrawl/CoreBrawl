using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        Texture2D respawnPlatform;
        void DrawRespawnPlatform(Vector2 position)
        {
            if(respawnPlatform==null) respawnPlatform=Resources.Load<Texture2D>("BattleEffects/Sprite_RespawnPlatform");
            if(respawnPlatform==null) return;
            // Crop the transparent export padding so the deck meets the fighter's feet.
            var uv=new Rect(49f/2172,138f/724,2071f/2172,356f/724);
            GUI.DrawTextureWithTexCoords(new Rect(position.x-72,position.y+33.8f,144,180*356f/2071),respawnPlatform,uv,true);
        }
    }
}
