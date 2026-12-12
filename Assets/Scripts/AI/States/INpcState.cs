namespace OfisChibi.AI.States
{
    // One state of the NPC state machine. Enter runs once when the state starts,
    // Tick runs every frame while it is active, Exit runs once when it ends.
    public interface INpcState
    {
        NpcStateId Id { get; }
        void Enter();
        void Tick(float deltaTime);
        void Exit();
    }
}
