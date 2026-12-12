using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using OfisChibi.Characters;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OfisChibi.Tests
{
    // Plays DemoFloor with a fake keyboard and checks that the player walks, turns, animates and hits walls.
    public class PlayerMovementTests : InputTestFixture
    {
        Keyboard keyboard;
        GameObject player;
        Rigidbody2D body;
        CharacterFacing facing;
        Animator animator;

        // Called at the start of each test, after InputTestFixture has reset the input system.
        IEnumerator LoadScene()
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("DemoFloor");
            yield return null;
            player = GameObject.Find("Player");
            Assert.IsNotNull(player, "Player is missing from DemoFloor");
            body = player.GetComponent<Rigidbody2D>();
            facing = player.GetComponent<CharacterFacing>();
            animator = player.GetComponentInChildren<Animator>();
        }

        string Diag()
        {
            var reader = player.GetComponent<OfisChibi.Player.PlayerInputReader>();
            var field = typeof(OfisChibi.Player.PlayerInputReader).GetField("moveAction", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var action = ((UnityEngine.InputSystem.InputActionReference)field.GetValue(reader)).action;
            string controls = string.Join(",", System.Linq.Enumerable.Select(action.controls, c => c.path));
            return $"enabled={action.enabled} mapEnabled={action.actionMap.enabled} controls=[{controls}] read={reader.Move} dPressed={keyboard.dKey.isPressed} devices={InputSystem.devices.Count} kbAdded={keyboard.added} locked={player.GetComponent<OfisChibi.Player.PlayerMovement>().Locked} ts={Time.timeScale}";
        }

        [UnityTearDown]
        public IEnumerator ClearScene() => TestScenes.Clear();

        [UnityTest]
        public IEnumerator WalksRight_TurnsSide_AndRuns()
        {
            yield return LoadScene();
            float startX = player.transform.position.x;
            Press(keyboard.dKey);
            yield return new WaitForSeconds(0.25f);
            Shot("player_run_side.png");
            yield return new WaitForSeconds(0.25f);

            Assert.Greater(player.transform.position.x, startX + 0.8f, "player did not move right " + Diag());
            Assert.AreEqual(Facing.Side, facing.Current);
            Assert.IsFalse(facing.FacingLeft);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Run"), "Animator is not in Run");

            Release(keyboard.dKey);
            yield return new WaitForSeconds(0.4f);
            Assert.Less(body.linearVelocity.magnitude, 0.05f, "player kept sliding");
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "Animator did not return to Idle");
        }

        [UnityTest]
        public IEnumerator WalkingLeftUpDown_ChangesFacing()
        {
            yield return LoadScene();
            // Short presses inside the open lobby, away from the doorway above the spawn.
            Press(keyboard.aKey);
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(Facing.Side, facing.Current);
            Assert.IsTrue(facing.FacingLeft);
            Shot("player_run_left.png");
            Release(keyboard.aKey);
            yield return new WaitForSeconds(0.15f); // let the player slow down before the next key
            Press(keyboard.wKey);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(Facing.Up, facing.Current, $"v={body.linearVelocity} pos={player.transform.position} t={Time.time}");
            Shot("player_run_up.png");
            Release(keyboard.wKey);
            yield return new WaitForSeconds(0.15f); // let the player slow down before the next key
            Press(keyboard.sKey);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(Facing.Down, facing.Current);
            Shot("player_run_down.png");
            Release(keyboard.sKey);
        }

        [UnityTest]
        public IEnumerator WallStopsThePlayer()
        {
            yield return LoadScene();
            // The lobby's left wall is the tile column x = 0; its right edge is at x = 1.
            Press(keyboard.aKey);
            yield return new WaitForSeconds(2f);
            Release(keyboard.aKey);
            Assert.Greater(player.transform.position.x, 1.0f, "player walked into the wall");
            Assert.Less(player.transform.position.x, 2.0f, "player stopped too early");
        }

        // Saves what the game camera sees when the test runs with -shotDir <folder>.
        static void Shot(string file)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-shotDir");
            if (i < 0 || i + 1 >= args.Length || Camera.main == null) return;

            var cam = Camera.main;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            File.WriteAllBytes(Path.Combine(args[i + 1], file), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            UnityEngine.Object.Destroy(rt);
            UnityEngine.Object.Destroy(tex);
        }
    }
}
