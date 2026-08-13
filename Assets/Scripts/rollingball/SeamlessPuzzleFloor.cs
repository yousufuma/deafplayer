using UnityEngine;
using System.Collections.Generic;

public class SeamlessPuzzleFloor : MonoBehaviour
{
    [Header("整体轮廓设置")]
    public int totalTiles = 100;     // 你希望整个地面由多少个格子组成（决定岛屿的大小）
    public float tileSize = 1.0f;    // 每个格子的大小
    public float floorThickness = 0.5f; // 地板厚度

    [Header("板块形状设置")]
    public int minPieceSize = 3;     // 每个独立板块最小由几个格子组成
    public int maxPieceSize = 8;     // 每个独立板块最大由几个格子组成

    [Header("材质")]
    public Material baseMaterial;    // 基础材质球（建议给一个白色的 Standard 材质）

    // 内部数据结构
    private HashSet<Vector2Int> validMapCoords; // 存储生成的岛屿坐标
    private HashSet<Vector2Int> visitedCoords;  // 记录哪些格子已经被分配给了板块

    void Start()
    {
        GenerateIsland();
    }

    public void GenerateIsland()
    {
        // 1. 清理旧物体
        foreach (Transform child in transform) Destroy(child.gameObject);

        // 2. 生成不规则的岛屿轮廓
        GenerateRandomMapShape();

        // 3. 在这个轮廓内，生成随机的拼图板块
        visitedCoords = new HashSet<Vector2Int>();
        foreach (Vector2Int coord in validMapCoords)
        {
            // 如果这个坐标属于岛屿，且还没被分配给任何板块
            if (!visitedCoords.Contains(coord))
            {
                CreatePuzzlePiece(coord);
            }
        }
    }

    // --- 第一步：生成不规则地图轮廓 (Random Walk) ---
    void GenerateRandomMapShape()
    {
        validMapCoords = new HashSet<Vector2Int>();
        Vector2Int currentPos = Vector2Int.zero; // 从 (0,0) 开始

        // 循环直到我们凑够了 totalTiles 个格子
        while (validMapCoords.Count < totalTiles)
        {
            validMapCoords.Add(currentPos);

            // 随机向 上下左右 移动一步
            int dir = Random.Range(0, 4);
            switch (dir)
            {
                case 0: currentPos += Vector2Int.up; break;
                case 1: currentPos += Vector2Int.down; break;
                case 2: currentPos += Vector2Int.left; break;
                case 3: currentPos += Vector2Int.right; break;
            }
        }
    }

    // --- 第二步：生成内部的板块 (Region Growing) ---
    void CreatePuzzlePiece(Vector2Int startPos)
    {
        // 创建板块的父物体（这就是你以后可以独立移动/拉伸的那个“面”）
        GameObject pieceObj = new GameObject("Ground_Piece");
        pieceObj.transform.parent = this.transform;
        pieceObj.transform.localPosition = Vector3.zero;

        // 随机决定这个板块要吃掉多少个格子
        int targetSize = Random.Range(minPieceSize, maxPieceSize + 1);
        
        List<Vector2Int> currentPieceCoords = new List<Vector2Int>();
        List<Vector2Int> candidates = new List<Vector2Int>();

        // 初始化生长
        AddCellToPiece(startPos, currentPieceCoords, candidates);

        // 开始生长循环
        int safety = 0;
        while (currentPieceCoords.Count < targetSize && candidates.Count > 0 && safety < 100)
        {
            safety++;
            // 从候选邻居中随机挑一个
            int idx = Random.Range(0, candidates.Count);
            Vector2Int pick = candidates[idx];
            AddCellToPiece(pick, currentPieceCoords, candidates);
        }

        // 赋予随机颜色
        Color pieceColor = Random.ColorHSV(0f, 1f, 0.4f, 0.8f, 0.6f, 1f);

        // 生成实体 Mesh
        foreach (Vector2Int pos in currentPieceCoords)
        {
            CreateCubeMesh(pos, pieceObj.transform, pieceColor);
        }
        
        // (可选) 为父物体添加 BoxCollider 方便整体点击，或者依靠子物体的 Collider
        // 这里我们依靠子物体的 Collider 供玩家行走
    }

    void AddCellToPiece(Vector2Int pos, List<Vector2Int> pieceCoords, List<Vector2Int> candidates)
    {
        visitedCoords.Add(pos);
        pieceCoords.Add(pos);
        candidates.Remove(pos);

        // 检查四周的邻居
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        foreach (var d in dirs)
        {
            Vector2Int neighbor = pos + d;
            
            // 关键判断：
            // 1. 邻居必须在“岛屿轮廓”内 (validMapCoords)
            // 2. 邻居必须还没被分配给其他板块 (!visitedCoords)
            // 3. 邻居不能已经在候选列表里
            if (validMapCoords.Contains(neighbor) && !visitedCoords.Contains(neighbor) && !candidates.Contains(neighbor))
            {
                candidates.Add(neighbor);
            }
        }
    }

    void CreateCubeMesh(Vector2Int pos, Transform parent, Color col)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.parent = parent;
        
        // 计算位置：pos.x * size, 0, pos.y * size
        cube.transform.localPosition = new Vector3(pos.x * tileSize, 0, pos.y * tileSize);
        cube.transform.localScale = new Vector3(tileSize, floorThickness, tileSize);

        Renderer r = cube.GetComponent<Renderer>();
        if (baseMaterial != null) r.material = baseMaterial;
        r.material.color = col;
    }
}