namespace OfisChibi.AI.States
{
    // Walks the patrol loop point by point. Seeing the player starts a chase.
    public class PatrolState : INpcState
    {
        readonly NpcBrain brain;
        public PatrolState(NpcBrain brain) => this.brain = brain;
        public NpcStateId Id => NpcStateId.Patrol;

        public void Enter()
        {
            brain.Motor.Speed = brain.Config.walkSpeed;
            brain.Motor.MoveTo(brain.Route.Current);
        }

        public void Tick(float deltaTime)
        {
            if (brain.Perception.CanSeeTarget())
            {
                brain.ChangeState(NpcStateId.Chase);
                return;
            }

            if (brain.Motor.Arrived)
            {
                brain.Route.Advance();
                brain.Motor.MoveTo(brain.Route.Current);
            }
        }

        public void Exit() { }
    }
}
