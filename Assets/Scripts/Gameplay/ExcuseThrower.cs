using System;
using OfisChibi.Player;
using UnityEngine;

namespace OfisChibi.Gameplay
{
    // Mazeret Fırlatma: throws one excuse note in the direction the player last walked.
    public class ExcuseThrower : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerMovement movement;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] PlayerAbilityConfig config;
        [SerializeField] ExcuseProjectile projectilePrefab;
        [Tooltip("Throw from chest height, not from the feet.")]
        [SerializeField] float handHeight = 0.5f;

        public event Action Thrown;

        void OnEnable() => input.ThrowPressed += Throw;
        void OnDisable() => input.ThrowPressed -= Throw;

        void Throw()
        {
            if (movement.Locked || !inventory.UseExcuse()) return;
            Vector2 start = (Vector2)transform.position + Vector2.up * handHeight;
            var note = Instantiate(projectilePrefab, start, Quaternion.identity);
            note.Launch(movement.Facing, config, gameObject);
            Thrown?.Invoke();
        }
    }
}
