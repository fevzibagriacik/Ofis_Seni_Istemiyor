using UnityEngine;

namespace OfisChibi.Characters
{
    // Feeds the Animator: the "Speed" parameter drives the Idle <-> Run transition
    // set up in the Animator Controller (Assets/Animation/Character.controller).
    public class CharacterAnimator : MonoBehaviour
    {
        static readonly int SpeedParam = Animator.StringToHash("Speed");

        [SerializeField] Rigidbody2D body;
        [SerializeField] Animator animator;

        void Update() => animator.SetFloat(SpeedParam, body.linearVelocity.magnitude);
    }
}
