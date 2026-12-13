using OfisChibi.Audio;
using OfisChibi.CameraRig;
using OfisChibi.Core;
using OfisChibi.Feedback;
using OfisChibi.Gameplay;
using OfisChibi.UI;
using UnityEngine;

namespace OfisChibi.EditorTools
{
    // Adds the scene-level game objects of a level: the game-state manager, the suspicion meter,
    // audio (music, effects), particle feedback, camera shake, the EventSystem and the HUD canvas
    // (caffeine, excuses, task, suspicion, pause and end panels).
    // Called by LevelBuilder for each floor; it replaces these objects each time it runs.
    public static class GameplaySceneBuilder
    {
        static readonly Color SuspicionRed = new Color(0.90f, 0.33f, 0.24f);

        public static void Build(GameObject player, string nextScene, string wonText)
        {
            foreach (var name in new[] { "Game", "Audio", "HUD", "EventSystem" })
            {
                var old = GameObject.Find(name);
                if (old != null) Object.DestroyImmediate(old);
            }

            var game = new GameObject("Game");
            var state = game.AddComponent<GameStateManager>();
            GameplayAssetsFactory.Set(state, "pauseAction", GameplayAssetsFactory.Action("Player/Pause"));
            SetString(state, "nextScene", nextScene);
            var meter = game.AddComponent<SuspicionMeter>();
            GameplayAssetsFactory.Set(meter, "config", GameplayAssetsFactory.Load<SuspicionConfig>("SuspicionConfig"));

            BuildAudioAndFeedback(player, meter);
            AddCameraShake();
            UiKit.EventSystem();
            BuildHud(player, state, meter, wonText);
        }

