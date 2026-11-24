using UnityEngine;

namespace CoreBrawl
{
    // Host-side hit numbers until team member 2's characters arrive: the warrior's first slash and Core Breaker from ArenaSimulation.
    // shortcut: every job swings the same melee and the ultimate is a wider melee; add per-job attacks and projectiles with the real characters.
    public static class CombatRules
    {
        public const double AttackCooldown = .45;
        public const float Range = 2.1f, Damage = 13, Force = 8;
        public const float UltimateRange = 4, UltimateDamage = 42, UltimateForce = 17;
        public const float Height = 1.5f, CoreHeight = 1.6f, CoreMaxHp = 100;
        // Above the ground's centre, so it takes a jump to reach.
        public static readonly Vector2 CorePosition = new Vector2(0, 1.3f);

        // Same volume as ArenaSimulation.Melee: in front of the attacker, with a little room behind.
        public static bool InReach(Vector2 attacker, int face, Vector2 target, float range, float height)
            => (target.x - attacker.x) * face >= -.4f && Mathf.Abs(target.x - attacker.x) < range && Mathf.Abs(target.y - attacker.y) < height;

        // Seconds the victim's own input is ignored, so the launch is not overwritten; the training room's formula.
        public static float Stun(Vector2 launch) => Mathf.Clamp(.14f + Mathf.Abs(launch.x) * .018f, .18f, .85f);
    }
}
