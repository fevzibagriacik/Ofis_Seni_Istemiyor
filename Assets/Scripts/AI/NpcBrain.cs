using System;
using System.Collections.Generic;
using OfisChibi.AI.States;
using UnityEngine;

namespace OfisChibi.AI
{
    public enum NpcStateId { Patrol, Investigate, Chase, Distracted, Retreat }

    // The finite state machine. It holds one state at a time and switches between them.
    // Each state is its own small class in AI/States; the brain only stores shared data
    // and handles outside events (noises, excuse notes).
    //
    //   Patrol --sees player--> Chase --loses player--> Investigate --nothing found--> Patrol
    //   Patrol --hears noise--> Investigate --sees player--> Chase
    //   any   --excuse note---> Distracted (Micromanager) or Retreat (HR) --> Patrol
    public class NpcBrain : MonoBehaviour
    {
        [SerializeField] NpcConfig config;
        [SerializeField] NpcMotor motor;
        [SerializeField] NpcPerception perception;
        [SerializeField] PatrolRoute route;

        Dictionary<NpcStateId, INpcState> states;
        INpcState state;

        public event Action<NpcStateId> StateChanged;

        public NpcStateId Current => state.Id;
        public NpcConfig Config => config;
        public NpcMotor Motor => motor;
        public NpcPerception Perception => perception;
        public PatrolRoute Route => route;

        // Where to look in Investigate: a noise, or the last place the player was seen.
        public Vector2 PointOfInterest { get; set; }

        void Awake()
        {
            states = new Dictionary<NpcStateId, INpcState>
            {
                { NpcStateId.Patrol, new PatrolState(this) },
                { NpcStateId.Investigate, new InvestigateState(this) },
                { NpcStateId.Chase, new ChaseState(this) },
                { NpcStateId.Distracted, new DistractedState(this) },
                { NpcStateId.Retreat, new RetreatState(this) },
            };
        }

        void OnEnable() => perception.NoiseHeard += OnNoiseHeard;
        void OnDisable() => perception.NoiseHeard -= OnNoiseHeard;

        void Start() => ChangeState(NpcStateId.Patrol);

        void Update() => state?.Tick(Time.deltaTime);

        // True during the short stop right after catching the player. That stop reuses the
        // Distracted state, so the speech bubble checks this to avoid an excuse line.
        public bool PausedAfterCatch { get; private set; }

        public void ChangeState(NpcStateId id) => ChangeState(id, false);

        // Called by ChaseState when it catches the player.
        public void PauseAfterCatch() => ChangeState(NpcStateId.Distracted, true);

        void ChangeState(NpcStateId id, bool afterCatch)
        {
            PausedAfterCatch = afterCatch;
            state?.Exit();
            state = states[id];
            state.Enter();
            StateChanged?.Invoke(id);
        }

        // A noise only matters when the NPC is not already busy with the player.
        void OnNoiseHeard(Vector2 position)
        {
            if (state == null || (state.Id != NpcStateId.Patrol && state.Id != NpcStateId.Investigate)) return;
            PointOfInterest = position;
            ChangeState(NpcStateId.Investigate);
        }

        // Called by a thrown excuse note when it hits this NPC.
        public void HitByExcuse() =>
            ChangeState(config.excuseReaction == ExcuseReaction.Retreat ? NpcStateId.Retreat : NpcStateId.Distracted);
    }
}
