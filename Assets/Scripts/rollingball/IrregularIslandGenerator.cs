using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class IrregularIslandGenerator : MonoBehaviour
{
    [Header("生成设置")]
    public int totalTiles = 100;     // 岛屿面积（格子数）
    public float tileSize = 1.0f;    // 格子大小 (配合迷宫用)
    public float floorHeight = 1.0f; // 地面厚度

    [Header("材质与标签")]
    public Material groundMaterial;  // 地面材质
    public string targetTag = "Ground"; // 自动设置的标签名
    public int targetLayer = 0;      // 自动设置的Layer (默认Default=0, 建议设为Ground层对应的ID)

    // 内部数据
    private HashSet<Vector2Int> mapCoords;

    void Start()
    {
        GenerateIsland();
    }

    public void GenerateIsland()
    {
        // 1. 设置自身属性
        // 尝试设置标签 (注意：Unity编辑器里必须先创建这个Tag，否则会报错)
        try { gameObject.tag = targetTag; }
        catch { Debug.LogError($"请在Unity编辑器中添加标签 '{targetTag}'！"); }
        
        // 设置层级 (为了配合迷宫生成器的射线检测)
        // 如果你知道Ground层的ID（比如6），可以在Inspector里填，或者用代码找
        int groundLayerIndex = LayerMask.NameToLayer("Ground");
        if (groundLayerIndex != -1) gameObject.layer = groundLayerIndex;
        else gameObject.layer = targetLayer;

        // 2. 核心算法：生成随机坐标 (Random Walk)
        GenerateRandomShape();

        // 3. 构建模型 (Mesh Combine)
        CreateCombinedMesh();
    }

    // 生成随机坐标集合
    void GenerateRandomShape()
    {
        mapCoords = new HashSet<Vector2Int>();
        Vector2Int currentPos = Vector2Int.zero;

        // 循环直到凑够数量
        while (mapCoords.Count < totalTiles)
        {
            mapCoords.Add(currentPos);

            // 随机游走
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

    // 将所有虚拟格子合并成一个真实的 Mesh
    void CreateCombinedMesh()
    {
        // 准备合并实例数组
        CombineInstance[] combine = new CombineInstance[mapCoords.Count];
        
        // 创建一个临时的Cube作为模具
        GameObject tempCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Mesh cubeMesh = tempCube.GetComponent<MeshFilter>().sharedMesh;
        
        int i = 0;
        foreach (Vector2Int pos in mapCoords)
        {
            combine[i].mesh = cubeMesh;
            
            // 计算每个方块的位置矩阵
            // 注意：这里我们让所有的方块顶部对齐到 Y=0，这样迷宫好生成
            Vector3 position = new Vector3(pos.x * tileSize, -floorHeight / 2f, pos.y * tileSize);
            Vector3 scale = new Vector3(tileSize, floorHeight, tileSize);
            
            // 构建变换矩阵 (位置, 旋转, 缩放)
            Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, scale);
            
            combine[i].transform = matrix;
            i++;
        }

        // 销毁模具
        Destroy(tempCube);

        // 合并 Mesh
        Mesh finalMesh = new Mesh();
        finalMesh.name = "ProceduralIsland";
        // mergeSubMeshes = true (合并为一个材质), useMatrices = true (使用上面的变换矩阵)
        finalMesh.CombineMeshes(combine, true, true);

        // 赋值给当前的 MeshFilter
        GetComponent<MeshFilter>().mesh = finalMesh;
        GetComponent<MeshRenderer>().material = groundMaterial;

        // 更新 Mesh Collider (非常重要，否则迷宫生成器检测不到地面)
        GetComponent<MeshCollider>().sharedMesh = finalMesh;
    }
}