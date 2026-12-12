using System.Collections.Generic;
using System.Linq;
using OfisChibi.AI;
using OfisChibi.Characters;
using OfisChibi.Gameplay;
using OfisChibi.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace OfisChibi.EditorTools
{
    // Builds the cut-out rigs from Antigravity's part sprites:
    //   Root (Rigidbody2D, collider, scripts)
    //     Visual (Animator, SortingGroup)
    //       Down / Up / Side
    //         leg_l, leg_r          joints at the hip
    //         Upper                 bobs up and down
    //           body, arm_l, arm_r  arms jointed at the shoulder
    //           head (+ hair)       jointed at the neck
    // Rotating a joint turns the part around the hip/shoulder/neck instead of around the feet.
    public static class CharacterRigBuilder
    {
        public const string PrefabFolder = "Assets/Prefabs/Characters";
        const string AnimFolder = "Assets/Animation";
        const string ControllerPath = AnimFolder + "/Character.controller";
        const string MoveConfigPath = "Assets/Settings/Gameplay/PlayerMovementConfig.asset";
        const string InputActionsPath = "Assets/Settings/InputSystem_Actions.inputactions";

        static readonly string[] Directions = { "down", "up", "side" };

        // Back-to-front order from teslim/001/README.md.
        static readonly string[] FrontBackOrder = { "leg_l", "leg_r", "arm_l", "arm_r", "body", "head", "hair", "acc" };
        static readonly string[] SideOrder = { "arm_l", "leg_l", "leg_r", "body", "head", "hair", "acc", "arm_r" };

        [MenuItem("OfisChibi/Characters/Build Character Rigs")]
        public static void BuildAll()
        {
            EnsureFolder("Assets/Prefabs", "Characters");
            EnsureFolder("Assets", "Animation");
            EnsureFolder("Assets/Settings", "Gameplay");

            var controller = CharacterAnimationFactory.CreateController(ControllerPath, AnimFolder);
            BuildPlayer(controller);
            BuildNpc("micromanager", "Micromanager", controller);
            BuildNpc("hr", "HR", controller);
            AssetDatabase.SaveAssets();
        }

        public static GameObject Load(string prefabName) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{prefabName}.prefab");

        static void BuildPlayer(AnimatorController controller)
        {
            var root = BuildBody("player", "Player", ProjectSetup.PlayerLayer, controller);

            var reader = root.AddComponent<PlayerInputReader>();
            Set(reader, "moveAction", AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
                .OfType<InputActionReference>().First(r => r.name == "Player/Move"));

            var movement = root.AddComponent<PlayerMovement>();
            Set(movement, "config", LoadOrCreateMoveConfig());
            Set(movement, "input", reader);

            Set(reader, "interactAction", GameplayAssetsFactory.Action("Player/Interact"));
            Set(reader, "throwAction", GameplayAssetsFactory.Action("Player/Attack"));
            Set(reader, "dashAction", GameplayAssetsFactory.Action("Player/Sprint"));

            var stealth = root.AddComponent<PlayerStealth>();
            var abilities = GameplayAssetsFactory.Load<PlayerAbilityConfig>("PlayerAbilityConfig");

            var inventory = root.AddComponent<PlayerInventory>();
            Set(inventory, "config", abilities);

            var interactor = root.AddComponent<PlayerInteractor>();
            Set(interactor, "input", reader);
            Set(interactor, "config", abilities);
            SetMask(interactor, "interactableLayers", LayerMask.GetMask(ProjectSetup.PropsLayer, ProjectSetup.TriggersLayer));

            var busy = root.AddComponent<PlayerBusyFake>();
            Set(busy, "input", reader);
            Set(busy, "movement", movement);
            Set(busy, "stealth", stealth);
            Set(busy, "facing", root.GetComponent<CharacterFacing>());

            var dash = root.AddComponent<CaffeineDash>();
            Set(dash, "input", reader);
            Set(dash, "movement", movement);
            Set(dash, "inventory", inventory);
            Set(dash, "config", abilities);

            var thrower = root.AddComponent<ExcuseThrower>();
            Set(thrower, "input", reader);
            Set(thrower, "movement", movement);
            Set(thrower, "inventory", inventory);
            Set(thrower, "config", abilities);
            Set(thrower, "projectilePrefab", GameplayAssetsFactory.Projectile);

            var respawn = root.AddComponent<PlayerRespawn>();
            Set(respawn, "busyFake", busy);
            Set(respawn, "movement", movement);
            Set(respawn, "characterAnimator", root.GetComponent<CharacterAnimator>());

            Save(root, "Player");
        }

        // NPC = body + motor (walks A* paths) + perception (eyes/ears) + brain (state machine) + alert icon.
        // The NavGrid and PatrolRoute live in the scene, so LevelBuilder connects them.
        static void BuildNpc(string character, string prefabName, AnimatorController controller)
        {
            var root = BuildBody(character, prefabName, ProjectSetup.NpcLayer, controller);
            root.GetComponent<Rigidbody2D>().mass = 5f; // the player cannot shove NPCs around
            var config = NpcConfigFactory.LoadOrCreate(prefabName);

            var motor = root.AddComponent<NpcMotor>();
            Set(motor, "facing", root.GetComponent<CharacterFacing>());

            var perception = root.AddComponent<NpcPerception>();
            Set(perception, "config", config);
            Set(perception, "motor", motor);
            SetMask(perception, "sightBlockers", LayerMask.GetMask(ProjectSetup.WallsLayer, ProjectSetup.CoverLayer));

            var brain = root.AddComponent<NpcBrain>();
            Set(brain, "config", config);
            Set(brain, "motor", motor);
            Set(brain, "perception", perception);

            var iconObject = new GameObject("AlertIcon");
            iconObject.transform.SetParent(root.transform, false);
            iconObject.transform.localPosition = new Vector3(0f, 1.75f, 0f); // above the head
            var iconRenderer = iconObject.AddComponent<SpriteRenderer>();
            iconRenderer.sortingOrder = 100;
            iconRenderer.enabled = false;
            var icon = iconObject.AddComponent<NpcAlertIcon>();
            Set(icon, "brain", brain);
            Set(icon, "icon", iconRenderer);
            Set(icon, "suspicious", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/hud/hud_npc_suspicious.png"));
            Set(icon, "alert", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/hud/hud_npc_alert.png"));

            var barks = GameplayAssetsFactory.Load<NpcBarks>(prefabName == "HR" ? "NpcBarks_HR" : "NpcBarks_Micromanager");
            BuildSpeechBubble(root, brain, barks);

            Save(root, prefabName);
        }

        // World-space canvas over the head: a 9-slice bubble that grows with its text, and a tail under it.
        static void BuildSpeechBubble(GameObject root, NpcBrain brain, NpcBarks barks)
        {
            var canvasObject = new GameObject("Speech", typeof(RectTransform));
            var canvasRect = (RectTransform)canvasObject.transform;
            canvasRect.SetParent(root.transform, false);
            canvasRect.localPosition = new Vector3(0f, 2.05f, 0f);
            canvasRect.localScale = Vector3.one * 0.0075f; // 1 canvas pixel = 0.0075 world units
            canvasRect.sizeDelta = new Vector2(600, 200);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 110; // above characters and the ?/! icon

            var bubble = new GameObject("Bubble", typeof(RectTransform));
            var bubbleRect = (RectTransform)bubble.transform;
            bubbleRect.SetParent(canvasRect, false);
            bubbleRect.anchorMin = bubbleRect.anchorMax = bubbleRect.pivot = new Vector2(0.5f, 0f);
            var background = bubble.AddComponent<UnityEngine.UI.Image>();
            background.sprite = UiKit.Hud("hud_speech_9slice");
            background.type = UnityEngine.UI.Image.Type.Sliced;
            var layout = bubble.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 12, 14);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var fitter = bubble.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            var textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(bubbleRect, false);
            var label = textObject.AddComponent<UnityEngine.UI.Text>();
            label.font = UiKit.Body;
            label.fontSize = 30;
            label.fontStyle = FontStyle.Bold;
            label.color = UiKit.Ink;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow; // lines are short (max 6 words)

            var tail = new GameObject("Tail", typeof(RectTransform));
            var tailRect = (RectTransform)tail.transform;
            tailRect.SetParent(bubbleRect, false);
            tailRect.anchorMin = tailRect.anchorMax = new Vector2(0.5f, 0f);
            tailRect.pivot = new Vector2(0.5f, 1f);
            tailRect.anchoredPosition = new Vector2(0f, 4f);
            tailRect.sizeDelta = new Vector2(32, 24);
            tail.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
            tail.AddComponent<UnityEngine.UI.Image>().sprite = UiKit.Hud("hud_speech_tail");

            var speech = root.AddComponent<NpcSpeechBubble>();
            Set(speech, "brain", brain);
            Set(speech, "barks", barks);
            Set(speech, "bubble", bubble);
            Set(speech, "label", label);
            bubble.SetActive(false);
        }

        static void SetMask(Object target, string field, int mask)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).intValue = mask;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject BuildBody(string character, string name, string layer, AnimatorController controller)
        {
            var root = new GameObject(name) { layer = LayerMask.NameToLayer(layer) };

            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // Small capsule at the feet: in a 3/4 view only the feet touch walls and furniture.
            var feet = root.AddComponent<CapsuleCollider2D>();
            feet.direction = CapsuleDirection2D.Horizontal;
            feet.size = new Vector2(0.5f, 0.26f);
            feet.offset = new Vector2(0f, 0.13f);

            var shadow = new GameObject("Shadow");
            shadow.transform.SetParent(root.transform, false);
            shadow.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            var shadowRenderer = shadow.AddComponent<SpriteRenderer>();
            shadowRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/vfx/vfx_shadow_ellipse.png");
            shadowRenderer.sortingOrder = -1;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.AddComponent<SortingGroup>(); // all parts sort as one object against walls and props
            var animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            var rigs = Directions.Select(d => BuildDirection(character, d, visual.transform)).ToArray();

            var facing = root.AddComponent<CharacterFacing>();
            Set(facing, "body", body);
            Set(facing, "downRig", rigs[0]);
            Set(facing, "upRig", rigs[1]);
            Set(facing, "sideRig", rigs[2]);

            var anim = root.AddComponent<CharacterAnimator>();
            Set(anim, "body", body);
            Set(anim, "animator", animator);
            return root;
        }

        static GameObject BuildDirection(string character, string dir, Transform visual)
        {
            var rig = new GameObject(Capitalize(dir));
            rig.transform.SetParent(visual, false);
            var upper = new GameObject("Upper").transform;
            upper.SetParent(rig.transform, false);

            var order = dir == "side" ? SideOrder : FrontBackOrder;
            var sprites = order.ToDictionary(p => p, p => LoadPart(character, dir, p));
            var joints = new Dictionary<string, Transform>();

            joints["leg_l"] = Joint("leg_l", sprites["leg_l"], rig.transform, Hip(sprites["leg_l"]));
            joints["leg_r"] = Joint("leg_r", sprites["leg_r"], rig.transform, Hip(sprites["leg_r"]));
            joints["body"] = Joint("body", sprites["body"], upper, Vector2.zero);
            joints["arm_l"] = Joint("arm_l", sprites["arm_l"], upper, Shoulder(sprites["arm_l"]));
            joints["arm_r"] = Joint("arm_r", sprites["arm_r"], upper, Shoulder(sprites["arm_r"]));
            joints["head"] = Joint("head", sprites["head"], upper, Neck(sprites["head"]));
            Attach("hair", sprites["hair"], joints["head"]);
            // The accessory (tie, clipboard, folder) follows the part it overlaps most.
            Attach("acc", sprites["acc"], BestOwner(sprites["acc"], sprites, joints));

            for (int i = 0; i < order.Length; i++)
                rig.GetComponentsInChildren<SpriteRenderer>(true).First(r => r.name == order[i] + "_sprite").sortingOrder = i;
            return rig;
        }

        // A joint is an empty object at the pivot point; the sprite is its child, shifted back so it lines up.
        static Transform Joint(string name, Sprite sprite, Transform parent, Vector2 pivot)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = pivot;
            AddSprite(name + "_sprite", sprite, joint, -pivot);
            return joint;
        }

        static void Attach(string name, Sprite sprite, Transform owner) =>
            AddSprite(name + "_sprite", sprite, owner, -(Vector2)owner.localPosition - ParentOffset(owner));

        static void AddSprite(string name, Sprite sprite, Transform parent, Vector2 offset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            go.AddComponent<SpriteRenderer>().sprite = sprite;
        }

        // Offset of a joint's parent from the direction rig (Upper starts at zero, so this is zero today).
        static Vector2 ParentOffset(Transform joint) =>
            joint.parent != null && joint.parent.name == "Upper" ? (Vector2)joint.parent.localPosition : Vector2.zero;

        static Transform BestOwner(Sprite acc, Dictionary<string, Sprite> parts, Dictionary<string, Transform> joints)
        {
            var accRect = Rect(acc);
            return new[] { "arm_l", "arm_r", "head", "body" }
                .OrderByDescending(p => Overlap(accRect, Rect(parts[p])))
                .Select(p => joints[p]).First();
        }

        // Pivot points from the visible pixels (the sprite mesh) of each part.
        static Vector2 Hip(Sprite s) { var r = Rect(s); return new Vector2(r.center.x, r.yMax - 0.04f); }
        static Vector2 Shoulder(Sprite s) { var r = Rect(s); return new Vector2(r.center.x, r.yMax - 0.06f); }
        static Vector2 Neck(Sprite s) { var r = Rect(s); return new Vector2(r.center.x, r.yMin + 0.1f * r.height); }

        static Rect Rect(Sprite s)
        {
            var v = s.vertices;
            Vector2 min = v[0], max = v[0];
            foreach (var p in v) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            return new Rect(min, max - min);
        }

        static float Overlap(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }

        static Sprite LoadPart(string character, string dir, string part) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/characters/{character}/chr_{character}_{dir}_{part}.png");

        static PlayerMovementConfig LoadOrCreateMoveConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<PlayerMovementConfig>(MoveConfigPath);
            if (config != null) return config;
            config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            AssetDatabase.CreateAsset(config, MoveConfigPath);
            return config;
        }

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Save(GameObject root, string prefabName)
        {
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{prefabName}.prefab");
            Object.DestroyImmediate(root);
        }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}")) AssetDatabase.CreateFolder(parent, child);
        }

        static string Capitalize(string s) => char.ToUpper(s[0]) + s.Substring(1);
    }
}
