using UnityEngine;

public class BalloonBody : MonoBehaviour
{
    [Header("绑定目标")]
    [Tooltip("请拖入角色的 Spine (脊椎) 或 Hips (盆骨) 骨骼，效果最好")]
    public Transform targetBone;

    [Header("控制键")]
    public KeyCode expandKey = KeyCode.A;
    public KeyCode shrinkKey = KeyCode.S;

    [Header("气球形态 (关键设置)")]
    // 膨胀时：横向(XZ)变很宽，纵向(Y)变大得少一点 -> 显得很鼓
    [Tooltip("按A膨胀时的目标形状 (X, Y, Z)")]
    public Vector3 inflatedScale = new Vector3(1.8f, 1.2f, 1.8f);
    
    // 坍塌时：横向(XZ)变得极细，纵向(Y)稍微拉长或不变 -> 显得被抽干了
    [Tooltip("按S坍塌时的目标形状 (X, Y, Z)")]
    public Vector3 deflatedScale = new Vector3(0.4f, 0.9f, 0.4f);

    [Header("物理手感")]
    [Tooltip("回弹硬度：值越小越软")]
    public float stiffness = 100f;
    [Tooltip("阻尼：值越小抖动越久")]
    public float damping = 8f;

    [Header("充气张力 (细节)")]
    [Tooltip("当膨胀到最大时，是否模拟气压不稳的抖动？")]
    public bool enablePressureJitter = true;
    [Tooltip("抖动幅度")]
    public float jitterAmount = 0.05f;

    // 内部变量
    private Vector3 _initialScale;
    private Vector3 _currentScale;
    private Vector3 _targetScale;
    private Vector3 _velocity; // 现在的速度也是 Vector3，因为三个轴要独立计算

    void Start()
    {
        if (targetBone == null) targetBone = transform;
        _initialScale = targetBone.localScale;
        _currentScale = _initialScale;
        _targetScale = _initialScale;
    }

    void Update()
    {
        if (targetBone == null) return;

        // 1. 设定目标形态 (非等比缩放)
        if (Input.GetKey(expandKey))
        {
            // 目标 = 初始大小 * 膨胀倍率
            _targetScale = Vector3.Scale(_initialScale, inflatedScale);

            // 模拟充气过满时的颤抖 (高频噪音)
            if (enablePressureJitter)
            {
                float jitter = Mathf.Sin(Time.time * 50f) * jitterAmount;
                _targetScale += new Vector3(jitter, jitter, jitter);
            }
        }
        else if (Input.GetKey(shrinkKey))
        {
            // 目标 = 初始大小 * 坍塌倍率
            _targetScale = Vector3.Scale(_initialScale, deflatedScale);
        }
        else
        {
            // 松手恢复原状
            _targetScale = _initialScale;
        }

        // 2. 三轴独立的弹簧物理 (XYZ 分别计算，互不干扰)
        // 这样可以让它在恢复时，横向和纵向的抖动不同步，看起来更像软肉
        UpdateSpringPhysics();

        // 3. 应用缩放
        targetBone.localScale = _currentScale;
    }

    void UpdateSpringPhysics()
    {
        // 虎克定律 F = -kx
        Vector3 displacement = _targetScale - _currentScale;
        Vector3 force = displacement * stiffness;
        Vector3 drag = _velocity * damping;
        Vector3 acceleration = force - drag;

        _velocity += acceleration * Time.deltaTime;
        _currentScale += _velocity * Time.deltaTime;
    }
}