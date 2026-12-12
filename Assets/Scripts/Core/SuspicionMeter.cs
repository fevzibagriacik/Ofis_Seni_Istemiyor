using System;
using System.Collections.Generic;
using OfisChibi.AI;
using UnityEngine;

namespace OfisChibi.Core
{
    // The "şüphe / sabır" bar. Rises while NPCs chase the player, jumps when one catches them,
    // slowly drains when the player is unseen. Full bar = game over.
    public class SuspicionMeter : MonoBehaviour
    {
        [SerializeField] SuspicionConfig config;

        readonly HashSet<NpcBrain> chasers = new HashSet<NpcBrain>();
        NpcBrain[] brains;
        bool full;

        public float Value { get; private set; }
        public float Normalized => Value / config.max;

        public event Action<float> Changed; // 0..1, for the HUD

        // Each brain reports its state changes; the meter only counts who is chasing right now.
        void Start()
        {
            brains = FindObjectsByType<NpcBrain>(FindObjectsSortMode.None);
            foreach (var brain in brains)
            {
                var b = brain;
                b.StateChanged += state => { if (state == NpcStateId.Chase) chasers.Add(b); else chasers.Remove(b); };
            }
            Changed?.Invoke(0f);
        }

        void OnEnable() => GameEvents.PlayerCaught += OnCaught;
        void OnDisable() => GameEvents.PlayerCaught -= OnCaught;

        void Update()
        {
            float rate = chasers.Count > 0 ? chasers.Count * config.risePerChaser : -config.decayPerSecond;
            Add(rate * Time.deltaTime);
        }

        void OnCaught(GameObject npc) => Add(config.catchPenalty);

        public void Add(float amount)
        {
            if (full) return;
            float before = Value;
            Value = Mathf.Clamp(Value + amount, 0f, config.max);
            if (Mathf.Approximately(before, Value)) return;
            Changed?.Invoke(Normalized);
            if (Value >= config.max)
            {
                full = true;
                GameEvents.RaiseSuspicionFull();
            }
        }
    }
}
