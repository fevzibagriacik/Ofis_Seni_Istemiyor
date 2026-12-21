using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// Unity New Input System (com.unity.inputsystem) tabanli merkezi girdi katmani.
// Hem klavye hem gamepad destekler; tum karakter ve menu kontrolleri buradan okunur.
public static class GameInput
{
    static InputActionMap map;
    public static InputAction MoveAction { get; private set; }
    public static InputAction JumpAction { get; private set; }
    public static InputAction DownAction { get; private set; }
    public static InputAction InteractAction { get; private set; }
    public static InputAction ThrowAction { get; private set; }
    public static InputAction LensAction { get; private set; }
    public static InputAction InventoryAction { get; private set; }
    public static InputAction PauseAction { get; private set; }
    public static InputAction SubmitAction { get; private set; }
    public static InputAction CancelAction { get; private set; }
    public static InputAction NavAction { get; private set; }

    // Unity New Input System InputActionMap'ini bir kez kurar (klavye + gamepad baglantilari).
    public static void EnsureInit()
    {
        if (map != null) return;
        map = new InputActionMap("Gameplay");

        MoveAction = map.AddAction("Move", InputActionType.Value);
        MoveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/a")
            .With("Positive", "<Keyboard>/d");
        MoveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/leftArrow")
            .With("Positive", "<Keyboard>/rightArrow");
        MoveAction.AddBinding("<Gamepad>/leftStick/x");
        MoveAction.AddBinding("<Gamepad>/dpad/x");

        JumpAction = map.AddAction("Jump", InputActionType.Button);
        JumpAction.AddBinding("<Keyboard>/space");
        JumpAction.AddBinding("<Keyboard>/w");
        JumpAction.AddBinding("<Keyboard>/upArrow");
        JumpAction.AddBinding("<Gamepad>/buttonSouth");

        DownAction = map.AddAction("Down", InputActionType.Button);
        DownAction.AddBinding("<Keyboard>/s");
        DownAction.AddBinding("<Keyboard>/downArrow");
        DownAction.AddBinding("<Gamepad>/dpad/down");
        DownAction.AddBinding("<Gamepad>/leftStick/down");

        InteractAction = map.AddAction("Interact", InputActionType.Button);
        InteractAction.AddBinding("<Keyboard>/e");
        InteractAction.AddBinding("<Gamepad>/buttonWest");

        ThrowAction = map.AddAction("Throw", InputActionType.Button);
        ThrowAction.AddBinding("<Keyboard>/f");
        ThrowAction.AddBinding("<Keyboard>/j");
        ThrowAction.AddBinding("<Gamepad>/buttonEast");

        LensAction = map.AddAction("Lens", InputActionType.Button);
        LensAction.AddBinding("<Keyboard>/q");
        LensAction.AddBinding("<Gamepad>/leftShoulder");

        InventoryAction = map.AddAction("Inventory", InputActionType.Button);
        InventoryAction.AddBinding("<Keyboard>/tab");
        InventoryAction.AddBinding("<Keyboard>/i");
        InventoryAction.AddBinding("<Gamepad>/buttonNorth");

        PauseAction = map.AddAction("Pause", InputActionType.Button);
        PauseAction.AddBinding("<Keyboard>/escape");
        PauseAction.AddBinding("<Keyboard>/p");
        PauseAction.AddBinding("<Gamepad>/start");

        SubmitAction = map.AddAction("Submit", InputActionType.Button);
        SubmitAction.AddBinding("<Keyboard>/enter");
        SubmitAction.AddBinding("<Keyboard>/numpadEnter");
        SubmitAction.AddBinding("<Keyboard>/space");
        SubmitAction.AddBinding("<Keyboard>/e");
        SubmitAction.AddBinding("<Gamepad>/buttonSouth");

        CancelAction = map.AddAction("Cancel", InputActionType.Button);
        CancelAction.AddBinding("<Keyboard>/escape");
        CancelAction.AddBinding("<Gamepad>/buttonEast");

        NavAction = map.AddAction("Navigate", InputActionType.Value);
        NavAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        NavAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        NavAction.AddBinding("<Gamepad>/dpad");

        map.Enable();
    }

