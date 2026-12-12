using UnityEditor;
using UnityEngine;

namespace OfisChibi.EditorTools
{
    // Builds one prefab per prop: sprite + floor shadow + collider on the right physics layer.
    // Gameplay scripts (copier bait, microwave DING, pickups) are added to these prefabs later.
    public static class PropPrefabFactory
    {
        public const string PrefabFolder = "Assets/Prefabs/Props";
        const string ShadowSprite = "Assets/Art/vfx/vfx_shadow_ellipse.png";

        // footprint = collider size in tiles. Solid props get it at their base (top-down 3/4 view);
        // triggers get it around the visible object.
        struct PropDef
        {
            public string Prefab, Sprite, Layer;
            public Vector2 Footprint;
            public bool Trigger;

            public PropDef(string prefab, string sprite, string layer, float w, float h, bool trigger = false)
            {
                Prefab = prefab; Sprite = sprite; Layer = layer; Footprint = new Vector2(w, h); Trigger = trigger;
            }
        }

        static readonly PropDef[] Props =
        {
            new PropDef("Cabinet", "prop_cabinet", ProjectSetup.CoverLayer, 0.75f, 0.4f),
            new PropDef("Plant", "prop_plant", ProjectSetup.CoverLayer, 0.6f, 0.35f),
            new PropDef("Chair", "prop_chair", ProjectSetup.PropsLayer, 0.5f, 0.3f),
            new PropDef("Trash", "prop_trash", ProjectSetup.PropsLayer, 0.45f, 0.3f),
            new PropDef("Desk", "prop_desk_idle", ProjectSetup.PropsLayer, 1.8f, 0.5f),
            new PropDef("CoffeeMachine", "prop_coffee_machine_idle", ProjectSetup.PropsLayer, 0.7f, 0.4f),
            new PropDef("Microwave", "prop_microwave_idle", ProjectSetup.PropsLayer, 0.8f, 0.4f),
            new PropDef("Copier", "prop_copier_idle", ProjectSetup.PropsLayer, 0.9f, 0.45f),
            new PropDef("GoalForm", "prop_goal_stamp", ProjectSetup.TriggersLayer, 0.8f, 0.8f, true),
            new PropDef("CoffeeCup", "prop_coffee_cup", ProjectSetup.TriggersLayer, 0.6f, 0.6f, true),
            new PropDef("ExcuseNote", "prop_excuse_item", ProjectSetup.TriggersLayer, 0.6f, 0.6f, true),
            new PropDef("Elevator", "prop_elevator_door", ProjectSetup.TriggersLayer, 1.8f, 0.6f, true),
            // Kat 2 (teslim/002)
            new PropDef("ElevatorArrival", "prop_elevator_door", ProjectSetup.PropsLayer, 1.8f, 0.5f),
            new PropDef("AssetTagChair", "prop_chair_asset_tag", ProjectSetup.PropsLayer, 0.5f, 0.3f),
            new PropDef("GoalStamp", "prop_goal_gm_stamp", ProjectSetup.TriggersLayer, 0.8f, 0.8f, true),
            new PropDef("SecurityButton", "prop_security_button_off", ProjectSetup.PropsLayer, 0.5f, 0.3f),
            new PropDef("SecurityDoor", "prop_security_door_locked", ProjectSetup.PropsLayer, 1f, 1f),
            new PropDef("EmergencyExit", "prop_emergency_exit_locked", ProjectSetup.TriggersLayer, 1.8f, 0.6f, true),
        };

        [MenuItem("OfisChibi/Art/Create Prop Prefabs")]
        public static void CreateAll()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Props");

            foreach (var def in Props) CreatePrefab(def);
            AssetDatabase.SaveAssets();
        }

        public static GameObject Load(string prefabName) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{prefabName}.prefab");

        static void CreatePrefab(PropDef def)
        {
            string path = $"{PrefabFolder}/{def.Prefab}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return; // keep manual edits

            var root = new GameObject(def.Prefab) { layer = LayerMask.NameToLayer(def.Layer) };
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/props/{def.Sprite}.png");

            var shadow = new GameObject("Shadow");
            shadow.transform.SetParent(root.transform, false);
            shadow.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            shadow.transform.localScale = new Vector3(def.Footprint.x, def.Footprint.x, 1f);
            var shadowRenderer = shadow.AddComponent<SpriteRenderer>();
            shadowRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowSprite);
            shadowRenderer.sortingOrder = -1; // above the floor, below every standing object

            var box = root.AddComponent<BoxCollider2D>();
            box.size = def.Footprint;
            box.isTrigger = def.Trigger;
            box.offset = new Vector2(0f, def.Trigger ? 0.45f : def.Footprint.y / 2f);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
    }
}
