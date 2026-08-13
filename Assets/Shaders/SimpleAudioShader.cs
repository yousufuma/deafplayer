using UnityEngine;

public class SimpleAudioVisualizer : MonoBehaviour
{
    [Header("Setup")]
    public AudioSource audioSource;
    public Renderer targetRenderer;

    [Header("Volume Settings")]
    [Tooltip("音量倍增器：控制 Noise 的出现阈值")]
    public float volumeMultiplier = 50.0f;
    [Tooltip("静音阈值")]
    public float noiseThreshold = 0.05f;

    [Header("Frequency Settings (Color)")]
    [Tooltip("频率灵敏度：值越大，颜色变化越剧烈")]
    public float freqSensitivity = 3.0f; 
    [Tooltip("色彩偏移：调整基础颜色")]
    public float hueOffset = 0.0f;

    private float[] _spectrumData = new float[512];
    private float _currentAmplitude = 0f;
    private float _currentFreqColor = 0f;
    private Material _mat;

    void Start()
    {
        if (targetRenderer != null) _mat = targetRenderer.material;
        if (audioSource == null) audioSource = FindObjectOfType<AudioSource>();
    }

    void Update()
    {
        if (audioSource == null || _mat == null) return;

        // 1. 获取频谱
        audioSource.GetSpectrumData(_spectrumData, 0, FFTWindow.Blackman);

        // 2. 计算总音量 & 频谱质心 (Spectral Centroid)
        float totalAmp = 0f;
        float weightedFreqSum = 0f;

        for (int i = 0; i < _spectrumData.Length; i++)
        {
            float val = _spectrumData[i];
            totalAmp += val;
            // 核心算法：频率 * 振幅 = 加权值
            weightedFreqSum += i * val; 
        }

        // --- 处理音量 (Amplitude) ---
        float rawAmplitude = totalAmp * volumeMultiplier;
        if (rawAmplitude < noiseThreshold) rawAmplitude = 0f;
        
        // 平滑音量
        _currentAmplitude = Mathf.Lerp(_currentAmplitude, Mathf.Clamp01(rawAmplitude), Time.deltaTime * 15f);

        // --- 处理频率 (Frequency) ---
        float rawFreq = 0f;
        if (totalAmp > 0.0001f) // 防止除以0
        {
            // 计算重心：加权总和 / 总音量 = 平均频率位置 (Index)
            float centroidIndex = weightedFreqSum / totalAmp;
            
            // 归一化：除以采样长度的一半（因为高频通常没声音，除以一半能拉伸范围）
            rawFreq = centroidIndex / (_spectrumData.Length * 0.3f); 
        }

        // 增强：使用 Pow 让低频区间的变化更明显，并乘以灵敏度
        rawFreq = Mathf.Pow(rawFreq, 0.5f) * freqSensitivity;
        
        // 加上偏移并取小数部分 (保持在 0-1 循环)
        float finalFreq = Mathf.Repeat(rawFreq + hueOffset, 1.0f);

        // 平滑颜色变化 (比音量慢一点，看起来更舒服)
        _currentFreqColor = Mathf.Lerp(_currentFreqColor, finalFreq, Time.deltaTime * 8f);

        // 3. 传给 Shader
        _mat.SetFloat("_Amplitude", _currentAmplitude);
        _mat.SetFloat("_Frequency", _currentFreqColor);
    }
}