    public static float MoveX() { EnsureInit(); float v = MoveAction.ReadValue<float>(); return Mathf.Abs(v) > 0.15f ? Mathf.Sign(v) : 0f; }
    public static bool JumpPressed() { EnsureInit(); return JumpAction.WasPressedThisFrame(); }
    public static bool JumpHeld() { EnsureInit(); return JumpAction.IsPressed(); }
    public static bool DownHeld() { EnsureInit(); return DownAction.IsPressed(); }
    public static bool InteractPressed() { EnsureInit(); return InteractAction.WasPressedThisFrame(); }
    public static bool ThrowPressed() { EnsureInit(); return ThrowAction.WasPressedThisFrame(); }
    public static bool LensPressed() { EnsureInit(); return LensAction.WasPressedThisFrame(); }
    public static bool InventoryPressed() { EnsureInit(); return InventoryAction.WasPressedThisFrame(); }
    public static bool PausePressed() { EnsureInit(); return PauseAction.WasPressedThisFrame(); }
    public static bool SubmitPressed() { EnsureInit(); return SubmitAction.WasPressedThisFrame(); }
    public static bool CancelPressed() { EnsureInit(); return CancelAction.WasPressedThisFrame(); }
    public static Vector2 MousePos() { EnsureInit(); return padPointer ? padPos : Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero; }

    // ---------- mini oyunlar ve menuler: tus / fare / gamepad tek yerden ----------
    // KeyCode degerini Unity New Input System Key enum'una guvenli bicimde cevirir.
    static Key ToKey(KeyCode k)
    {
        if (k >= KeyCode.A && k <= KeyCode.Z)
            return UnityEngine.InputSystem.Key.A + (k - KeyCode.A);
        if (k == KeyCode.Alpha0) return UnityEngine.InputSystem.Key.Digit0;
        if (k >= KeyCode.Alpha1 && k <= KeyCode.Alpha9)
            return UnityEngine.InputSystem.Key.Digit1 + (k - KeyCode.Alpha1);
        switch (k)
        {
            case KeyCode.Space: return UnityEngine.InputSystem.Key.Space;
            case KeyCode.Tab: return UnityEngine.InputSystem.Key.Tab;
            case KeyCode.Return: return UnityEngine.InputSystem.Key.Enter;
            case KeyCode.KeypadEnter: return UnityEngine.InputSystem.Key.NumpadEnter;
            case KeyCode.Escape: return UnityEngine.InputSystem.Key.Escape;
            case KeyCode.Backspace: return UnityEngine.InputSystem.Key.Backspace;
            case KeyCode.LeftArrow: return UnityEngine.InputSystem.Key.LeftArrow;
            case KeyCode.RightArrow: return UnityEngine.InputSystem.Key.RightArrow;
            case KeyCode.UpArrow: return UnityEngine.InputSystem.Key.UpArrow;
            case KeyCode.DownArrow: return UnityEngine.InputSystem.Key.DownArrow;
            case KeyCode.LeftShift: return UnityEngine.InputSystem.Key.LeftShift;
            case KeyCode.RightShift: return UnityEngine.InputSystem.Key.RightShift;
        }
        Debug.LogError("GameInput: tanimsiz tus " + k);
        return UnityEngine.InputSystem.Key.None;
    }

    // Mini oyun tuslarinin gamepad karsiligi (yonler: d-pad ya da sol cubuk).
    static bool Pad(KeyCode k, bool down)
    {
        var g = Gamepad.current;
        if (g == null) return false;
        switch (k)
        {
            case KeyCode.LeftArrow: return On(g.dpad.left, down) || On(g.leftStick.left, down);
            case KeyCode.RightArrow: return On(g.dpad.right, down) || On(g.leftStick.right, down);
            case KeyCode.UpArrow: return On(g.dpad.up, down) || On(g.leftStick.up, down);
            case KeyCode.DownArrow: return On(g.dpad.down, down) || On(g.leftStick.down, down);
            case KeyCode.Space: return On(g.buttonSouth, down);
            case KeyCode.E: return On(g.buttonWest, down);
            case KeyCode.Escape: return On(g.buttonEast, down);
            case KeyCode.Tab: return On(g.buttonNorth, down);
            case KeyCode.Q: return On(g.leftShoulder, down);
            case KeyCode.R: return On(g.selectButton, down);
            case KeyCode.C: return On(g.buttonWest, down);
        }
        return false;
    }
    static bool On(ButtonControl b, bool down) => down ? b.wasPressedThisFrame : b.isPressed;

