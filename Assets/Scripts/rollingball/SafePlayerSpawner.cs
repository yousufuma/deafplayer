using UnityEngine;
using System.Collections;

public class SafePlayerSpawner : MonoBehaviour
{
    [Header("核心设置")]
    public GameObject playerPrefab;   // 玩家预制体 (必须拖入)
    public Transform groundTarget;    // 你的生成地面 (MyGround)
    
    [Header("出生参数")]
    public float dropHeight = 15.0f;  // 从多高的地方掉下来
    public float searchStep = 1.0f;   // 如果中心是空的，每次向外搜索的步长
    public int maxSearchRadius = 50;  // 最大搜索尝试次数

    void Start()
    {
        // 同样需要等待地面和碰撞体生成完毕
        StartCoroutine(SpawnSequence());
    }

    IEnumerator SpawnSequence()
    {
        // 等待地面生成 (比迷宫稍微晚一点点，确保万无一失)
        yield return new WaitForSeconds(0.5f);
        yield return new WaitForFixedUpdate();

        if (playerPrefab == null || groundTarget == null)
        {
            Debug.LogError("【错误】PlayerSpawner 缺少 PlayerPrefab 或 GroundTarget！");
            yield break;
        }

        SpawnPlayer();
    }

    void SpawnPlayer()
    {
        Vector3 safeSpot = FindSafeCenter();

        // 抬高 Y 轴，实现空降
        Vector3 spawnPos = safeSpot + Vector3.up * dropHeight;

        // 生成玩家
        GameObject player = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
        
        Debug.Log($"玩家已生成于: {spawnPos} (正下方是实地)");
    }

    // 核心算法：寻找安全的中心点
    Vector3 FindSafeCenter()
    {
        Renderer r = groundTarget.GetComponent<Renderer>();
        if (r == null) return new Vector3(0, 0, 0);

        // 1. 获取视觉上的绝对中心 (包围盒中心)
        Vector3 center = r.bounds.center;
        
        // 我们把中心的高度(Y)强制设为射线发射点的高度
        center.y = dropHeight + 5f; 

        // 2. 先检查正中心是不是地面
        if (IsGroundBelow(center, out Vector3 hitPoint))
        {
            return hitPoint;
        }

        // 3. 如果正中心是虚空 (比如地图生成了个甜甜圈)，开始螺旋搜索
        // 我们以中心为原点，向外画圈寻找最近的陆地
        Debug.Log("地图中心是虚空，正在搜索最近的安全着陆点...");

        for (int i = 1; i < maxSearchRadius; i++)
        {
            // 在当前半径圆周上取 8 * i 个点进行检测
            int checkPoints = 8 * i; 
            float angleStep = 360f / checkPoints;
            float currentRadius = i * searchStep;

            for (int j = 0; j < checkPoints; j++)
            {
                float angle = j * angleStep * Mathf.Deg2Rad;
                
                // 计算圆周上的点
                float x = Mathf.Cos(angle) * currentRadius;
                float z = Mathf.Sin(angle) * currentRadius;
                
                Vector3 searchPos = center + new Vector3(x, 0, z);

                if (IsGroundBelow(searchPos, out hitPoint))
                {
                    // 找到了！画一条线方便调试看
                    Debug.DrawLine(searchPos, hitPoint, Color.blue, 10f);
                    return hitPoint;
                }
            }
        }

        // 如果实在找不到（极不可能），就返回原点
        Debug.LogWarning("未找到安全点，强制生成在 (0,0,0)");
        return new Vector3(0, 0, 0);
    }

    // 辅助函数：检测脚下有没有地
    bool IsGroundBelow(Vector3 origin, out Vector3 hitPoint)
    {
        RaycastHit hit;
        // 向下发射长射线
        if (Physics.Raycast(origin, Vector3.down, out hit, 100f))
        {
            // 确保打到的是我们要的地面，或者是标有 Ground 的东西
            if (hit.collider.gameObject == groundTarget.gameObject || hit.collider.CompareTag("Ground"))
            {
                hitPoint = hit.point;
                return true;
            }
        }
        hitPoint = Vector3.zero;
        return false;
    }
}