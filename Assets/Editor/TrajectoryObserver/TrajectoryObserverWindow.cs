// =========================================
// 功能：可拖动、停靠的第三人称轨迹观察窗口。
// 使用位置：Unity Editor 的 Window / PK_3D / Trajectory Observer。
// 负责：展示画面和参数、选择目标、调用取景与渲染模块、管理窗口事件。
// 不负责：计算镜头位置与取景、管理底层纹理、计算曲线、接管游戏输入或控制游戏状态。
// =========================================

using UnityEditor;
using UnityEngine;

public sealed class TrajectoryObserverWindow : EditorWindow
{
    [SerializeField] private GameObject player;
    [SerializeField] private TrajectoryObserverCamera observer = new TrajectoryObserverCamera();

    private readonly TrajectoryObserverRender renderer = new TrajectoryObserverRender();
    [System.NonSerialized] private bool observing;

    [MenuItem("Window/PK_3D/Trajectory Observer")]
    private static void Open()
    {
        GetWindow<TrajectoryObserverWindow>("Trajectory Observer").Show();
    }

    private void OnEnable()
    {
        minSize = new Vector2(300f, 240f);
        observing = EditorApplication.isPlaying;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload += StopObserving;
        FindPlayer();
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload -= StopObserving;
        StopObserving();
    }

    private void StopObserving()
    {
        observing = false;
        renderer.Dispose();
    }

    private void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
            observing = true;
        else
            StopObserving();

        Repaint();
    }

    private void FindPlayer()
    {
        if (!player)
            player = GameObject.FindGameObjectWithTag("Player");
    }

    private void Update()
    {
        if (observing)
        {
            FindPlayer();
            Repaint();
        }
    }

    private void OnGUI()
    {
        player = (GameObject)EditorGUILayout.ObjectField(
            "Player 观察目标", player, typeof(GameObject), true);
        observer.azimuth = EditorGUILayout.Slider("水平方位角 (°)", observer.azimuth, -180f, 180f);
        observer.elevation = EditorGUILayout.Slider("俯视角度 (°)", observer.elevation, 0f, 90f);
        observer.viewSize = Mathf.Max(0.01f,
            EditorGUILayout.FloatField("基础范围（半高）", observer.viewSize));
        observer.framingPadding = Mathf.Max(0f,
            EditorGUILayout.FloatField("边缘留白（世界单位）", observer.framingPadding));
        observer.autoFrameCurve = EditorGUILayout.Toggle("完整曲线自动取景", observer.autoFrameCurve);

        if (!observing || !EditorApplication.isPlaying)
        {
            EditorGUILayout.HelpBox("进入 Play Mode 后显示观察画面。", MessageType.Info);
            return;
        }

        if (!player || !player.scene.isLoaded)
        {
            EditorGUILayout.HelpBox("请选择场景中的 Player。", MessageType.Info);
            return;
        }

        Rect area = GUILayoutUtility.GetRect(1f, 1f,
            GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (Event.current.type != EventType.Repaint || area.width < 1f || area.height < 1f)
            return;

        float scale = EditorGUIUtility.pixelsPerPoint;
        int width = Mathf.Max(1, Mathf.RoundToInt(area.width * scale));
        int height = Mathf.Max(1, Mathf.RoundToInt(area.height * scale));
        var frame = observer.Calculate(player, (float)width / height);
        Texture image = renderer.Render(frame, width, height);
        GUI.DrawTexture(area, image, ScaleMode.StretchToFill, false);
    }
}
