// 功能：在第一人称镜头视口中心绘制准星。
// 挂载对象：Main Camera。
// 负责：计算视口中心、配置准星外观、根据光标锁定状态显示或隐藏准星。
// 不负责：绳索检测与发射、射线命中、目标选择、自动瞄准、鼠标输入、
//         光标控制、镜头旋转与位置、FOV 或状态切换。
using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class Crosshair : MonoBehaviour
{
    [Header("Crosshair")]
    [SerializeField, Tooltip("准星中心点与四条短线的颜色。")]
    private Color crosshairColor = Color.white;

    [SerializeField, Min(0f), Tooltip("中心点边长，单位为像素。")]
    private float dotSize = 4f;

    [SerializeField, Min(0f), Tooltip("每条短线的长度，单位为像素。")]
    private float lineLength = 8f;

    [SerializeField, Min(0f), Tooltip("短线宽度，单位为像素。")]
    private float lineWidth = 2f;

    [SerializeField, Min(0f), Tooltip("中心点边缘到短线内端的距离，不计描边，单位为像素。")]
    private float centerGap = 4f;

    [Header("Outline")]
    [SerializeField, Tooltip("中心点与短线的描边颜色。")]
    private Color outlineColor = Color.black;

    [SerializeField, Min(0f), Tooltip("向外扩展的描边宽度，单位为像素。设为 0 关闭描边。")]
    private float outlineWidth = 1f;

    private Camera viewCamera;

    private void Awake()
    {
        viewCamera = GetComponent<Camera>();
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || Cursor.lockState != CursorLockMode.Locked ||
            !viewCamera || !viewCamera.isActiveAndEnabled)
            return;

        // pixelRect 原点在屏幕左下，OnGUI 原点在左上。
        Vector2 center = viewCamera.pixelRect.center;
        center.y = Screen.height - center.y;

        Color previous = GUI.color;
        try
        {
            if (outlineWidth > 0f)
                DrawLayer(center, outlineColor, outlineWidth);
            DrawLayer(center, crosshairColor, 0f);
        }
        finally
        {
            GUI.color = previous;
        }
    }

    private void DrawLayer(Vector2 center, Color color, float padding)
    {
        GUI.color = color;
        float offset = dotSize * 0.5f + centerGap + lineLength * 0.5f;
        DrawPart(center, dotSize, dotSize, padding);
        DrawPart(center + Vector2.left * offset, lineLength, lineWidth, padding);
        DrawPart(center + Vector2.right * offset, lineLength, lineWidth, padding);
        DrawPart(center + Vector2.up * offset, lineWidth, lineLength, padding);
        DrawPart(center + Vector2.down * offset, lineWidth, lineLength, padding);
    }

    private static void DrawPart(Vector2 center, float width, float height, float padding)
    {
        if (width <= 0f || height <= 0f)
            return;

        Rect rect = new Rect(center.x - width * 0.5f - padding,
            center.y - height * 0.5f - padding, width + 2f * padding, height + 2f * padding);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
    }
}
