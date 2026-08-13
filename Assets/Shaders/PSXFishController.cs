using UnityEngine;

public class PSXFishController : MonoBehaviour
{
    [Header("PSX 效果设置")]
    [Tooltip("平静时的亮度")]
    public float minBrightness = 1.0f;
    [Tooltip("播放音乐时的最大亮度")]
    public float maxBrightness = 2.5f;
    
    [Header("色相控制 (Hue)")]
    [Tooltip("基础色相变化速度")]
    public float baseHueSpeed = 0.5f;

    // 内部变量
    private Renderer rend;
    private MaterialPropertyBlock propBlock;
    
    // Shader 属性 ID
    private int emissionID;
    private int hueShiftID;
    private int saturationID;

    // 运行时状态
    private float currentHue = 0f;
    private float currentBrightness;

    void Start()
    {
        rend = GetComponent<Renderer>();
        propBlock = new MaterialPropertyBlock();
        
        // 获取 Shader 里的变量 ID
        emissionID = Shader.PropertyToID("_Emission");
        hueShiftID = Shader.PropertyToID("_HueShift");
        saturationID = Shader.PropertyToID("_Saturation");

        // 默认亮度
        currentBrightness = minBrightness;
    }

    void Update()
    {
        if (rend == null || DJAudioPlayerii.Instance == null) return;

        bool isPlaying = DJAudioPlayerii.Instance.IsProducingSound();
        float pitch = DJAudioPlayerii.Instance.GetCurrentPitch(); // 获取 W/S 控制的速度 (0.5 - 1.5)

        // ------------------
        // 1. 亮度控制 (按空格变亮)
        // ------------------
        float targetBrightness = isPlaying ? maxBrightness : minBrightness;
        // 平滑过渡亮度
        currentBrightness = Mathf.Lerp(currentBrightness, targetBrightness, Time.deltaTime * 5f);


        // ------------------
        // 2. 色相控制 (W/S 控制速度)
        // ------------------
        if (isPlaying)
        {
            // 色相变化速度 = 基础速度 * 音乐Pitch (W/S键)
            // Pitch 越大 (W键)，颜色变得越快
            float hueStep = Time.deltaTime * baseHueSpeed * pitch;
            currentHue += hueStep;
            
            // 保证 hue 在 0-1 之间循环
            if (currentHue > 1.0f) currentHue -= 1.0f;
        }
        else
        {
            // 如果暂停了，可以选择让颜色慢慢停下来，或者重置
            // 这里我们保持当前颜色不变
        }

        // ------------------
        // 3. 应用到 Shader
        // ------------------
        rend.GetPropertyBlock(propBlock);

        propBlock.SetFloat(emissionID, currentBrightness);
        propBlock.SetFloat(hueShiftID, currentHue);
        
        // 音乐播放时，饱和度也稍微提高一点，让颜色更“艳”
        propBlock.SetFloat(saturationID, isPlaying ? 1.5f : 1.0f);

        rend.SetPropertyBlock(propBlock);
    }
}