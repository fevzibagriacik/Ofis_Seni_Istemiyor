using UnityEditor;
using UnityEngine;

namespace OfisChibi.EditorTools
{
    // One-time project settings for a top-down 2D game: physics layers, no gravity, Y sorting.
    public static class ProjectSetup
    {
        public const string WallsLayer = "Walls";       // blocks movement and sight
        public const string GlassLayer = "Glass";       // blocks movement, NPCs can see through
        public const string CoverLayer = "Cover";       // cabinets, plants: block movement and sight
        public const string PropsLayer = "Props";       // blocks movement only
        public const string TriggersLayer = "Triggers"; // pickups, goal, exit
        public const string PlayerLayer = "Player";
        public const string NpcLayer = "NPC";

        static readonly string[] UserLayers =
            { WallsLayer, GlassLayer, CoverLayer, PropsLayer, TriggersLayer, PlayerLayer, NpcLayer };

        const string Renderer2DPath = "Assets/Settings/Renderer2D.asset";

        [MenuItem("OfisChibi/Setup/Apply Project Settings")]
        public static void Apply()
        {
            AddLayers();
            UseYSorting();
            Physics2D.gravity = Vector2.zero;            // top-down: nothing falls
            Physics2D.queriesStartInColliders = false;   // NPC raycasts must not hit their own collider
            AssetDatabase.SaveAssets();
        }

        static void AddLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 0; i < UserLayers.Length; i++)
                layers.GetArrayElementAtIndex(6 + i).stringValue = UserLayers[i]; // 0-5 are Unity's built-in layers
            tagManager.ApplyModifiedProperties();
        }

        // Objects lower on the screen are drawn in front (Transparency Sort Axis = Y).
        static void UseYSorting()
        {
            var renderer = AssetDatabase.LoadMainAssetAtPath(Renderer2DPath);
            if (renderer == null) return;
            var so = new SerializedObject(renderer);
            so.FindProperty("m_TransparencySortMode").intValue = (int)TransparencySortMode.CustomAxis;
            so.FindProperty("m_TransparencySortAxis").vector3Value = new Vector3(0f, 1f, 0f);
            so.ApplyModifiedProperties();
        }
    }
}
