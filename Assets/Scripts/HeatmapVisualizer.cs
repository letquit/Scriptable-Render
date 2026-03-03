using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 热力图可视化组件，用于显示热力图纹理到UI图像上
/// </summary>
public class HeatmapVisualizer : MonoBehaviour
{
    /// <summary>
    /// 用于渲染热力图的材质
    /// </summary>
    public Material material;

    /// <summary>
    /// 热力图显示的UI图像组件
    /// </summary>
    private Image heatmapImage;

    /// <summary>
    /// 初始化方法，在对象开始运行时获取Image组件
    /// </summary>
    private void Start()
    {
        heatmapImage = GetComponent<Image>();
    }

    /// <summary>
    /// 每帧更新方法，负责获取热力图纹理并更新UI显示
    /// </summary>
    private void Update()
    {
        // 获取热力图渲染功能实例
        var feature = HeatmapRendererFeature.Instance;
        if (feature == null) return;

        // 获取热力图纹理
        var texture = feature.GetHeatmapTexture();
        if (texture != null)
        {
            material.SetTexture("_MainTex", texture);
        }

        // 将渲染纹理转换为普通纹理并设置为精灵
        if (heatmapImage && texture != null)
        {
            Texture2D texture2D = new Texture2D(texture.rt.width, texture.rt.height, TextureFormat.RFloat, false);

            RenderTexture.active = texture;
            texture2D.ReadPixels(new Rect(0, 0, texture.rt.width, texture.rt.height), 0, 0);
            texture2D.Apply();
            heatmapImage.sprite = Sprite.Create(texture2D, new Rect(0, 0, texture.rt.width, texture.rt.height),
                new Vector2(0.5f, 0.5f));
        }
    }
}