        static void SetString(Object target, string field, string value)
        {
            var so = new UnityEditor.SerializedObject(target);
            so.FindProperty(field).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildAudioAndFeedback(GameObject player, SuspicionMeter meter)
        {
            var audio = new GameObject("Audio");
            audio.AddComponent<SfxPlayer>();

            var music = audio.AddComponent<MusicPlayer>();
            GameplayAssetsFactory.Set(music, "calm", GameplayAssetsFactory.Music("muzik_ofis"));
            GameplayAssetsFactory.Set(music, "tense", GameplayAssetsFactory.Music("muzik_patron"));

            var sfx = audio.AddComponent<GameplaySfx>();
            GameplayAssetsFactory.Set(sfx, "inventory", player.GetComponent<PlayerInventory>());
            GameplayAssetsFactory.Set(sfx, "dash", player.GetComponent<CaffeineDash>());
            GameplayAssetsFactory.Set(sfx, "thrower", player.GetComponent<ExcuseThrower>());
            GameplayAssetsFactory.Set(sfx, "meter", meter);
            GameplayAssetsFactory.Set(sfx, "music", music);
            foreach (var (field, clip) in new[] {
                ("caffeine", "kafein"), ("excuse", "kagit"), ("form", "damga"), ("dashClip", "kahve"), ("throwClip", "firlat"),
                ("spotted", "alarm"), ("caught", "vurulma"), ("won", "jingle_imza"), ("lost", "jingle_gunsonu"),
                ("buttonBeep", "bildirim"), ("doorOpen", "kapi_acil"), ("exitUnlocked", "dogru") })
                GameplayAssetsFactory.Set(sfx, field, GameplayAssetsFactory.Sfx(clip));

            var vfx = audio.AddComponent<GameplayVfx>();
            GameplayAssetsFactory.Set(vfx, "inventory", player.GetComponent<PlayerInventory>());
            GameplayAssetsFactory.Set(vfx, "dash", player.GetComponent<CaffeineDash>());
            GameplayAssetsFactory.Set(vfx, "dustPuff", VfxFactory.Load("DustPuff"));
            GameplayAssetsFactory.Set(vfx, "pickupSparkle", VfxFactory.Load("PickupSparkle"));
            GameplayAssetsFactory.Set(vfx, "soundWave", VfxFactory.Load("SoundWave"));
        }

        static void AddCameraShake()
        {
            var cam = Camera.main;
            var shake = cam.GetComponent<CameraShake>();
            if (shake == null) shake = cam.gameObject.AddComponent<CameraShake>(); // no "??": Unity objects compare to null specially
            GameplayAssetsFactory.Set(cam.GetComponent<CameraFollow>(), "shake", shake);
        }

        static void BuildHud(GameObject player, GameStateManager state, SuspicionMeter meter, string wonText)
        {
            var inventory = player.GetComponent<PlayerInventory>();
            var abilities = GameplayAssetsFactory.Load<PlayerAbilityConfig>("PlayerAbilityConfig");
            var hud = UiKit.Canvas("HUD");

            // Top-left: pockets.
            var pockets = UiKit.Panel(hud.transform, "Pockets", new Vector2(0, 1), new Vector2(24, -24), new Vector2(600, 120));
            UiKit.Icon(pockets, "CaffeineIcon", "hud_icon_caffeine", new Vector2(24, -28));
            var caffeineFill = UiKit.Bar(pockets, "CaffeineBar", new Vector2(96, -36), Color.white);
            var caffeine = pockets.gameObject.AddComponent<CaffeineHud>();
            GameplayAssetsFactory.Set(caffeine, "inventory", inventory);
            GameplayAssetsFactory.Set(caffeine, "config", abilities);
            GameplayAssetsFactory.Set(caffeine, "fill", caffeineFill);

            UiKit.Icon(pockets, "ExcuseIcon", "hud_icon_excuse", new Vector2(372, -28));
            var excuseLabel = UiKit.Label(pockets, "ExcuseCount", "×0", new Vector2(440, -28), new Vector2(60, 64), 34, TextAnchor.MiddleLeft);
            var excuses = pockets.gameObject.AddComponent<ExcuseHud>();
            GameplayAssetsFactory.Set(excuses, "inventory", inventory);
            GameplayAssetsFactory.Set(excuses, "label", excuseLabel);

            var taskIcon = UiKit.Icon(pockets, "TaskIcon", "hud_icon_task", new Vector2(492, -28));
            var task = pockets.gameObject.AddComponent<TaskHud>();
            GameplayAssetsFactory.Set(task, "inventory", inventory);
            GameplayAssetsFactory.Set(task, "icon", taskIcon);

            // Top-right: suspicion.
            var suspicionPanel = UiKit.Panel(hud.transform, "Suspicion", new Vector2(1, 1), new Vector2(-24, -24), new Vector2(380, 120));
            UiKit.Icon(suspicionPanel, "SuspicionIcon", "hud_icon_suspicion", new Vector2(24, -28));
            var suspicionFill = UiKit.Bar(suspicionPanel, "SuspicionBar", new Vector2(96, -36), SuspicionRed);
            var suspicion = suspicionPanel.gameObject.AddComponent<SuspicionHud>();
            GameplayAssetsFactory.Set(suspicion, "meter", meter);
            GameplayAssetsFactory.Set(suspicion, "fill", suspicionFill);

            // Pause panel: volumes + resume / restart / main menu.
            var pauseRoot = new GameObject("PauseMenu", typeof(RectTransform));
            pauseRoot.transform.SetParent(hud.transform, false);
            var pausePanel = UiKit.Overlay(pauseRoot.transform, "Panel", new Vector2(720, 780));
            UiKit.Label(pausePanel, "Title", "Mola", new Vector2(0, 310), new Vector2(560, 90), 56, TextAnchor.MiddleCenter, true).font = UiKit.Title;
            UiKit.VolumeSlider(pausePanel, "Müzik", VolumeChannel.Music, new Vector2(0, 220));
            UiKit.VolumeSlider(pausePanel, "Efekt", VolumeChannel.Sfx, new Vector2(0, 160));
            var resume = UiKit.Button(pausePanel, "Resume", "Devam", new Vector2(0, 60));
            var controlsFromPause = UiKit.Button(pausePanel, "Controls", "Kontroller", new Vector2(0, -40));
            var restartFromPause = UiKit.Button(pausePanel, "Restart", "Yeniden Başla", new Vector2(0, -140));
            var menuFromPause = UiKit.Button(pausePanel, "Menu", "Ana Menü", new Vector2(0, -240));
            UiKit.ControlsPanel(pauseRoot.transform, controlsFromPause);
            UiKit.Focus(pausePanel.gameObject, resume);
            var pause = pauseRoot.AddComponent<PauseMenu>();
            GameplayAssetsFactory.Set(pause, "game", state);
            GameplayAssetsFactory.Set(pause, "panel", pausePanel.gameObject);
            GameplayAssetsFactory.Set(pause, "resumeButton", resume);
            GameplayAssetsFactory.Set(pause, "restartButton", restartFromPause);
            GameplayAssetsFactory.Set(pause, "menuButton", menuFromPause);
            pausePanel.gameObject.SetActive(false);

            // End panel.
            var endRoot = new GameObject("EndScreen", typeof(RectTransform));
            endRoot.transform.SetParent(hud.transform, false);
            var endPanel = UiKit.Overlay(endRoot.transform, "Panel", new Vector2(760, 480));
            var title = UiKit.Label(endPanel, "Title", "", new Vector2(0, 110), new Vector2(660, 170), 44, TextAnchor.MiddleCenter, true);
            title.font = UiKit.Title;
            var restart = UiKit.Button(endPanel, "Restart", "Yeniden Başla", new Vector2(0, -40));
            var next = UiKit.Button(endPanel, "Continue", "Devam", new Vector2(0, -40));
            var menu = UiKit.Button(endPanel, "Menu", "Ana Menü", new Vector2(0, -140));
            var end = endRoot.AddComponent<EndScreen>();
            GameplayAssetsFactory.Set(end, "game", state);
            GameplayAssetsFactory.Set(end, "panel", endPanel.gameObject);
            GameplayAssetsFactory.Set(end, "title", title);
            GameplayAssetsFactory.Set(end, "restartButton", restart);
            GameplayAssetsFactory.Set(end, "menuButton", menu);
            GameplayAssetsFactory.Set(end, "continueButton", next);
            UiKit.Focus(endPanel.gameObject, next, restart);
            SetString(end, "wonText", wonText);
            endPanel.gameObject.SetActive(false);
        }
    }
}
