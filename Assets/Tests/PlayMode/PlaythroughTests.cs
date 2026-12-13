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
    public class PlaythroughTests : InputTestFixture
    {
        Keyboard keyboard;
        GameObject player;
        PlayerInventory inventory;
        GameStateManager game;
        NavGrid nav;
        readonly StringBuilder log = new StringBuilder();
        int caught;
        string stuckAt;

        [UnityTearDown]
        public IEnumerator ClearScene()
        {
            GameEvents.PlayerCaught -= CountCatch;
            yield return TestScenes.Clear();
        }

        void CountCatch(GameObject _) { caught++; Log($"  CAUGHT #{caught}"); }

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

        // ---------- bot ----------

        IEnumerator TryRoute(Func<IEnumerator> step)
        {
            for (int attempt = 0; attempt < 4 && game.State == GameState.Playing; attempt++)
            {
                int before = caught;
                stuckAt = null;
                yield return step();
                if (caught == before && stuckAt == null) yield break; // done
                if (game.State != GameState.Playing) yield break; // lost: time is frozen now
                yield return new WaitForSecondsRealtime(0.8f); // let the catch flinch and respawn finish
            }
        }

        IEnumerator WalkToPickup(PickupKind kind, string label, bool nearest = false)
        {
            var pickups = UnityEngine.Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None)
                .Where(p => p.isActiveAndEnabled && KindOf(p) == kind).ToArray();
            Assert.IsNotEmpty(pickups, $"no {label} in the scene");
            var target = nearest ? Nearest(pickups) : pickups[0];
            yield return WalkTo(target.transform.position, label, exact: true);
        }

        IEnumerator WalkAndUse(Component target, string label)
        {
            Assert.IsNotNull(target, $"{label} missing");
            // Stand straight in front of it (below, then beside), like a player would; standing
            // diagonally can put a neighbouring device closer, and E uses the closest one.
            var cell = nav.WorldToCell(target.transform.position);
            var spots = new[] { Vector2Int.down, Vector2Int.left, Vector2Int.right, Vector2Int.up }
                .Select(d => cell + d).Where(nav.IsWalkable).ToList();
            Vector2 stand = spots.Count > 0 ? nav.CellToWorld(spots[0]) : (Vector2)target.transform.position;
            yield return WalkTo(stand, label, exact: true);
            if (stuckAt != null || game.State != GameState.Playing) yield break;
            PressAndRelease(keyboard.eKey);
            yield return null;
            Log($"  used {label}");
        }

        // Follows the A* path cell by cell with WASD. 'exact' also steps onto the target itself
        // (pickups are triggers), otherwise it stops on the closest free cell next to it.
        IEnumerator WalkTo(Vector2 target, string label, bool exact = false, GameState? stopAtState = null)
        {
            int catchesAtStart = caught;
            var path = nav.FindPath(player.transform.position, target);
            if (path == null) { stuckAt = $"{label}: no A* path"; Log("  " + stuckAt); Assert.IsTrue(npcsOn(), stuckAt); yield break; }
            var points = new List<Vector2>(path);
            if (exact) points.Add(target);

            for (int i = 1; i < points.Count; i++)
            {
                bool last = i == points.Count - 1;
                Vector2 goal = points[i] + (exact && last ? Vector2.zero : Vector2.down * 0.2f); // feet a bit low in the cell
                float best = float.MaxValue, lastGain = Time.time;
                while (true)
                {
                    if (caught != catchesAtStart) { ReleaseKeys(); yield break; }
                    if (stopAtState.HasValue && game.State == stopAtState.Value) { ReleaseKeys(); Log($"  reached {label}"); yield break; }
                    if (game.State != GameState.Playing) { ReleaseKeys(); yield break; }

                    Vector2 delta = goal - (Vector2)player.transform.position;
                    float distance = delta.magnitude;
                    if (distance < (last ? 0.15f : 0.3f)) break;
                    if (distance < best - 0.05f) { best = distance; lastGain = Time.time; }
                    if (Time.time - lastGain > 2f)
                    {
                        ReleaseKeys();
                        stuckAt = $"{label}: stuck at {(Vector2)player.transform.position:F2} on the way to {goal:F2}";
                        Log("  " + stuckAt);
                        yield return Shot($"stuck_{label.Replace(' ', '_')}.png");
                        if (!npcsOn()) Assert.Fail(stuckAt);
                        yield break;
                    }
                    SteerKeys(delta, last);
                    yield return null;
                }
            }
            ReleaseKeys();
            yield return null;
            if (stopAtState.HasValue && game.State != stopAtState.Value)
                for (int i = 0; i < 20 && game.State == GameState.Playing; i++) yield return new WaitForFixedUpdate();
            Log($"  reached {label}");
        }

        bool npcsOn() => UnityEngine.Object.FindObjectsByType<NpcBrain>(FindObjectsSortMode.None).Any(b => b.enabled);

        void SteerKeys(Vector2 delta, bool last)
        {
            float dead = last ? 0.06f : 0.12f;
            Set(keyboard.dKey, delta.x > dead);
            Set(keyboard.aKey, delta.x < -dead);
            Set(keyboard.wKey, delta.y > dead);
            Set(keyboard.sKey, delta.y < -dead);
        }

        void Set(KeyControl key, bool down)
        {
            if (down && !key.isPressed) Press(key);
            else if (!down && key.isPressed) Release(key);
        }

        void ReleaseKeys()
        {
            foreach (var key in new[] { keyboard.wKey, keyboard.aKey, keyboard.sKey, keyboard.dKey })
                if (key.isPressed) Release(key);
        }

        IEnumerator Hold(KeyControl key, float seconds)
        {
            Press(key);
            yield return new WaitForSeconds(seconds);
            Release(key);
            yield return null;
        }

        // ---------- scene helpers ----------

        IEnumerator Load(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
        }

        IEnumerator WaitForScene(string scene)
        {
            for (int i = 0; i < 300 && SceneManager.GetActiveScene().name != scene; i++) yield return null;
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
            yield return null;
            yield return null;
        }

        void BindLevel(bool npcsOn)
        {
            player = GameObject.Find("Player");
            inventory = player.GetComponent<PlayerInventory>();
            game = UnityEngine.Object.FindAnyObjectByType<GameStateManager>();
            nav = UnityEngine.Object.FindAnyObjectByType<NavGrid>();
            Log($"[{SceneManager.GetActiveScene().name}]");
            if (npcsOn) return;
            foreach (var brain in UnityEngine.Object.FindObjectsByType<NpcBrain>(FindObjectsSortMode.None))
            {
                brain.enabled = false;
                brain.Motor.Stop();
            }
        }

        static T Find<T>(Func<T, bool> match = null) where T : Component
        {
            var all = UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None);
            var found = match == null ? all.FirstOrDefault() : all.FirstOrDefault(match);
            Assert.IsNotNull(found, $"{typeof(T).Name} not found");
            return found;
        }

        T Nearest<T>(IEnumerable<T> items) where T : Component =>
            items.OrderBy(c => Vector2.Distance(c.transform.position, player.transform.position)).First();

        static PickupKind KindOf(Pickup pickup)
        {
            var field = typeof(Pickup).GetField("kind", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return (PickupKind)field.GetValue(pickup);
        }

        static Button FindButton(string name) =>
            UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(b => b.name == name).OrderByDescending(b => b.gameObject.activeInHierarchy).FirstOrDefault();

        void Click(string name)
        {
            var button = FindButton(name);
            Assert.IsNotNull(button, $"button {name} missing");
            Assert.IsTrue(button.gameObject.activeInHierarchy && button.interactable, $"button {name} not clickable");
            button.onClick.Invoke();
            Log($"  clicked {name}");
        }

        static string Selected()
        {
            var events = UnityEngine.EventSystems.EventSystem.current;
            return events != null && events.currentSelectedGameObject != null ? events.currentSelectedGameObject.name : null;
        }

        static string Title()
        {
            var end = GameObject.Find("HUD/EndScreen/Panel/Title");
            return end != null ? end.GetComponent<Text>().text : null;
        }

        static float Suspicion()
        {
            var meter = UnityEngine.Object.FindAnyObjectByType<SuspicionMeter>();
            return meter != null ? meter.Value : -1f;
        }

        void Log(string line)
        {
            log.AppendLine(line);
            Debug.Log("[Playthrough] " + line);
        }

        static string ShotDir()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-shotDir");
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        void SaveReport()
        {
            var dir = ShotDir();
            if (dir != null) File.AppendAllText(Path.Combine(dir, "playthrough_report.txt"), log.ToString());
        }

        // Screenshot of what the player sees: the game camera plus the screen-space UI.
        static IEnumerator Shot(string file)
        {
            var dir = ShotDir();
            yield return null;
            if (dir == null || Camera.main == null) yield break;

            var cam = Camera.main;
            var rt = new RenderTexture(1600, 900, 24);
            var changed = new List<Canvas>();
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay || !canvas.isRootCanvas) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                canvas.sortingOrder += 1000; // overlay UI is always on top; keep it above sprites in the shot
                changed.Add(canvas);
            }
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            foreach (var canvas in changed) { canvas.sortingOrder -= 1000; canvas.renderMode = RenderMode.ScreenSpaceOverlay; }
            UnityEngine.Object.Destroy(rt);
            UnityEngine.Object.Destroy(tex);
        }
    }
}
