using UnityEngine;

namespace CoreBrawl
{
    public sealed class RuanCombatArt : ScriptableObject
    {
        [Header("Combo and directional smashes")]
        public Texture2D comboPoses, comboFx, smashPoses, smashFx;
        [Header("Dash and tiger")]
        public Texture2D tigerPoses, tigerFx, tigerHead;

        public bool IsReady => comboPoses != null && comboFx != null && smashPoses != null && smashFx != null
            && tigerPoses != null && tigerFx != null && tigerHead != null;
    }
}
