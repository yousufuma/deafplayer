using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public struct TileType
{
    public string name;           // 名字 (方便你看)
    public GameObject prefab;     // 这种地块的预制体 (如果没脚本就是普通地块)
    public Material material;     // 这种地块的材质
    [Range(0, 100)]
    public float weight;          // 生成权重 (概率)
}

public class WeightedGroundGenerator : MonoBehaviour
{
    [Header("地图设置")]
    public int totalTiles = 100;
    public float tileSize = 1.0f;
    public string groundTag = "Ground";

    [Header("地块类型配置 (权重越高出现概率越大)")]
    public List<TileType> tileTypes; //在这里配置那4种地块

    // 内部数据
    private HashSet<Vector2Int> mapCoords;

    void Start()
    {
        GenerateMap();
    }

    public void GenerateMap()
    {
        // 清理
        foreach (Transform child in transform) Destroy(child.gameObject);

        // 1. 生成随机坐标 (随机游走算法)
        GenerateRandomShape();

        // 2. 计算总权重
        float totalWeight = 0f;
        foreach (var t in tileTypes) totalWeight += t.weight;

        // 3. 在每个坐标生成地块
        foreach (Vector2Int pos in mapCoords)
        {
            SpawnRandomTile(pos, totalWeight);
        }
    }

    void SpawnRandomTile(Vector2Int pos, float totalWeight)
    {
        // --- 核心：权重随机算法 ---
        float randomVal = Random.Range(0, totalWeight);
        TileType selectedType = tileTypes[0]; // 默认第一个

        foreach (var type in tileTypes)
        {
            if (randomVal < type.weight)
            {
                selectedType = type;
                break;
            }
            randomVal -= type.weight;
        }
        // -------------------------

        // 生成地块
        Vector3 position = new Vector3(pos.x * tileSize, 0, pos.y * tileSize);
        
        // 如果预制体为空，就创建一个默认Cube
        GameObject tileObj;
        if (selectedType.prefab != null)
        {
            tileObj = Instantiate(selectedType.prefab, transform);
        }
        else
        {
            tileObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tileObj.transform.parent = transform;
        }

        // 设置位置和属性
        tileObj.transform.localPosition = position;
        tileObj.transform.localScale = new Vector3(tileSize, 1f, tileSize); // 假设高度为1
        tileObj.tag = groundTag;
        tileObj.layer = LayerMask.NameToLayer("Default"); // 建议设为 Ground Layer

        // 设置材质
        Renderer r = tileObj.GetComponent<Renderer>();
        if (r != null && selectedType.material != null)
        {
            r.material = selectedType.material;
        }
    }

    void GenerateRandomShape()
    {
        mapCoords = new HashSet<Vector2Int>();
        Vector2Int currentPos = Vector2Int.zero;

        while (mapCoords.Count < totalTiles)
        {
            mapCoords.Add(currentPos);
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
}