using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using OfisChibi.AI;
using OfisChibi.AI.Pathfinding;
using OfisChibi.Core;
using OfisChibi.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace OfisChibi.Tests
{
    // A bot plays the whole game with a fake keyboard, the way a player would: main menu, Kat 1
    // (pickups, every mechanic, the form, the elevator), "Devam", Kat 2 (button, security door,
    // stamp, emergency exit) and back to the menu. It walks with WASD along A* paths, so walls,
    // props and doors are tested by real movement.
    //   Completion run: NPCs are switched off, so it proves the game can be finished.
    //   Stealth run: NPCs are on; the bot is not sneaky, so it only reports what happened.
    // With -shotDir <dir> it saves screenshots (including the UI) and playthrough_report.txt there.
    public class PlaythroughTests : GameBot
    {
        [UnityTearDown]
        public IEnumerator ClearScene()
        {
            GameEvents.PlayerCaught -= CountCatch;
            yield return TestScenes.Clear();
        }


        [UnityTest, Timeout(240000)]
        public IEnumerator CompletionRun_MenuToEnding_WithRealInput()
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            Log("== Completion run (NPCs off) ==");

            // Main menu
            yield return Load("MainMenu");
            yield return Shot("play_00_menu.png");
            Assert.AreEqual("Play", Selected(), "keyboard focus is not on Başla");
            Click("Controls");
            yield return null;
            Assert.AreEqual("Close", Selected(), "Kontroller panel did not take the focus");
            yield return Shot("play_00b_menu_controls.png");
            Click("Close");
            yield return null;
            Assert.AreEqual("Play", Selected(), "focus did not return to the menu");
            Click("Sound");
            yield return null;
            Assert.IsTrue(FindButton("Sound") != null && GameObject.Find("SoundPanel") != null, "Ses panel did not open");
            yield return Shot("play_01_menu_sound.png");
            Click("Sound");
            Click("Play");
            yield return WaitForScene("DemoFloor");
            BindLevel(npcsOn: false);
            yield return Shot("play_02_kat1_start.png");

            // Pause menu with the keyboard: Esc, Kontroller, back, Esc again
            PressAndRelease(keyboard.escapeKey);
            yield return null;
            Assert.AreEqual(GameState.Paused, game.State, "Esc did not pause");
            Assert.AreEqual("Resume", Selected(), "pause menu has no keyboard focus");
            Click("Controls");
            yield return null;
            Assert.AreEqual("Close", Selected());
            yield return Shot("play_02b_pause_controls.png");
            Click("Close");
            yield return null;
            Assert.AreEqual("Resume", Selected());
            PressAndRelease(keyboard.escapeKey);
            yield return null;
            Assert.AreEqual(GameState.Playing, game.State, "Esc did not resume");

            // Kat 1: lobby pickups
            yield return WalkToPickup(PickupKind.Caffeine, "lobby coffee", nearest: true);
            yield return WalkToPickup(PickupKind.Excuse, "lobby excuse note", nearest: true);
            Assert.GreaterOrEqual(inventory.Caffeine, 1, "coffee cup not picked up");
            Assert.GreaterOrEqual(inventory.Excuses, 1, "excuse note not picked up");

            // Kitchen: microwave DİNG and the coffee machine
            var microwave = Find<NoisyDevice>(d => d.name.StartsWith("Microwave"));
            bool started = false;
            microwave.Started += () => started = true;
            yield return WalkAndUse(microwave, "microwave");
            Assert.IsTrue(started, "microwave did not start");
            yield return Shot("play_03_kat1_microwave.png");

            int caffeineBefore = inventory.Caffeine;
            yield return WalkAndUse(Find<CoffeeMachine>(), "coffee machine");
            yield return new WaitForSeconds(1.4f); // it pours for 1.2 s; the player waits next to it
            Assert.Greater(inventory.Caffeine, caffeineBefore, "coffee machine gave no caffeine");

            // Open office: busy-desk fake, throw an excuse, caffeine dash
            var desk = Nearest(UnityEngine.Object.FindObjectsByType<BusyDesk>(FindObjectsSortMode.None));
            yield return WalkAndUse(desk, "busy desk");
            Assert.IsTrue(player.GetComponent<PlayerBusyFake>().Active, "busy fake did not start");
            yield return Shot("play_04_kat1_busy.png");
            yield return Hold(keyboard.sKey, 0.2f);
            Assert.IsFalse(player.GetComponent<PlayerBusyFake>().Active, "moving did not end the busy fake");

            int excuses = inventory.Excuses;
            PressAndRelease(keyboard.qKey);
            yield return null;
            Assert.AreEqual(excuses - 1, inventory.Excuses, "Q did not throw an excuse");

            int caffeine = inventory.Caffeine;
            Press(keyboard.dKey);
            yield return null;
            PressAndRelease(keyboard.leftShiftKey);
            yield return new WaitForSeconds(0.3f);
            Release(keyboard.dKey);
            Assert.AreEqual(caffeine - 1, inventory.Caffeine, "Shift did not dash");

            // Copy room: copier jam
            yield return WalkAndUse(Find<NoisyDevice>(d => d.name.StartsWith("Copier")), "copier");

            // Manager's room: the form, then back to the elevator
            yield return WalkToPickup(PickupKind.Form, "form");
            Assert.IsTrue(inventory.HasForm, "form not picked up");
            yield return Shot("play_05_kat1_form.png");
            yield return WalkTo(Find<LevelExit>().transform.position, "elevator", stopAtState: GameState.Won);
            Assert.AreEqual(GameState.Won, game.State, "elevator did not finish Kat 1");
            yield return Shot("play_06_kat1_won.png");
            Assert.AreEqual("İlk imza tamam. Asansör nedense yukarı çıkıyor...", Title());
            Assert.IsTrue(FindButton("Continue").gameObject.activeInHierarchy, "no Devam on Kat 1");
            yield return null;
            Assert.AreEqual("Continue", Selected(), "end screen has no keyboard focus");

            // Kat 2
            Click("Continue");
            yield return WaitForScene("Kat2");
            Assert.AreEqual(1f, Time.timeScale, "time still frozen on Kat 2");
            BindLevel(npcsOn: false);
            yield return Shot("play_07_kat2_start.png");

            var door = Find<SecurityDoor>();
            yield return WalkAndUse(Find<SecurityButton>(), "security button");
            Assert.IsTrue(door.IsOpen, "button did not open the door");
            yield return Shot("play_08_kat2_button.png");
            nav.Build(); // the bot's map: the open door is now a free cell
            float opened = Time.time;
            yield return WalkToPickup(PickupKind.Form, "GM stamp");
            Log($"  reached the stamp {Time.time - opened:0.0} s after the button (door stays open 12 s)");
            Assert.IsTrue(inventory.HasForm, "stamp not picked up");
            yield return Shot("play_09_kat2_stamp.png");

            yield return WalkTo(Find<LevelExit>().transform.position, "emergency exit", stopAtState: GameState.Won);
            Assert.AreEqual(GameState.Won, game.State, "emergency exit did not finish the game");
            Assert.AreEqual("Staj onaylandı! Kadroya girmeden, sandalye olmadan kaçtın.", Title());
            Assert.IsFalse(FindButton("Continue").gameObject.activeInHierarchy, "Devam on the last floor");
            yield return Shot("play_10_kat2_won.png");

            // Back to the menu
            Click("Menu");
            yield return WaitForScene("MainMenu");
            Assert.AreEqual(1f, Time.timeScale);
            Log("Completion run finished.");
            SaveReport();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator StealthRun_NpcsOn_ReportOnly()
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            Log("== Stealth run (NPCs on; same route, no sneaking) ==");
            GameEvents.PlayerCaught += CountCatch;

            yield return Load("DemoFloor");
            BindLevel(npcsOn: true);
            yield return TryRoute(() => WalkToPickup(PickupKind.Form, "form"));
            if (game.State == GameState.Playing)
                yield return TryRoute(() => WalkTo(Find<LevelExit>().transform.position, "elevator", stopAtState: GameState.Won));
            Log($"Kat 1 result: {game.State}, caught {caught}x, suspicion {Suspicion():0}");
            yield return Shot("stealth_kat1_end.png");

            caught = 0;
            yield return Load("Kat2");
            BindLevel(npcsOn: true);
            yield return TryRoute(() => WalkAndUse(Find<SecurityButton>(), "security button"));
            nav.Build();
            yield return TryRoute(() => WalkToPickup(PickupKind.Form, "GM stamp"));
            if (game.State == GameState.Playing)
                yield return TryRoute(() => WalkTo(Find<LevelExit>().transform.position, "emergency exit", stopAtState: GameState.Won));
            Log($"Kat 2 result: {game.State}, caught {caught}x, suspicion {Suspicion():0}");
            yield return Shot("stealth_kat2_end.png");
            SaveReport();
            Assert.Pass(log.ToString());
        }

    }
}
