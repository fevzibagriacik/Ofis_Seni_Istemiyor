using System.Collections;
using System.Linq;
using NUnit.Framework;
using OfisChibi.AI;
using OfisChibi.Gameplay;
using OfisChibi.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace OfisChibi.Tests
{
    // Meşgul Taklidi the way a player does it: E at a desk, then the Micromanager walks right up.
    public class BusyDeskTests : GameBot
    {
        [UnityTearDown]
        public IEnumerator ClearScene()
        {
            Time.captureFramerate = 0;
            yield return TestScenes.Clear();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator DeskBusyFake_FoolsTheMicromanagerWhoComesToCheck([Values(0, 30)] int fixedFps)
        {
            Time.captureFramerate = fixedFps; // 30 = the demo recorder's fixed frame time
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return Load("DemoFloor");
            BindLevel(npcsOn: true);
            GameObject.Find("HR").SetActive(false);

            var desk = UnityEngine.Object.FindObjectsByType<BusyDesk>(FindObjectsSortMode.None)
                .OrderBy(d => Vector2.Distance(d.transform.position, new Vector2(11.5f, 8.3f))).First();
            var body = player.GetComponent<Rigidbody2D>();
            body.position = new Vector2(11.5f, 7.3f);
            player.transform.position = body.position;
            var mm = GameObject.Find("Micromanager").GetComponent<NpcBrain>();
            mm.GetComponent<Rigidbody2D>().position = new Vector2(17.5f, 6.3f);
            Physics2D.SyncTransforms();

            PressAndRelease(keyboard.eKey);
            yield return null;
            yield return null;
            var busy = player.GetComponent<PlayerBusyFake>();
            var stealth = player.GetComponent<PlayerStealth>();
            var reader = player.GetComponent<PlayerInputReader>();
            Assert.IsTrue(busy.Active, "E at the desk did not start the busy fake");

            mm.PointOfInterest = desk.Seat;
            mm.ChangeState(NpcStateId.Investigate);
            for (float t = 0; t < 8f; t += Time.deltaTime)
            {
                Assert.IsTrue(stealth.IsBusyFaking,
                    $"busy fake ended by itself at {t:0.00}s: move={reader.Move} pos={(Vector2)player.transform.position} seat={desk.Seat}");
                Assert.AreNotEqual(NpcStateId.Chase, mm.Current, $"Micromanager chased a busy intern at {t:0.00}s");
                yield return null;
            }
        }
    }
}
