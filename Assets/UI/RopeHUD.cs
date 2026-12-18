// 功能：在 Game 画面左下角展示当前绳索。
// 挂载对象：具有 PlayerController 的 Player。
// 负责：只读获取当前绳索配置并绘制名称与序号。
// 不负责：输入、切绳、绳索生命周期、运动或镜头控制。
using UnityEngine;

public sealed class RopeHUD : MonoBehaviour
{
    private PlayerController player;
    // private GUIStyle boxStyle;
    private GUIStyle nameStyle;
    private GUIStyle numberStyle;
    private static readonly Color Cyan = new Color(0.48f, 0.79f, 0.81f);
    private static readonly Color Amber = new Color(0.89f, 0.72f, 0.45f);
    private static readonly Color Coral = new Color(0.91f, 0.57f, 0.53f);
    private static readonly Color Sage = new Color(0.58f, 0.79f, 0.61f);
    private static readonly Color Lavender = new Color(0.76f, 0.65f, 0.89f);
    private static readonly Color Edge = new Color(0.75f, 0.84f, 0.88f, 0.28f);

    private void Awake()
    {
        player = GetComponent<PlayerController>();
    }

    private void OnGUI()
    {
        if (!player || player.ropeController == null)
            return;

        RopeData data = player.ropeController.currentRope;
        if (!data)
            return;

        /* 原 HUD 绘制，保留供对照。
        if (boxStyle == null)
        {
            boxStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                richText = false
            };
        }

        bool steering = data.ropeType == RopeType.Steering;
        string label = string.IsNullOrWhiteSpace(data.ropeName)
            ? (steering ? "转向绳" : "基础绳")
            : data.ropeName;
        boxStyle.normal.textColor = steering
            ? new Color(1f, 0.82f, 0.36f)
            : new Color(0.4f, 0.9f, 1f);
        GUI.Box(new Rect(20f, Screen.height - 88f, 132f, 68f),
            label + (steering ? "\n2 / 2" : "\n1 / 2"), boxStyle);
        */
        if (Event.current.type != EventType.Repaint)
            return;

        if (nameStyle == null)
        {
            nameStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(),
                richText = false
            };
            nameStyle.normal.textColor = Color.white;
            numberStyle = new GUIStyle(nameStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleRight
            };
            numberStyle.normal.textColor = new Color(0.76f, 0.81f, 0.84f);
        }

        bool steering = data.ropeType == RopeType.Steering;
        bool launch = data.ropeType == RopeType.Launch;
        // Color accent = steering ? Amber : Cyan;
        bool shortRope = data.ropeType == RopeType.Short;
        // Color accent = launch ? Coral : steering ? Amber : Cyan;
        bool breakRope = data.ropeType == RopeType.Break;
        // Color accent = shortRope ? Sage : launch ? Coral : steering ? Amber : Cyan;
        Color accent = breakRope ? Lavender : shortRope ? Sage : launch ? Coral : steering ? Amber : Cyan;
        string label = string.IsNullOrWhiteSpace(data.ropeName)
            // ? (steering ? "转向绳" : "基础绳") : data.ropeName;
            // ? (launch ? "弹射绳" : steering ? "转向绳" : "基础绳") : data.ropeName;
            // ? (shortRope ? "短绳" : launch ? "弹射绳" : steering ? "转向绳" : "基础绳") : data.ropeName;
            ? (breakRope ? "断裂绳" : shortRope ? "短绳" : launch ? "弹射绳" : steering ? "转向绳" : "基础绳")
            : data.ropeName;

