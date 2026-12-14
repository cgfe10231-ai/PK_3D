// =========================================
// 功能：独立渲染第三人称观察画面。
// 使用位置：由 TrajectoryObserverWindow 持有，不挂载到正式摄像机。
// 负责：创建临时 Camera 和 RenderTexture，应用取景结果、按尺寸渲染并释放资源。
// 不负责：跟随与取景算法、曲线计算、窗口布局或游戏逻辑。
// =========================================

using UnityEngine;

internal sealed class TrajectoryObserverRender : System.IDisposable
{
    private Camera camera;
    private RenderTexture texture;

    internal Texture Render(TrajectoryObserverCamera.Frame frame, int width, int height)
    {
        if (!camera)
        {
            var root = new GameObject("Trajectory Observer Camera")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            root.SetActive(false);
            camera = root.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.nearClipPlane = 0.01f;
            root.SetActive(true);
        }

        if (!texture || texture.width != width || texture.height != height)
        {
            ReleaseTexture();
            texture = new RenderTexture(width, height, 24)
            {
                name = "Trajectory Observer View",
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        camera.targetTexture = texture;
        camera.aspect = (float)width / height;
        camera.transform.SetPositionAndRotation(frame.position, frame.rotation);
        camera.orthographicSize = frame.orthographicSize;
        camera.farClipPlane = frame.farClip;

        RenderTexture previous = RenderTexture.active;
        try
        {
            camera.Render();
        }
        finally
        {
            RenderTexture.active = previous;
        }
        return texture;
    }

    private void ReleaseTexture()
    {
        if (camera)
            camera.targetTexture = null;
        if (texture)
        {
            texture.Release();
            Object.DestroyImmediate(texture);
        }
        texture = null;
    }

    public void Dispose()
    {
        ReleaseTexture();
        if (camera)
            Object.DestroyImmediate(camera.gameObject);
        camera = null;
    }
}
