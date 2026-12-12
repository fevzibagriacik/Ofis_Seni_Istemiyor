using OfisChibi.Core;
using OfisChibi.Gameplay;
using OfisChibi.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace OfisChibi.EditorTools
{
    // Adds the scene-level game objects: the game-state manager, the suspicion meter,
    // the EventSystem and the HUD canvas (caffeine, excuses, task, suspicion, pause and end panels).
    // Called by DemoFloorBuilder; it replaces these objects each time it runs.
    public static class GameplaySceneBuilder
    {
        static readonly Color SuspicionRed = new Color(0.90f, 0.33f, 0.24f);
        static readonly Color Ink = new Color32(0x24, 0x20, 0x38, 0xFF); // palette "ink"
        static Font font;

        public static void Build(GameObject player)
        {
            foreach (var name in new[] { "Game", "HUD", "EventSystem" })
            {
                var old = GameObject.Find(name);
                if (old != null) Object.DestroyImmediate(old);
            }
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var game = new GameObject("Game");
            var state = game.AddComponent<GameStateManager>();
            GameplayAssetsFactory.Set(state, "pauseAction", GameplayAssetsFactory.Action("Player/Pause"));
            var meter = game.AddComponent<SuspicionMeter>();
            GameplayAssetsFactory.Set(meter, "config", GameplayAssetsFactory.Load<SuspicionConfig>("SuspicionConfig"));

            var events = new GameObject("EventSystem", typeof(EventSystem));
            events.AddComponent<InputSystemUIInputModule>();

            BuildHud(player, state, meter);
        }

        static void BuildHud(GameObject player, GameStateManager state, SuspicionMeter meter)
        {
            var inventory = player.GetComponent<PlayerInventory>();
            var abilities = GameplayAssetsFactory.Load<PlayerAbilityConfig>("PlayerAbilityConfig");

            var hud = new GameObject("HUD", typeof(RectTransform));
            var canvas = hud.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = hud.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            hud.AddComponent<GraphicRaycaster>();

            // Top-left: pockets.
            var pockets = Panel(hud.transform, "Pockets", new Vector2(0, 1), new Vector2(24, -24), new Vector2(560, 120));
            Icon(pockets, "CaffeineIcon", "hud_icon_caffeine", new Vector2(24, -28));
            var caffeineFill = Bar(pockets, "CaffeineBar", new Vector2(96, -36), Color.white);
            var caffeine = pockets.gameObject.AddComponent<CaffeineHud>();
            GameplayAssetsFactory.Set(caffeine, "inventory", inventory);
            GameplayAssetsFactory.Set(caffeine, "config", abilities);
            GameplayAssetsFactory.Set(caffeine, "fill", caffeineFill);

            Icon(pockets, "ExcuseIcon", "hud_icon_excuse", new Vector2(372, -28));
            var excuseLabel = Label(pockets, "ExcuseCount", "×0", new Vector2(440, -28), new Vector2(60, 64), 34, TextAnchor.MiddleLeft);
            var excuses = pockets.gameObject.AddComponent<ExcuseHud>();
            GameplayAssetsFactory.Set(excuses, "inventory", inventory);
            GameplayAssetsFactory.Set(excuses, "label", excuseLabel);

            var taskIcon = Icon(pockets, "TaskIcon", "hud_icon_task", new Vector2(492, -28));
            var task = pockets.gameObject.AddComponent<TaskHud>();
            GameplayAssetsFactory.Set(task, "inventory", inventory);
            GameplayAssetsFactory.Set(task, "icon", taskIcon);

            // Top-right: suspicion.
            var suspicionPanel = Panel(hud.transform, "Suspicion", new Vector2(1, 1), new Vector2(-24, -24), new Vector2(380, 120));
            Icon(suspicionPanel, "SuspicionIcon", "hud_icon_suspicion", new Vector2(24, -28));
            var suspicionFill = Bar(suspicionPanel, "SuspicionBar", new Vector2(96, -36), SuspicionRed);
            var suspicion = suspicionPanel.gameObject.AddComponent<SuspicionHud>();
            GameplayAssetsFactory.Set(suspicion, "meter", meter);
            GameplayAssetsFactory.Set(suspicion, "fill", suspicionFill);

            // Pause panel.
            var pauseRoot = new GameObject("PauseMenu", typeof(RectTransform));
            pauseRoot.transform.SetParent(hud.transform, false);
            var pausePanel = Overlay(pauseRoot.transform, "Panel");
            Label(pausePanel, "Title", "Mola", new Vector2(0, 110), new Vector2(560, 90), 56, TextAnchor.MiddleCenter, true);
            var resume = Button(pausePanel, "Resume", "Devam", new Vector2(0, 0));
            var restartFromPause = Button(pausePanel, "Restart", "Yeniden Başla", new Vector2(0, -100));
            var pause = pauseRoot.AddComponent<PauseMenu>();
            GameplayAssetsFactory.Set(pause, "game", state);
            GameplayAssetsFactory.Set(pause, "panel", pausePanel.gameObject);
            GameplayAssetsFactory.Set(pause, "resumeButton", resume);
            GameplayAssetsFactory.Set(pause, "restartButton", restartFromPause);
            pausePanel.gameObject.SetActive(false);

            // End panel.
            var endRoot = new GameObject("EndScreen", typeof(RectTransform));
            endRoot.transform.SetParent(hud.transform, false);
            var endPanel = Overlay(endRoot.transform, "Panel");
            var title = Label(endPanel, "Title", "", new Vector2(0, 70), new Vector2(620, 160), 44, TextAnchor.MiddleCenter, true);
            var restart = Button(endPanel, "Restart", "Yeniden Başla", new Vector2(0, -90));
            var end = endRoot.AddComponent<EndScreen>();
            GameplayAssetsFactory.Set(end, "game", state);
            GameplayAssetsFactory.Set(end, "panel", endPanel.gameObject);
            GameplayAssetsFactory.Set(end, "title", title);
            GameplayAssetsFactory.Set(end, "restartButton", restart);
            endPanel.gameObject.SetActive(false);
        }

        // ---- small UI helpers ----

        static Sprite Hud(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/hud/{name}.png");

        static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = Rect(parent, name, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Hud("hud_panel_9slice");
            image.type = Image.Type.Sliced;
            return rect;
        }

        static Image Icon(RectTransform parent, string name, string sprite, Vector2 topLeft)
        {
            var image = Rect(parent, name, new Vector2(0, 1), topLeft, new Vector2(64, 64)).gameObject.AddComponent<Image>();
            image.sprite = Hud(sprite);
            return image;
        }

        // Frame with a horizontally filled image inside; returns the fill.
        static Image Bar(RectTransform parent, string name, Vector2 topLeft, Color tint)
        {
            var frame = Rect(parent, name, new Vector2(0, 1), topLeft, new Vector2(256, 48));
            frame.gameObject.AddComponent<Image>().sprite = Hud("hud_caffeine_frame");
            var fillRect = Rect(frame, "Fill", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(256, 48));
            var fill = fillRect.gameObject.AddComponent<Image>();
            fill.sprite = Hud("hud_caffeine_fill");
            fill.color = tint;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;
            return fill;
        }

        static Text Label(RectTransform parent, string name, string text, Vector2 position, Vector2 size, int fontSize, TextAnchor align, bool centered = false)
        {
            var anchor = centered ? new Vector2(0.5f, 0.5f) : new Vector2(0, 1);
            var label = Rect(parent, name, anchor, position, size).gameObject.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = FontStyle.Bold;
            label.alignment = align;
            label.color = Ink;
            return label;
        }

        // Dark full-screen backdrop with a centered panel; returns the panel.
        static RectTransform Overlay(Transform parent, string name)
        {
            var backdrop = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)backdrop.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            backdrop.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            Panel(rect, "Box", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720, 420));
            return rect;
        }

        static Button Button(RectTransform parent, string name, string text, Vector2 position)
        {
            var rect = Rect(parent, name, new Vector2(0.5f, 0.5f), position, new Vector2(320, 80));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Hud("hud_btn_normal");
            image.type = Image.Type.Sliced;
            var button = rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { highlightedSprite = Hud("hud_btn_hover"), selectedSprite = Hud("hud_btn_hover"), pressedSprite = Hud("hud_btn_pressed") };
            var label = Label(rect, "Label", text, Vector2.zero, new Vector2(300, 70), 32, TextAnchor.MiddleCenter, true);
            label.color = Color.white;
            return button;
        }
    }
}
