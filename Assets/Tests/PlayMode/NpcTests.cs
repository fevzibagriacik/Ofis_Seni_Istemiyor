using System.Collections;
using System.Linq;
using NUnit.Framework;
using OfisChibi.AI;
using OfisChibi.AI.Pathfinding;
using OfisChibi.Core;
using OfisChibi.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OfisChibi.Tests
{
    // Checks the NPC AI in DemoFloor: A* paths, sight (range, cone, Raycast2D through walls/glass),
    // hearing, the state machine transitions and the two NPC personalities.
    public class NpcTests
    {
        const int GridHeight = 20;

        GameObject player, micromanager, hr;
        NpcBrain mmBrain, hrBrain;
        NavGrid nav;

        IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("DemoFloor");
            yield return null; // let Start run
            player = GameObject.Find("Player");
            micromanager = GameObject.Find("Micromanager");
            hr = GameObject.Find("HR");
            mmBrain = micromanager.GetComponent<NpcBrain>();
            hrBrain = hr.GetComponent<NpcBrain>();
            nav = Object.FindAnyObjectByType<NavGrid>();
        }

        // Feet position in the middle of a cell of map_grid.md (x right, y down from the top row).
        static Vector2 Cell(int x, int y) => new Vector2(x + 0.5f, GridHeight - 1 - y + 0.3f);

        static void Place(GameObject go, Vector2 position)
        {
            var body = go.GetComponent<Rigidbody2D>();
            body.position = position;
            body.linearVelocity = Vector2.zero;
            go.transform.position = position;
            Physics2D.SyncTransforms();
        }

        // Stops the state machines so sight can be tested from exact positions.
        void FreezeBrains()
        {
            foreach (var npc in new[] { micromanager, hr })
            {
                npc.GetComponent<NpcBrain>().enabled = false;
                npc.GetComponent<NpcMotor>().Stop();
            }
        }

        [UnityTearDown]
        public IEnumerator ClearScene() => TestScenes.Clear();

        [UnityTest]
        public IEnumerator AStar_GoesAroundTheDesk()
        {
            yield return LoadScene();
            var path = nav.FindPath(Cell(11, 9), Cell(11, 4));
            Assert.IsNotNull(path, "no path from the office to the top row");

            var deskCells = new[] { nav.WorldToCell(Cell(11, 5)), nav.WorldToCell(Cell(12, 5)) };
            foreach (var point in path)
            {
                var cell = nav.WorldToCell(point);
                Assert.IsTrue(nav.IsWalkable(cell), $"path crosses a blocked cell {cell}");
                CollectionAssert.DoesNotContain(deskCells, cell, "path goes through the desk");
            }
            Assert.Greater(path.Count, 6, "path is a straight line, so the desk was ignored");
        }

        [UnityTest]
        public IEnumerator Micromanager_Patrols()
        {
            yield return LoadScene();
            Vector2 start = micromanager.transform.position;
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(NpcStateId.Patrol, mmBrain.Current);
            Assert.Greater(Vector2.Distance(start, micromanager.transform.position), 1f, "Micromanager did not walk");
        }

        [UnityTest]
        public IEnumerator Noise_SendsOnlyTheNpcInEarshotToInvestigate()
        {
            yield return LoadScene();
            Vector2 microwave = Cell(3, 1);
            NoiseBus.Emit(microwave, 12f);
            Assert.AreEqual(NpcStateId.Investigate, mmBrain.Current, "Micromanager did not hear the DING");
            Assert.AreEqual(NpcStateId.Patrol, hrBrain.Current, "HR is too far away to hear it");

            float before = Vector2.Distance(micromanager.transform.position, microwave);
            yield return new WaitForSeconds(3f);
            float after = Vector2.Distance(micromanager.transform.position, microwave);
            Assert.Less(after, before - 1f, "Micromanager did not walk toward the noise");
        }

        [UnityTest]
        public IEnumerator Sight_WallBlocks_DoorAndGlassDoNot()
        {
            yield return LoadScene();
            FreezeBrains();
            var mm = micromanager.GetComponent<NpcPerception>();
            var motor = micromanager.GetComponent<NpcMotor>();

            Place(micromanager, Cell(5, 15)); motor.Face(Vector2.up);
            Place(player, Cell(5, 12));
            Assert.IsFalse(mm.CanSeeTarget(), "saw the player through a wall");

            // Kitchen door (7,5): looking left from the office into the kitchen.
            Place(micromanager, Cell(10, 5)); motor.Face(Vector2.left);
            Place(player, Cell(5, 5));
            Assert.IsTrue(mm.CanSeeTarget(), "did not see the player through the open doorway");

            // A cabinet (Cover layer) hides the player: (10,7) is a cabinet, (10,5) is behind it.
            Place(micromanager, Cell(10, 9)); motor.Face(Vector2.up);
            Place(player, Cell(10, 5));
            Assert.IsFalse(mm.CanSeeTarget(), "saw the player behind a cabinet");

            // ...and from the side: (22,15) is a cabinet between them on the same row.
            Place(micromanager, Cell(24, 15)); motor.Face(Vector2.left);
            Place(player, Cell(20, 15));
            Assert.IsFalse(mm.CanSeeTarget(), "saw the player beside a cabinet");

            Place(micromanager, Cell(22, 10)); motor.Face(Vector2.up);
            Place(player, Cell(22, 7));
            Assert.IsTrue(mm.CanSeeTarget(), "glass should not block sight");

            Place(player, Cell(12, 10));
            Assert.IsFalse(mm.CanSeeTarget(), "saw a player who is out of range");
            yield return null;
        }

        [UnityTest]
        public IEnumerator BusyFake_FoolsMicromanager_ButNotHR()
        {
            yield return LoadScene();
            FreezeBrains();
            var stealth = player.GetComponent<PlayerStealth>();

            Place(micromanager, Cell(12, 9)); micromanager.GetComponent<NpcMotor>().Face(Vector2.right);
            Place(hr, Cell(12, 10)); hr.GetComponent<NpcMotor>().Face(Vector2.right);
            Place(player, Cell(15, 9));
            Assert.IsTrue(micromanager.GetComponent<NpcPerception>().CanSeeTarget());
            Assert.IsTrue(hr.GetComponent<NpcPerception>().CanSeeTarget());

            stealth.IsBusyFaking = true;
            Assert.IsFalse(micromanager.GetComponent<NpcPerception>().CanSeeTarget(), "Micromanager should fall for the busy act");
            Assert.IsTrue(hr.GetComponent<NpcPerception>().CanSeeTarget(), "HR should not fall for the busy act");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SeesPlayer_Chases_AndCatches()
        {
            yield return LoadScene();
            bool chased = false;
            GameObject catcher = null;
            mmBrain.StateChanged += s => chased |= s == NpcStateId.Chase;
            System.Action<GameObject> onCaught = npc => catcher = npc;
            GameEvents.PlayerCaught += onCaught;

            yield return new WaitForSeconds(0.2f);
            var motor = micromanager.GetComponent<NpcMotor>();
            Place(player, motor.Position + motor.Heading * 1.5f);

            for (float t = 0f; t < 4f && catcher == null; t += Time.deltaTime) yield return null;
            GameEvents.PlayerCaught -= onCaught;

            Assert.IsTrue(chased, "Micromanager never started chasing");
            Assert.AreEqual(micromanager, catcher, "Micromanager did not catch the player");

            // The pause after a catch must not say an excuse-note line.
            var barks = micromanager.GetComponent<NpcSpeechBubble>();
            var excuseLines = Resources.FindObjectsOfTypeAll<NpcBarks>().SelectMany(b => b.excuse).ToArray();
            Assert.IsTrue(mmBrain.PausedAfterCatch, "catch did not start the catch pause");
            CollectionAssert.DoesNotContain(excuseLines, barks.Line, "bubble says an excuse line after a catch");
        }

        [UnityTest]
        public IEnumerator ExcuseNote_DistractsMicromanager_AndMakesHRRetreat()
        {
            yield return LoadScene();
            mmBrain.HitByExcuse();
            hrBrain.HitByExcuse();
            Assert.AreEqual(NpcStateId.Distracted, mmBrain.Current);
            Assert.AreEqual(NpcStateId.Retreat, hrBrain.Current);

            yield return new WaitForSeconds(3.5f);
            Assert.AreEqual(NpcStateId.Patrol, mmBrain.Current, "Micromanager did not go back to patrol");
            Assert.AreEqual(NpcStateId.Patrol, hrBrain.Current, "HR did not go back to the door");
        }
    }
}
