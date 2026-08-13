using UnityEngine;
using MoreMountains.Tools;

public class AudioSpotlightTracker : MonoBehaviour
{
    [Header("核心组件")]
    public MMAudioAnalyzer analyzer;
    public Transform targetObj; // 那个飞行的球

    [Header("左眼光柱总成")]
    public Transform leftEyeBone;    // 左眼球骨骼(位置跟随)
    public Light leftLight;          // 真灯光 (Spotlight)
    public Renderer leftBeamMesh;    // 可见光柱模型 (Cylinder/Cone)

    [Header("右眼光柱总成")]
    public Transform rightEyeBone;   // 右眼球骨骼
    public Light rightLight;         // 真灯光
    public Renderer rightBeamMesh;   // 可见光柱模型

    [Header("音频反应设置")]
    public int bandID = 0;           // 0=低音
    public float sensitivity = 2f;   // 亮度倍增器
    public float smoothSpeed = 10f;  // 反应平滑度

    [Header("灯光动态参数")]
    public float minIntensity = 0f;  // 没声音时的亮度
    public float maxIntensity = 5f;  // 最大声音时的亮度 (根据你的场景单位调整)
    
    [Header("光柱模型透明度")]
    public float minAlpha = 0.05f;   // 没声音时稍微有一点点可见
    public float maxAlpha = 0.8f;    // 声音大时很亮

    // 内部变量
    private float _currentAudioVal;
    // 材质属性块，用来高效修改透明度
    private MaterialPropertyBlock _propBlock; 
    private int _colorID;

    void Start()
    {
        _propBlock = new MaterialPropertyBlock();
        // 针对 Particle/Additive Shader，主颜色属性通常叫 "_TintColor" 或 "_Color"
        // 如果你的材质没反应，试着改成 "_Color"
        _colorID = Shader.PropertyToID("_TintColor"); 
    }

    void Update()
    {
        // 1. 获取并平滑音频数据
        float rawValue = 0f;
        if (analyzer != null && analyzer.BufferedBandLevels != null && bandID < analyzer.BufferedBandLevels.Length)
        {
            rawValue = analyzer.BufferedBandLevels[bandID];
        }
        _currentAudioVal = Mathf.Lerp(_currentAudioVal, rawValue, Time.deltaTime * smoothSpeed);

        // 2. 更新两只眼睛
        UpdateSingleEye(leftLight, leftBeamMesh, leftEyeBone);
        UpdateSingleEye(rightLight, rightBeamMesh, rightEyeBone);
    }

    void UpdateSingleEye(Light spotLight, Renderer beamMesh, Transform bone)
    {
        if (spotLight == null || targetObj == null) return;

        // --- A. 位置与朝向同步 ---
        if (bone != null)
        {
            spotLight.transform.position = bone.position;
        }
        
        // 让聚光灯看着目标
        spotLight.transform.LookAt(targetObj);

        // --- B. 亮度控制 (真光) ---
        float intensityFactor = _currentAudioVal * sensitivity;
        float targetIntensity = Mathf.Lerp(minIntensity, maxIntensity, intensityFactor);
        spotLight.intensity = targetIntensity;

        // --- C. 透明度控制 (假光柱) ---
        if (beamMesh != null)
        {
            // 获取当前的颜色 (我们需要保留颜色，只改 Alpha)
            // 注意：Additive shader 的 Alpha 决定亮度
            float targetAlpha = Mathf.Lerp(minAlpha, maxAlpha, intensityFactor);
            
            beamMesh.GetPropertyBlock(_propBlock);
            
            // 假设光柱是白色的，或者你可以由材质决定
            Color color = Color.white; 
            // 如果你想让光柱颜色跟灯光颜色一致：
            color = spotLight.color;
            
            color.a = targetAlpha;
            _propBlock.SetColor(_colorID, color);
            
            beamMesh.SetPropertyBlock(_propBlock);
        }
    }
}