using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using OfisChibi.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OfisChibi.Tests
{
    // Records the demo video: game time runs at a fixed 30 frames per second (Time.captureFramerate),
    // and every frame the main camera, with the screen UI on top, is saved as a JPG. Sound cannot be
    // captured in batch mode, so it is logged instead: every effect SfxPlayer starts, and each frame
    // the music mood and volume. Tools/Video/make_video.py rebuilds the sound track from the log
    // and the same WAV files, and joins it with the frames.
    public class DemoRecorder : MonoBehaviour
    {
        public const int Fps = 30;
        const int Width = 1920, Height = 1080;

        string dir;
        int frame;
        RenderTexture target;
        Texture2D pixels;
        readonly StringBuilder events = new StringBuilder();

        // Paused while a segment is being set up (scene load, placing characters).
        public bool Paused { get; set; } = true;
        public int Frame => frame;

        public static DemoRecorder Begin(string folder)
        {
            Directory.CreateDirectory(Path.Combine(folder, "frames"));
            var go = new GameObject("DemoRecorder");
            DontDestroyOnLoad(go);
            var recorder = go.AddComponent<DemoRecorder>();
            recorder.dir = folder;
            recorder.target = new RenderTexture(Width, Height, 24);
            recorder.pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            Time.captureFramerate = Fps;
            SfxPlayer.Played += recorder.OnSfx;
            return recorder;
        }

        public void Mark(string name, string description) =>
            events.AppendLine($"G\t{frame}\t{name}\t{description}");

        public void End()
        {
            SfxPlayer.Played -= OnSfx;
            Time.captureFramerate = 0;
            File.WriteAllText(Path.Combine(dir, "events.tsv"), events.ToString());
            Destroy(target);
            Destroy(pixels);
            Destroy(gameObject);
        }

        void OnSfx(AudioClip clip, float volume)
        {
            if (!Paused) events.AppendLine(string.Format(CultureInfo.InvariantCulture, "S\t{0}\t{1}\t{2:0.###}", frame, clip.name, volume));
        }

        void LateUpdate()
        {
            if (Paused) return;
            var cam = Camera.main;
            if (cam == null) return;
            LogMusic();
            Capture(cam);
            frame++;
        }

        void Capture(Camera cam)
        {
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera; // overlay UI is not drawn into a camera texture
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                canvas.sortingOrder += 1000; // keep it above every sprite, like the overlay
            }
            cam.targetTexture = target;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(dir, "frames", $"f_{frame:D5}.jpg"), pixels.EncodeToJPG(92));
        }

        // One line per frame: which music player (a new one starts its loop from 0), its two clips,
        // the calm/tense mix and the music volume.
        void LogMusic()
        {
            var music = FindAnyObjectByType<MusicPlayer>();
            if (music == null) return;
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var calm = (AudioClip)typeof(MusicPlayer).GetField("calm", flags).GetValue(music);
            var tense = (AudioClip)typeof(MusicPlayer).GetField("tense", flags).GetValue(music);
            float weight = (float)typeof(MusicPlayer).GetField("calmWeight", flags).GetValue(music);
            float volume = AudioSettingsStore.Get(VolumeChannel.Music);
            events.AppendLine(string.Format(CultureInfo.InvariantCulture, "M\t{0}\t{1}\t{2}\t{3}\t{4:0.###}\t{5:0.###}\t{6}",
                frame, music.GetInstanceID(), calm != null ? calm.name : "-", tense != null ? tense.name : "-",
                weight, volume, SceneManager.GetActiveScene().name));
        }
    }
}
