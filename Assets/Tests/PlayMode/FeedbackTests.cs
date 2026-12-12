using System.Collections;
using System.Linq;
using NUnit.Framework;
using OfisChibi.Audio;
using OfisChibi.Core;
using OfisChibi.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace OfisChibi.Tests
{
    // Main menu, volume settings, music mood, hit animation and particles.
    public class FeedbackTests
    {
        [UnityTearDown]
        public IEnumerator ClearScene() => TestScenes.Clear();

        [UnityTest]
        public IEnumerator MainMenu_PlayLoadsTheLevel()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Object.FindAnyObjectByType<OfisChibi.UI.MainMenu>().Play();
            yield return null;
            yield return null;
            Assert.AreEqual("DemoFloor", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator MusicSlider_SavesAndChangesTheMusicVolume()
        {
            float saved = AudioSettingsStore.Get(VolumeChannel.Music);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Object.FindAnyObjectByType<OfisChibi.UI.MainMenu>().ToggleSettings(); // open the "Ses" panel
            yield return null;
            try
            {
                var slider = Object.FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .First(s => s.name == "MüzikSlider");
                slider.value = 0.2f;
                Assert.AreEqual(0.2f, AudioSettingsStore.Get(VolumeChannel.Music), 0.001f);
                var source = Object.FindAnyObjectByType<MusicPlayer>().GetComponent<AudioSource>();
                Assert.AreEqual(0.2f, source.volume, 0.001f, "music did not follow the slider");
            }
            finally
            {
                AudioSettingsStore.Set(VolumeChannel.Music, saved); // PlayerPrefs survive the test
            }
        }

        [UnityTest]
        public IEnumerator Chase_SwitchesTheMusicToTense()
        {
            yield return SceneManager.LoadSceneAsync("DemoFloor");
            yield return new WaitForSeconds(0.2f);
            var music = Object.FindAnyObjectByType<MusicPlayer>();
            Assert.IsFalse(music.IsTense);

            var npc = GameObject.Find("Micromanager").GetComponent<OfisChibi.AI.NpcMotor>();
            var player = GameObject.Find("Player");
            var body = player.GetComponent<Rigidbody2D>();
            body.position = npc.Position + npc.Heading * 1.5f;
            player.transform.position = body.position;
            Physics2D.SyncTransforms();

            for (float t = 0f; t < 1f && !music.IsTense; t += Time.deltaTime) yield return null;
            Assert.IsTrue(music.IsTense, "music did not change when the chase started");
        }

        [UnityTest]
        public IEnumerator Caught_PlaysTheHitAnimation()
        {
            yield return SceneManager.LoadSceneAsync("DemoFloor");
            yield return null;
            var player = GameObject.Find("Player");
            var animator = player.GetComponentInChildren<Animator>();

            GameEvents.RaisePlayerCaught(GameObject.Find("HR"));
            yield return new WaitForSeconds(0.15f);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Hit"), "Hit state is not playing");
            Assert.IsTrue(player.GetComponent<OfisChibi.Player.PlayerMovement>().Locked, "player can move while flinching");

            yield return new WaitForSeconds(0.8f);
            Assert.IsFalse(animator.GetCurrentAnimatorStateInfo(0).IsName("Hit"), "Hit did not return to Idle");
        }

        [UnityTest]
        public IEnumerator Pickup_SpawnsSparkles()
        {
            yield return SceneManager.LoadSceneAsync("DemoFloor");
            yield return null;
            GameObject.Find("Player").GetComponent<PlayerInventory>().AddCaffeine();
            yield return null;
            Assert.IsNotNull(GameObject.Find("PickupSparkle(Clone)"), "no sparkle effect");
        }
    }
}
