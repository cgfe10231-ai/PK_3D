using UnityEngine;

public class TunnelZone : MonoBehaviour
{
    public Transform center;   // 圆柱中心
     [Header("Top Exit")]
    public bool enableTopExit = true;
    
     [Range(0.5f,0.99f)]
    public float exitDot = 0.85f;
}