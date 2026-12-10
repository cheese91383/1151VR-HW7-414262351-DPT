using UnityEngine;
#if !ENABLE_LEGACY_INPUT_MANAGER && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// 統一讀取鍵盤 / 滑鼠輸入（不用掛在物件上，其他腳本直接呼叫）。
// 不管 Project Settings > Player > Active Input Handling 設成
// 「Input Manager (Old)」、「Input System Package (New)」或「Both」都能用，不用改程式。
public static class GameInput
{
    // A / D 或 ← / →，回傳 -1（左）、0、1（右）
    public static float MoveX()
    {
        float x = 0f;
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))  x -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
#elif ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.aKey.isPressed || k.leftArrowKey.isPressed)  x -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
        }
#endif
        return x;
    }

    // 滑鼠左鍵（或手指）按住時回傳 true，並給出螢幕座標
    public static bool PointerHeld(out Vector2 position)
    {
        position = Vector2.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0) { position = Input.GetTouch(0).position; return true; }
        if (Input.GetMouseButton(0)) { position = Input.mousePosition; return true; }
#elif ENABLE_INPUT_SYSTEM
        var touch = Touchscreen.current;
        if (touch != null && touch.primaryTouch.press.isPressed)
        {
            position = touch.primaryTouch.position.ReadValue();
            return true;
        }
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed)
        {
            position = mouse.position.ReadValue();
            return true;
        }
#endif
        return false;
    }

    // 空白鍵 或 Enter（開始 / 重新開始）
    public static bool StartPressed()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#elif ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
#else
        return false;
#endif
    }
}
