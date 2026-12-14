// =========================================
// 功能：第三人称轨迹观察镜头的跟随与正交取景。
// 使用位置：由 TrajectoryObserverWindow 持有，不挂载到场景对象。
// 负责：保存观察参数，只读获取角色位置、身体范围及曲线凸包，计算取景结果。
// 不负责：创建摄像机、管理纹理、绘制窗口、计算或绘制曲线、控制游戏行为。
// =========================================

using UnityEngine;

[System.Serializable]
internal sealed class TrajectoryObserverCamera
{
    public float azimuth = 45f;
    public float elevation = 45f;
    public float viewSize = 8f;
    public float framingPadding = 1.5f;
    public bool autoFrameCurve = true;

    internal struct Frame
    {
        public Vector3 position;
        public Quaternion rotation;
        public float orthographicSize;
        public float farClip;
    }

    internal Frame Calculate(GameObject player, float aspect)
    {
        Vector3 origin = player.transform.position;
        Quaternion rotation = Quaternion.Euler(elevation, azimuth, 0f);
        Quaternion worldToView = Quaternion.Inverse(rotation);

        // 以角色为画面中心，分别记录镜头空间三轴所需的最大半径。
        Vector3 extent = Vector3.zero;
        void Include(Vector3 point)
        {
            Vector3 p = worldToView * (point - origin);
            extent.x = Mathf.Max(extent.x, Mathf.Abs(p.x));
            extent.y = Mathf.Max(extent.y, Mathf.Abs(p.y));
            extent.z = Mathf.Max(extent.z, Mathf.Abs(p.z));
        }

        Collider body = player.GetComponent<CharacterController>();
        if (!body)
            body = player.GetComponent<Collider>();

        if (body && body.enabled && player.activeInHierarchy)
        {
            Bounds bounds = body.bounds;
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            for (int i = 0; i < 8; i++)
            {
                Include(new Vector3(
                    (i & 1) == 0 ? min.x : max.x,
                    (i & 2) == 0 ? min.y : max.y,
                    (i & 4) == 0 ? min.z : max.z));
            }
        }

        if (autoFrameCurve && player.TryGetComponent(out SecondBezierAim curve)
            && curve.IsComplete)
        {
            Include(curve.GetStartPoint());
            Include(curve.GetControlPoint());
            Include(curve.GetEndPoint());
        }

        float halfHeight = Mathf.Max(extent.y + framingPadding,
            (extent.x + framingPadding) / aspect);
        float size = Mathf.Max(viewSize, halfHeight);
        float distance = extent.z + size + 1f;
        return new Frame
        {
            position = origin - rotation * Vector3.forward * distance,
            rotation = rotation,
            orthographicSize = size,
            farClip = distance * 2f
        };
    }
}
