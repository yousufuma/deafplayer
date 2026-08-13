using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class MeshAdaptiveMaze : MonoBehaviour
{
    [Header("必须配置")]
    public Transform groundTarget;   // 拖入你的 MyGround 物体
    public string validTag = "Ground"; // 地面的标签 (可选)

    [Header("迷宫规格 (必须与地面一致)")]
    public float cellSize = 1.0f;    // 必须等于地面的 Tile Size
    public float wallHeight = 2.0f;
    public float wallThickness = 0.2f;
    public Material wallMaterial;

    [Header("生成参数")]
    [Range(0f, 1f)]
    public float density = 0.8f;     // 1.0 = 迷宫(死路多), 0.5 = 开放
    public bool outerWalls = true;   // 是否要围墙

    // 内部数据
    private struct Cell { public bool isValid; public bool visited; }
    private Cell[,] grid;
    private bool[,] hWalls, vWalls;
    private int sizeX, sizeZ;
    private int minX, minZ; // 坐标偏移量

    void Start()
    {
        // 启动协程，确保等待地面生成完毕
        StartCoroutine(GenerateSequence());
    }

    IEnumerator GenerateSequence()
    {
        // 1. 等待几帧，确保地面的 MeshCollider 已经烘焙好
        yield return new WaitForSeconds(0.2f);
        yield return new WaitForFixedUpdate();

        if (groundTarget == null)
        {
            Debug.LogError("【错误】请将生成的地面物体拖入 'Ground Target' 槽位！");
            yield break;
        }

        GenerateMaze();
    }

    public void GenerateMaze()
    {
        // 清理旧墙
        foreach (Transform child in transform) Destroy(child.gameObject);

        // 获取地面边界
        Renderer r = groundTarget.GetComponent<Renderer>();
        if (r == null) { Debug.LogError("地面没有 Renderer！"); return; }
        
        // 强制刷新一下物理系统，防止射线穿透
        Physics.SyncTransforms();

        Bounds b = r.bounds;

        // --- 核心修复：更稳健的坐标计算 ---
        // 我们根据格子大小，反推网格索引范围
        // RoundToInt 确保我们对齐到最近的整数中心，而不是边缘
        minX = Mathf.RoundToInt(b.min.x / cellSize);
        int maxX = Mathf.RoundToInt(b.max.x / cellSize);
        minZ = Mathf.RoundToInt(b.min.z / cellSize);
        int maxZ = Mathf.RoundToInt(b.max.z / cellSize);

        // 加上适当的 padding 保证完全覆盖
        minX -= 1; minZ -= 1;
        maxX += 1; maxZ += 1;

        sizeX = maxX - minX;
        sizeZ = maxZ - minZ;

        // 初始化数组
        grid = new Cell[sizeX, sizeZ];
        hWalls = new bool[sizeX, sizeZ + 1];
        vWalls = new bool[sizeX + 1, sizeZ];

        // 默认全墙
        for (int x = 0; x < sizeX; x++)
            for (int z = 0; z <= sizeZ; z++) hWalls[x, z] = true;
        for (int x = 0; x <= sizeX; x++)
            for (int z = 0; z < sizeZ; z++) vWalls[x, z] = true;

        // 开始扫描
        ScanGround();
        // 生成迷宫路径
        BuildPath();
        // 稀疏化
        RemoveWalls();
        // 生成模型
        InstantiateGeometry();
    }

    void ScanGround()
    {
        int validCount = 0;
        for (int x = 0; x < sizeX; x++)
        {
            for (int z = 0; z < sizeZ; z++)
            {
                // 还原回世界坐标中心
                float worldX = (x + minX) * cellSize;
                float worldZ = (z + minZ) * cellSize;

                // 射线起点：从高空垂直向下
                Vector3 rayOrigin = new Vector3(worldX, 10f, worldZ);
                
                RaycastHit hit;
                // 检测所有层级
                if (Physics.Raycast(rayOrigin, Vector3.down, out hit, 50f))
                {
                    // 只要撞到的是我们指定的地面物体，或者拥有指定的Tag，都算有效
                    if (hit.collider.gameObject == groundTarget.gameObject || hit.collider.CompareTag(validTag))
                    {
                        grid[x, z].isValid = true;
                        validCount++;
                        // 可视化调试：命中了画绿线
                        Debug.DrawLine(rayOrigin, hit.point, Color.green, 5f);
                    }
                }
                else
                {
                    // 可视化调试：没命中画红线
                    Debug.DrawRay(rayOrigin, Vector3.down * 5f, Color.red, 5f);
                }
            }
        }
        Debug.Log($"迷宫扫描完成：发现 {validCount} 个有效地面格子。");
    }

    void BuildPath()
    {
        // 寻找所有可能的起点
        List<Vector2Int> candidates = new List<Vector2Int>();
        for (int x = 0; x < sizeX; x++)
            for (int z = 0; z < sizeZ; z++)
                if (grid[x, z].isValid) candidates.Add(new Vector2Int(x, z));

        if (candidates.Count == 0) return;

        // 遍历所有可能的区域（处理断开的岛屿）
        foreach (var startNode in candidates)
        {
            if (!grid[startNode.x, startNode.y].visited)
            {
                RecursiveBacktracker(startNode.x, startNode.y);
            }
        }
    }

    void RecursiveBacktracker(int x, int z)
    {
        grid[x, z].visited = true;
        int[] dirs = { 0, 1, 2, 3 };
        Shuffle(dirs);

        foreach (int dir in dirs)
        {
            int nx = x, nz = z;
            // 0:N, 1:S, 2:W, 3:E
            if (dir == 0) nz++;
            else if (dir == 1) nz--;
            else if (dir == 2) nx--;
            else if (dir == 3) nx++;

            if (nx >= 0 && nx < sizeX && nz >= 0 && nz < sizeZ &&
                grid[nx, nz].isValid && !grid[nx, nz].visited)
            {
                // 打通墙
                if (dir == 0) hWalls[x, z + 1] = false; // 上横墙
                else if (dir == 1) hWalls[x, z] = false; // 本横墙(下)
                else if (dir == 2) vWalls[x, z] = false; // 本竖墙(左)
                else if (dir == 3) vWalls[x + 1, z] = false; // 右竖墙

                RecursiveBacktracker(nx, nz);
            }
        }
    }

    void RemoveWalls()
    {
        float keepChance = density;
        for (int x = 0; x < sizeX; x++)
        {
            for (int z = 0; z < sizeZ; z++)
            {
                if (!grid[x, z].isValid) continue;

                // 随机拆除内部墙壁
                if (x + 1 < sizeX && grid[x + 1, z].isValid && vWalls[x + 1, z])
                {
                    if (Random.value > keepChance) vWalls[x + 1, z] = false;
                }
                if (z + 1 < sizeZ && grid[x, z + 1].isValid && hWalls[x, z + 1])
                {
                    if (Random.value > keepChance) hWalls[x, z + 1] = false;
                }
            }
        }
    }

    void InstantiateGeometry()
    {
        GameObject wallRoot = new GameObject("Maze_Walls");
        wallRoot.transform.parent = this.transform;
        wallRoot.transform.localPosition = Vector3.zero;

        // 横墙
        for (int x = 0; x < sizeX; x++)
        {
            for (int z = 0; z <= sizeZ; z++)
            {
                if (!hWalls[x, z]) continue;
                
                // 判断是否是外墙
                bool validDown = (z > 0) && grid[x, z - 1].isValid;
                bool validUp = (z < sizeZ) && grid[x, z].isValid;

                if (!validDown && !validUp) continue; // 虚空中的墙，不生成
                if (validDown != validUp && !outerWalls) continue; // 外墙且不想要

                float wx = (x + minX) * cellSize;
                float wz = (z + minZ) * cellSize - (cellSize / 2f);
                
                SpawnWall(new Vector3(wx, wallHeight / 2f, wz), 
                          new Vector3(cellSize + wallThickness, wallHeight, wallThickness), wallRoot.transform);
            }
        }

        // 竖墙
        for (int x = 0; x <= sizeX; x++)
        {
            for (int z = 0; z < sizeZ; z++)
            {
                if (!vWalls[x, z]) continue;

                bool validLeft = (x > 0) && grid[x - 1, z].isValid;
                bool validRight = (x < sizeX) && grid[x, z].isValid;

                if (!validLeft && !validRight) continue;
                if (validLeft != validRight && !outerWalls) continue;

                float wx = (x + minX) * cellSize - (cellSize / 2f);
                float wz = (z + minZ) * cellSize;

                SpawnWall(new Vector3(wx, wallHeight / 2f, wz), 
                          new Vector3(wallThickness, wallHeight, cellSize + wallThickness), wallRoot.transform);
            }
        }
    }

    void SpawnWall(Vector3 pos, Vector3 size, Transform parent)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.parent = parent;
        cube.transform.position = pos;
        cube.transform.localScale = size;
        if (wallMaterial != null) cube.GetComponent<Renderer>().material = wallMaterial;
        
        // 移除墙的Tag，防止干扰下一次生成
        cube.tag = "Untagged";
    }

    void Shuffle(int[] arr)
    {
        for (int i = 0; i < arr.Length; i++)
        {
            int r = Random.Range(0, arr.Length);
            int t = arr[i]; arr[i] = arr[r]; arr[r] = t;
        }
    }
}