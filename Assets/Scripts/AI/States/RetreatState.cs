using UnityEngine;

namespace OfisChibi.AI.States
{
    // HR's reaction to an excuse note ("Başka toplantın mı var?"): backs away from the player,
    // checks the calendar for a moment, then returns to guarding the door.
    public class RetreatState : INpcState
    {
        const float RetreatDistance = 3f; // tiles

        readonly NpcBrain brain;
        float timeLeft;

        public RetreatState(NpcBrain brain) => this.brain = brain;
        public NpcStateId Id => NpcStateId.Retreat;

        public void Enter()
        {
            timeLeft = brain.Config.distractedTime;
            brain.Motor.Speed = brain.Config.walkSpeed;

            Vector2 me = brain.Motor.Position;
            Vector2 away = brain.Perception.Target != null
                ? (me - (Vector2)brain.Perception.Target.position).normalized
                : -brain.Motor.Heading;
            brain.Motor.MoveTo(me + away * RetreatDistance); // NavGrid picks the nearest free cell
        }

        public void Tick(float deltaTime)
        {
            timeLeft -= deltaTime;
            if (timeLeft <= 0f) brain.ChangeState(NpcStateId.Patrol);
        }

        public void Exit() { }
    }
}
