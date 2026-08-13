using UnityEngine;
using MoreMountains.Tools;

/// <summary>
/// 将 20 Hz - 20 kHz 划分为 16 个固定频段，并把每段的绝对频谱响度发送给对应 Renderer。
/// kelpRenderers[0] 是最低频，kelpRenderers[15] 是最高频。
/// </summary>
public class KelpShaderBridge : MonoBehaviour
{
    private const int BandCount = 16;

    // 16 个固定频段的 17 条边界，单位 Hz。
    // 超低频 -> 低频 -> 中低频 -> 中频 -> 中高频 -> 高频。
    private static readonly float[] BandEdgesHz =
    {
        20f, 40f, 60f, 100f, 160f,
        250f, 400f, 630f, 1000f, 1600f,
        2500f, 4000f, 6300f, 8000f, 10000f,
        14000f, 20000f
    };

    [Header("核心组件")]
    public MMAudioAnalyzer analyzer;

    [Tooltip("按从低频到高频排列。元素 0 对应 20-40 Hz，元素 15 对应 14-20 kHz。")]
    public Renderer[] kelpRenderers = new Renderer[BandCount];

    [Tooltip("使用低频谱泄漏的 FFT 窗。听障信息展示建议始终开启。")]
    public bool forceBlackmanHarrisWindow = true;

    [Header("绝对响度映射 (dB)")]
    [Tooltip("低于此值的频谱视为底噪，不显示。若仍然全部在动，请提高此值，例如从 -70 调到 -60。")]
    public float noiseFloorDb = -70f;

    [Tooltip("达到此值时视觉输出为 1。若整体动作太弱，请降低此值。")]
    public float fullResponseDb = -25f;

    [Tooltip("所有频段统一的校准增益。它不会把每个频段单独归一化。")]
    public float calibrationGainDb = 0f;

    [Tooltip("每个频段的可选校准增益，默认全部为 0。只用于设备/模型校准，不建议凭视觉随意补偿高频。")]
    public float[] bandGainDb = new float[BandCount];

    [Header("视觉响应")]
    [Min(0f)] public float sensitivity = 1f;
    [Min(0.001f)] public float attackTime = 0.045f;
    [Min(0.001f)] public float releaseTime = 0.18f;
    [Range(0.2f, 3f)] public float responseExponent = 1f;
    public string shaderPropertyName = "_AudioValue";

    [Header("运行时调试 (0=最低频，15=最高频)")]
    [SerializeField] private float[] currentBandDb = new float[BandCount];
    [SerializeField] private float[] currentBandValues = new float[BandCount];

    private MaterialPropertyBlock _propertyBlock;
    private int _audioValueID;

    private void Awake()
    {
        EnsureArraySizes();
        _propertyBlock = new MaterialPropertyBlock();
        _audioValueID = Shader.PropertyToID(shaderPropertyName);

        if (analyzer != null && forceBlackmanHarrisWindow)
        {
            analyzer.Window = FFTWindow.BlackmanHarris;
        }
    }

    private void Start()
    {
        if (analyzer != null && !forceBlackmanHarrisWindow && analyzer.Window == FFTWindow.Rectangular)
        {
            Debug.LogWarning(
                "KelpShaderBridge: MMAudioAnalyzer 的 FFT Window 目前是 Rectangular，容易产生频谱泄漏。" +
                "为了让 16 个频段区分更准确，建议改为 BlackmanHarris。",
                this);
        }

        if (analyzer != null && analyzer.SpectrumSamples < 2048)
        {
            Debug.LogWarning(
                "KelpShaderBridge: SpectrumSamples 小于 2048，超低频分辨率会偏低。" +
                "建议使用 4096（性能不足时使用 2048）。",
                this);
        }
    }

    private void Update()
    {
        if (analyzer == null || kelpRenderers == null || analyzer.RawSpectrum == null || analyzer.RawSpectrum.Length == 0)
        {
            SetAllRenderersToZero();
            return;
        }

        float[] spectrum = analyzer.RawSpectrum;
        float nyquist = AudioSettings.outputSampleRate * 0.5f;
        float hzPerBin = nyquist / spectrum.Length;

        for (int band = 0; band < BandCount; band++)
        {
            int firstBin = Mathf.Clamp(Mathf.CeilToInt(BandEdgesHz[band] / hzPerBin), 1, spectrum.Length - 1);
            int lastBinExclusive = Mathf.Clamp(Mathf.CeilToInt(BandEdgesHz[band + 1] / hzPerBin), firstBin + 1, spectrum.Length);

            // 积分该 Hz 区间内的频谱功率。这里不除以 bin 数，避免宽频段中的单音被人为压低。
            float power = 0f;
            for (int bin = firstBin; bin < lastBinExclusive; bin++)
            {
                float magnitude = spectrum[bin];
                power += magnitude * magnitude;
            }

            float amplitude = Mathf.Sqrt(power);
            float db = 20f * Mathf.Log10(Mathf.Max(amplitude, 0.0000001f));
            db += calibrationGainDb + bandGainDb[band];
            currentBandDb[band] = db;

            // 统一的绝对 dB 标尺。低于 noiseFloorDb 的泄漏/底噪不会被放大成有效频段。
            float target = Mathf.InverseLerp(noiseFloorDb, fullResponseDb, db);
            target = Mathf.Pow(Mathf.Clamp01(target), responseExponent);
            target = Mathf.Clamp01(target * sensitivity);

            float timeConstant = target > currentBandValues[band] ? attackTime : releaseTime;
            float blend = 1f - Mathf.Exp(-Time.deltaTime / timeConstant);
            currentBandValues[band] = Mathf.Lerp(currentBandValues[band], target, blend);

            ApplyAudioValue(band, currentBandValues[band]);
        }

        // 超过 16 个的 Renderer 不循环复用频段，以免造成错误的频率含义。
        for (int i = BandCount; i < kelpRenderers.Length; i++)
        {
            ApplyAudioValue(i, 0f);
        }
    }

    private void ApplyAudioValue(int rendererIndex, float value)
    {
        if (kelpRenderers == null || rendererIndex < 0 || rendererIndex >= kelpRenderers.Length) return;
        Renderer targetRenderer = kelpRenderers[rendererIndex];
        if (targetRenderer == null) return;

        targetRenderer.GetPropertyBlock(_propertyBlock);
        _propertyBlock.SetFloat(_audioValueID, value);
        targetRenderer.SetPropertyBlock(_propertyBlock);
    }

    private void SetAllRenderersToZero()
    {
        if (_propertyBlock == null || kelpRenderers == null) return;
        for (int i = 0; i < kelpRenderers.Length; i++)
        {
            ApplyAudioValue(i, 0f);
        }
    }

    private void OnValidate()
    {
        EnsureArraySizes();
        if (fullResponseDb <= noiseFloorDb)
        {
            fullResponseDb = noiseFloorDb + 1f;
        }
    }

    private void EnsureArraySizes()
    {
        if (bandGainDb == null || bandGainDb.Length != BandCount)
        {
            float[] resized = new float[BandCount];
            if (bandGainDb != null)
            {
                System.Array.Copy(bandGainDb, resized, Mathf.Min(bandGainDb.Length, BandCount));
            }
            bandGainDb = resized;
        }

        if (currentBandDb == null || currentBandDb.Length != BandCount)
        {
            currentBandDb = new float[BandCount];
        }

        if (currentBandValues == null || currentBandValues.Length != BandCount)
        {
            currentBandValues = new float[BandCount];
        }
    }
}
