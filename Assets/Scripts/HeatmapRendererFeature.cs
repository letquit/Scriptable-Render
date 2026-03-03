using UnityEngine.Rendering.Universal;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Experimental.Rendering;

/// <summary>
/// 渲染特性类，用于在URP管线中添加热力图渲染功能
/// </summary>
public class HeatmapRendererFeature : ScriptableRendererFeature
{
    [SerializeField] private ComputeShader computeShader;
    private HeatmapPass pass;

    /// <summary>
    /// 获取当前热力图渲染特性的单例实例
    /// </summary>
    public static HeatmapRendererFeature Instance { get; private set; }

    /// <summary>
    /// 热力图渲染通道类，负责具体的渲染逻辑
    /// </summary>
    private class HeatmapPass : ScriptableRenderPass
    {
        #region PassFields

        private ComputeShader computeShader;
        private int kernel;

        private GraphicsBuffer enemyBuffer;
        private Vector2[] enemyPositions;
        private int enemyCount = 64;

        private RTHandle heatmapHandle;
        private int width = 256, height = 256;

        /// <summary>
        /// 获取热力图纹理句柄
        /// </summary>
        public RTHandle Heatmap => heatmapHandle;

        #endregion

        /// <summary>
        /// 设置热力图渲染通道的计算着色器和其他资源
        /// </summary>
        /// <param name="cs">用于热力图计算的计算着色器</param>
        public void Setup(ComputeShader cs)
        {
            computeShader = cs;
            kernel = cs.FindKernel("CSMain");

            // 检查并创建/重新创建热力图纹理
            if (heatmapHandle == null || heatmapHandle.rt.width != width || heatmapHandle.rt.height != height)
            {
                heatmapHandle?.Release();

                var desc = new RenderTextureDescriptor(width, height, GraphicsFormat.R32_SFloat, 0)
                {
                    enableRandomWrite = true,
                    msaaSamples = 1,
                    sRGB = false,
                    useMipMap = false
                };

                heatmapHandle = RTHandles.Alloc(desc, name: "_HeatmapRT");
            }

            // 检查并创建/重新创建敌人位置缓冲区
            if (enemyBuffer == null || enemyBuffer.count != enemyCount)
            {
                enemyBuffer?.Release();
                enemyBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, enemyCount, sizeof(float) * 2);
                enemyPositions = new Vector2[enemyCount];
            }
        }

        /// <summary>
        /// 渲染通道数据类，用于在渲染图中传递参数
        /// </summary>
        private class PassData
        {
            public ComputeShader compute; // Reference to the compute shader
            public int kernel; // Kernel index
            public TextureHandle output; // Output heatmap texture
            public BufferHandle enemyHandle; // GPU-side handle to enemy positions
            public int enemyCount; // Count of active enemies
        }

        /// <summary>
        /// 在渲染图中记录渲染命令
        /// </summary>
        /// <param name="graph">渲染图对象</param>
        /// <param name="context">上下文容器</param>
        public override void RecordRenderGraph(RenderGraph graph, ContextContainer context)
        {
            // 生成动态敌人位置数据
            for (int i = 0; i < enemyCount; i++)
            {
                float t = Time.time * 0.5f + i * 0.1f;
                // random num -> 1.31f and 0.91f
                float x = Mathf.PerlinNoise(t, i * 1.31f) * width;
                float y = Mathf.PerlinNoise(i * 0.91f, t) * height;
                enemyPositions[i] = new Vector2(x, y);
            }

            enemyBuffer.SetData(enemyPositions);

            TextureHandle texHandle = graph.ImportTexture(heatmapHandle);
            BufferHandle enemyHandle = graph.ImportBuffer(enemyBuffer);

            using IComputeRenderGraphBuilder builder = graph.AddComputePass("HeatmapPass", out PassData data);

            data.compute = computeShader;
            data.kernel = kernel;
            data.output = texHandle;
            data.enemyHandle = enemyHandle;
            data.enemyCount = enemyCount;

            builder.UseTexture(texHandle, AccessFlags.Write);
            builder.UseBuffer(enemyHandle, AccessFlags.Read);

            builder.SetRenderFunc((PassData d, ComputeGraphContext ctx) =>
            {
                ctx.cmd.SetComputeIntParam(d.compute, "enemyCount", d.enemyCount);
                ctx.cmd.SetComputeBufferParam(d.compute, d.kernel, "enemyPositions", d.enemyHandle);
                ctx.cmd.SetComputeTextureParam(d.compute, d.kernel, "heatmapTexture", d.output);

                ctx.cmd.DispatchCompute(d.compute, d.kernel, Mathf.CeilToInt(width / 8f), Mathf.CeilToInt(height / 8f),
                    1);
            });
        }

        /// <summary>
        /// 清理渲染通道使用的GPU资源
        /// </summary>
        public void Cleanup()
        {
            heatmapHandle?.Release();
            heatmapHandle = null;

            enemyBuffer?.Release();
            enemyBuffer = null;
        }
    }

    /// <summary>
    /// 当渲染特性被Unity创建时调用
    /// </summary>
    public override void Create()
    {
        pass = new HeatmapPass
        {
            renderPassEvent = RenderPassEvent.BeforeRendering
        };
        Instance = this;
    }

    /// <summary>
    /// 每帧每相机调用一次，将'ScriptableRenderPass'实例注入到渲染器中
    /// </summary>
    /// <param name="renderer">脚本化渲染器</param>
    /// <param name="renderingData">渲染数据</param>
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (!SystemInfo.supportsComputeShaders || computeShader == null) return;

        pass.Setup(computeShader);
        renderer.EnqueuePass(pass);
    }

    /// <summary>
    /// 获取热力图纹理
    /// </summary>
    /// <returns>热力图纹理句柄，如果不存在则返回null</returns>
    public RTHandle GetHeatmapTexture() => pass?.Heatmap;

    /// <summary>
    /// 释放资源
    /// </summary>
    /// <param name="disposing">是否正在释放托管资源</param>
    protected override void Dispose(bool disposing)
    {
        // Free any GPU buffers or handles
        pass?.Cleanup();
    }
}