using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Use one input backend consistently for pointer positions, buttons, UI and shortcuts.</summary>
public static class InvestigationInput
{
    public static Vector2 PointerPosition
    {
        get
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePosition;
#else
            return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#endif
        }
    }

    public static bool HasPointer
    {
        get
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePresent;
#else
            return Mouse.current != null;
#endif
        }
    }

    public static bool LeftPressed
    {
        get
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0);
#else
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#endif
        }
    }

    public static bool RightPressed
    {
        get
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(1);
#else
            return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
#endif
        }
    }

    public static float ScrollSteps
    {
        get
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mouseScrollDelta.y;
#else
            return Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0;
#endif
        }
    }

    public static bool EscapePressed => KeyPressed(KeyCode.Escape, Key.Escape);
    public static bool MapPressed => KeyPressed(KeyCode.M, Key.M);
    public static bool HintPressed => KeyPressed(KeyCode.H, Key.H);
    public static bool NotebookPressed => KeyPressed(KeyCode.Tab, Key.Tab) || KeyPressed(KeyCode.N, Key.N);

    private static bool KeyPressed(KeyCode legacy, Key modern)
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(legacy);
#else
        return Keyboard.current != null && Keyboard.current[modern].wasPressedThisFrame;
#endif
    }
}
