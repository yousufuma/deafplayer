using UnityEngine;
using System.Collections.Generic;

public class AdaptiveMazeGenerator : MonoBehaviour
{
    [Header("迷宫尺寸与范围")]
    public int gridWidth = 20;       // 扫描范围 X
    public int gridDepth = 20;       // 扫描范围 Z
    public float cellSize = 1.0f;    // 每个迷宫格的大小 (建议与地面TileSize一致)

    [Header("墙体外观")]
    public float wallHeight = 2.0f;     // 墙高
    public float wallThickness = 0.2f;  // 墙厚
    public Material wallMaterial;       // 墙的材质

    [Header("生成规则")]
    [Range(0f, 1f)]
    public float mazeDensity = 1.0f;    // 密度：1.0 = 完美迷宫(死路多)，0.0 = 空地(无墙)
    public bool generateOuterWalls = true; // 是否生成边缘围墙
    public LayerMask groundLayer;       // 关键：只在检测到这一层的物体上生成迷宫

    // 内部数据结构
    private struct Cell
    {
        public bool visited;
        public bool valid; // 是否在地面上
    }
    
    // 墙的网格记录 (竖直墙和水平墙)
    private bool[,] hWalls; // Horizontal Walls
    private bool[,] vWalls; // Vertical Walls
    private Cell[,] cells;

    void Start()
    {
        // 自动找到 Ground 层 (如果没有设置)
        if (groundLayer == 0) groundLayer = LayerMask.GetMask("Default");
        
        GenerateMaze();
    }

    public void GenerateMaze()
    {
        // 1. 清理旧墙
        foreach (Transform child in transform) Destroy(child.gameObject);

        // 2. 初始化数据
        cells = new Cell[gridWidth, gridDepth];
        hWalls = new bool[gridWidth, gridDepth + 1]; // 横墙比格子多一行
        vWalls = new bool[gridWidth + 1, gridDepth]; // 竖墙比格子多一列

        // 3. 初始状态：所有墙都存在
        for (int x = 0; x < gridWidth; x++)
            for (int z = 0; z <= gridDepth; z++) hWalls[x, z] = true;

        for (int x = 0; x <= gridWidth; x++)
            for (int z = 0; z < gridDepth; z++) vWalls[x, z] = true;

        // 4. 扫描地形：确定哪些格子是“有效”的
        int validCellCount = 0;
        List<Vector2Int> startCandidates = new List<Vector2Int>();

        float startX = - (gridWidth * cellSize) / 2f + (cellSize / 2f);
        float startZ = - (gridDepth * cellSize) / 2f + (cellSize / 2f);

        for (int x = 0; x < gridWidth; x++)
        {
            for (int z = 0; z < gridDepth; z++)
            {
                // 向下发射射线，检测有没有地面
                Vector3 rayOrigin = transform.position + new Vector3(startX + x * cellSize, 5f, startZ + z * cellSize);
                if (Physics.Raycast(rayOrigin, Vector3.down, 10f, groundLayer))
                {
                    cells[x, z].valid = true;
                    cells[x, z].visited = false;
                    validCellCount++;
                    startCandidates.Add(new Vector2Int(x, z));
                }
                else
                {
                    cells[x, z].valid = false;
                    cells[x, z].visited = true; // 无效格子视为已访问，算法会跳过它
                }
            }
        }

        if (validCellCount == 0)
        {
            Debug.LogWarning("未检测到地面！请检查 GroundLayer 设置或位置。");
            return;
        }

        // 5. 生成迷宫算法 (递归回溯 Recursive Backtracker)
        // 随机选一个有效的起点
        Vector2Int startNode = startCandidates[Random.Range(0, startCandidates.Count)];
        CarvePassage(startNode.x, startNode.y);

        // 6. 根据密度剔除多余的墙
        // 如果密度 < 1，随机打通一些墙，减少死路，增加环路
        RemoveRandomWalls();

        // 7. 实例化墙体模型
        BuildWalls();
    }

    // 深度优先搜索生成迷宫
    void CarvePassage(int x, int z)
    {
        cells[x, z].visited = true;

        // 定义四个方向 (上, 下, 左, 右)
        // 顺序随机打乱
        int[] dirs = { 0, 1, 2, 3 };
        Shuffle(dirs);

        foreach (int dir in dirs)
        {
            int nx = x, nz = z;
            
            // 0: Up (Z+1), 1: Down (Z-1), 2: Left (X-1), 3: Right (X+1)
            if (dir == 0) nz++;
            else if (dir == 1) nz--;
            else if (dir == 2) nx--;
            else if (dir == 3) nx++;

            // 检查邻居是否在网格内且有效且未访问
            if (nx >= 0 && nx < gridWidth && nz >= 0 && nz < gridDepth && 
                cells[nx, nz].valid && !cells[nx, nz].visited)
            {
                // 打通墙壁 (设置为 false)
                if (dir == 0) hWalls[x, z + 1] = false; // 上方的横墙
                else if (dir == 1) hWalls[x, z] = false;   // 本格的横墙(即下方)
                else if (dir == 2) vWalls[x, z] = false;   // 本格的竖墙(即左方)
                else if (dir == 3) vWalls[x + 1, z] = false; // 右方的竖墙

                // 递归
                CarvePassage(nx, nz);
            }
        }
    }

