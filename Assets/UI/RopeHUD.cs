// 功能：在 Game 画面左下角展示当前绳索。
// 挂载对象：具有 PlayerController 的 Player。
// 负责：只读获取当前绳索配置并绘制名称与序号。
// 不负责：输入、切绳、绳索生命周期、运动或镜头控制。
using UnityEngine;

public sealed class RopeHUD : MonoBehaviour
{
    private PlayerController player;
    private GUIStyle boxStyle;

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
    }
}
