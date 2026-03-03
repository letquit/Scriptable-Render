using UnityEngine;

/// <summary>
/// 将指定材质附加到四边形对象的组件
/// </summary>
public class AttachMaterialToQuad : MonoBehaviour
{
    /// <summary>
    /// 热力图材质，用于替换默认材质
    /// </summary>
    public Material heatmapMaterial;

    /// <summary>
    /// 初始化方法，在对象开始运行时执行材质绑定操作
    /// </summary>
    void Start()
    {
        // 获取当前对象的网格渲染器组件
        var renderer = GetComponent<MeshRenderer>();
        if (renderer && heatmapMaterial)
        {
            // 将热力图材质应用到渲染器
            renderer.material = heatmapMaterial;
        }
    }
}