using UnityEngine;

public class SimpleJellyBounce : MonoBehaviour
{
    [Header("设置目标 (非常重要)")]
    [Tooltip("请拖入角色的'Hips'骨骼，或者'Model'子物体。千万不要拖角色最外层的父物体！")]
    public Transform targetVisualTransform; 

    [Header("按键设置")]
    public KeyCode expandKey = KeyCode.D; // 膨胀
    public KeyCode shrinkKey = KeyCode.A; // 紧缩

    [Header("变形程度")]
    public float maxMultiplier = 1.5f; // 按D变大多少倍
    public float minMultiplier = 0.5f; // 按A缩小多少倍
    [Header("果冻弹性 (手感调整)")]
    [Tooltip("硬度：数值越大，回弹越快")]
    public float stiffness = 120f; 
    [Tooltip("阻尼：数值越小，抖动越久")]
    public float damping = 10f;

    // 内部变量
    private Vector3 _initialScale;
    private float _currentFactor = 1.0f;
    private float _targetFactor = 1.0f;
    private float _velocity = 0f;

    void Start()
    {
        // 自动防呆：如果没拖物体，就尝试获取当前的，但会发出警告
        if (targetVisualTransform == null)
        {
            Debug.LogError("【ManualJellyScale】请在 Inspector 中手动指定 Target Visual Transform！不要用角色根物体！");
            return;
        }

        // 记住一开始原本的大小
        _initialScale = targetVisualTransform.localScale;
    }

    void Update()
    {
        if (targetVisualTransform == null) return;

        // 1. 纯按键逻辑
        if (Input.GetKey(expandKey))
        {
            _targetFactor = maxMultiplier;
        }
        else if (Input.GetKey(shrinkKey))
        {
            _targetFactor = minMultiplier;
        }
        else
        {
            _targetFactor = 1.0f; // 松手回正
        }

        // 2. 弹簧物理模拟 (Hooke's Law)
        // 只有这个数学公式在模拟果冻感，没有任何音频干扰
        float displacement = _targetFactor - _currentFactor;
        float force = displacement * stiffness;
        float drag = _velocity * damping;
        float acceleration = force - drag;

        _velocity += acceleration * Time.deltaTime;
        _currentFactor += _velocity * Time.deltaTime;

        // 3. 应用缩放
        targetVisualTransform.localScale = _initialScale * _currentFactor;
    }
}