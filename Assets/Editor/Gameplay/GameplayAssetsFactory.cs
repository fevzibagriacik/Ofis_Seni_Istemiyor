using System.Linq;
using OfisChibi.AI;
using OfisChibi.Core;
using OfisChibi.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OfisChibi.EditorTools
{
    // Creates the gameplay config assets and the thrown excuse prefab, and gives the prop prefabs
    // their behaviour (desk = Meşgul Taklidi, microwave/copier = noise, cups/notes/form = pickups...).
    // Safe to run again: existing configs keep their tuned values, existing components are reused.
    public static class GameplayAssetsFactory
    {
        public const string SettingsFolder = "Assets/Settings/Gameplay";
        const string InputActionsPath = "Assets/Settings/InputSystem_Actions.inputactions";
        const string ProjectilePath = "Assets/Prefabs/Gameplay/ExcuseProjectile.prefab";

        [MenuItem("OfisChibi/Setup/Create Gameplay Assets")]
        public static void CreateAll()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Gameplay")) AssetDatabase.CreateFolder("Assets/Prefabs", "Gameplay");

            LoadOrCreate<PlayerAbilityConfig>("PlayerAbilityConfig", null);
            LoadOrCreate<SuspicionConfig>("SuspicionConfig", null);
            var microwave = LoadOrCreate<NoisyDeviceConfig>("NoisyDevice_Microwave", c => { c.runTime = 2f; c.noiseRadius = 9f; });
            var copier = LoadOrCreate<NoisyDeviceConfig>("NoisyDevice_Copier", c => { c.runTime = 1.5f; c.noiseRadius = 11f; c.alertTime = 2.5f; });
            SetSoundsIfEmpty(microwave, "mikrodalga", "ding");
            SetSoundsIfEmpty(copier, "fotokopi", "sikisma");
            CreateProjectile();
            VfxFactory.CreateAll();

            EditProp("Desk", root =>
            {
                var desk = Ensure<BusyDesk>(root);
                Set(desk, "spriteRenderer", root.GetComponent<SpriteRenderer>());
                Set(desk, "idleSprite", Prop("prop_desk_idle"));
                Set(desk, "busySprite", Prop("prop_desk_busy"));
            });
            EditProp("Microwave", root => SetUpNoisy(root, microwave, "prop_microwave_idle", "prop_microwave_running", "prop_microwave_ding"));
            EditProp("Copier", root => SetUpNoisy(root, copier, "prop_copier_idle", "prop_copier_running", "prop_copier_jammed"));
            EditProp("CoffeeMachine", root =>
            {
                var machine = Ensure<CoffeeMachine>(root);
                Set(machine, "spriteRenderer", root.GetComponent<SpriteRenderer>());
                Set(machine, "idleSprite", Prop("prop_coffee_machine_idle"));
                Set(machine, "pouringSprite", Prop("prop_coffee_machine_pouring"));
            });
            EditProp("CoffeeCup", root => SetEnum(Ensure<Pickup>(root), "kind", (int)PickupKind.Caffeine));
            EditProp("ExcuseNote", root => SetEnum(Ensure<Pickup>(root), "kind", (int)PickupKind.Excuse));
            EditProp("GoalForm", root => SetEnum(Ensure<Pickup>(root), "kind", (int)PickupKind.Form));
            EditProp("Elevator", root => Ensure<LevelExit>(root));

            // Kat 2 (teslim/002)
            EditProp("GoalStamp", root => SetEnum(Ensure<Pickup>(root), "kind", (int)PickupKind.Form));
            EditProp("EmergencyExit", root =>
            {
                var exit = Ensure<LevelExit>(root);
                Set(exit, "spriteRenderer", root.GetComponent<SpriteRenderer>());
                Set(exit, "lockedSprite", Prop("prop_emergency_exit_locked"));
                Set(exit, "openSprite", Prop("prop_emergency_exit_open"));
            });
            EditProp("SecurityDoor", root =>
            {
                var door = Ensure<SecurityDoor>(root);
                Set(door, "spriteRenderer", root.GetComponent<SpriteRenderer>());
                Set(door, "blocker", root.GetComponent<BoxCollider2D>());
                Set(door, "lockedSprite", Prop("prop_security_door_locked"));
                Set(door, "openSprite", Prop("prop_security_door_open"));
            });
            EditProp("SecurityButton", root =>
            {
                var button = Ensure<SecurityButton>(root);
                Set(button, "spriteRenderer", root.GetComponent<SpriteRenderer>());
                Set(button, "offSprite", Prop("prop_security_button_off"));
                Set(button, "onSprite", Prop("prop_security_button_on"));
            });

            // Cover props hide the player from every side. Their solid collider is only the base
            // (so the player can walk close), so a taller trigger on the Cover layer stops the sight ray.
            EditProp("Cabinet", root => SightBlock(root, new Vector2(0.8f, 0.85f)));
            EditProp("Plant", root => SightBlock(root, new Vector2(0.6f, 0.75f)));

            CreateBarks();
            AssetDatabase.SaveAssets();
        }

        public static T Load<T>(string name) where T : ScriptableObject =>
            AssetDatabase.LoadAssetAtPath<T>($"{SettingsFolder}/{name}.asset");

        public static InputActionReference Action(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(InputActionsPath).OfType<InputActionReference>().First(r => r.name == name);

        public static ExcuseProjectile Projectile => AssetDatabase.LoadAssetAtPath<ExcuseProjectile>(ProjectilePath);

        static T LoadOrCreate<T>(string name, System.Action<T> init) where T : ScriptableObject
        {
            var asset = Load<T>(name);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            init?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, $"{SettingsFolder}/{name}.asset");
            return asset;
        }

        static void CreateProjectile()
        {
            var root = new GameObject("ExcuseProjectile");
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = Prop("prop_excuse_thrown");
            renderer.sortingOrder = 50;
            root.transform.localScale = Vector3.one * 0.6f;
            var projectile = root.AddComponent<ExcuseProjectile>();
            SetMask(projectile, "hitLayers", LayerMask.GetMask(ProjectSetup.NpcLayer, ProjectSetup.WallsLayer, ProjectSetup.CoverLayer, ProjectSetup.PropsLayer));
            PrefabUtility.SaveAsPrefabAsset(root, ProjectilePath);
            Object.DestroyImmediate(root);
        }

        public static AudioClip Sfx(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Sfx/{name}.wav");
        public static AudioClip Music(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Music/{name}.wav");

        static void SetSoundsIfEmpty(NoisyDeviceConfig config, string run, string alert)
        {
            if (config.runSound == null) config.runSound = Sfx(run);
            if (config.alertSound == null) config.alertSound = Sfx(alert);
            EditorUtility.SetDirty(config);
        }

        // Speech-bubble lines, word for word from Antigravity's teslim/002 README (section 3).
        // Created once; edit them in the Inspector afterwards.
        static void CreateBarks()
        {
            LoadOrCreate<NpcBarks>("NpcBarks_Micromanager", b =>
            {
                b.patrol = new[] { "Herkes ekrana bakıyor mu?", "Bu iş beş dakikalık.", "Excel açan stajyer candır." };
                b.suspicious = new[] { "O ses mutfaktan mı?", "Biri mikrodalgayı mı açtı?", "Kim var orada, bakayım?" };
                b.chase = new[] { "Bir dakikan var mı?", "Dur, acil revizyon geldi!", "Bunu toplantıda konuşalım!" };
                b.excuse = new[] { "Başka toplantın mı var?", "Hemen not alıyorum, bekle.", "Takvimine bakarım, sonra konuşuruz." };
            });
            LoadOrCreate<NpcBarks>("NpcBarks_HR", b =>
            {
                b.patrol = new[] { "Yeni kadrolar sandalyeye hazır.", "Takvimler boş kalmamalı.", "Cuma oryantasyonu gibisi yok." };
                b.suspicious = new[] { "Buralarda bir stajyer mi?", "Fotokopi yine mi çalışıyor?", "Şu sese bir bakalım." };
                b.chase = new[] { "Sürpriz oryantasyon zamanı!", "Boş ekrana bakma, gel!", "Kadroya geçmeye hazır mısın?" };
                b.excuse = new[] { "Mazeretini dosyaya ekliyorum...", "Bunu İK kuruluna sorayım.", "Tamam, takvimi güncelliyorum." };
            });
        }

        static void SetUpNoisy(GameObject root, NoisyDeviceConfig config, string idle, string running, string alert)
        {
            var device = Ensure<NoisyDevice>(root);
            Set(device, "config", config);
            Set(device, "spriteRenderer", root.GetComponent<SpriteRenderer>());
            Set(device, "idleSprite", Prop(idle));
            Set(device, "runningSprite", Prop(running));
            Set(device, "alertSprite", Prop(alert));
        }

        static void EditProp(string prefabName, System.Action<GameObject> edit)
        {
            string path = $"Assets/Prefabs/Props/{prefabName}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static void SightBlock(GameObject root, Vector2 size)
        {
            var child = root.transform.Find("SightBlock");
            var go = child != null ? child.gameObject : new GameObject("SightBlock");
            go.transform.SetParent(root.transform, false);
            go.layer = root.layer;
            var box = Ensure<BoxCollider2D>(go);
            box.isTrigger = true; // no effect on walking; Raycast2D still hits triggers
            box.size = size;
            box.offset = new Vector2(0f, size.y / 2f);
        }

        static Sprite Prop(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/props/{name}.png");

        static T Ensure<T>(GameObject go) where T : Component
        {
            var existing = go.GetComponent<T>();
            return existing != null ? existing : go.AddComponent<T>(); // no "??": Unity objects compare to null specially
        }

        public static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetMask(Object target, string field, int mask)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).intValue = mask;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetEnum(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).enumValueIndex = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
