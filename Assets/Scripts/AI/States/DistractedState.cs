namespace OfisChibi.AI.States
{
    // Micromanager's reaction to an excuse note: stops on the spot and "takes notes" for a while.
    // Blind and deaf meanwhile (the brain ignores noises outside Patrol/Investigate).
    public class DistractedState : INpcState
    {
        readonly NpcBrain brain;
        float timeLeft;

        public DistractedState(NpcBrain brain) => this.brain = brain;
        public NpcStateId Id => NpcStateId.Distracted;

        public void Enter()
        {
            timeLeft = brain.Config.distractedTime;
            brain.Motor.Stop();
        }

        public void Tick(float deltaTime)
        {
            timeLeft -= deltaTime;
            if (timeLeft <= 0f) brain.ChangeState(NpcStateId.Patrol);
        }

        public void Exit() { }
    }
}