    void RemoveRandomWalls()
    {
        // 遍历所有存在的墙，根据密度概率随机移除
        // 密度 1.0 = 不移除 (保留完美迷宫)
        // 密度 0.0 = 移除大部分 (变成空旷大厅)
        
        float removeChance = 1.0f - mazeDensity;

        // 处理横墙
        for (int x = 0; x < gridWidth; x++)
        {
            for (int z = 1; z < gridDepth; z++) // 跳过边缘
            {
                if (hWalls[x, z] && cells[x,z].valid && cells[x,z-1].valid) 
                {
                    if (Random.value < removeChance) hWalls[x, z] = false;
                }
            }
        }
        // 处理竖墙
        for (int x = 1; x < gridWidth; x++) // 跳过边缘
        {
            for (int z = 0; z < gridDepth; z++)
            {
                if (vWalls[x, z] && cells[x,z].valid && cells[x-1,z].valid)
                {
                    if (Random.value < removeChance) vWalls[x, z] = false;
                }
            }
        }
    }

    void BuildWalls()
    {
        // 计算起始偏移
        float offsetX = (gridWidth * cellSize) / 2f;
        float offsetZ = (gridDepth * cellSize) / 2f;

        // 生成横墙 (Horizontal)
        for (int x = 0; x < gridWidth; x++)
        {
            for (int z = 0; z <= gridDepth; z++)
            {
                // 如果墙被算法打通了，就不生成
                if (!hWalls[x, z]) continue;

                // 外围墙控制：如果是在边缘，且 valid 状态显示是边界
                // 简化逻辑：如果在边缘 或 邻居有一个是空的(虚空边界)
                bool isBorder = false;
                if (z == 0 || z == gridDepth) isBorder = true;
                else if (cells[x, z].valid != cells[x, z - 1].valid) isBorder = true;

                if (isBorder && !generateOuterWalls) continue;
                
                // 如果是内部无效区域的墙(两边都是虚空)，不生成
                bool cellAbove = (z < gridDepth) && cells[x, z].valid;
                bool cellBelow = (z > 0) && cells[x, z - 1].valid;
                if (!cellAbove && !cellBelow) continue;

                // 生成
                Vector3 pos = new Vector3(x * cellSize + cellSize / 2f - offsetX, wallHeight / 2f, z * cellSize - offsetZ);
                CreateWall(pos, new Vector3(cellSize + wallThickness, wallHeight, wallThickness));
            }
        }

        // 生成竖墙 (Vertical)
        for (int x = 0; x <= gridWidth; x++)
        {
            for (int z = 0; z < gridDepth; z++)
            {
                if (!vWalls[x, z]) continue;

                bool isBorder = false;
                if (x == 0 || x == gridWidth) isBorder = true;
                else if (cells[x, z].valid != cells[x - 1, z].valid) isBorder = true;

                if (isBorder && !generateOuterWalls) continue;

                bool cellRight = (x < gridWidth) && cells[x, z].valid;
                bool cellLeft = (x > 0) && cells[x - 1, z].valid;
                if (!cellRight && !cellLeft) continue;

                Vector3 pos = new Vector3(x * cellSize - offsetX, wallHeight / 2f, z * cellSize + cellSize / 2f - offsetZ);
                CreateWall(pos, new Vector3(wallThickness, wallHeight, cellSize + wallThickness));
            }
        }
    }

    void CreateWall(Vector3 localPos, Vector3 size)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.parent = this.transform;
        wall.transform.localPosition = localPos;
        wall.transform.localScale = size;
        
        // 赋予材质
        if(wallMaterial != null) wall.GetComponent<Renderer>().material = wallMaterial;
        
        // 确保有碰撞器 (Cube默认就有，但以防万一)
        if (wall.GetComponent<BoxCollider>() == null) wall.AddComponent<BoxCollider>();
    }

    // 辅助：打乱数组
    void Shuffle(int[] array)
    {
        for (int i = 0; i < array.Length; i++)
        {
            int rnd = Random.Range(0, array.Length);
            int temp = array[rnd];
            array[rnd] = array[i];
            array[i] = temp;
        }
    }
}