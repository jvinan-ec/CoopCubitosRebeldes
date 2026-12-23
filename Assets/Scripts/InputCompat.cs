using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Entrada compatible con Active Input Handling = Input System Package
/// (lo que Jonathan tuvo que poner para Quest) y tambien con el
/// sistema antiguo. Asi el codigo NO depende de UnityEngine.Input
/// legacy, que deja de funcionar cuando el proyecto usa solo el
/// Input System nuevo.
/// </summary>
public static class InputCompat
{
    public struct TouchInfo
    {
        public int Id;
        public Vector2 Position;
        public Vector2 StartPosition; // donde se apoyo el dedo
        public int Phase; // 0=empieza 1=se mueve/quieto 2=termina
    }

    private static readonly List<TouchInfo> _touches = new List<TouchInfo>();

    public static List<TouchInfo> GetTouches()
    {
        _touches.Clear();
#if ENABLE_INPUT_SYSTEM
        var screen = Touchscreen.current;
        if (screen != null)
        {
            foreach (var t in screen.touches)
            {
                var phase = t.phase.ReadValue();
                if (phase == UnityEngine.InputSystem.TouchPhase.None) continue;
                int p = phase == UnityEngine.InputSystem.TouchPhase.Began ? 0
                    : (phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                       phase == UnityEngine.InputSystem.TouchPhase.Canceled) ? 2 : 1;
                _touches.Add(new TouchInfo
                {
                    Id = t.touchId.ReadValue(),
                    Position = t.position.ReadValue(),
                    StartPosition = t.startPosition.ReadValue(),
                    Phase = p
                });
            }
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        foreach (Touch t in Input.touches)
        {
            int p = t.phase == UnityEngine.TouchPhase.Began ? 0
                : (t.phase == UnityEngine.TouchPhase.Ended ||
                   t.phase == UnityEngine.TouchPhase.Canceled) ? 2 : 1;
            _touches.Add(new TouchInfo { Id = t.fingerId, Position = t.position, StartPosition = t.rawPosition, Phase = p });
        }
#endif
        return _touches;
    }

    public static Vector2 MoveAxes()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return Vector2.zero;
        float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f)
                - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
        float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f)
                - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
        return new Vector2(x, y);
#elif ENABLE_LEGACY_INPUT_MANAGER
        return new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
#else
        return Vector2.zero;
#endif
    }

    public static Vector2 MouseDelta()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        if (m == null || (!m.rightButton.isPressed && !Application.isEditor)) return Vector2.zero;
        return m.delta.ReadValue() * 0.08f;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#else
        return Vector2.zero;
#endif
    }

    public static bool FireDown()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null && m.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonDown(0);
#else
        return false;
#endif
    }

    public static bool SpaceDown()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && k.spaceKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Space);
#else
        return false;
#endif
    }

    public static bool KeyRDown()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && k.rKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.R);
#else
        return false;
#endif
    }
}
