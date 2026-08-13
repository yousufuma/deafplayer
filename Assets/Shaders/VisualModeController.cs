using UnityEngine;

public class VisualModeController : MonoBehaviour
{
    [Header("绑定渲染器")]
    public Renderer targetRenderer;

    [Header("A/D 形态强度")]
    // 可以在这里直接调整 D 键的效果明不明显
    [Range(0, 1)] public float glitchIntensity = 0.1f; // A键抖动幅度
    [Range(0, 1)] public float liquidIntensity = 0.3f; // D键波浪幅度 (调大这个!)

    [Header("W/S 速度控制")]
    public float visualAcc = 2.0f;
    public float minSpeed = 0.5f;
    public float maxSpeed = 3.0f;

    [Header("切换平滑度")]
    public float switchSpeed = 10.0f;

    // 内部变量
    private Material _mat;
    private float _currentSpeed = 1.0f;
    private float _weightA = 0f;
    private float _weightD = 0f;

    void Start()
    {
        if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
        if (targetRenderer != null) _mat = targetRenderer.material;
    }

    void Update()
    {
        if (_mat == null) return;

        // --- 1. 速度控制 (W/S) ---
        // W 只管速度，不管变形
        if (Input.GetKey(KeyCode.W))
        {
            _currentSpeed += visualAcc * Time.deltaTime;
        }
        else if (Input.GetKey(KeyCode.S))
        {
            _currentSpeed -= visualAcc * Time.deltaTime;
        }
        else
        {
            // 松手回弹
            _currentSpeed = Mathf.Lerp(_currentSpeed, 1.0f, Time.deltaTime * 3f);
        }
        _currentSpeed = Mathf.Clamp(_currentSpeed, minSpeed, maxSpeed);

        // --- 2. 形态控制 (A/D) ---
        float targetA = 0f;
        float targetD = 0f;

        if (Input.GetKey(KeyCode.A))
        {
            targetA = 1.0f; // 开启 A 模式
        }
        else if (Input.GetKey(KeyCode.D))
        {
            targetD = 1.0f; // 开启 D 模式
        }

        // 平滑过渡
        _weightA = Mathf.Lerp(_weightA, targetA, Time.deltaTime * switchSpeed);
        _weightD = Mathf.Lerp(_weightD, targetD, Time.deltaTime * switchSpeed);

        // --- 3. 更新 Shader ---
        _mat.SetFloat("_Speed", _currentSpeed);
        
        // 传值时乘以强度系数，这样你只用改 Inspector 里的参数
        _mat.SetFloat("_ModeA", _weightA);
        _mat.SetFloat("_ModeD", _weightD);
        
        _mat.SetFloat("_GlitchIntensity", glitchIntensity);
        _mat.SetFloat("_LiquidIntensity", liquidIntensity);
    }
}