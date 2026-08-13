using UnityEngine;

public class AnimSpeedControl : MonoBehaviour
{
    [Header("核心设置")]
    public Animator animator;
    [Tooltip("Animator中对应的Float参数名称")]
    public string speedParamName = "ActionSpeed"; 

    [Header("按键设置")]
    public KeyCode speedUpKey = KeyCode.W;   // 加速键
    public KeyCode slowDownKey = KeyCode.S;  // 减速键

    [Header("数值限制")]
    public float defaultSpeed = 1.0f; // 默认正常速度
    public float maxSpeed = 3.0f;     // 最大倍速
    public float minSpeed = 0.1f;     // 最小倍速 (防倒放，设为0即停止)

    [Header("手感调节")]
    [Tooltip("数值变化的灵敏度")]
    public float sensitivity = 2.0f; 
    
    [Tooltip("勾选此项：松手后速度会自动恢复到默认值\n不勾选：松手后速度保持在当前状态")]
    public bool autoReset = false; 

    private float _currentSpeed;

    void Start()
    {
        // 如果没手动拖拽，尝试自动获取
        if (animator == null) animator = GetComponent<Animator>();
        
        _currentSpeed = defaultSpeed;
    }

    void Update()
    {
        if (animator == null) return;

        // 1. 处理按键输入
        if (Input.GetKey(speedUpKey))
        {
            // 按住 W，速度增加
            _currentSpeed += Time.deltaTime * sensitivity;
        }
        else if (Input.GetKey(slowDownKey))
        {
            // 按住 S，速度减少
            _currentSpeed -= Time.deltaTime * sensitivity;
        }
        else
        {
            // 2. 如果开启了自动回弹 (松手恢复)
            if (autoReset)
            {
                // 使用 Lerp 平滑恢复到 defaultSpeed
                _currentSpeed = Mathf.Lerp(_currentSpeed, defaultSpeed, Time.deltaTime * sensitivity);
            }
        }

        // 3. 安全限制 (Clamp)
        // 这一步确保速度永远不会超过你设定的 minSpeed 和 maxSpeed
        _currentSpeed = Mathf.Clamp(_currentSpeed, minSpeed, maxSpeed);

        // 4. 将数值传递给 Animator
        animator.SetFloat(speedParamName, _currentSpeed);
    }
}