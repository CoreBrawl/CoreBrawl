using UnityEngine;

namespace CoreBrawl
{
    public sealed class TaekCombatArt : ScriptableObject
    {
        [Header("Combo and directional smashes")]
        public Texture2D comboPoses, comboFx, smashPoses, smashFx;
        [Header("Dash and Azure Dragon")]
        public Texture2D dragonPoses, dragonFx, dragonSpirit, dragonRush, dragonMoon;

        public bool IsReady => comboPoses != null && comboFx != null && smashPoses != null && smashFx != null
            && dragonPoses != null && dragonFx != null && dragonSpirit != null && dragonRush != null && dragonMoon != null;
    }
}
