using System.Linq;
using System.Collections;
using NUnit.Framework;
using OfisChibi.AI;
using OfisChibi.Core;
using OfisChibi.Gameplay;
using OfisChibi.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OfisChibi.Tests
{
    // Plays DemoFloor with a fake keyboard and checks the office tricks, the suspicion bar,
    // pause, win and lose.
    [Timeout(60000)] // a frozen timeScale must fail the test, not hang the run
    public class MechanicsTests : InputTestFixture
    {
        const int GridHeight = 20;

        Keyboard keyboard;
        GameObject player, micromanager;
        PlayerInventory inventory;
        GameStateManager game;
        SuspicionMeter meter;

        IEnumerator LoadScene()
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("DemoFloor");
            yield return null;
            player = GameObject.Find("Player");
            micromanager = GameObject.Find("Micromanager");
            inventory = player.GetComponent<PlayerInventory>();
            game = Object.FindAnyObjectByType<GameStateManager>();
            meter = Object.FindAnyObjectByType<SuspicionMeter>();
        }

        [UnityTearDown]
        public IEnumerator ClearScene() => TestScenes.Clear();

        static Vector2 Cell(int x, int y) => new Vector2(x + 0.5f, GridHeight - 1 - y + 0.3f);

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
        public IEnumerator CoffeeCup_IsPickedUp()
        {
            yield return LoadScene();
            Place(player, Cell(3, 17));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(1, inventory.Caffeine, "coffee cup was not picked up");
        }

        [UnityTest]
        public IEnumerator CaffeineDash_SpendsCoffee_AndSpeedsUp()
        {
            yield return LoadScene();
            StopNpcs();
            var body = player.GetComponent<Rigidbody2D>();
            Place(player, Cell(9, 10));
            inventory.AddCaffeine();

            Press(keyboard.dKey);
            yield return new WaitForSeconds(0.4f);
            float walkSpeed = body.linearVelocity.magnitude;
            Press(keyboard.leftShiftKey);
            yield return new WaitForSeconds(0.2f);
            float dashSpeed = body.linearVelocity.magnitude;
            Release(keyboard.leftShiftKey);
            Release(keyboard.dKey);

            Assert.AreEqual(0, inventory.Caffeine, "dash did not use the coffee");
            Assert.Greater(dashSpeed, walkSpeed * 1.5f, $"dash is not faster: walk {walkSpeed}, dash {dashSpeed}");
        }

        [UnityTest]
        public IEnumerator Microwave_Ding_CallsTheMicromanager()
        {
            yield return LoadScene();
            Place(player, Cell(3, 2));
            var brain = micromanager.GetComponent<NpcBrain>();

            PressAndRelease(keyboard.eKey);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(NpcStateId.Patrol, brain.Current, "noise came before the microwave finished");
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(NpcStateId.Investigate, brain.Current, "Micromanager did not come for the DING");
        }

        [UnityTest]
        public IEnumerator BusyDesk_HidesFromMicromanager_UntilThePlayerMoves()
        {
            yield return LoadScene();
            StopNpcs();
            var stealth = player.GetComponent<PlayerStealth>();
            var movement = player.GetComponent<PlayerMovement>();
            Place(player, Cell(13, 6));

            PressAndRelease(keyboard.eKey);
            yield return null;
            Assert.IsTrue(stealth.IsBusyFaking, "pressing E at the desk did not start the busy act");
            Assert.IsTrue(movement.Locked);

            yield return new WaitForSeconds(0.3f);
            Press(keyboard.sKey);
            yield return new WaitForSeconds(0.1f);
            Release(keyboard.sKey);
            Assert.IsFalse(stealth.IsBusyFaking, "moving did not end the busy act");
            Assert.IsFalse(movement.Locked);
        }

        [UnityTest]
        public IEnumerator ThrownExcuse_DistractsTheMicromanager()
        {
            yield return LoadScene();
            StopNpcs();
            var brain = micromanager.GetComponent<NpcBrain>();
            Place(micromanager, Cell(13, 10));
            Place(player, Cell(13, 8)); // the player faces down at the start, so the note flies down
            inventory.AddExcuse();

            PressAndRelease(keyboard.qKey);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0, inventory.Excuses);
            Assert.AreEqual(NpcStateId.Distracted, brain.Current, "the note did not hit the Micromanager");
        }

        [UnityTest]
        public IEnumerator ThrownExcuse_HitsAnNpcRunningAtThePlayer()
        {
            // The NPC runs into the note between two physics steps; the note must still hit.
            yield return LoadScene();
            StopNpcs();
            var brain = micromanager.GetComponent<NpcBrain>();
            Place(micromanager, Cell(13, 11));
            Place(player, Cell(13, 8)); // faces down at the start, so the note flies at the NPC
            inventory.AddExcuse();
            brain.Motor.Speed = 3.3f;
            brain.Motor.MoveTo(Cell(13, 8));

            PressAndRelease(keyboard.qKey);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(NpcStateId.Distracted, brain.Current, "the note flew through the running NPC");
        }

        [UnityTest]
        public IEnumerator Camera_ShowsTheMicrowaveBelowTheHudBar()
        {
            // The microwave is on the top row; the HUD bar covers the top ~12% of the screen.
            yield return LoadScene();
            StopNpcs();
            var microwave = Object.FindObjectsByType<NoisyDevice>(FindObjectsSortMode.None).First(d => d.name.StartsWith("Microwave"));
            Place(player, (Vector2)microwave.transform.position + Vector2.down * 0.8f);
            yield return new WaitForSeconds(1f);
            float top = Camera.main.WorldToViewportPoint(microwave.GetComponentInChildren<SpriteRenderer>().bounds.max).y;
            Assert.Less(top, 0.875f, "the HUD bar covers the microwave");
        }

        [UnityTest]
        public IEnumerator Elevator_WinsOnlyWithTheForm()
        {
            yield return LoadScene();
            StopNpcs();
            Vector2 elevator = new Vector2(4f, 1.3f);

            Place(player, elevator);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(GameState.Playing, game.State, "won without the form");

            Place(player, Cell(4, 15));
            yield return new WaitForFixedUpdate();
            inventory.CollectForm();
            Place(player, elevator);
            // Winning freezes time, so stop waiting for physics as soon as the state changes.
            for (int i = 0; i < 10 && game.State == GameState.Playing; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(GameState.Won, game.State, "reaching the elevator with the form did not win");
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(GameObject.Find("HUD/EndScreen/Panel") != null, "end panel is not shown");
        }

        [UnityTest]
        public IEnumerator Caught_SendsBack_AndRaisesSuspicion()
        {
            yield return LoadScene();
            StopNpcs();
            Vector2 start = player.transform.position;
            Place(player, Cell(9, 10));

            GameEvents.RaisePlayerCaught(micromanager);
            yield return new WaitForSeconds(0.8f); // the Hit flinch plays first
            Assert.Less(Vector2.Distance(player.transform.position, start), 0.1f, "player was not sent back to the lobby");
            Assert.GreaterOrEqual(meter.Value, 36f, "catching did not raise suspicion"); // +40, minus a little decay during the flinch
        }

        [UnityTest]
        public IEnumerator FullSuspicion_Loses_AndRestartReloads()
        {
            yield return LoadScene();
            meter.Add(1000f);
            yield return null;
            Assert.AreEqual(GameState.Lost, game.State);
            var title = GameObject.Find("HUD/EndScreen/Panel/Title").GetComponent<UnityEngine.UI.Text>();
            Assert.AreEqual("Kadroya alındın. Yeni yerin: lobi, sandalye no 0112.", title.text);

            game.Restart();
            yield return null;
            yield return null;
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(GameState.Playing, Object.FindAnyObjectByType<GameStateManager>().State);
        }

        [UnityTest]
        public IEnumerator Escape_PausesAndResumes()
        {
            yield return LoadScene();
            PressAndRelease(keyboard.escapeKey);
            yield return null;
            Assert.AreEqual(GameState.Paused, game.State);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsNotNull(GameObject.Find("HUD/PauseMenu/Panel"), "pause panel is not shown");

            PressAndRelease(keyboard.escapeKey);
            yield return null;
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
