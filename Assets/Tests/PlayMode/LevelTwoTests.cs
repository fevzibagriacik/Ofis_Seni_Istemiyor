using System.Collections;
using System.Linq;
using NUnit.Framework;
using OfisChibi.AI;
using OfisChibi.Core;
using OfisChibi.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

namespace OfisChibi.Tests
{
    // Kat 2 (teslim/002): three NPCs, auto-tiled walls, security button + door, emergency exit,
    // the Kat 1 -> Kat 2 step and the NPC speech bubbles.
    public class LevelTwoTests
    {
        GameObject player;
        PlayerInventory inventory;
        GameStateManager game;

        [UnityTearDown]
        public IEnumerator ClearScene() => TestScenes.Clear();

        IEnumerator Load(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            player = GameObject.Find("Player");
            inventory = player.GetComponent<PlayerInventory>();
            game = Object.FindAnyObjectByType<GameStateManager>();
        }

        static void Place(GameObject go, Vector2 position)
        {
            var body = go.GetComponent<Rigidbody2D>();
            body.position = position;
            body.linearVelocity = Vector2.zero;
            go.transform.position = position;
            Physics2D.SyncTransforms();
        }

        void StopNpcs()
        {
            foreach (var brain in Object.FindObjectsByType<NpcBrain>(FindObjectsSortMode.None))
            {
                brain.enabled = false;
                brain.Motor.Stop();
            }
        }

        [UnityTest]
        public IEnumerator Kat2_HasThreeNpcs_AllPatrolling()
        {
            yield return Load("Kat2");
            var names = new[] { "Micromanager", "Micromanager2", "HR" };
            var npcs = names.Select(GameObject.Find).ToArray();
            var starts = npcs.Select(n => (Vector2)n.transform.position).ToArray();
            var farthest = new float[npcs.Length]; // a route can turn back toward the start, so keep the max
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                for (int i = 0; i < npcs.Length; i++)
                    farthest[i] = Mathf.Max(farthest[i], Vector2.Distance(starts[i], npcs[i].transform.position));
                yield return null;
            }
            for (int i = 0; i < npcs.Length; i++)
            {
                Assert.AreEqual(NpcStateId.Patrol, npcs[i].GetComponent<NpcBrain>().Current, names[i]);
                Assert.Greater(farthest[i], 1f, $"{names[i]} did not walk");
            }
        }

        [UnityTest]
        public IEnumerator Kat2_WallsAreAutoTiled()
        {
            yield return Load("Kat2");
            var walls = GameObject.Find("Level/Grid/Walls").GetComponent<Tilemap>();
            Assert.AreEqual("wall_corner_tl", walls.GetTile(new Vector3Int(0, 21, 0)).name);
            Assert.AreEqual("wall_corner_br", walls.GetTile(new Vector3Int(33, 0, 0)).name);
            Assert.AreEqual("wall_t_down", walls.GetTile(new Vector3Int(7, 21, 0)).name, "kitchen wall meets the outer wall");
            Assert.AreEqual("wall_end_bottom", walls.GetTile(new Vector3Int(7, 18, 0)).name, "wall ends above the kitchen door");
        }

        [UnityTest]
        public IEnumerator SecurityButton_OpensTheDoor_ThenItLocksAgain()
        {
            yield return Load("Kat2");
            var button = Object.FindAnyObjectByType<SecurityButton>();
            var door = Object.FindAnyObjectByType<SecurityDoor>();
            var blocker = door.GetComponent<Collider2D>();
            Assert.IsFalse(door.IsOpen);
            Assert.IsTrue(blocker.enabled);

            button.Interact(player);
            yield return null;
            Assert.IsTrue(door.IsOpen, "button did not open the door");
            Assert.IsFalse(blocker.enabled, "open door still blocks");

            door.OpenFor(0.2f); // shorten the 12 s for the test
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(door.IsOpen, "door did not lock again");
            Assert.IsTrue(blocker.enabled);
        }

        [UnityTest]
        public IEnumerator SecurityButton_BeepCallsTheNpcNearby()
        {
            yield return Load("Kat2");
            var brain = GameObject.Find("Micromanager2").GetComponent<NpcBrain>();
            Object.FindAnyObjectByType<SecurityButton>().Interact(player);
            yield return null;
            Assert.AreEqual(NpcStateId.Investigate, brain.Current, "the copy-room micromanager did not hear the beep");
        }

        [UnityTest]
        public IEnumerator LockedDoor_LetsThePlayerOutFromInside()
        {
            yield return Load("Kat2");
            StopNpcs();
            var door = Object.FindAnyObjectByType<SecurityDoor>();
            Place(player, (Vector2)door.transform.position + new Vector2(0f, 0.8f)); // inside the room
            yield return null;
            yield return null;
            Assert.IsTrue(door.IsOpen, "player is locked in the manager's room");
        }

        [UnityTest]
        public IEnumerator EmergencyExit_WinsOnlyWithTheStamp()
        {
            yield return Load("Kat2");
            StopNpcs();
            var exit = Object.FindAnyObjectByType<LevelExit>();
            var exitSprite = exit.GetComponent<SpriteRenderer>();
            Assert.AreEqual("prop_emergency_exit_locked", exitSprite.sprite.name);

            Vector2 exitPoint = new Vector2(31f, 1.3f);
            Place(player, exitPoint);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(GameState.Playing, game.State, "escaped without the stamp");

            Place(player, new Vector2(28f, 4f));
            yield return new WaitForFixedUpdate();
            inventory.CollectForm();
            Assert.AreEqual("prop_emergency_exit_open", exitSprite.sprite.name, "exit did not turn green");

            Place(player, exitPoint);
            for (int i = 0; i < 10 && game.State == GameState.Playing; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(GameState.Won, game.State);
            Assert.IsFalse(game.HasNextLevel, "Kat 2 is the last floor");
            Assert.IsFalse(GameObject.Find("HUD/EndScreen/Panel/Continue").activeSelf, "no Devam after the last floor");
            Assert.IsTrue(GameObject.Find("HUD/EndScreen/Panel/Restart").activeSelf);
        }

        [UnityTest]
        public IEnumerator Kat1Win_ContinueLoadsKat2()
        {
            yield return Load("DemoFloor");
            inventory.CollectForm();
            GameEvents.RaiseLevelCompleted();
            yield return null;
            Assert.AreEqual(GameState.Won, game.State);
            var title = GameObject.Find("HUD/EndScreen/Panel/Title").GetComponent<UnityEngine.UI.Text>();
            Assert.AreEqual("İlk imza tamam. Asansör nedense yukarı çıkıyor...", title.text);
            Assert.IsTrue(GameObject.Find("HUD/EndScreen/Panel/Continue").activeSelf, "Devam button is missing");
            Assert.IsFalse(GameObject.Find("HUD/EndScreen/Panel/Restart").activeSelf, "Devam replaces Yeniden Başla");

            game.LoadNextLevel();
            yield return null;
            yield return null;
            Assert.AreEqual("Kat2", SceneManager.GetActiveScene().name);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator SpeechBubble_SaysAChaseLine()
        {
            yield return Load("DemoFloor");
            var npc = GameObject.Find("Micromanager");
            var speech = npc.GetComponent<NpcSpeechBubble>();
            npc.GetComponent<NpcBrain>().ChangeState(NpcStateId.Chase);
            yield return null;
            var chaseLines = new[] { "Bir dakikan var mı?", "Dur, acil revizyon geldi!", "Bunu toplantıda konuşalım!" };
            CollectionAssert.Contains(chaseLines, speech.Line, "bubble does not show a chase line");
        }
    }
}
