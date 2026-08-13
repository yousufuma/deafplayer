using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class TileAdaptiveMaze : MonoBehaviour
{
    [Header("必须配置")]
    public Transform groundTarget;   // 拖入 GroundSystem (那个挂着权重生成器的物体)
    public string validTag = "Ground"; // 地块的Tag

    [Header("迷宫规格")]
    public float cellSize = 1.0f;    // 【必须】等于 WeightedGroundGenerator 的 Tile Size
    public float wallHeight = 2.0f;
    public float wallThickness = 0.2f;
    public Material wallMaterial;

    [Header("生成规则")]
    [Range(0f, 1f)]
    public float density = 0.8f;     // 1.0 = 迷宫(死路多), 0.5 = 开放
    public bool outerWalls = true;   // 是否要边缘围墙

    // 内部数据
    private struct Cell { public bool isValid; public bool visited; }
    private Cell[,] grid;
    private bool[,] hWalls, vWalls;
    private int sizeX, sizeZ;
    private int minX, minZ; 

    void Start()
    {
        // 增加等待时间，因为生成几百个小方块比生成一个大Mesh慢
        StartCoroutine(GenerateSequence());
    }

    IEnumerator GenerateSequence()
    {
        // 等待 0.5 秒，确保所有地块都Instantiate完毕
        yield return new WaitForSeconds(0.5f);
        yield return new WaitForFixedUpdate();

        if (groundTarget == null)
        {
            Debug.LogError("【错误】请拖入 GroundSystem 物体！");
            yield break;
        }

        GenerateMaze();
    }

    public void GenerateMaze()
    {
        // 清理旧墙
        foreach (Transform child in transform) Destroy(child.gameObject);

        // --- 核心修复：计算所有子物体的总边界 ---
        Bounds totalBounds = new Bounds(groundTarget.position, Vector3.zero);
        Renderer[] renderers = groundTarget.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogError("【错误】地面物体下没有任何子物体带有Renderer！地图生成了吗？");
            return;
        }

        // 遍历所有子地块，把边界撑大
        foreach (Renderer r in renderers)
        {
            totalBounds.Encapsulate(r.bounds);
        }
        // ------------------------------------

        // 计算网格范围
        minX = Mathf.RoundToInt(totalBounds.min.x / cellSize);
        int maxX = Mathf.RoundToInt(totalBounds.max.x / cellSize);
        minZ = Mathf.RoundToInt(totalBounds.min.z / cellSize);
        int maxZ = Mathf.RoundToInt(totalBounds.max.z / cellSize);

        // 稍微扩大一圈扫描范围，防止边缘遗漏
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

        // 开始扫描 & 生成
        ScanGround();
        BuildPath();
        RemoveWalls();
        InstantiateGeometry();
    }

    void ScanGround()
    {
        int validCount = 0;
        for (int x = 0; x < sizeX; x++)
        {
            for (int z = 0; z < sizeZ; z++)
            {
                float worldX = (x + minX) * cellSize;
                float worldZ = (z + minZ) * cellSize;

                // 射线起点
                Vector3 rayOrigin = new Vector3(worldX, 10f, worldZ);
                
                RaycastHit hit;
                // 检测下面有没有东西
                if (Physics.Raycast(rayOrigin, Vector3.down, out hit, 20f))
                {
                    // 只要是地面系统里的子物体，或者是带有Ground标签的
                    if (hit.collider.transform.IsChildOf(groundTarget) || hit.collider.CompareTag(validTag))
                    {
                        grid[x, z].isValid = true;
                        validCount++;
                    }
                }
            }
        }
        Debug.Log($"迷宫扫描完成：发现 {validCount} 个地块。");
    }

    void BuildPath()
    {
        List<Vector2Int> candidates = new List<Vector2Int>();
        for (int x = 0; x < sizeX; x++)
            for (int z = 0; z < sizeZ; z++)
                if (grid[x, z].isValid) candidates.Add(new Vector2Int(x, z));

        if (candidates.Count == 0) return;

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
            if (dir == 0) nz++; else if (dir == 1) nz--; else if (dir == 2) nx--; else if (dir == 3) nx++;

            if (nx >= 0 && nx < sizeX && nz >= 0 && nz < sizeZ &&
                grid[nx, nz].isValid && !grid[nx, nz].visited)
            {
                if (dir == 0) hWalls[x, z + 1] = false;
                else if (dir == 1) hWalls[x, z] = false;
                else if (dir == 2) vWalls[x, z] = false;
                else if (dir == 3) vWalls[x + 1, z] = false;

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

        // 计算Y轴偏移：方块高度如果是1，中心在0，那表面在0.5。墙应该建在0.5 + wallHeight/2
        // 这里做一个简单的Raycast检测表面高度，或者假设所有地块高度一致
        float groundSurfaceY = 0.5f; // 假设地块Scale Y=1

        // 生成横墙
        for (int x = 0; x < sizeX; x++)
        {
            for (int z = 0; z <= sizeZ; z++)
            {
                if (!hWalls[x, z]) continue;
                
                bool validDown = (z > 0) && grid[x, z - 1].isValid;
                bool validUp = (z < sizeZ) && grid[x, z].isValid;

                if (!validDown && !validUp) continue;
                if (validDown != validUp && !outerWalls) continue;

                float wx = (x + minX) * cellSize;
                float wz = (z + minZ) * cellSize - (cellSize / 2f);
                
                SpawnWall(new Vector3(wx, groundSurfaceY + wallHeight / 2f, wz), 
                          new Vector3(cellSize + wallThickness, wallHeight, wallThickness), wallRoot.transform);
            }
        }

        // 生成竖墙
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

                SpawnWall(new Vector3(wx, groundSurfaceY + wallHeight / 2f, wz), 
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
        cube.tag = "Untagged"; // 确保墙不会被当成地面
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