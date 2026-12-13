using OfisChibi.Audio;
using OfisChibi.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OfisChibi.EditorTools
{
    // Builds Assets/Scenes/MainMenu.unity: Antigravity's background and logo (teslim/002), Başla / Ses / Çıkış
    // buttons, a sound panel with the two volume sliders, title music. Also sets the build order:
    // MainMenu, Kat 1, Kat 2.
    public static class MenuSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/MainMenu.unity";


        [MenuItem("OfisChibi/Setup/Build Main Menu")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("Main Camera", typeof(Camera));
            camera.tag = "MainCamera";
            var cam = camera.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x3A, 0x40, 0x5A, 0xFF); // palette "suit_navy"

            var audio = new GameObject("Audio");
            audio.AddComponent<SfxPlayer>();
            var music = audio.AddComponent<MusicPlayer>();
            GameplayAssetsFactory.Set(music, "calm", GameplayAssetsFactory.Music("muzik_baslik"));

            UiKit.EventSystem();
            var canvas = UiKit.Canvas("Menu");
            var root = (RectTransform)canvas.transform;

            // Full-screen background; the left side is kept empty for the logo and the buttons.
            var background = UiKit.Rect(root, "Background", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            var backgroundImage = background.gameObject.AddComponent<UnityEngine.UI.Image>();
            backgroundImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/menu/background.png");
            backgroundImage.preserveAspect = false;

            var logo = UiKit.Rect(root, "Logo", new Vector2(0, 1), new Vector2(110, -70), new Vector2(840, 210)).gameObject.AddComponent<UnityEngine.UI.Image>();
            logo.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/menu/logo.png");
            logo.preserveAspect = true;

            var buttons = UiKit.Rect(root, "Buttons", new Vector2(0, 0.5f), new Vector2(370, -40), new Vector2(10, 10));
            var play = UiKit.Button(buttons, "Play", "Başla", new Vector2(0, 150));
            var sound = UiKit.Button(buttons, "Sound", "Ses", new Vector2(0, 50));
            var controls = UiKit.Button(buttons, "Controls", "Kontroller", new Vector2(0, -50));
            var quit = UiKit.Button(buttons, "Quit", "Çıkış", new Vector2(0, -150));

            var settings = UiKit.Panel(root, "SoundPanel", new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(620, 320));
            UiKit.VolumeSlider(settings, "Müzik", VolumeChannel.Music, new Vector2(0, 90));
            UiKit.VolumeSlider(settings, "Efekt", VolumeChannel.Sfx, new Vector2(0, 20));
            var close = UiKit.Button(settings, "Close", "Tamam", new Vector2(0, -90));

            var menu = canvas.AddComponent<MainMenu>();
            GameplayAssetsFactory.Set(menu, "settingsPanel", settings.gameObject);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(play.onClick, menu.Play);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(sound.onClick, menu.ToggleSettings);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(close.onClick, menu.ToggleSettings);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(quit.onClick, menu.Quit);
            settings.gameObject.SetActive(false); // opened with "Ses"
            UiKit.ControlsPanel(root, controls);
            UiKit.Focus(canvas, play);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(LevelBuilder.Kat1.ScenePath, true),
                new EditorBuildSettingsScene(LevelBuilder.Kat2.ScenePath, true),
            };
        }
    }
}
