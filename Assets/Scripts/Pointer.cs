using UnityEngine;


/// <summary>
/// Simple unified pointer helper for PC (mouse) and Mobile (touch).
/// Pointer 0 = main finger / left mouse (for drag & launch)
/// Pointer 1 = second finger / right mouse (we'll use for jump)
/// </summary>
public static class Pointer
{
    // === MAIN POINTER (DRAG / LAUNCH) ===

    public static bool DownThisFrame
    {
        get
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            return Input.GetMouseButtonDown(0);
#elif UNITY_ANDROID || UNITY_IOS
            return Input.touchCount > 0 && 
                   Input.GetTouch(0).phase == TouchPhase.Began;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }
    }

    public static bool UpThisFrame
    {
        get
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            return Input.GetMouseButtonUp(0);
#elif UNITY_ANDROID || UNITY_IOS
            if (Input.touchCount == 0) return false;
            Touch t0 = Input.GetTouch(0);
            return t0.phase == TouchPhase.Ended || t0.phase == TouchPhase.Canceled;
#else
            return Input.GetMouseButtonUp(0);
#endif
        }
    }

    public static Vector2 Position
    {
        get
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            return Input.mousePosition;
#elif UNITY_ANDROID || UNITY_IOS
            if (Input.touchCount == 0) return Vector2.zero;
            return Input.GetTouch(0).position;
#else
            return Input.mousePosition;
#endif
        }
    }

    // === SECOND POINTER (JUMP) ===
    // PC: right mouse button
    // Mobile: second finger (touch index 1)

    public static bool JumpDownThisFrame
    {
        get
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            return Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Space);
#elif UNITY_ANDROID || UNITY_IOS
            // second finger starts touching
            return Input.touchCount > 1 &&
                   Input.GetTouch(1).phase == TouchPhase.Began;
#else
            return Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Space);
#endif
        }
    }
}
