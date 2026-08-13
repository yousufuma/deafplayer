using UnityEngine;

public class VibrationController : MonoBehaviour
{
    [Header("Target Renderer")]
    public Renderer targetRenderer;

    [Header("Settings")]
    public float baseFrequency = 10.0f; // 波浪的密度
    public float acceleration = 10.0f;  // W/S 调整速度的快慢
    public float minSpeed = 5.0f;       // 最慢震动速度
    public float maxSpeed = 50.0f;      // 最快震动速度

    // 内部状态
    private Material _mat;
    private float _currentSpeed = 10.0f;
    
    // 震动幅度 (XYZ)
    private Vector3 _currentAmp = Vector3.zero;
    private Vector3 _targetAmp = Vector3.zero;

    void Start()
    {
        if (targetRenderer == null) 
            targetRenderer = GetComponent<Renderer>();
            
        if (targetRenderer != null)
            _mat = targetRenderer.material;
            
        // 初始化 Shader 参数
        if (_mat != null)
        {
            _mat.SetFloat("_Frequency", baseFrequency);
        }
    }

    void Update()
    {
        if (_mat == null) return;

        HandleDirectionInput();
        HandleSpeedInput();
        UpdateShader();
    }

    void HandleDirectionInput()
    {
        // 逻辑：
        // 按 A -> X轴震动 (Target = 1,0,0)
        // 按 D -> Y轴震动 (Target = 0,1,0)
        // 都不按 -> 停止震动 (Target = 0,0,0)
        
        if (Input.GetKey(KeyCode.A))
        {
            _targetAmp = new Vector3(1f, 0f, 0f); // 横向震动
        }
        else if (Input.GetKey(KeyCode.D)) // 为了避开S键冲突，这里改用了D键
        {
            _targetAmp = new Vector3(0f, 1f, 0f); // 纵向震动
        }
        else
        {
            _targetAmp = Vector3.zero; // 归零
        }
        
        // 使用 Lerp 让震动的开始和停止有过渡，不生硬
        _currentAmp = Vector3.Lerp(_currentAmp, _targetAmp, Time.deltaTime * 5f);
    }

    void HandleSpeedInput()
    {
        // 逻辑：
        // 按 W -> 加速
        // 按 S -> 减速
        
        if (Input.GetKey(KeyCode.W))
        {
            _currentSpeed += acceleration * Time.deltaTime;
        }
        else if (Input.GetKey(KeyCode.S))
        {
            _currentSpeed -= acceleration * Time.deltaTime;
        }

        // 限制速度范围
        _currentSpeed = Mathf.Clamp(_currentSpeed, minSpeed, maxSpeed);
    }

    void UpdateShader()
    {
        // 将计算好的值传给 Shader
        _mat.SetFloat("_VibrateSpeed", _currentSpeed);
        _mat.SetVector("_VibrateAmp", new Vector4(_currentAmp.x, _currentAmp.y, _currentAmp.z, 0));
    }
}