using UnityEngine;
using System.Collections;

public class MusicalFish : MonoBehaviour
{
    [Header("组件设置")]
    public Animator animator;
    public Transform orbitCenter;

    [Header("基础游动 (Wander)")]
    public Transform[] waypoints;
    public float wanderSpeed = 2f;

    [Header("音乐轨道 - 基础参数")]
    public float baseOrbitRadius = 6f;   // 基础半径
    public float baseOrbitSpeed = 30f;   // 基础旋转速度
    public float heightAmplitude = 2f;   // 上下起伏的高度

    [Header("音乐轨道 - 动态参数")]
    [Tooltip("每条鱼的垂直分层间距，防止穿模")]
    public float layerSeparation = 1.5f; 
    [Tooltip("柏林噪声强度，让游动更像生物")]
    public float noiseAmount = 0.5f;

    // --- 内部变量 ---
    private float currentAngle;
    private float angleOffset;
    private float uniqueHeightOffset; // 每条鱼独特的垂直高度
    private float uniqueRadiusOffset; // 每条鱼独特的半径微调
    private float noiseSeed;          // 噪声种子
    
    // 【修复：之前漏掉了这个变量的定义】
    private int currentWaypointIndex; 
    
    // 状态标记
    private bool isOrbiting = false;
    private int hashSpeed, hashIsMusic, hashIdleState;

    void Awake()
    {
        animator = GetComponent<Animator>();
        // 初始化 Hash ID
        hashSpeed = Animator.StringToHash("SpeedMultiplier");
        hashIsMusic = Animator.StringToHash("IsMusicMode");
        hashIdleState = Animator.StringToHash("IdleState");
    }

    void OnEnable()
    {
        // 1. 初始化随机参数 (解决穿模和单一的关键)
        // 给每条鱼一个随机的起始角度
        angleOffset = Random.Range(0f, 360f);
        currentAngle = angleOffset;

        // 给每条鱼一个独特的“层级高度”，比如 -2 到 2 之间
        uniqueHeightOffset = Random.Range(-layerSeparation, layerSeparation);

        // 给每条鱼一个独特的半径偏移
        uniqueRadiusOffset = Random.Range(-1f, 1f);

        // 随机噪声种子
        noiseSeed = Random.Range(0f, 100f);

        // 随机选择初始路点
        if (waypoints != null && waypoints.Length > 0)
            currentWaypointIndex = Random.Range(0, waypoints.Length);

        StartCoroutine(IdleStateRoutine());
        isOrbiting = false;
    }

    void OnDisable()
    {
        StopAllCoroutines();
    }

    void Update()
    {
        if (DJAudioPlayerii.Instance == null) return;

        bool hasMusic = DJAudioPlayerii.Instance.IsProducingSound();
        float pitch = DJAudioPlayerii.Instance.GetCurrentPitch();
        float filterVal = DJAudioPlayerii.Instance.GetFilterInfluence(); // -1(薄) 到 1(闷)
        // 更新动画
        animator.SetBool(hashIsMusic, hasMusic);
        // 如果声音变尖(Filter<0)，动画速度也可以稍微加快一点
        float animSpeed = hasMusic ? pitch * (1 + (filterVal < 0 ? -filterVal * 0.5f : 0)) : 1f;
        animator.SetFloat(hashSpeed, animSpeed);

        if (hasMusic)
        {
            PerformAdvancedOrbit(pitch, filterVal);
            isOrbiting = true;
        }
        else
        {
            if (isOrbiting) isOrbiting = false;
            PerformWander();
        }
    }

    // ================= 核心升级逻辑 =================

    void PerformAdvancedOrbit(float pitch, float filterVal)
    {
        if (orbitCenter == null) return;

        // 1. 角度计算
        currentAngle += Time.deltaTime * baseOrbitSpeed * pitch;

        // 2. 动态半径计算 (响应 AD 键)
        float currentRadius = baseOrbitRadius + uniqueRadiusOffset;
        if (filterVal > 0) currentRadius += filterVal * 4f; // 变闷时扩得很大
        else currentRadius += filterVal * 2f; // 变薄时缩紧

        // 3. 动态高度计算 (解决单一轨迹)
        // D键 (filterVal > 0) 会让起伏变得非常剧烈
        float waveSpeed = Time.time * 2f;
        float verticalWave = Mathf.Sin(waveSpeed + uniqueHeightOffset) * (heightAmplitude + (filterVal * 3f));
        float currentY = uniqueHeightOffset + verticalWave;

        // 4. 柏林噪声 (增加生物感)
        float jitterStrength = noiseAmount;
        if (filterVal < 0) jitterStrength += Mathf.Abs(filterVal) * 1.5f; // 声音越尖，抖动越厉害

        float noiseX = (Mathf.PerlinNoise(Time.time + noiseSeed, 0) - 0.5f) * jitterStrength;
        float noiseZ = (Mathf.PerlinNoise(0, Time.time + noiseSeed) - 0.5f) * jitterStrength;

        // 5. 最终坐标合成
        float rad = currentAngle * Mathf.Deg2Rad;
        
        Vector3 finalPos = orbitCenter.position;
        finalPos.x += Mathf.Cos(rad) * currentRadius + noiseX;
        finalPos.y += currentY; 
        finalPos.z += Mathf.Sin(rad) * currentRadius + noiseZ;

        // 6. 移动
        transform.position = Vector3.Lerp(transform.position, finalPos, Time.deltaTime * 8f);

        // 7. 朝向 (平滑)
        float nextRad = (currentAngle + 10f) * Mathf.Deg2Rad;
        Vector3 lookTarget = orbitCenter.position;
        lookTarget.x += Mathf.Cos(nextRad) * currentRadius;
        lookTarget.y += currentY + (Mathf.Cos(waveSpeed) * 0.5f);
        lookTarget.z += Mathf.Sin(nextRad) * currentRadius;
        
        transform.LookAt(lookTarget);
    }

    void PerformWander()
    {
        if (waypoints == null || waypoints.Length == 0) return;
        
        Transform target = waypoints[currentWaypointIndex];
        
        transform.position = Vector3.MoveTowards(transform.position, target.position, wanderSpeed * Time.deltaTime);
        transform.LookAt(target);
        
        if (Vector3.Distance(transform.position, target.position) < 0.5f)
        {
            // 这里现在不会报错了，因为上面定义了 currentWaypointIndex
            currentWaypointIndex = Random.Range(0, waypoints.Length);
        }
    }

    IEnumerator IdleStateRoutine()
    {
        while (true) {
            // 只有在没音乐时才切换
            if (DJAudioPlayerii.Instance != null && !DJAudioPlayerii.Instance.IsProducingSound()) {
                animator.SetFloat(hashIdleState, Random.value > 0.5f ? 1f : 0f);
            }
            yield return new WaitForSeconds(Random.Range(2f, 5f));
        }
    }
}