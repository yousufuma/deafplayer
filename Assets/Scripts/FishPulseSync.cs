using UnityEngine;

// 如果你的 Analyzer 有 namespace (比如 MoreMountains.Tools)，请在这里加上
// using MoreMountains.Tools; 

public class FishPulseSync : MonoBehaviour
{
    [Header("引用设置")]
    // 1. 在这里拖入你的 MMAudioAnalyzer 所在的物体
    // 如果它是单例 (Singleton)，你可以去掉这行，直接在 Update 里用 Instance
    [Tooltip("请将挂载了 MMAudioAnalyzer 的物体拖到这里")]
    public MonoBehaviour targetAnalyzer; 

    [Header("参数微调")]
    public float sensitivity = 5.0f; // 如果反应不够强，调大这个数
    public float baseFlowSpeed = 0.5f;

    // 内部变量
    private Renderer rend;
    private MaterialPropertyBlock propBlock;
    private int pulseAmountID;
    private int flowOffsetID;
    private float currentOffset = 0f;

    void Start()
    {
        rend = GetComponent<Renderer>();
        propBlock = new MaterialPropertyBlock();
        pulseAmountID = Shader.PropertyToID("_PulseAmount");
        flowOffsetID = Shader.PropertyToID("_FlowOffset");
        currentOffset = Random.Range(0f, 10f);
    }

    void Update()
    {
        if (rend == null) return;
        // 如果 targetAnalyzer 没拖，尝试自动找一下 (防止报错)
        if (targetAnalyzer == null) 
        {
            // 假设你的脚本叫 MMAudioAnalyzer，尝试找一下
            // targetAnalyzer = FindObjectOfType<MMAudioAnalyzer>(); 
            return;
        }

        // --- 1. 获取音乐速度 (Pitch) ---
        // 继续用 DJAudioPlayer 控制流速，因为 Analyzer 通常不管 Pitch
        float pitch = (DJAudioPlayerii.Instance != null && DJAudioPlayerii.Instance.IsProducingSound()) 
                      ? DJAudioPlayerii.Instance.GetCurrentPitch() : 0.1f;
        
        currentOffset += Time.deltaTime * baseFlowSpeed * pitch;
        if (currentOffset > 100f) currentOffset -= 100f;

        // --- 2. 获取音量/节拍数据 (关键修改点) ---
        float rawValue = 0f;

        // ================================================================
        // 【请在这里修改代码，读取你的 MMAudioAnalyzer】
        // 下面是几种常见的写法，请取消注释适合你的一种：
        // ================================================================

        // 写法 A: 如果你的脚本叫 MMAudioAnalyzer 且有一个 public float amplitude
        // var analyzer = targetAnalyzer as MMAudioAnalyzer;
        // if (analyzer != null) rawValue = analyzer.amplitude; 

        // 写法 B: 如果它是一个 Get 方法 (比如 GetBandVolume)
        // var analyzer = targetAnalyzer as MMAudioAnalyzer;
        // if (analyzer != null) rawValue = analyzer.GetAverageVolume(); 

        // 写法 C: 如果它是 MoreMountains 的 MMAudioAnalyzer
        // rawValue = MoreMountains.Tools.MMAudioAnalyzer.Instance.NormalizedBufferedAmplitude;

        // ================================================================

        // 3. 处理数据 (乘上敏感度，并限制在 0-1 之间)
        float finalPulse = Mathf.Clamp01(rawValue * sensitivity);

        // 4. 发送给 Shader
        rend.GetPropertyBlock(propBlock);
        propBlock.SetFloat(pulseAmountID, finalPulse); // 控制炸裂
        propBlock.SetFloat(flowOffsetID, currentOffset); // 控制流动
        rend.SetPropertyBlock(propBlock);
    }
}