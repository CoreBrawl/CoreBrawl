using UnityEngine;

namespace CoreBrawl
{
    public sealed class VesperCombatArt : ScriptableObject
    {
        [Header("Dash, impact, leaves and seal")]
        public Texture2D inkFx, ultimateBackdrop;
        [Header("Eclipse Break")]
        public Texture2D eclipseDagger, eclipseSeal, eclipseBreak;
        [Header("Side, up, down")]
        public Texture2D[] smashes;
        [Header("Combo in hit order")]
        public Texture2D[] combo;
        public bool IsReady => eclipseDagger != null && eclipseSeal != null && eclipseBreak != null
            && combo?.Length == 4 && System.Array.TrueForAll(combo,t => t != null)
            && smashes?.Length == 3 && System.Array.TrueForAll(smashes,t => t != null);
    }
}
