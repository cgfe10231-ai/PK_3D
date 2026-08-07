// 临时测试谁在改脚本位置

using UnityEngine;

public class PositionWatcher : MonoBehaviour
{
    Vector3 last;

    void Start()
    {
        last = transform.position;
    }

    void Update()
    {
        if(Mathf.Abs(transform.position.y - last.y) > 0.05f)
        {
            Debug.LogError(
                $"Y被修改 {last.y} -> {transform.position.y}"
            );
        }

        last = transform.position;
    }


void LateUpdate()
{
    if(Mathf.Abs(transform.position.y-last.y)>0.05f)
    {
        Debug.LogError(
        $"Late发现Y变化 {last.y}->{transform.position.y}"
        );
    }
}

}