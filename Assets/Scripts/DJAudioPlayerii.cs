using UnityEngine;

// 自动添加所需的组件，防止报错
[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(AudioHighPassFilter))]
[RequireComponent(typeof(AudioLowPassFilter))]
public class DJAudioPlayerii : MonoBehaviour
{
    // --- 新增：单例模式，让鱼群能随时找到我 ---
    public static DJAudioPlayerii Instance;

    [Header("音频设置")]
    [Tooltip("在此处拖入你想播放的音频文件")]
    public AudioClip audioClip;

    [Header("按键控制 - 播放")]
    public KeyCode playKey = KeyCode.Space;
    [Tooltip("音量渐起速度 (按住时)")]
    public float fadeInSpeed = 2f;
    [Tooltip("音量快速渐弱速度 (松开时)")]
    public float fadeOutSpeed = 5f;

    [Header("按键控制 - 滤波器 (Filter)")]
    public KeyCode highPassKey = KeyCode.A; // 按下变"薄" (去除低音)
    public KeyCode lowPassKey = KeyCode.D;  // 按下变"闷" (去除高音)
    [Tooltip("滤波器变化的平滑速度")]
    public float filterLerpSpeed = 5f;

    [Header("按键控制 - 速度/音调 (Pitch)")]
    public KeyCode speedUpKey = KeyCode.W;   // 加速
    public KeyCode speedDownKey = KeyCode.S; // 减速
    [Tooltip("速度变化的平滑速度")]
    public float pitchLerpSpeed = 3f;
    
    [Header("极限数值限制")]
    [Range(10f, 22000f)] public float minHighPass = 10f;    // 高通默认值 (全通)
    [Range(10f, 22000f)] public float maxHighPass = 3000f;  // 高通最大值 (只剩高音)
    
    [Range(10f, 22000f)] public float maxLowPass = 22000f;  // 低通默认值 (全通)
    [Range(10f, 22000f)] public float minLowPass = 800f;    // 低通最小值 (只剩低音)

    [Range(0.1f, 3f)] public float maxPitch = 1.5f; // 最大速度
    [Range(0.1f, 3f)] public float minPitch = 0.5f; // 最小速度

    // 内部组件引用
    private AudioSource _audioSource;
    private AudioHighPassFilter _highPassFilter;
    private AudioLowPassFilter _lowPassFilter;

    // --- 新增：在Awake中初始化单例 ---
    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // 1. 获取并初始化 AudioSource
        _audioSource = GetComponent<AudioSource>();
        _audioSource.clip = audioClip;
        _audioSource.loop = true; 
        _audioSource.playOnAwake = false;
        _audioSource.volume = 0f;
        _audioSource.pitch = 1f;

        // 2. 获取并初始化 滤波器
        _highPassFilter = GetComponent<AudioHighPassFilter>();
        _lowPassFilter = GetComponent<AudioLowPassFilter>();

        // 初始化滤波器数值
        _highPassFilter.cutoffFrequency = minHighPass;
        _lowPassFilter.cutoffFrequency = maxLowPass;
    }

    void Update()
    {
        HandlePlayAndVolume();
        HandleFilters();
        HandlePitch();
    }

    // --- 逻辑部分 1: 播放与音量 ---
    void HandlePlayAndVolume()
    {
        if (Input.GetKey(playKey))
        {
            if (!_audioSource.isPlaying) _audioSource.Play();
            _audioSource.volume = Mathf.Lerp(_audioSource.volume, 1f, Time.deltaTime * fadeInSpeed);
        }
        else
        {
            _audioSource.volume = Mathf.Lerp(_audioSource.volume, 0f, Time.deltaTime * fadeOutSpeed);
            if (_audioSource.volume < 0.01f && _audioSource.isPlaying)
            {
                _audioSource.Pause();
            }
        }
    }

    // --- 逻辑部分 2: 滤波器 (High/Low Pass) ---
    void HandleFilters()
    {
        // A键：高通 (High Pass)
        float targetHP = Input.GetKey(highPassKey) ? maxHighPass : minHighPass;
        _highPassFilter.cutoffFrequency = Mathf.Lerp(_highPassFilter.cutoffFrequency, targetHP, Time.deltaTime * filterLerpSpeed);

        // D键：低通 (Low Pass)
        float targetLP = Input.GetKey(lowPassKey) ? minLowPass : maxLowPass;
        _lowPassFilter.cutoffFrequency = Mathf.Lerp(_lowPassFilter.cutoffFrequency, targetLP, Time.deltaTime * filterLerpSpeed);
    }

    // --- 逻辑部分 3: 播放速度 (Pitch) ---
    void HandlePitch()
    {
        float targetP = 1f; 

        if (Input.GetKey(speedUpKey)) targetP = maxPitch;
        else if (Input.GetKey(speedDownKey)) targetP = minPitch;

        _audioSource.pitch = Mathf.Lerp(_audioSource.pitch, targetP, Time.deltaTime * pitchLerpSpeed);
    }

    // =========================================================
    //               以下是新增的供外部调用的接口
    // =========================================================

    /// <summary>
    /// 获取当前是否“有声音”（正在播放且音量不为0）
    /// </summary>
    public bool IsProducingSound()
    {
        return _audioSource != null && _audioSource.isPlaying && _audioSource.volume > 0.05f;
    }

    /// <summary>
    /// 获取当前的播放速度 (Pitch)
    /// </summary>
    public float GetCurrentPitch()
    {
        return _audioSource != null ? _audioSource.pitch : 1f;
    }

    /// <summary>
    /// 获取 Filter 的影响因子 (-1 到 1)
    /// 返回负数表示变薄(半径收缩)，返回正数表示变闷(半径扩张)，0表示正常
    /// </summary>
    public float GetFilterInfluence()
    {
        if (_highPassFilter == null || _lowPassFilter == null) return 0f;

        float influence = 0f;

        // 检测高通 (A键效果): 如果Cutoff明显高于最小值，说明声音变薄了
        // 比如正常是10，现在变成了1000，那就返回 -1.0
        if (_highPassFilter.cutoffFrequency > minHighPass + 200f)
        {
            // 计算一个 0到1 的强度
            float t = Mathf.InverseLerp(minHighPass, maxHighPass, _highPassFilter.cutoffFrequency);
            influence -= t; // 负值
        }

        // 检测低通 (D键效果): 如果Cutoff明显低于最大值，说明声音变闷了
        // 比如正常是22000，现在变成了1000，那就返回 +1.0
        if (_lowPassFilter.cutoffFrequency < maxLowPass - 200f)
        {
            // 注意：低通是数值越小效果越强，所以 InverseLerp 参数要反过来或者手动计算
            float t = Mathf.InverseLerp(maxLowPass, minLowPass, _lowPassFilter.cutoffFrequency);
            influence += t; // 正值
        }

        // 限制在 -1 到 1 之间
        return Mathf.Clamp(influence, -1f, 1f);
    }
}