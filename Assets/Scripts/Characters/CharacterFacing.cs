using UnityEngine;

namespace OfisChibi.Characters
{
    public enum Facing { Down, Up, Side }

    // Shows the right drawing for the direction the character moves in.
    // Each character has three part rigs (Down, Up, Side); left is the Side rig mirrored.
    // Used by the player and by NPCs, because all of them move with a Rigidbody2D.
    public class CharacterFacing : MonoBehaviour
    {
        [SerializeField] Rigidbody2D body;
        [SerializeField] GameObject downRig;
        [SerializeField] GameObject upRig;
        [SerializeField] GameObject sideRig;
        [Tooltip("Below this speed the character keeps its last direction.")]
        [SerializeField] float turnThreshold = 0.2f;

        public Facing Current { get; private set; } = Facing.Down;
        public bool FacingLeft { get; private set; }

        void Start() => Show(Facing.Down, false);

        void Update()
        {
            Vector2 v = body.linearVelocity;
            if (v.magnitude < turnThreshold) return;

            // The bigger axis wins: mostly sideways = Side, mostly vertical = Up/Down.
            if (Mathf.Abs(v.x) > Mathf.Abs(v.y)) Show(Facing.Side, v.x < 0f);
            else Show(v.y > 0f ? Facing.Up : Facing.Down, FacingLeft);
        }

        // Lets NPC code turn the character toward something without moving (e.g. looking at a sound).
        public void LookAt(Vector2 direction)
        {
            if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y)) Show(Facing.Side, direction.x < 0f);
            else Show(direction.y > 0f ? Facing.Up : Facing.Down, FacingLeft);
        }

        void Show(Facing facing, bool left)
        {
            Current = facing;
            FacingLeft = left;
            downRig.SetActive(facing == Facing.Down);
            upRig.SetActive(facing == Facing.Up);
            sideRig.SetActive(facing == Facing.Side);

            var scale = sideRig.transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (left ? -1f : 1f);
            sideRig.transform.localScale = scale;
        }
    }
}
