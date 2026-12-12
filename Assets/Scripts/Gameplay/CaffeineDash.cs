using System;
using System.Collections;
using OfisChibi.Player;
using UnityEngine;

namespace OfisChibi.Gameplay
{
    // Kafein Dash: spend one coffee for a short burst of speed (Left Shift).
    public class CaffeineDash : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerMovement movement;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] PlayerAbilityConfig config;

        float readyAt;

        public bool Dashing { get; private set; }
        public event Action Dashed;

        void OnEnable() => input.DashPressed += TryDash;
        void OnDisable() => input.DashPressed -= TryDash;

        void TryDash()
        {
            if (Dashing || movement.Locked || Time.time < readyAt) return;
            if (!inventory.UseCaffeine()) return;
            StartCoroutine(Dash());
            Dashed?.Invoke();
        }

        IEnumerator Dash()
        {
            Dashing = true;
            movement.SpeedMultiplier = config.dashSpeedMultiplier;
            yield return new WaitForSeconds(config.dashDuration);
            movement.SpeedMultiplier = 1f;
            Dashing = false;
            readyAt = Time.time + config.dashCooldown;
        }
    }
}
