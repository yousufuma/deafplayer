using UnityEngine;

// 自动添加所需的组件，防止报错
[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(AudioHighPassFilter))]
[RequireComponent(typeof(AudioLowPassFilter))]
public class DJAudioPlayer : MonoBehaviour
{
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

    // 运行时状态变量
    private float _targetVolume = 0f;
    private float _targetHighPass;
    private float _targetLowPass;
    private float _targetPitch = 1f;

    void Start()
    {
        // 1. 获取并初始化 AudioSource
        _audioSource = GetComponent<AudioSource>();
        _audioSource.clip = audioClip;
        _audioSource.loop = true; // 通常这种交互需要循环，你可以根据需求关掉
        _audioSource.playOnAwake = false;
        _audioSource.volume = 0f;
        _audioSource.pitch = 1f;

        // 2. 获取并初始化 滤波器
        _highPassFilter = GetComponent<AudioHighPassFilter>();
        _lowPassFilter = GetComponent<AudioLowPassFilter>();

        // 初始化滤波器数值 (让声音默认是正常的)
        _targetHighPass = minHighPass;
        _highPassFilter.cutoffFrequency = minHighPass;

        _targetLowPass = maxLowPass;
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
            // 如果没在播放，就开始播放
            if (!_audioSource.isPlaying) _audioSource.Play();

            // 目标音量设为 1，使用 fadeInSpeed 渐变
            _audioSource.volume = Mathf.Lerp(_audioSource.volume, 1f, Time.deltaTime * fadeInSpeed);
        }
        else
        {
            // 目标音量设为 0，使用 fadeOutSpeed (更快) 渐变
            _audioSource.volume = Mathf.Lerp(_audioSource.volume, 0f, Time.deltaTime * fadeOutSpeed);

            // 如果音量几乎为0，暂停播放以节省性能并重置播放头(可选)
            // 如果你想松手后继续默默播放，注释掉下面这行 Pause 即可
            if (_audioSource.volume < 0.01f && _audioSource.isPlaying)
            {
                _audioSource.Pause();
            }
        }
    }

    // --- 逻辑部分 2: 滤波器 (High/Low Pass) ---
    void HandleFilters()
    {
        // 高通 (High Pass): 去除低频，声音变细变尖
        // 按下时目标是 maxHighPass，否则回到 minHighPass
        float targetHP = Input.GetKey(highPassKey) ? maxHighPass : minHighPass;
        _highPassFilter.cutoffFrequency = Mathf.Lerp(_highPassFilter.cutoffFrequency, targetHP, Time.deltaTime * filterLerpSpeed);

        // 低通 (Low Pass): 去除高频，声音变闷
        // 注意：低通的数值越小，声音越闷。
        // 按下时目标是 minLowPass (闷)，否则回到 maxLowPass (清晰)
        float targetLP = Input.GetKey(lowPassKey) ? minLowPass : maxLowPass;
        _lowPassFilter.cutoffFrequency = Mathf.Lerp(_lowPassFilter.cutoffFrequency, targetLP, Time.deltaTime * filterLerpSpeed);
    }

    // --- 逻辑部分 3: 播放速度 (Pitch) ---
    void HandlePitch()
    {
        float targetP = 1f; // 默认为正常速度

        if (Input.GetKey(speedUpKey))
        {
            targetP = maxPitch;
        }
        else if (Input.GetKey(speedDownKey))
        {
            targetP = minPitch;
        }

        // 平滑改变 Pitch
        _audioSource.pitch = Mathf.Lerp(_audioSource.pitch, targetP, Time.deltaTime * pitchLerpSpeed);
    }
}