    public static bool KeyHeld(KeyCode k) { var key = ToKey(k); return (Keyboard.current != null && key != UnityEngine.InputSystem.Key.None && Keyboard.current[key].isPressed) || Pad(k, false); }
    public static bool KeyDown(KeyCode k) { var key = ToKey(k); return (Keyboard.current != null && key != UnityEngine.InputSystem.Key.None && Keyboard.current[key].wasPressedThisFrame) || Pad(k, true); }

    // Fare dugmesi: 0 sol, 1 sag. Gamepad'de sag tetik = sol tik, sol tetik = sag tik.
    static bool MouseBtn(int b, bool down)
    {
        var m = Mouse.current; var g = Gamepad.current;
        return (m != null && On(b == 0 ? m.leftButton : m.rightButton, down)) || (g != null && On(b == 0 ? g.rightTrigger : g.leftTrigger, down));
    }
    public static bool MouseHeld(int b) => MouseBtn(b, false);
    public static bool MouseDown(int b) => MouseBtn(b, true);
    public static float MouseDeltaX() => padPointer ? padStick.x : Mouse.current != null ? Mouse.current.delta.x.ReadValue() : 0;
    public static float Scroll() => Mouse.current != null ? Mathf.Clamp(Mouse.current.scroll.y.ReadValue(), -1, 1) : 0;   // bir tik = 1
    public static bool AnyDown() => (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) || PadAny() || MouseDown(0);
    static bool PadAny()
    {
        foreach (var k in new[] { KeyCode.Space, KeyCode.E, KeyCode.Escape, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.UpArrow, KeyCode.DownArrow })
            if (Pad(k, true)) return true;
        return false;
    }

    // Klavyeden yazilan harfler (Turkce duzen dahil). '\b' = silme tusu.
    static Keyboard typedFrom; static string typedBuf = ""; static int typedFrame = -1;
    static void OnText(char c)
    {
        if (char.IsControl(c)) return;
        if (typedFrame != Time.frameCount) { typedFrame = Time.frameCount; typedBuf = ""; }
        typedBuf += c;
    }
    public static string Typed()
    {
        string s = typedFrame == Time.frameCount ? typedBuf : "";
        if (Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame) s += '\b';
        return s;
    }

    // Her karede bir kez (UI.Update): klavye degisirse yeniden baglan, sag cubukla imleci gezdir.
    public static void Tick()
    {
        EnsureInit();
        if (typedFrom != Keyboard.current)
        {
            if (typedFrom != null) typedFrom.onTextInput -= OnText;
            typedFrom = Keyboard.current;
            if (typedFrom != null) typedFrom.onTextInput += OnText;
        }
        if (padPointer && Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 1) UsePad(false);   // fareye donuldu
        padStick = Gamepad.current != null ? Gamepad.current.rightStick.ReadValue() : Vector2.zero;
        if (padStick.sqrMagnitude < .04f) { padStick = Vector2.zero; return; }
        if (!padPointer) { padPos = MousePos(); UsePad(true); }
        padPos += padStick * (Screen.height * 1.1f * Time.unscaledDeltaTime);
        padPos = new Vector2(Mathf.Clamp(padPos.x, 0, Screen.width - 1), Mathf.Clamp(padPos.y, 0, Screen.height - 1));
    }

    // Gamepad imleci: sag cubukla gezer, oyun icinde cizilir (UI.PadCursorTick). Fare oynayinca kapanir.
    static bool padPointer; static Vector2 padPos, padStick;
    public static bool PadPointer => padPointer;
    static void UsePad(bool on) { padPointer = on; Cursor.visible = !on; }
}
