using UnityEngine;

public class GenerativeGround : MonoBehaviour
{
    [Header("基本设置 (Basic Settings)")]
    public GameObject cubePrefab; // 拖入一个简单的Cube预制体
    public int gridWidth = 20;    // 网格宽度 (X轴数量)
    public int gridDepth = 20;    // 网格深度 (Z轴数量)
    public float spacing = 1.1f;  // 方块之间的间距 (1.0为紧贴)

    [Header("生成参数 (Generation Params)")]
    public float baseHeight = 1.0f;    // 基础高度
    public float heightMultiplier = 5.0f; // 拉伸的幅度
    public float noiseScale = 0.1f;    // 噪声的平滑度 (越小越平滑，越大越破碎)
    
    [Header("动画设置 (Animation)")]
    public bool animate = true;        // 是否开启动画
    public float waveSpeed = 1.0f;     // 波动的速度
    public float timeOffset = 0.0f;    // 时间偏移量

    private GameObject[,] blockGrid;   // 存储生成的方块

    void Start()
    {
        GenerateGrid();
    }

    void Update()
    {
        if (animate)
        {
            UpdateTerrain();
        }
    }

    // 1. 初始化生成网格
    void GenerateGrid()
    {
        // 如果已有网格，先清除（防止重复生成）
        if (blockGrid != null)
        {
            foreach (var block in blockGrid) Destroy(block);
        }

        blockGrid = new GameObject[gridWidth, gridDepth];

        // 计算中心偏移，让生成的地面居中
        float offsetX = (gridWidth * spacing) / 2f;
        float offsetZ = (gridDepth * spacing) / 2f;

        for (int x = 0; x < gridWidth; x++)
        {
            for (int z = 0; z < gridDepth; z++)
            {
                // 实例化方块
                Vector3 pos = new Vector3(x * spacing - offsetX, 0, z * spacing - offsetZ);
                GameObject block = Instantiate(cubePrefab, pos, Quaternion.identity);
                
                // 将方块设为本物体的子物体，保持层级整洁
                block.transform.parent = this.transform; 
                
                blockGrid[x, z] = block;
            }
        }
        
        // 初始更新一次形态
        UpdateTerrain();
    }

    // 2. 更新方块形态 (核心逻辑)
    void UpdateTerrain()
    {
        float time = animate ? Time.time * waveSpeed : timeOffset;

        for (int x = 0; x < gridWidth; x++)
        {
            for (int z = 0; z < gridDepth; z++)
            {
                GameObject block = blockGrid[x, z];
                if (block == null) continue;

                // 使用 Perlin Noise 生成平滑的随机值 (0.0 到 1.0 之间)
                // 加入 time 实现流动效果
                float noiseVal = Mathf.PerlinNoise(x * noiseScale + time, z * noiseScale + time);

                // 计算新的高度 (拉伸)
                float newHeight = baseHeight + (noiseVal * heightMultiplier);

                // 应用形变:
                // 1. 改变 Scale.y 实现拉伸
                Vector3 targetScale = block.transform.localScale;
                targetScale.y = newHeight;
                block.transform.localScale = targetScale;

                // 2. 改变 Position.y 让底部保持对齐 (可选)
                // 如果你想让方块上下浮动而不是单向拉伸，可以修改这里的逻辑
                Vector3 targetPos = block.transform.localPosition;
                targetPos.y = newHeight / 2f; // 让方块底部始终贴在 Y=0 平面上
                block.transform.localPosition = targetPos;
                
                // 3. (可选) 随机化扁平形状 - 如果你想要每个面不仅仅是正方形
                // float randomWidth = Mathf.PerlinNoise(x * 0.5f, z * 0.5f) * 0.5f + 0.8f;
                // block.transform.localScale = new Vector3(randomWidth, newHeight, randomWidth);
            }
        }
    }
}