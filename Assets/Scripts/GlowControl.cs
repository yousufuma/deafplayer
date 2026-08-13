using UnityEngine;

public class GlowControl : MonoBehaviour
{
    [Header("设置")]
    [Tooltip("指定触发的按键")]
    public KeyCode triggerKey = KeyCode.Space;

    [Header("颜色与强度")]
    [Tooltip("发光的基础颜色")]
    [ColorUsage(true, true)] // 允许在检视面板中选择HDR高亮颜色
    public Color glowColor = Color.cyan;

    [Tooltip("最大发光强度倍数 (建议 2-10 之间)")]
    public float maxIntensity = 5f;

    [Header("变化速度")]
    [Tooltip("变亮的速度 (数值越小越慢)")]
    public float chargeSpeed = 2f; 

    [Tooltip("熄灭的速度 (数值越大越快)")]
    public float dischargeSpeed = 10f; 

    private Material _targetMaterial;
    private float _currentIntensity = 0f;
    private Color _originalEmissionColor;

    void Start()
    {
        // 获取Renderer组件并拿到材质实例
        // 注意：这会创建一个材质副本，确保不会影响到其他使用同一种材质的物体
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            _targetMaterial = renderer.material;
            
            // 确保材质开启了 Emission 关键字 (部分Shader需要显式开启)
            _targetMaterial.EnableKeyword("_EMISSION");
            
            // 记录初始状态（假设一开始是不发光的）
            _originalEmissionColor = _targetMaterial.GetColor("_EmissionColor");
        }
        else
        {
            Debug.LogError("物体上没有找到 Renderer 组件！");
        }
    }

    void Update()
    {
        if (_targetMaterial == null) return;

        // 1. 确定目标强度
        // 按下时目标是 maxIntensity，松开时目标是 0
        float targetIntensity = Input.GetKey(triggerKey) ? maxIntensity : 0f;

        // 2. 确定变化速度
        // 按下时用 chargeSpeed (慢)，松开时用 dischargeSpeed (快)
        float speed = Input.GetKey(triggerKey) ? chargeSpeed : dischargeSpeed;

        // 3. 计算当前强度 (使用 Lerp 插值实现平滑过渡)
        _currentIntensity = Mathf.Lerp(_currentIntensity, targetIntensity, Time.deltaTime * speed);

        // 4. 应用颜色
        // HDR颜色的原理就是：颜色 * 强度倍数
        // 只有当强度足够大，且场景中有 Bloom 效果时，才会产生光晕
        Color finalColor = glowColor * _currentIntensity;
        _targetMaterial.SetColor("_EmissionColor", finalColor);
    }

    // 脚本销毁时清理材质实例，避免内存泄漏警告
    void OnDestroy()
    {
        if (_targetMaterial != null)
        {
            Destroy(_targetMaterial);
        }
    }
}