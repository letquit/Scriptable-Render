using UnityEngine;

public class AttachMaterialToQuad : MonoBehaviour
{
    public Material heatmapMaterial;

    void Start()
    {
        var renderer = GetComponent<MeshRenderer>();
        if (renderer && heatmapMaterial)
        {
            renderer.material = heatmapMaterial;
        }
    }
}