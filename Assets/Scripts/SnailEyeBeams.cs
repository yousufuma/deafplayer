using UnityEngine;
using MoreMountains.Tools;

public class SnailEyeBeams : MonoBehaviour
{
    [Header("核心组件")]
    public MMAudioAnalyzer analyzer;
    public Transform targetObj; // 那个飞行的球

    [Header("左眼设置")]
    public Transform leftEyeBone;   // 左眼骨骼的位置 (起点)
    public LineRenderer leftBeam;   // 左眼的光柱

    [Header("右眼设置")]
    public Transform rightEyeBone;  // 右眼骨骼的位置 (起点)
    public LineRenderer rightBeam;  // 右眼的光柱

    [Header("音频反应设置")]
    public int bandID = 0;          // 监听频段
    public float sensitivity = 2f;  // 音频敏感度
    [ColorUsage(true, true)]        // 允许 HDR 颜色 (非常亮的光)
    public Color beamColor = Color.green; 
    
    [Header("光柱动态参数")]
    public float minWidth = 0.05f;  // 没声音时的粗细
    public float maxWidth = 0.3f;   // 最大音量时的粗细
    public float minAlpha = 0.1f;   // 没声音时的透明度 (隐约可见)
    public float maxAlpha = 1.0f;   // 最大音量时的透明度
    public float textureScrollSpeed = 5f; // 光柱纹理流动速度 (看起来像能量传输)

    // 内部变量
    private float _currentAudioVal;

    void Update()
    {
        // 1. 获取音频数据并平滑
        float rawValue = 0f;
        if (analyzer != null && analyzer.BufferedBandLevels != null && bandID < analyzer.BufferedBandLevels.Length)
        {
            rawValue = analyzer.BufferedBandLevels[bandID];
        }
        
        // 使用 Lerp 让光柱变化不那么闪烁，稍微柔和一点
        _currentAudioVal = Mathf.Lerp(_currentAudioVal, rawValue, Time.deltaTime * 15f);

        // 2. 更新两束光柱
        UpdateSingleBeam(leftBeam, leftEyeBone);
        UpdateSingleBeam(rightBeam, rightEyeBone);
    }

    void UpdateSingleBeam(LineRenderer beam, Transform startPoint)
    {
        if (beam == null || startPoint == null || targetObj == null) return;

        // --- A. 位置同步 ---
        // 起点：眼球的位置
        beam.SetPosition(0, startPoint.position);
        // 终点：目标的位置
        beam.SetPosition(1, targetObj.position);

        // --- B. 宽度随音频变化 ---
        // 强度 = 音频值 * 敏感度
        float intensity = Mathf.Clamp01(_currentAudioVal * sensitivity);
        float targetWidth = Mathf.Lerp(minWidth, maxWidth, intensity);
        
        beam.startWidth = targetWidth;
        beam.endWidth = targetWidth; // 或者设为 targetWidth * 2 做成扩散效果

        // --- C. 颜色/透明度随音频变化 ---
        float targetAlpha = Mathf.Lerp(minAlpha, maxAlpha, intensity);
        
        // 创建一个新的颜色，保留原有的色相，只改 Alpha
        Color finalColor = beamColor;
        finalColor.a = targetAlpha;

        // 设置给 LineRenderer
        beam.startColor = finalColor;
        beam.endColor = finalColor;

        // --- D. 纹理流动 (可选，增加 PS2 科技感) ---
        // 让材质的 MainTextureOffset 动起来
        beam.material.mainTextureOffset = new Vector2(-Time.time * textureScrollSpeed, 0);
    }
}