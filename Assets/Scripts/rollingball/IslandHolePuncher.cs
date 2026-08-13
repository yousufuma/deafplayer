using UnityEngine;
using System.Collections.Generic;
using System.Linq;

[RequireComponent(typeof(IrregularIslandGenerator))]
public class IslandHolePuncher : MonoBehaviour
{
    [Header("洞穴设置")]
    public GameObject holePrefab;    // 你的洞模型（底部带触发器）
    public int holeCount = 5;        // 洞的数量
    
    // 引用原脚本获取参数 (tileSize, floorHeight)
    private IrregularIslandGenerator generator;

    void Start()
    {
        generator = GetComponent<IrregularIslandGenerator>();
        
        // 这里的 Invoke 是为了确保 Generator 的 Start() 先跑完，Mesh 已经生成好了
        // 0.1秒通常足够，或者放在 LateUpdate 里只执行一次也可以
        Invoke("PunchHoles", 0.1f);
    }

    void PunchHoles()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        Mesh originalMesh = mf.mesh;

        if (originalMesh == null || originalMesh.vertexCount == 0) return;

        // 1. 找出所有可能的“地块”位置
        // 我们通过遍历顶点来反推有哪些格子是存在的
        float tSize = generator.tileSize;
        HashSet<Vector2Int> validTiles = new HashSet<Vector2Int>();
        
        foreach (Vector3 v in originalMesh.vertices)
        {
            // 反推网格坐标：位置 / 格子大小，四舍五入取整
            int x = Mathf.RoundToInt(v.x / tSize);
            int z = Mathf.RoundToInt(v.z / tSize);
            validTiles.Add(new Vector2Int(x, z));
        }

        // 2. 随机选择洞的位置
        List<Vector2Int> allTiles = new List<Vector2Int>(validTiles);
        // 移除原点(0,0)，防止出生就掉下去
        allTiles.Remove(Vector2Int.zero);

        HashSet<Vector2Int> holes = new HashSet<Vector2Int>();
        for (int i = 0; i < holeCount && allTiles.Count > 0; i++)
        {
            int idx = Random.Range(0, allTiles.Count);
            holes.Add(allTiles[idx]);
            allTiles.RemoveAt(idx);
        }

        // 3. 开始“切割”Mesh (重建三角形列表)
        int[] oldTriangles = originalMesh.triangles;
        Vector3[] vertices = originalMesh.vertices;
        List<int> newTriangles = new List<int>();

        // 遍历所有三角形（每3个索引代表一个三角形）
        for (int i = 0; i < oldTriangles.Length; i += 3)
        {
            // 获取三角形的三个顶点索引
            int t1 = oldTriangles[i];
            int t2 = oldTriangles[i+1];
            int t3 = oldTriangles[i+2];

            // 计算三角形的中心点 (局部坐标)
            Vector3 center = (vertices[t1] + vertices[t2] + vertices[t3]) / 3f;

            // 检查这个三角形属于哪个格子
            int gridX = Mathf.RoundToInt(center.x / tSize);
            int gridZ = Mathf.RoundToInt(center.z / tSize);
            Vector2Int gridPos = new Vector2Int(gridX, gridZ);

            // 如果这个格子被标记为“洞”，就跳过不添加这个三角形（相当于删除了）
            if (!holes.Contains(gridPos))
            {
                newTriangles.Add(t1);
                newTriangles.Add(t2);
                newTriangles.Add(t3);
            }
        }

        // 4. 应用新的 Mesh
        originalMesh.triangles = newTriangles.ToArray();
        originalMesh.RecalculateNormals(); // 重新计算法线
        
        // 重要：更新碰撞体，这样小球才能掉下去！
        GetComponent<MeshCollider>().sharedMesh = originalMesh;

        // 5. 生成洞的模型
        foreach (Vector2Int pos in holes)
        {
            Vector3 spawnPos = new Vector3(
                pos.x * tSize, 
                -generator.floorHeight / 2f, // 保持和原生成器一致的高度逻辑
                pos.y * tSize
            );

            GameObject holeObj = Instantiate(holePrefab, spawnPos, Quaternion.identity, transform);
            
            // 确保洞的大小适配格子
            holeObj.transform.localScale = new Vector3(tSize, generator.floorHeight, tSize);
        }
        
        Debug.Log($"成功挖了 {holes.Count} 个洞！");
    }
}