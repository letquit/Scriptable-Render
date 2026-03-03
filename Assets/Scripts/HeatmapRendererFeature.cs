using UnityEngine.Rendering.Universal;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Experimental.Rendering;

public class HeatmapRendererFeature : ScriptableRendererFeature
{
    [SerializeField] private ComputeShader computeShader;
    private HeatmapPass pass;

    public static HeatmapRendererFeature Instance { get; private set; }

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

        public RTHandle Heatmap => heatmapHandle;

        #endregion

        public void Setup(ComputeShader cs)
        {
            computeShader = cs;
            kernel = cs.FindKernel("CSMain");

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

            if (enemyBuffer == null || enemyBuffer.count != enemyCount)
            {
                enemyBuffer?.Release();
                enemyBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, enemyCount, sizeof(float) * 2);
                enemyPositions = new Vector2[enemyCount];
            }
        }

        private class PassData
        {
            public ComputeShader compute; // Reference to the compute shader
            public int kernel; // Kernel index
            public TextureHandle output; // Output heatmap texture
            public BufferHandle enemyHandle; // GPU-side handle to enemy positions
            public int enemyCount; // Count of active enemies
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer context)
        {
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

        public void Cleanup()
        {
            heatmapHandle?.Release();
            heatmapHandle = null;

            enemyBuffer?.Release();
            enemyBuffer = null;
        }
    }

    // Called when the renderer feature is created by Unity
    public override void Create()
    {
        pass = new HeatmapPass
        {
            renderPassEvent = RenderPassEvent.BeforeRendering
        };
        Instance = this;
    }

    // Called once per frame per camera, this method injects 'ScriptableRenderPass' instances into the renderer
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (!SystemInfo.supportsComputeShaders || computeShader == null) return;

        pass.Setup(computeShader);
        renderer.EnqueuePass(pass);
    }

    public RTHandle GetHeatmapTexture() => pass?.Heatmap;

    protected override void Dispose(bool disposing)
    {
        // Free any GPU buffers or handles
        pass?.Cleanup();
    }
}