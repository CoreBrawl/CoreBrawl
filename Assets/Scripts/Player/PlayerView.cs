using UnityEngine;

namespace CoreBrawl
{
    // Placeholder look until the sprite animations arrive: slot colour and a marker on the facing side.
    [RequireComponent(typeof(PlayerNetworkState))]
    public sealed class PlayerView : MonoBehaviour
    {
        static readonly Color[] SlotColors = { new Color(.3f, .75f, 1f), new Color(1f, .42f, .35f), new Color(.45f, .9f, .45f), new Color(1f, .82f, .3f) };
        static readonly Color[] TeamColors = { SlotColors[0], SlotColors[1] };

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
            // Team mode colours by team so allies read at a glance; free-for-all colours by slot.
            var game = GameManager.Instance;
            bool teams = game != null && game.Mode.Value == MatchMode.Teams;
            int index = teams ? state.Team.Value : state.Slot.Value;
            var colors = teams ? TeamColors : SlotColors;
            body.color = index >= 0 && index < colors.Length ? colors[index] : Color.gray;
            var position = face.localPosition;
            position.x = state.Facing.Value < 0 ? -faceOffset : faceOffset;
            face.localPosition = position;
        }
    }
}
