using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OfisChibi.EditorTools
{
    // Command-line entry: runs every setup step in order and can save preview screenshots.
    // Unity.exe -batchmode -projectPath <p> -executeMethod OfisChibi.EditorTools.SetupBatch.RunAll -shotDir <dir> -quit
    public static class SetupBatch
    {
        [MenuItem("OfisChibi/Setup/Run All Setup Steps")]
        public static void RunAll()
        {
            ProjectSetup.Apply();
            TileSheetSlicer.SliceAll();
            TileAssetFactory.CreateAll();
            PropPrefabFactory.CreateAll();
            GameplayAssetsFactory.CreateAll();
            CharacterRigBuilder.BuildAll();
            LevelBuilder.BuildAll();
            MenuSceneBuilder.Build();

            string shotDir = ArgValue("-shotDir");
            if (shotDir == null) return;
            EditorSceneManager.OpenScene(LevelBuilder.Kat2.ScenePath);
            Capture(Path.Combine(shotDir, "kat2_full.png"), new Vector2(17f, 11f), 11.5f, 1800, 1200);
            EditorSceneManager.OpenScene(LevelBuilder.Kat1.ScenePath);
            Capture(Path.Combine(shotDir, "demo_floor_full.png"), new Vector2(15f, 10f), 10f, 1800, 1200);
            var player = GameObject.Find("Spawn_Player");
            if (player != null)
                Capture(Path.Combine(shotDir, "demo_floor_player.png"), player.transform.position, 6f, 1600, 900);
        }

        // Preview of the menu and the in-game UI (not saved): screen-space canvases are drawn by the
        // preview camera for the shot, because a batch-mode camera render does not include overlay UI.
        // Unity.exe -batchmode -projectPath <p> -executeMethod OfisChibi.EditorTools.SetupBatch.CaptureUi -shotDir <dir> -quit
        public static void CaptureUi()
        {
            string shotDir = ArgValue("-shotDir");
            if (shotDir == null) return;

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            Capture(Path.Combine(shotDir, "ui_menu.png"), Vector2.zero, 5f, 1920, 1080);

            EditorSceneManager.OpenScene(LevelBuilder.Kat1.ScenePath);
            var npc = GameObject.Find("Micromanager");
            var bubble = npc.transform.Find("Speech/Bubble").gameObject;
            bubble.SetActive(true);
            bubble.GetComponentInChildren<UnityEngine.UI.Text>().text = "Dur, acil revizyon geldi!";
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)bubble.transform);
            Capture(Path.Combine(shotDir, "ui_hud.png"), npc.transform.position, 5f, 1920, 1080);

            var end = GameObject.Find("HUD/EndScreen").transform.Find("Panel").gameObject;
            end.SetActive(true);
            end.transform.Find("Title").GetComponent<UnityEngine.UI.Text>().text = "İlk imza tamam. Asansör nedense yukarı çıkıyor...";
            end.transform.Find("Restart").gameObject.SetActive(false);
            Capture(Path.Combine(shotDir, "ui_end.png"), npc.transform.position, 5f, 1920, 1080);
        }

        static void Capture(string path, Vector2 center, float orthoSize, int width, int height)
        {
            var go = new GameObject("PreviewCamera");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.transform.position = new Vector3(center.x, center.y, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            var rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.renderMode == RenderMode.WorldSpace) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                canvas.sortingOrder += 1000; // overlay UI is always on top; keep it above sprites in the shot
            }
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());

            RenderTexture.active = null;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(go);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        static string ArgValue(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
