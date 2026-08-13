using UnityEngine;
using MoreMountains.Tools;

public class AudioHorizontalMover : MonoBehaviour
{
    [Header("核心组件")]
    public MMAudioAnalyzer analyzer;
    public int bandID = 0; 

    [Header("路径形状 (莫比乌斯/数字8)")]
    public Vector3 loopScale = new Vector3(10f, 0f, 5f); 
    
    [Header("速度控制 (WS键)")]
    public float baseSpeed = 2f;        // 默认基础速度
    public float speedAdjustmentRate = 10f; // 按键时数值变化的加速度
    public float speedReturnRate = 5f;  // ★新功能：松开WS时，速度回弹的快慢
    public float maxSpeed = 20f;

    [Header("抖动控制 (AD键)")]
    public float noiseAmount = 0f;      // 默认抖动强度
    public float noiseAdjustmentRate = 5f; 
    public float noiseReturnRate = 5f;  // ★新功能：松开AD时，噪波回弹的快慢
    public float maxNoise = 5f;

    [Header("音频反应")]
    public float audioSensitivity = 5f; 

    // 内部状态
    private Vector3 _startPosition;
    private Quaternion _startRotation;
    private float _currentPhase = 0f; 

    // 记录初始默认值
    private float _defaultSpeed;
    private float _defaultNoise;

    // 调试显示
    [Header("当前状态 (只读)")]
    [SerializeField] private float _currentSpeed;
    [SerializeField] private float _currentNoise;

    void Start()
    {
        _startPosition = transform.position;
        _startRotation = transform.rotation;
        
        // 记录你最开始填写的数值
        _defaultSpeed = baseSpeed;
        _defaultNoise = noiseAmount;
    }

    void Update()
    {
        HandleInput();

        if (Input.GetKey(KeyCode.Space))
        {
            MoveAlongPath();
        }
        else
        {
            ResetObject();
        }
    }

    void HandleInput()
    {
        // --- 1. 速度控制 (WS) ---
        bool isAdjustingSpeed = false;

        if (Input.GetKey(KeyCode.W)) 
        { 
            baseSpeed += speedAdjustmentRate * Time.deltaTime; 
            isAdjustingSpeed = true;
        }
        else if (Input.GetKey(KeyCode.S)) 
        { 
            baseSpeed -= speedAdjustmentRate * Time.deltaTime; 
            isAdjustingSpeed = true;
        }

        // 限制最大最小速度
        baseSpeed = Mathf.Clamp(baseSpeed, 0.1f, maxSpeed);

        // ★关键修改：如果没有按 W 或 S，自动回弹到默认速度
        if (!isAdjustingSpeed)
        {
            // 使用 Lerp 平滑回归，Time.deltaTime * speedReturnRate 决定了回弹有多快
            baseSpeed = Mathf.Lerp(baseSpeed, _defaultSpeed, Time.deltaTime * speedReturnRate);
        }

        // --- 2. 噪波控制 (AD) ---
        bool isAdjustingNoise = false;

        if (Input.GetKey(KeyCode.D)) 
        { 
            noiseAmount += noiseAdjustmentRate * Time.deltaTime; 
            isAdjustingNoise = true;
        }
        else if (Input.GetKey(KeyCode.A)) 
        { 
            noiseAmount -= noiseAdjustmentRate * Time.deltaTime; 
            isAdjustingNoise = true;
        }

        noiseAmount = Mathf.Clamp(noiseAmount, 0f, maxNoise);

        // ★关键修改：如果没有按 A 或 D，自动回弹到默认噪波
        if (!isAdjustingNoise)
        {
            noiseAmount = Mathf.Lerp(noiseAmount, _defaultNoise, Time.deltaTime * noiseReturnRate);
        }

        // 更新面板显示
        _currentSpeed = baseSpeed;
        _currentNoise = noiseAmount;
    }

    void MoveAlongPath()
    {
        if (analyzer == null) return;

        float audioValue = 0f;
        if (analyzer.BufferedBandLevels != null && bandID < analyzer.BufferedBandLevels.Length)
        {
            audioValue = analyzer.BufferedBandLevels[bandID];
        }

        // 计算当前速度
        float moveSpeed = baseSpeed + (baseSpeed * audioValue * audioSensitivity);
        
        // 推进路径
        _currentPhase += moveSpeed * Time.deltaTime;

        // 8字形路径计算
        float x = Mathf.Sin(_currentPhase) * loopScale.x;
        float z = Mathf.Sin(_currentPhase * 2f) * loopScale.z; 
        float y = Mathf.Cos(_currentPhase) * loopScale.y;      

        Vector3 pathOffset = new Vector3(x, y, z);
        Vector3 noiseOffset = Random.insideUnitSphere * noiseAmount;

        transform.position = _startPosition + pathOffset + noiseOffset;
    }

    void ResetObject()
    {
        _currentPhase = 0f; 
        transform.position = _startPosition;
        transform.rotation = _startRotation;

        // 松开Space时，为了保险起见，强制瞬间归位
        baseSpeed = _defaultSpeed;
        noiseAmount = _defaultNoise;
    }
}