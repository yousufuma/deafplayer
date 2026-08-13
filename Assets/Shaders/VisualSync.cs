using UnityEngine;

public class VisualSync : MonoBehaviour
{
    [Header("目标")]
    [Tooltip("将角色的 MeshRenderer 拖到这里")]
    public Renderer targetRenderer;

    [Header("按键定义")]
    public KeyCode keySpiky = KeyCode.A; // 横向震动
    public KeyCode keyRound = KeyCode.S; // 纵向震动 (兼减速)
    public KeyCode keyFast  = KeyCode.W; // 加速

    [Header("视觉参数模拟")]
    // 这些值仅仅用于 Shader 显示，不影响真实声音
    public float visualAcc = 2.0f; // 视觉变化的灵敏度
    public float minVisualSpeed = 0.2f;
    public float maxVisualSpeed = 3.0f;

    // 内部变量
    private Material _mat;
    private float _currentVisualSpeed = 1.0f;
    private float _currentVibrateState = 0.0f; // 0=无, 1=A, -1=S

    void Start()
    {
        if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
        if (targetRenderer != null) _mat = targetRenderer.material;
    }

    void Update()
    {
        if (_mat == null) return;

        // --- 1. 处理速度输入 (W / S) ---
        // 这里我们模拟一个“视觉速度值”，用来驱动 Shader 的颜色和快慢
        if (Input.GetKey(keyFast)) // 按 W
        {
            _currentVisualSpeed += visualAcc * Time.deltaTime;
        }
        else if (Input.GetKey(keyRound)) // 按 S (既是变慢，也是纵向震动)
        {
            _currentVisualSpeed -= visualAcc * Time.deltaTime;
        }
        else
        {
            // (可选) 如果不按键，是否要自动回弹到 1.0？
            // 如果您的音频脚本是松手回弹的，这里最好也回弹
             _currentVisualSpeed = Mathf.Lerp(_currentVisualSpeed, 1.0f, Time.deltaTime * 2f);
        }

        // 限制视觉速度范围
        _currentVisualSpeed = Mathf.Clamp(_currentVisualSpeed, minVisualSpeed, maxVisualSpeed);


        // --- 2. 处理震动方向输入 (A / S) ---
        float targetState = 0.0f;

        if (Input.GetKey(keySpiky)) // 按 A -> 状态 1 (横向)
        {
            targetState = 1.0f;
        }
        else if (Input.GetKey(keyRound)) // 按 S -> 状态 -1 (纵向)
        {
            targetState = -1.0f;
        }

        // 平滑过渡震动状态
        _currentVibrateState = Mathf.Lerp(_currentVibrateState, targetState, Time.deltaTime * 10f);


        // --- 3. 更新 Shader ---
        _mat.SetFloat("_VisualSpeed", _currentVisualSpeed);
        _mat.SetFloat("_VibrateState", _currentVibrateState);
    }
}