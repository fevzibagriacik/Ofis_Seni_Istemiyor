using OfisChibi.Core;
using UnityEngine;

namespace OfisChibi.AI.States
{
    // Runs after the player, asking A* for a fresh path a few times per second.
    // Close enough = caught. Out of sight for too long = go and look where the player was last seen.
    public class ChaseState : INpcState
    {
        readonly NpcBrain brain;
        float lostFor;
        float repathIn;

        public ChaseState(NpcBrain brain) => this.brain = brain;
        public NpcStateId Id => NpcStateId.Chase;

        public void Enter()
        {
            lostFor = 0f;
            repathIn = 0f;
            brain.Motor.Speed = brain.Config.chaseSpeed;
            brain.PointOfInterest = brain.Perception.Target.position;
        }

        public void Tick(float deltaTime)
        {
            Vector2 target = brain.Perception.Target.position;

            if (brain.Perception.CanSeeTarget())
            {
                lostFor = 0f;
                brain.PointOfInterest = target; // remember the last place the player was seen

                if (Vector2.Distance(brain.Motor.Position, target) <= brain.Config.catchDistance)
                {
                    GameEvents.RaisePlayerCaught(brain.gameObject);
                    brain.ChangeState(NpcStateId.Distracted); // short pause so the catch fires once
                    return;
                }
            }
            else
            {
                lostFor += deltaTime;
                if (lostFor >= brain.Config.giveUpAfter)
                {
                    brain.ChangeState(NpcStateId.Investigate);
                    return;
                }
            }

            repathIn -= deltaTime;
            if (repathIn <= 0f)
            {
                brain.Motor.MoveTo(brain.PointOfInterest);
                repathIn = brain.Config.repathInterval;
            }
        }

        public void Exit() { }
    }
}
