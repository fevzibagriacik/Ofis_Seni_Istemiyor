using UnityEngine;

namespace OfisChibi.AI
{
    // What an NPC says in each mood (speech bubble). Lines come from Antigravity's teslim/002.
    [CreateAssetMenu(menuName = "OfisChibi/NPC Barks", fileName = "NpcBarks")]
    public class NpcBarks : ScriptableObject
    {
        [Tooltip("Mumbled now and then while patrolling.")]
        public string[] patrol;
        [Tooltip("Heard something (?).")]
        public string[] suspicious;
        [Tooltip("Saw the player (!).")]
        public string[] chase;
        [Tooltip("Hit by an excuse note.")]
        public string[] excuse;

        public string[] For(NpcStateId state) => state switch
        {
            NpcStateId.Patrol => patrol,
            NpcStateId.Investigate => suspicious,
            NpcStateId.Chase => chase,
            _ => excuse, // Distracted and Retreat are both reactions to an excuse note
        };
    }
}
