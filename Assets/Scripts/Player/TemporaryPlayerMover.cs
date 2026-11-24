using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    // Temporary M2 movement for checking two synced players. Team member 2 replaces it with the real controller.
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(PlayerNetworkState))]
    public sealed class TemporaryPlayerMover : NetworkBehaviour
    {
        const float Speed = 7, JumpSpeed = 13;

        // Set by -coreSmoke runs instead of the keyboard.
        public static float? AutomatedMove;

        Rigidbody2D body;
        Collider2D hitbox;
        PlayerNetworkState state;
        ContactFilter2D ground;
        bool jumpRequested;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitbox = GetComponent<Collider2D>();
            state = GetComponent<PlayerNetworkState>();
            ground = new ContactFilter2D();
            ground.SetNormalAngle(45, 135);
        }

        public override void OnNetworkSpawn()
        {
            if (IsOwner) state.Facing.Value = (sbyte)(transform.position.x > 0 ? -1 : 1);
        }

        void Update()
        {
            if (!IsOwner || AutomatedMove.HasValue) return;
            var keyboard = Keyboard.current;
            if (keyboard == null || !Application.isFocused) return;
            if (keyboard.spaceKey.wasPressedThisFrame) jumpRequested = true;
            // The host checks the cooldown, the phase and the ultimate again, so these checks only save requests.
            bool ultimate = keyboard.iKey.wasPressedThisFrame && state.HasUltimate.Value;
            if ((ultimate || keyboard.jKey.wasPressedThisFrame) && GameManager.CanAct && !state.Stunned) state.AttackRpc(ultimate, state.Facing.Value);
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsOwner) return;
            if (state.Stunned) { jumpRequested = false; return; }
            float move = AutomatedMove ?? ReadKeyboardMove();
            if (!GameManager.CanAct) { move = 0; jumpRequested = false; }
            var velocity = body.linearVelocity;
            velocity.x = move * Speed;
            if (jumpRequested && hitbox.IsTouching(ground)) velocity.y = JumpSpeed;
            jumpRequested = false;
            body.linearVelocity = velocity;
            if (move != 0) state.Facing.Value = (sbyte)(move > 0 ? 1 : -1);
        }

        static float ReadKeyboardMove()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !Application.isFocused) return 0;
            return (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
        }
    }
}
