using UnityEngine;

namespace CoreBrawl
{
    // Placeholder look until the sprite animations arrive: slot colour and a marker on the facing side.
    [RequireComponent(typeof(PlayerNetworkState))]
    public sealed class PlayerView : MonoBehaviour
    {
        static readonly Color[] SlotColors = { new Color(.3f, .75f, 1f), new Color(1f, .42f, .35f) };

        public SpriteRenderer body;
        public Transform face;
        PlayerNetworkState state;
        float faceOffset;

        void Awake()
        {
            state = GetComponent<PlayerNetworkState>();
            faceOffset = Mathf.Abs(face.localPosition.x);
        }

        void LateUpdate()
        {
            int slot = state.Slot.Value;
            body.color = slot >= 0 && slot < SlotColors.Length ? SlotColors[slot] : Color.gray;
            var position = face.localPosition;
            position.x = state.Facing.Value < 0 ? -faceOffset : faceOffset;
            face.localPosition = position;
        }
    }
}
