using UnityEngine;

namespace OfisChibi.AI.States
{
    // Goes to the point of interest (a noise, or where the player was last seen),
    // looks around for a while, then goes back to patrolling.
    public class InvestigateState : INpcState
    {
        const float LookTurnEvery = 0.8f; // seconds between head turns while searching

        readonly NpcBrain brain;
        bool searching;
        float searchTimeLeft;
        float nextTurn;
        Vector2 lookDirection;

        public InvestigateState(NpcBrain brain) => this.brain = brain;
        public NpcStateId Id => NpcStateId.Investigate;

        public void Enter()
        {
            searching = false;
            brain.Motor.Speed = brain.Config.walkSpeed;
            brain.Motor.Face(brain.PointOfInterest - brain.Motor.Position);
            if (!brain.Motor.MoveTo(brain.PointOfInterest)) StartSearching();
        }

        public void Tick(float deltaTime)
        {
            if (brain.Perception.CanSeeTarget())
            {
                brain.ChangeState(NpcStateId.Chase);
                return;
            }

            if (!searching)
            {
                if (brain.Motor.Arrived) StartSearching();
                return;
            }

            searchTimeLeft -= deltaTime;
            nextTurn -= deltaTime;
            if (nextTurn <= 0f)
            {
                lookDirection = new Vector2(-lookDirection.y, lookDirection.x); // turn 90 degrees
                brain.Motor.Face(lookDirection);
                nextTurn = LookTurnEvery;
            }

            if (searchTimeLeft <= 0f) brain.ChangeState(NpcStateId.Patrol);
        }

        void StartSearching()
        {
            searching = true;
            searchTimeLeft = brain.Config.investigateWait;
            nextTurn = LookTurnEvery;
            lookDirection = brain.Motor.Heading;
            brain.Motor.Stop();
        }

        public void Exit() { }
    }
}
