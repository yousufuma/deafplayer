using UnityEngine;

public class FishSchoolSpawner : MonoBehaviour
{
    [Header("鱼群生成设置")]
    [Tooltip("请把各种不同的鱼Prefab拖到这里")]
    public GameObject[] fishPrefabs; 

    [Tooltip("每次按下空格生成多少条")]
    public int spawnCount = 10;
    
    [Tooltip("生成的范围半径")]
    public float spawnRadius = 5f;

    [Tooltip("鱼存活的时间 (秒)")]
    public float lifeTime = 15f;

    [Header("场景依赖 (自动赋值给新鱼)")]
    public Transform orbitCenter; // 必须赋值：鱼绕圈的中心
    public Transform[] waypoints; // 必须赋值：鱼闲逛的路点

    void Update()
    {
        // 监听空格键
        if (Input.GetKeyDown(KeyCode.Space))
        {
            SpawnSchool();
        }
    }

    void SpawnSchool()
    {
        if (fishPrefabs.Length == 0) return;

        for (int i = 0; i < spawnCount; i++)
        {
            // 1. 随机挑选一种鱼的Prefab
            GameObject prefabToSpawn = fishPrefabs[Random.Range(0, fishPrefabs.Length)];

            // 2. 计算随机生成位置 (在生成器周围的一个球形范围内)
            Vector3 randomPos = transform.position + Random.insideUnitSphere * spawnRadius;
            
            // 3. 随机朝向
            Quaternion randomRot = Random.rotation;

            // 4. 生成鱼！
            GameObject newFish = Instantiate(prefabToSpawn, randomPos, randomRot);

            // 5. 【关键】自动把场景里的路点和中心传给新鱼
            // 这样你就不用手动去Prefab里一个个设置了
            MusicalFish fishScript = newFish.GetComponent<MusicalFish>();
            
            if (fishScript != null)
            {
                fishScript.orbitCenter = orbitCenter;
                fishScript.waypoints = waypoints;
            }

            // 6. 设定定时销毁 (比如15秒后消失)
            Destroy(newFish, lifeTime);
        }
    }

    // 在编辑器里画一个黄色的圈，方便看生成范围
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, spawnRadius);
    }
}