        float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1280f, Screen.height / 720f), 0.8f, 2f);
        scale = Mathf.Min(scale, Screen.width / 220f, Screen.height / 92f);
        Matrix4x4 matrix = GUI.matrix;
        Color tint = GUI.color;
        try
        {
            Vector3 origin = new Vector3(18f * scale, Screen.height - 74f * scale, 0f);
            GUI.matrix = matrix * Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1f));
            Fill(0, 0, 184, 56, new Color(0.045f, 0.065f, 0.08f, 0.68f));
            Fill(0, 0, 184, 1, Edge);
            Fill(0, 55, 184, 1, Edge);
            Fill(0, 1, 1, 54, Edge);
            Fill(183, 1, 1, 54, Edge);
            Fill(0, 12, 2, 32, accent);
            // if (launch)
            // if (shortRope)
            if (breakRope)
                DrawBreakIcon(accent);
            else if (shortRope)
                DrawShortIcon(accent);
            else if (launch)
                DrawLaunchIcon(accent);
            else
                DrawRopeIcon(steering, accent);
            Fill(49, 12, 1, 32, Edge);

            GUI.color = Color.white;
            GUI.Label(new Rect(62, 8, 70, 26), label, nameStyle);
            // GUI.Label(new Rect(132, 9, 38, 24), steering ? "02 / 02" : "01 / 02", numberStyle);
            // Fill(63, 40, 51, 2, steering ? Edge : accent);
            // Fill(119, 40, 51, 2, steering ? accent : Edge);
            // GUI.Label(new Rect(132, 9, 38, 24), launch ? "03 / 03" : steering ? "02 / 03" : "01 / 03", numberStyle);
            // Fill(63, 40, 33, 2, data.ropeType == RopeType.Basic ? accent : Edge);
            // Fill(100, 40, 33, 2, steering ? accent : Edge);
            // Fill(137, 40, 33, 2, launch ? accent : Edge);
            // string number = shortRope ? "04 / 04" : launch ? "03 / 04" : steering ? "02 / 04" : "01 / 04";
            string number = breakRope ? "05 / 05" : shortRope ? "04 / 05" :
                launch ? "03 / 05" : steering ? "02 / 05" : "01 / 05";
            GUI.Label(new Rect(132, 9, 38, 24), number, numberStyle);
            // Fill(63, 40, 24, 2, data.ropeType == RopeType.Basic ? accent : Edge);
            // Fill(91, 40, 24, 2, steering ? accent : Edge);
            // Fill(119, 40, 24, 2, launch ? accent : Edge);
            // Fill(147, 40, 23, 2, shortRope ? accent : Edge);
            for (int slot = 0; slot < 5; slot++)
                Fill(63 + slot * 22, 40, 19, 2, (int)data.ropeType == slot ? accent : Edge);
        }
        finally
        {
            GUI.matrix = matrix;
            GUI.color = tint;
        }
    }

    private static void DrawBreakIcon(Color accent)
    {
        Segment(26, 12, 26, 20, accent);
        Segment(26, 20, 22, 24, accent);
        Segment(30, 32, 26, 36, accent);
        Segment(26, 36, 26, 44, accent);
        Segment(16, 23, 20, 27, accent);
        Segment(16, 33, 20, 29, accent);
        Segment(32, 27, 36, 23, accent);
        Segment(32, 29, 36, 33, accent);
    }

    private static void DrawShortIcon(Color accent)
    {
        // 双向内收的箭头与短绳段。
        Segment(17, 13, 26, 21, accent);
        Segment(26, 21, 35, 13, accent);
        Fill(25, 21, 2, 14, accent);
        Segment(17, 43, 26, 35, accent);
        Segment(26, 35, 35, 43, accent);
    }

    private static void DrawLaunchIcon(Color accent)
    {
        // 向上弹出的箭头与压缩弹簧。
        Segment(18, 21, 26, 13, accent);
        Segment(26, 13, 34, 21, accent);
        Segment(26, 13, 26, 26, accent);
        Segment(26, 26, 18, 29, accent);
        Segment(18, 29, 34, 33, accent);
        Segment(34, 33, 18, 37, accent);
        Segment(18, 37, 26, 41, accent);
        Fill(16, 41, 20, 2, accent);
    }

    private static void DrawRopeIcon(bool steering, Color accent)
    {
        // 上端为锚环，基础绳直连，转向绳以折线表示方向变化。
        Segment(26, 12, 31, 17, accent);
        Segment(31, 17, 26, 22, accent);
        Segment(26, 22, 21, 17, accent);
        Segment(21, 17, 26, 12, accent);
        if (steering)
        {
            Segment(26, 22, 17, 33, accent);
            Segment(17, 33, 35, 33, accent);
            Segment(29, 27, 35, 33, accent);
            Segment(29, 39, 35, 33, accent);
        }
        else
        {
            Segment(26, 22, 26, 40, accent);
            Fill(22, 39, 8, 2, accent);
        }
    }

    private static void Segment(float x, float y, float endX, float endY, Color color)
    {
        Vector2 delta = new Vector2(endX - x, endY - y);
        Matrix4x4 matrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, new Vector2(x, y));
        Fill(x - 0.5f, y - 1f, delta.magnitude + 1f, 2f, color);
        GUI.matrix = matrix;
    }

    private static void Fill(float x, float y, float width, float height, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
    }
}
