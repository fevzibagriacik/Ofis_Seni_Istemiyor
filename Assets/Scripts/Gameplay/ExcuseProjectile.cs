using OfisChibi.AI;
using UnityEngine;

namespace OfisChibi.Gameplay
{
    // The flying excuse note. Hits an NPC: that NPC reacts (notes / retreats).
    // Hits a wall or flies its full range: drops with a small sound that NPCs nearby come to check.
    public class ExcuseProjectile : MonoBehaviour
    {
        [Tooltip("What the note can hit: NPC, Walls, Cover, Props.")]
        [SerializeField] LayerMask hitLayers;
        [SerializeField] float radius = 0.35f; // wide enough to hit an NPC walking half a tile off the throw line
        [SerializeField] float spinSpeed = 720f;

        Vector2 direction;
        float speed, distanceLeft, noiseRadius;
        GameObject thrower;

        public void Launch(Vector2 dir, PlayerAbilityConfig config, GameObject owner)
        {
            direction = dir.normalized;
            speed = config.throwSpeed;
            distanceLeft = config.throwRange;
            noiseRadius = config.dropNoiseRadius;
            thrower = owner;
        }

        void FixedUpdate()
        {
            // An NPC running at the note can step into it between two casts, and a cast skips
            // colliders it starts inside (queriesStartInColliders is off for NPC sight). Check first.
            var npcUnderNote = Physics2D.OverlapCircle(transform.position, radius, hitLayers & LayerMask.GetMask("NPC"));
            if (npcUnderNote != null)
            {
                npcUnderNote.GetComponentInParent<NpcBrain>()?.HitByExcuse();
                Destroy(gameObject);
                return;
            }

            float step = Mathf.Min(speed * Time.fixedDeltaTime, distanceLeft);
            // A circle cast instead of a moving collider: a fast thin note cannot skip through a wall.
            var hit = Physics2D.CircleCast(transform.position, radius, direction, step, hitLayers);
            if (hit.collider != null && hit.collider.gameObject != thrower)
            {
                var brain = hit.collider.GetComponentInParent<NpcBrain>();
                if (brain != null) brain.HitByExcuse();
                else Drop(hit.centroid);
                Destroy(gameObject);
                return;
            }

            transform.position += (Vector3)(direction * step);
            transform.Rotate(0f, 0f, spinSpeed * Time.fixedDeltaTime);
            distanceLeft -= step;
            if (distanceLeft <= 0f)
            {
                Drop(transform.position);
                Destroy(gameObject);
            }
        }

        void Drop(Vector2 at) => NoiseBus.Emit(at, noiseRadius);
    }
}
