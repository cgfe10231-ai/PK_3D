using UnityEngine;


public class GrapplePoint : MonoBehaviour
{
    public Transform targetPoint;
    public Renderer rend;
    public Color normalColor = Color.white;
    public Color highlightColor = Color.yellow;

    public void Highlight(bool on)
    {
        if (rend == null) return;

        rend.material.color = on ? highlightColor : normalColor;
    }
}