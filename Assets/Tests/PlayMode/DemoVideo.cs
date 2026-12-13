using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using OfisChibi.AI;
using OfisChibi.CameraRig;
using OfisChibi.Core;
using OfisChibi.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OfisChibi.Tests
{
    // Raw footage for the gameplay video, shot as short segments, one feature each (Antigravity edits
    // them into the 2-3 minute video). At the start of a segment the characters may be placed (a cut);
    // after that everything is real play: keyboard input, the real NPC AI, physics, UI and sounds.
    // Explicit: it only runs when asked for by name.
    //   -testFilter OfisChibi.Tests.DemoVideo.RecordRawFootage -videoDir <folder>
    [Explicit]
    public class DemoVideo : GameBot
    {
        const int Kat1Height = 20, Kat2Height = 22;
        DemoRecorder rec;

        [UnityTearDown]
        public IEnumerator ClearScene()
        {
            GameEvents.PlayerCaught -= CountCatch;
            if (rec != null) rec.End();
            yield return TestScenes.Clear();
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator RecordRawFootage()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-videoDir");
            Assert.IsTrue(i >= 0 && i + 1 < args.Length, "-videoDir <folder> is missing");
            keyboard = InputSystem.AddDevice<Keyboard>();
            rec = DemoRecorder.Begin(args[i + 1]);
            GameEvents.PlayerCaught += CountCatch;

            int o = Array.IndexOf(args, "-only"); // e.g. -only 03,04 to retake some segments
            only = o >= 0 && o + 1 < args.Length ? args[o + 1].Split(',') : null;

            if (Want("01")) yield return MenuSegment();
            if (Want("02")) yield return PickupsAndDing();
            if (Want("03")) yield return BusyFakeFoolsMicromanager();
            if (Want("04")) yield return HrNotFooledExcuseAndDash();
            if (Want("05")) yield return CaughtByMicromanager();
            if (Want("06")) yield return CopierBait();
            if (Want("07")) yield return FormAndElevatorToKat2();
            if (Want("09")) yield return PauseAndControls();
            if (Want("10")) yield return SecurityDoorAndStamp();
            if (Want("12")) yield return LoseScreen();

            Log($"Recorded {rec.Frame} frames ({rec.Frame / (float)DemoRecorder.Fps:0.0} s).");
            rec.End();
            rec = null;
        }

        // ---------- segments ----------

        IEnumerator MenuSegment()
        {
            yield return Load("MainMenu");
            Start("01_menu", "Main menu: Kontroller panel (controls explained in game), Ses panel (music/SFX volume), Başla");
            yield return Frames(1.5f);
            Click("Controls");
            yield return Frames(2.5f);
            Click("Close");
            yield return Frames(0.5f);
            Click("Sound");
            yield return Frames(1.5f);
            Click("Sound");
            yield return Frames(0.4f);
            Click("Play");
            yield return WaitForScene("DemoFloor");
            BindLevel(npcsOn: true);
            yield return Frames(1f);
            rec.Paused = true;
        }

        IEnumerator PickupsAndDing()
        {
            // Continues from the menu: Kat 1 as it starts.
            yield return EnsureScene("DemoFloor");
            var mm = Npc("Micromanager");
            Place(mm.gameObject, Cell(14, 9, Kat1Height));
            Start("02_pickups_ding", "Kat 1: pick up coffee and an excuse note (HUD updates by events, sparkle particles); microwave DİNG! draws the Micromanager (hearing, Investigate state, ? icon)");
            yield return WalkToPickup(PickupKind.Caffeine, "lobby coffee", nearest: true);
            yield return WalkToPickup(PickupKind.Excuse, "lobby excuse note", nearest: true);
            var microwave = Find<NoisyDevice>(d => d.name.StartsWith("Microwave"));
            bool dinged = false;
            microwave.WentOff += _ => dinged = true;
            yield return WalkAndUse(microwave, "microwave");
            yield return WaitUntil(() => dinged, 4f); // stay by it so the DİNG! effect is in the shot
            yield return Frames(0.6f);
            yield return WalkTo(Cell(2, 10, Kat1Height), "hide in the side room", exact: true);
            yield return WaitUntil(() => mm.Current == NpcStateId.Investigate, 4f);
            yield return Frames(5f);
            rec.Paused = true;
        }

        IEnumerator BusyFakeFoolsMicromanager()
        {
            yield return Load("DemoFloor");
            BindLevel(npcsOn: true);
            StopNpc("HR");
            var desk = Nearest(UnityEngine.Object.FindObjectsByType<BusyDesk>(FindObjectsSortMode.None), Cell(11, 11, Kat1Height));
            Place(player, Cell(11, 12, Kat1Height));
            var mm = Npc("Micromanager");
            Place(mm.gameObject, Cell(17, 13, Kat1Height));
            SnapCamera();
            Start("03_busy_fake", "Meşgul Taklidi: the intern fakes work at a desk; the Micromanager comes to check but is fooled (NpcConfig.fooledByBusyFake)");
            yield return SitDown();
            yield return Frames(0.6f);
            mm.PointOfInterest = desk.Seat;
            mm.ChangeState(NpcStateId.Investigate);
            yield return WaitUntil(() => mm.Current != NpcStateId.Investigate, 9f);
            yield return Frames(2f);
            Log($"  busy fake: Micromanager ended in {mm.Current}");
            yield return Hold(keyboard.aKey, 0.4f);
            yield return Frames(0.5f);
            rec.Paused = true;
        }

        IEnumerator HrNotFooledExcuseAndDash()
        {
            yield return Load("DemoFloor");
            BindLevel(npcsOn: true);
            StopNpc("Micromanager");
            inventory.AddExcuse();
            inventory.AddExcuse();
            inventory.AddCaffeine();
            inventory.AddCaffeine();
            Place(player, Cell(24, 14, Kat1Height));
            var hr = Npc("HR");
            hr.enabled = false;
            Place(hr.gameObject, Cell(24, 9, Kat1Height)); // same column, 5 tiles up: out of HR's 4.5 sight range
            hr.Motor.Stop();
            hr.Motor.Face(Vector2.down);
            SnapCamera();
            Start("04_hr_chase_excuse_dash", "HR spots the intern (Raycast2D line of sight): Chase state (! icon, tense music, speech bubble); an excuse note makes HR retreat; Caffeine Dash (Shift) to slip away");
            yield return Frames(0.8f);
            hr.enabled = true;
            hr.PointOfInterest = player.transform.position; // come straight down the column, not off along the patrol route
            hr.ChangeState(NpcStateId.Investigate);
            yield return Hold(keyboard.wKey, 0.25f); // one step closer, into sight; also faces the throw up
            yield return WaitUntil(() => hr.Current == NpcStateId.Chase, 3f);
            // Let HR run at the intern with the ! icon, then throw while there is still room.
            yield return WaitUntil(() => Vector2.Distance(hr.Motor.Position, player.transform.position) <= 2.0f, 1.0f);
            Log($"  throw at distance {Vector2.Distance(hr.Motor.Position, player.transform.position):0.00}");
            PressAndRelease(keyboard.qKey);
            yield return WaitUntil(() => hr.Current == NpcStateId.Retreat || hr.Current == NpcStateId.Distracted, 1.5f);
            Log($"  excuse: HR is {hr.Current}");
            yield return Frames(1.2f);
            SetMoveKeys(true, false, false, false); // left, along the open row
            yield return Frames(0.15f);
            PressAndRelease(keyboard.leftShiftKey);
            yield return Frames(0.7f);
            ReleaseKeys();
            yield return Frames(1.5f);
            Log($"  caught in this shot: {caught}");
            rec.Paused = true;
        }

        IEnumerator CaughtByMicromanager()
        {
            yield return Load("DemoFloor");
            BindLevel(npcsOn: true);
            StopNpc("HR");
            var mm = Npc("Micromanager");
            Place(player, Cell(14, 9, Kat1Height));
            Place(mm.gameObject, Cell(14, 5, Kat1Height));
            mm.Motor.Stop();
            SnapCamera();
            Start("05_caught", "Spotted by the Micromanager (Chase state): caught -> flinch animation (Animator Hit), camera shake, suspicion +40, back to the lobby");
            yield return Frames(0.6f);
            mm.PointOfInterest = player.transform.position; // he turns toward a sound from the intern's side
            mm.ChangeState(NpcStateId.Investigate);
            yield return WaitUntil(() => caught > 0, 8f);
            Log($"  caught in this shot: {caught}");
            yield return Frames(2.5f);
            rec.Paused = true;
        }

        IEnumerator CopierBait()
        {
            yield return Load("DemoFloor");
            BindLevel(npcsOn: true);
            StopNpc("HR");
            var mm = Npc("Micromanager");
            Place(player, Cell(11, 17, Kat1Height));
            Place(mm.gameObject, Cell(8, 11, Kat1Height));
            SnapCamera();
            Start("06_copier_bait", "Fotokopi Yemi: the copier jams loudly; the Micromanager walks around the desks (grid A*) to check it while the intern slips out");
            PressAndRelease(keyboard.eKey);
            yield return Frames(0.4f);
            yield return WalkTo(Cell(16, 13, Kat1Height), "leave the copy room", exact: true);
            yield return WalkTo(Cell(18, 12, Kat1Height), "wait by the cabinet", exact: true);
            yield return WaitUntil(() => mm.Current == NpcStateId.Investigate, 4f);
            yield return Frames(5f);
            rec.Paused = true;
        }

        IEnumerator FormAndElevatorToKat2()
        {
            yield return Load("DemoFloor");
            BindLevel(npcsOn: true);
            StopNpc("Micromanager");
            var hr = Npc("HR");
            Place(hr.gameObject, Cell(21, 16, Kat1Height));
            hr.ChangeState(NpcStateId.Distracted);
            Place(player, Cell(24, 10, Kat1Height));
            SnapCamera();
            Start("07_form", "HR is busy taking notes; the intern slips into the glass manager's room and takes the signature form (HUD form icon)");
            yield return WalkToPickup(PickupKind.Form, "form");
            yield return Frames(1f);
            rec.Paused = true;

            // Cut: the lobby, form in hand.
            StopNpc("HR");
            Place(player, Cell(3, 15, Kat1Height));
            SnapCamera();
            Start("08_elevator_kat2", "Elevator with the form: Kat 1 complete (GameStateManager Won), keyboard focus on Devam, Enter -> Kat 2 loads");
            yield return WalkTo(Find<LevelExit>().transform.position, "elevator", stopAtState: GameState.Won);
            yield return Frames(2.5f);
            PressAndRelease(keyboard.enterKey);
            yield return Frames(0.5f);
            if (SceneManager.GetActiveScene().name != "Kat2") Click("Continue");
            yield return WaitForScene("Kat2");
            BindLevel(npcsOn: true);
            yield return Frames(2f);
            rec.Paused = true;
        }

        IEnumerator PauseAndControls()
        {
            yield return EnsureScene("Kat2");
            Start("09_pause", "Pause menu (Esc): volume sliders, Kontroller, Devam");
            PressAndRelease(keyboard.escapeKey);
            yield return Frames(1.5f);
            Click("Controls");
            yield return Frames(2f);
            Click("Close");
            yield return Frames(0.6f);
            PressAndRelease(keyboard.escapeKey);
            yield return Frames(0.6f);
            rec.Paused = true;
        }

        IEnumerator SecurityDoorAndStamp()
        {
            // Kat 2, staged at the copy room. HR looks out of the window for this shot.
            yield return EnsureScene("Kat2");
            var hr = Npc("HR");
            hr.enabled = false;
            hr.Motor.Stop();
            Place(hr.gameObject, Cell(31, 13, Kat2Height));
            hr.Motor.Face(Vector2.right);
            StopNpc("Micromanager2"); // the beep then calls the open-office Micromanager instead
            Place(player, Cell(14, 19, Kat2Height));
            SnapCamera();
            Start("10_security_door", "Kat 2: the wall button beeps (draws the copy-room Micromanager) and opens the security door for 12 s; the intern takes the GM stamp, the emergency exit turns green");
            yield return Frames(0.5f);
            PressAndRelease(keyboard.eKey);
            yield return Frames(0.3f);
            nav.Build(); // the bot's own map: the open door is a free cell now
            yield return WalkToPickup(PickupKind.Form, "GM stamp");
            yield return Frames(1.5f);
            Start("11_escape", "Out of the manager's room (the door opens from inside) to the emergency exit: Staj onaylandı ending");
            yield return WalkTo(Find<LevelExit>().transform.position, "emergency exit", stopAtState: GameState.Won);
            yield return Frames(3f);
            rec.Paused = true;
        }

        IEnumerator LoseScreen()
        {
            yield return Load("Kat2");
            BindLevel(npcsOn: true);
            StopNpc("HR");
            StopNpc("Micromanager2");
            UnityEngine.Object.FindAnyObjectByType<SuspicionMeter>().Add(70f);
            var mm = Npc("Micromanager");
            Place(player, Cell(14, 12, Kat2Height));
            Place(mm.gameObject, Cell(14, 8, Kat2Height));
            mm.Motor.Face(Vector2.down);
            SnapCamera();
            Start("12_lose", "Suspicion bar nearly full; one more catch fills it: lose screen (Kadroya alındın...), Yeniden Başla / Ana Menü");
            yield return WaitUntil(() => game.State == GameState.Lost, 10f);
            yield return Frames(3f);
            rec.Paused = true;
        }

        // ---------- staging helpers ----------

        string[] only;
        bool Want(string number) => only == null || only.Contains(number);

        IEnumerator EnsureScene(string scene)
        {
            if (SceneManager.GetActiveScene().name == scene && player != null) yield break;
            yield return Load(scene);
            BindLevel(npcsOn: true);
        }

        void Start(string name, string description)
        {
            caught = 0;
            ReleaseKeys(); // nothing held over from the previous shot
            rec.Mark(name, description);
            rec.Paused = false;
            Log($"[segment {name}] frame {rec.Frame}");
        }

        IEnumerator Frames(float seconds)
        {
            int n = Mathf.RoundToInt(seconds * DemoRecorder.Fps);
            for (int f = 0; f < n; f++) yield return null; // frames, not seconds: also works while time is frozen
        }

        IEnumerator WaitUntil(Func<bool> condition, float maxSeconds)
        {
            int n = Mathf.RoundToInt(maxSeconds * DemoRecorder.Fps);
            for (int f = 0; f < n && !condition(); f++) yield return null;
        }

        static Vector2 Cell(int x, int row, int height) => new Vector2(x + 0.5f, height - 1 - row + 0.3f);

        static NpcBrain Npc(string name) => GameObject.Find(name).GetComponent<NpcBrain>();

        static void StopNpc(string name)
        {
            var brain = Npc(name);
            brain.enabled = false;
            brain.Motor.Stop();
            brain.gameObject.SetActive(false); // off this shot
        }

        static void Place(GameObject go, Vector2 position)
        {
            var body = go.GetComponent<Rigidbody2D>();
            body.position = position;
            body.linearVelocity = Vector2.zero;
            go.transform.position = position;
            Physics2D.SyncTransforms();
        }

        T Nearest<T>(T[] items, Vector2 point) where T : Component =>
            items.OrderBy(c => Vector2.Distance(c.transform.position, point)).First();

        // The camera follows smoothly; after placing the player, jump it there instead of sliding across the map.
        void SnapCamera()
        {
            var follow = Camera.main.GetComponent<CameraFollow>();
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var clamp = typeof(CameraFollow).GetMethod("Clamp", flags);
            var goal = (Vector3)clamp.Invoke(follow, new object[] { player.transform.position });
            goal.z = Camera.main.transform.position.z;
            typeof(CameraFollow).GetField("followPosition", flags).SetValue(follow, goal);
            typeof(CameraFollow).GetField("velocity", flags).SetValue(follow, Vector3.zero);
            Camera.main.transform.position = goal;
        }

        // E at a desk, checked: the intern must really be faking work before the shot goes on.
        IEnumerator SitDown()
        {
            var busy = player.GetComponent<PlayerBusyFake>();
            for (int attempt = 0; attempt < 3 && !busy.Active; attempt++)
            {
                PressAndRelease(keyboard.eKey);
                yield return null;
                yield return null;
            }
            Log($"  busy fake active: {busy.Active}");
        }

        // A short key press toward a point, so "last walked direction" (the throw direction) points there.
        IEnumerator FaceToward(Vector2 point)
        {
            Vector2 d = point - (Vector2)player.transform.position;
            var keys = new System.Collections.Generic.List<UnityEngine.InputSystem.Controls.KeyControl>();
            if (d.x > 0.35f) keys.Add(keyboard.dKey);
            if (d.x < -0.35f) keys.Add(keyboard.aKey);
            if (d.y > 0.35f) keys.Add(keyboard.wKey);
            if (d.y < -0.35f) keys.Add(keyboard.sKey);
            foreach (var k in keys) Press(k);
            yield return Frames(0.1f);
            foreach (var k in keys) Release(k);
            yield return null;
        }
    }
}
