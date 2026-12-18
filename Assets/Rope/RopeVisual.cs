// 功能：用独立的 LineRenderer 显示已连接的基础绳或转向绳。
// 挂载对象：具有 PlayerController 的 Player。
// 负责：只读连接标记和世界坐标端点，管理自身的绘制资源与可见性。
// 不负责：绳索生命周期、状态判断与切换、绳长、运动、碰撞或镜头控制。
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RopeVisual : MonoBehaviour
{
    [SerializeField, Min(0f), Tooltip("绳索显示宽度（米）。")]
    private float width = 0.035f;

    [SerializeField] private Color color = new Color(0.78f, 0.85f, 0.87f);

    [SerializeField, Tooltip("未指定 Rope Origin 时，相对主摄像机的右、上、前偏移（米）。")]
    private Vector3 fallbackOffset = new Vector3(0.22f, -0.16f, 0.45f);

    private PlayerController player;
    private LineRenderer line;
    private Material lineMaterial;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        // 不占用 Player 上已有的瞄准线或轨迹线。
        GameObject visual = new GameObject("Rope Line");
        visual.transform.SetParent(transform, false);
        visual.layer = gameObject.layer;
        line = visual.AddComponent<LineRenderer>();
        line.enabled = false;
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        lineMaterial = new Material(Shader.Find("Sprites/Default"));
        line.sharedMaterial = lineMaterial;
    }

    private void LateUpdate()
    {
        RopeController rope = player ? player.ropeController : null;
        if (rope == null || !rope.isSwinging)
        {
            line.enabled = false;
            return;
        }

        Vector3 start;
        if (player.ropeOrigin)
        {
            start = player.ropeOrigin.position;
        }
        else
        {
            Camera view = player.runCamera ? player.MainCamera : null;
            if (!view)
                view = Camera.main;
            if (!view)
            {
                line.enabled = false;
                return;
            }
            Transform cameraTransform = view.transform;
            start = cameraTransform.position + cameraTransform.rotation * fallbackOffset;
        }

        line.widthMultiplier = width;
        line.startColor = line.endColor = color;
        line.SetPosition(0, start);
        line.SetPosition(1, rope.grapplePoint);
        line.enabled = true;
    }

    private void OnDisable()
    {
        if (line)
            line.enabled = false;
    }

    private void OnDestroy()
    {
        if (line)
            Destroy(line.gameObject);
        if (lineMaterial)
            Destroy(lineMaterial);
    }
}
