using UnityEngine;

// 計算「畫面」在世界座標中的範圍（不用掛在物件上，其他腳本直接呼叫）。
// 遊戲裡的角色和硬幣都在 Z = 0 這個平面上移動，
// 從相機往畫面左、右、上緣射出射線，和這個平面求交點，就知道畫面的邊界在哪裡。
// 換解析度或移動相機都會自動跟著變，不用手動填數字。
public static class ScreenArea
{
    // 畫面左右邊界的 X（在高度 viewportY 的位置；0 = 畫面底、1 = 畫面頂）
    public static bool XRange(float planeZ, float viewportY, out float minX, out float maxX)
    {
        minX = -7f; maxX = 7f;
        Camera cam = Camera.main;
        if (cam == null) return false;
        if (!Hit(cam, new Vector2(0f, viewportY), planeZ, out Vector3 left)) return false;
        if (!Hit(cam, new Vector2(1f, viewportY), planeZ, out Vector3 right)) return false;
        minX = left.x; maxX = right.x;
        return true;
    }

    // 畫面上緣的 Y（在 X = x 的位置）
    public static float TopY(float planeZ, float x)
    {
        Camera cam = Camera.main;
        if (cam == null) return 6f;
        Vector3 vp = cam.WorldToViewportPoint(new Vector3(x, 0f, planeZ));
        if (Hit(cam, new Vector2(vp.x, 1f), planeZ, out Vector3 top)) return top.y;
        return 6f;
    }

    // 某個位置是不是已經掉到畫面下方外面
    public static bool BelowScreen(Vector3 worldPos, float margin = 0.05f)
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        return cam.WorldToViewportPoint(worldPos).y < -margin;
    }

    static bool Hit(Camera cam, Vector2 viewport, float planeZ, out Vector3 point)
    {
        Ray ray = cam.ViewportPointToRay(new Vector3(viewport.x, viewport.y, 0f));
        Plane plane = new Plane(Vector3.forward, new Vector3(0f, 0f, planeZ));
        if (plane.Raycast(ray, out float d)) { point = ray.GetPoint(d); return true; }
        point = Vector3.zero;
        return false;
    }
}
