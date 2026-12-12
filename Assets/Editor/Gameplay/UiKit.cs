using OfisChibi.Audio;
using OfisChibi.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace OfisChibi.EditorTools
{
    // Small helpers that build uGUI pieces with Antigravity's HUD sprites (panels, bars, buttons, sliders).
    // Used by the HUD of the level and by the main menu.
    public static class UiKit
    {
        public static readonly Color Ink = new Color32(0x24, 0x20, 0x38, 0xFF);       // palette "ink"
        public static readonly Color Blue = new Color32(0x3F, 0x72, 0xC4, 0xFF);      // palette "intern_blue"

        // Fonts from teslim/002 (SIL OFL 1.1): Nunito for text, Baloo 2 for titles.
        public static Font Body => AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/fonts/Nunito.ttf");
        public static Font Title => AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/fonts/Baloo2.ttf");
        static Font Font => Body;

        public static Sprite Hud(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/hud/{name}.png");

        public static GameObject Canvas(string name)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();
            return root;
        }

        public static GameObject EventSystem()
        {
            var events = new GameObject("EventSystem", typeof(EventSystem));
            events.AddComponent<InputSystemUIInputModule>();
            return events;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = Rect(parent, name, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Hud("hud_panel_9slice");
            image.type = Image.Type.Sliced;
            return rect;
        }

        public static Image Icon(RectTransform parent, string name, string sprite, Vector2 topLeft)
        {
            var image = Rect(parent, name, new Vector2(0, 1), topLeft, new Vector2(64, 64)).gameObject.AddComponent<Image>();
            image.sprite = Hud(sprite);
            return image;
        }

        // Frame with a horizontally filled image inside; returns the fill.
        public static Image Bar(RectTransform parent, string name, Vector2 topLeft, Color tint)
        {
            var frame = Rect(parent, name, new Vector2(0, 1), topLeft, new Vector2(256, 48));
            frame.gameObject.AddComponent<Image>().sprite = Hud("hud_caffeine_frame");
            var fill = Rect(frame, "Fill", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(256, 48)).gameObject.AddComponent<Image>();
            fill.sprite = Hud("hud_caffeine_fill");
            fill.color = tint;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;
            return fill;
        }

        public static Text Label(RectTransform parent, string name, string text, Vector2 position, Vector2 size, int fontSize,
                                 TextAnchor align, bool centered = false)
        {
            var anchor = centered ? new Vector2(0.5f, 0.5f) : new Vector2(0, 1);
            var label = Rect(parent, name, anchor, position, size).gameObject.AddComponent<Text>();
            label.font = Font;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = FontStyle.Bold;
            label.alignment = align;
            label.color = Ink;
            return label;
        }

        // Dark full-screen backdrop with a centered panel; returns the backdrop (children go on it, centered).
        public static RectTransform Overlay(Transform parent, string name, Vector2 boxSize)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            Panel(rect, "Box", new Vector2(0.5f, 0.5f), Vector2.zero, boxSize);
            return rect;
        }

        public static Button Button(RectTransform parent, string name, string text, Vector2 position)
        {
            var rect = Rect(parent, name, new Vector2(0.5f, 0.5f), position, new Vector2(320, 80));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Hud("hud_btn_normal");
            image.type = Image.Type.Sliced;
            var button = rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { highlightedSprite = Hud("hud_btn_hover"), selectedSprite = Hud("hud_btn_hover"), pressedSprite = Hud("hud_btn_pressed") };
            Label(rect, "Label", text, Vector2.zero, new Vector2(300, 70), 32, TextAnchor.MiddleCenter, true).color = Color.white;
            var sound = rect.gameObject.AddComponent<ButtonSound>();
            GameplayAssetsFactory.Set(sound, "click", GameplayAssetsFactory.Sfx("sec"));
            return button;
        }

        // "Müzik" / "Efekt" label with a volume slider next to it.
        public static Slider VolumeSlider(RectTransform parent, string label, VolumeChannel channel, Vector2 position)
        {
            Label(parent, label + "Label", label, position + new Vector2(-170, 0), new Vector2(160, 50), 30, TextAnchor.MiddleRight, true);
            var go = DefaultControls.CreateSlider(new DefaultControls.Resources());
            go.name = label + "Slider";
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position + new Vector2(60, 0);
            rect.sizeDelta = new Vector2(260, 30);
            foreach (var image in go.GetComponentsInChildren<Image>())
                image.color = image.name == "Fill" ? Blue : image.name == "Handle" ? Color.white : new Color(0.8f, 0.82f, 0.88f);
            var volume = go.AddComponent<OfisChibi.UI.VolumeSlider>();
            var so = new SerializedObject(volume);
            so.FindProperty("channel").enumValueIndex = (int)channel;
            so.ApplyModifiedPropertiesWithoutUndo();
            return go.GetComponent<Slider>();
        }
    }
}
