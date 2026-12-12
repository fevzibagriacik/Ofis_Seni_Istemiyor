using OfisChibi.Audio;
using OfisChibi.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OfisChibi.EditorTools
{
    // Builds Assets/Scenes/MainMenu.unity: title, Başla / Ses / Çıkış buttons, a sound panel with
    // the two volume sliders, title music. Also puts MainMenu first in the build settings.
    public static class MenuSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/MainMenu.unity";
        const string GameScenePath = "Assets/Scenes/DemoFloor.unity";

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

            var title = UiKit.Label(root, "Title", "Ofis Seni İstemiyor", new Vector2(0, 260), new Vector2(1400, 160), 110, TextAnchor.MiddleCenter, true);
            title.color = Color.white;

            var play = UiKit.Button(root, "Play", "Başla", new Vector2(0, 40));
            var sound = UiKit.Button(root, "Sound", "Ses", new Vector2(0, -60));
            var quit = UiKit.Button(root, "Quit", "Çıkış", new Vector2(0, -160));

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

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true),
            };
        }
    }
}
