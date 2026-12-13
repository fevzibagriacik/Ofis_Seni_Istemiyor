using UnityEngine;
using UnityEngine.UI;

namespace OfisChibi.AI
{
    // Speech bubble over an NPC's head. Says a line when the NPC changes mood
    // (heard something, saw the player, got an excuse) and mumbles now and then on patrol.
    public class NpcSpeechBubble : MonoBehaviour
    {
        [SerializeField] NpcBrain brain;
        [SerializeField] NpcBarks barks;
        [SerializeField] GameObject bubble;
        [SerializeField] Text label;
        [SerializeField] float showTime = 2.2f;
        [SerializeField] Vector2 mumbleEvery = new Vector2(7f, 12f); // random seconds between patrol lines

        float hideAt, nextMumble;

        public string Line => bubble.activeSelf ? label.text : null;

        void OnEnable() => brain.StateChanged += OnState;
        void OnDisable() => brain.StateChanged -= OnState;

        void Start()
        {
            bubble.SetActive(false);
            nextMumble = Time.time + Random.Range(mumbleEvery.x, mumbleEvery.y);
        }

        void OnState(NpcStateId state)
        {
            // After a catch the chase line stays; the pause is not an excuse reaction.
            if (state != NpcStateId.Patrol && !brain.PausedAfterCatch) Say(state);
        }

        void Update()
        {
            if (bubble.activeSelf && Time.time > hideAt) bubble.SetActive(false);
            if (Time.time > nextMumble)
            {
                if (brain.Current == NpcStateId.Patrol && !bubble.activeSelf) Say(NpcStateId.Patrol);
                nextMumble = Time.time + Random.Range(mumbleEvery.x, mumbleEvery.y);
            }
        }

        void Say(NpcStateId state)
        {
            var lines = barks.For(state);
            if (lines == null || lines.Length == 0) return;
            label.text = lines[Random.Range(0, lines.Length)];
            bubble.SetActive(true);
            hideAt = Time.time + showTime;
        }
    }
}
