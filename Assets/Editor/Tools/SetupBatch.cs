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
            DemoFloorBuilder.Build();
            MenuSceneBuilder.Build();

            string shotDir = ArgValue("-shotDir");
            if (shotDir == null) return;
            EditorSceneManager.OpenScene(DemoFloorBuilder.ScenePath);
            Capture(Path.Combine(shotDir, "demo_floor_full.png"), new Vector2(15f, 10f), 10f, 1800, 1200);
            var player = GameObject.Find("Spawn_Player");
            if (player != null)
                Capture(Path.Combine(shotDir, "demo_floor_player.png"), player.transform.position, 6f, 1600, 900);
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
