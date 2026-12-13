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
    // The bot shared by the playthrough tests and the demo recording: it walks with WASD along A*
    // paths, uses things with E, clicks UI buttons, and saves screenshots with the UI on top.
    public abstract class GameBot : InputTestFixture
    {
        protected Keyboard keyboard;
        protected GameObject player;
        protected PlayerInventory inventory;
        protected GameStateManager game;
        protected NavGrid nav;
        protected readonly StringBuilder log = new StringBuilder();
        protected int caught;
        protected string stuckAt;

        protected void CountCatch(GameObject _) { caught++; Log($"  CAUGHT #{caught}"); }

        // ---------- bot ----------

        protected IEnumerator TryRoute(Func<IEnumerator> step)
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

        protected IEnumerator WalkToPickup(PickupKind kind, string label, bool nearest = false)
        {
            var pickups = UnityEngine.Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None)
                .Where(p => p.isActiveAndEnabled && KindOf(p) == kind).ToArray();
            Assert.IsNotEmpty(pickups, $"no {label} in the scene");
            var target = nearest ? Nearest(pickups) : pickups[0];
            yield return WalkTo(target.transform.position, label, exact: true);
        }

        protected IEnumerator WalkAndUse(Component target, string label)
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
        protected IEnumerator WalkTo(Vector2 target, string label, bool exact = false, GameState? stopAtState = null)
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

        protected bool npcsOn() => UnityEngine.Object.FindObjectsByType<NpcBrain>(FindObjectsSortMode.None).Any(b => b.enabled);

        protected void SteerKeys(Vector2 delta, bool last)
        {
            float dead = last ? 0.06f : 0.12f;
            SetMoveKeys(delta.x < -dead, delta.x > dead, delta.y > dead, delta.y < -dead);
        }

        // The four movement keys go in ONE keyboard state event (other held keys are kept).
        // Pressing or releasing several keys one by one in the same frame lost a release now and
        // then in the test input, which left a key stuck down.
        protected void SetMoveKeys(bool left, bool right, bool up, bool down)
        {
            var keys = new List<Key>();
            foreach (var k in keyboard.allKeys)
                if (k.isPressed && k.keyCode != Key.W && k.keyCode != Key.A && k.keyCode != Key.S && k.keyCode != Key.D)
                    keys.Add(k.keyCode);
            if (left) keys.Add(Key.A);
            if (right) keys.Add(Key.D);
            if (up) keys.Add(Key.W);
            if (down) keys.Add(Key.S);
            if (keyboard.aKey.isPressed == left && keyboard.dKey.isPressed == right &&
                keyboard.wKey.isPressed == up && keyboard.sKey.isPressed == down) return; // no change
            InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(keys.ToArray()));
            InputSystem.Update();
        }

        protected void Set(KeyControl key, bool down)
        {
            if (down && !key.isPressed) Press(key);
            else if (!down && key.isPressed) Release(key);
        }

        protected void ReleaseKeys() => SetMoveKeys(false, false, false, false);

        protected IEnumerator Hold(KeyControl key, float seconds)
        {
            Press(key);
            yield return new WaitForSeconds(seconds);
            Release(key);
            yield return null;
        }

        // ---------- scene helpers ----------

        protected IEnumerator Load(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
        }

        protected IEnumerator WaitForScene(string scene)
        {
            for (int i = 0; i < 300 && SceneManager.GetActiveScene().name != scene; i++) yield return null;
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
            yield return null;
            yield return null;
        }

        protected void BindLevel(bool npcsOn)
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

        protected static T Find<T>(Func<T, bool> match = null) where T : Component
        {
            var all = UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None);
            var found = match == null ? all.FirstOrDefault() : all.FirstOrDefault(match);
            Assert.IsNotNull(found, $"{typeof(T).Name} not found");
            return found;
        }

        protected T Nearest<T>(IEnumerable<T> items) where T : Component =>
            items.OrderBy(c => Vector2.Distance(c.transform.position, player.transform.position)).First();

        protected static PickupKind KindOf(Pickup pickup)
        {
            var field = typeof(Pickup).GetField("kind", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return (PickupKind)field.GetValue(pickup);
        }

        protected static Button FindButton(string name) =>
            UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(b => b.name == name).OrderByDescending(b => b.gameObject.activeInHierarchy).FirstOrDefault();

        protected void Click(string name)
        {
            var button = FindButton(name);
            Assert.IsNotNull(button, $"button {name} missing");
            Assert.IsTrue(button.gameObject.activeInHierarchy && button.interactable, $"button {name} not clickable");
            button.onClick.Invoke();
            Log($"  clicked {name}");
        }

        protected static string Selected()
        {
            var events = UnityEngine.EventSystems.EventSystem.current;
            return events != null && events.currentSelectedGameObject != null ? events.currentSelectedGameObject.name : null;
        }

        protected static string Title()
        {
            var end = GameObject.Find("HUD/EndScreen/Panel/Title");
            return end != null ? end.GetComponent<Text>().text : null;
        }

        protected static float Suspicion()
        {
            var meter = UnityEngine.Object.FindAnyObjectByType<SuspicionMeter>();
            return meter != null ? meter.Value : -1f;
        }

        protected void Log(string line)
        {
            log.AppendLine(line);
            Debug.Log("[Playthrough] " + line);
        }

        protected static string ShotDir()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-shotDir");
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        protected void SaveReport()
        {
            var dir = ShotDir();
            if (dir != null) File.AppendAllText(Path.Combine(dir, "playthrough_report.txt"), log.ToString());
        }

        // Screenshot of what the player sees: the game camera plus the screen-space UI.
        protected static IEnumerator Shot(string file)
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
