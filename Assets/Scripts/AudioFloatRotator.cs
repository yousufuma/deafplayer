using UnityEngine;
using UnityEngine.Events;

public class AudioFloatRotator : MonoBehaviour
{
    [Header("--- 1. 漂浮设置 (Floating) ---")]
    [Tooltip("按下空格时，物体升高的高度")]
    public float floatHeight = 2.0f;
    [Tooltip("物体上升和复位的平滑速度")]
    public float moveLerpSpeed = 5.0f;

    [Header("--- 2. 旋转设置 (Rotation) ---")]
    [Tooltip("旋转轴向")]
    public Vector3 rotationAxis = Vector3.up;
    
    [Tooltip("默认的初始旋转速度")]
    public float defaultSpeed = 50f;
    
    [Tooltip("按住 W/S 时的加速度")]
    public float acceleration = 50f;

    [Tooltip("松开 W/S 后，速度自动归位的快慢 (0=不归位, 值越大归位越快)")]
    public float speedResetRate = 2.0f;

    [Header("--- 3. 音频影响 (Audio) ---")]
    [Tooltip("在此处传入 MMaudio analyzer 的数值")]
    public float audioInputValue = 0f; 
    [Tooltip("音频数值对旋转速度的影响倍率")]
    public float audioSensitivity = 100f;

    [Header("--- 4. 复位设置 ---")]
    [Tooltip("松手时是否瞬间把速度重置为默认值")]
    public bool instantResetSpeedOnStop = true;
    [Tooltip("松手时是否复位旋转角度")]
    public bool resetRotationOnStop = false;

    [Header("--- 5. 事件系统 ---")]
    public UnityEvent OnStartRotate; 
    public UnityEvent OnStopRotate;  

    // 内部变量
    private Vector3 initialPos;
    private Quaternion initialRot;
    private float currentBaseSpeed; // 当前的基础速度（不含音频）
    private bool isActive = false;

    void Start()
    {
        initialPos = transform.position;
        initialRot = transform.rotation;
        
        // 初始化当前速度为默认速度
        currentBaseSpeed = defaultSpeed;
    }

    void Update()
    {
        // ==========================
        // A. 输入检测 (Space 开关)
        // ==========================
        if (Input.GetKeyDown(KeyCode.Space))
        {
            isActive = true;
            OnStartRotate.Invoke();
        }
        else if (Input.GetKeyUp(KeyCode.Space))
        {
            isActive = false;
            OnStopRotate.Invoke();

            // 如果需要在松手那一刻瞬间重置速度，方便下一次使用
            if (instantResetSpeedOnStop)
            {
                currentBaseSpeed = defaultSpeed;
            }
        }

        // ==========================
        // B. 速度控制与自动回弹
        // ==========================
        if (isActive)
        {
            bool isControlKeyPressed = false;

            // 1. 按键改变速度
            if (Input.GetKey(KeyCode.W)) 
            {
                currentBaseSpeed += acceleration * Time.deltaTime;
                isControlKeyPressed = true;
            }
            else if (Input.GetKey(KeyCode.S)) 
            {
                currentBaseSpeed -= acceleration * Time.deltaTime;
                isControlKeyPressed = true;
            }

            // 2. 如果没按键，速度逐渐复位到 Default Speed (回弹效果)
            if (!isControlKeyPressed && speedResetRate > 0)
            {
                currentBaseSpeed = Mathf.Lerp(currentBaseSpeed, defaultSpeed, speedResetRate * Time.deltaTime);
            }
        }

        // ==========================
        // C. 运动执行 (漂浮 + 旋转 + 复位)
        // ==========================
        if (isActive)
        {
            // --- 漂浮 ---
            Vector3 targetPos = initialPos + new Vector3(0, floatHeight, 0);
            transform.position = Vector3.Lerp(transform.position, targetPos, moveLerpSpeed * Time.deltaTime);

            // --- 旋转 ---
            // 最终速度 = (当前基础速度) + (音频影响)
            float finalSpeed = currentBaseSpeed + (audioInputValue * audioSensitivity);
            
            // 执行旋转
            transform.Rotate(rotationAxis * finalSpeed * Time.deltaTime);
        }
        else
        {
            // --- 位置复位 ---
            // 平滑回到原点
            transform.position = Vector3.Lerp(transform.position, initialPos, moveLerpSpeed * Time.deltaTime);

            // --- 旋转复位 (可选) ---
            if (resetRotationOnStop)
            {
                transform.rotation = Quaternion.Lerp(transform.rotation, initialRot, moveLerpSpeed * Time.deltaTime);
            }
        }
    }

    // 供外部音频脚本调用
    public void SetAudioValue(float value)
    {
        audioInputValue = value;
    }
}