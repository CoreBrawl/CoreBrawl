using UnityEngine;

namespace CoreBrawl
{
    public sealed class OrinCombatArt : ScriptableObject
    {
        [Header("Combo and directional smashes")]
        public Texture2D projectiles, sigils, smashes;
        [Header("Star collapse")]
        public Texture2D starCollapse, firmament, bindings;

        public bool IsReady => projectiles != null && sigils != null && smashes != null
            && starCollapse != null && firmament != null && bindings != null;
    }
}
