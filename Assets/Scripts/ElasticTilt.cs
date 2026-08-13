using UnityEngine;

public class ElasticTilt : MonoBehaviour
{
    [Header("倾斜设置")]
    [Tooltip("最大倾斜角度")]
    public float maxTiltAngle = 15f;

    [Header("手感调节")]
    [Tooltip("按下去时的阻力感（数值越大越慢/越重）")]
    public float tiltDamping = 0.2f;

    [Tooltip("回弹时的速度（数值越小回弹越快）")]
    public float returnDamping = 0.05f;

    // 用于SmoothDamp的平滑过程记录变量
    private float _currentVelocityX;
    private float _currentVelocityZ;

    void Update()
    {
        // 1. 获取输入 (WASD 或 方向键)
        float inputX = Input.GetAxis("Vertical");   // 对应物体的前后倾斜 (X轴)
        float inputZ = Input.GetAxis("Horizontal"); // 对应物体的左右倾斜 (Z轴)

        // 2. 计算目标角度
        // 注意：通常按下"右"键，物体应该向右倒，这意味着Z轴旋转是负的
        float targetX = inputX * maxTiltAngle;
        float targetZ = -inputZ * maxTiltAngle; 

        // 3. 判断当前是在"倾斜"还是"回弹"
        // 如果有输入，说明正在倾斜，使用较慢的 tiltDamping (模拟阻力)
        // 如果没有输入，说明正在回弹，使用较快的 returnDamping (模拟弹簧释放)
        bool isInputting = (Mathf.Abs(inputX) > 0.01f || Mathf.Abs(inputZ) > 0.01f);
        float currentSmoothTime = isInputting ? tiltDamping : returnDamping;

        // 4. 计算当前的平滑角度 (核心物理模拟)
        // Mathf.SmoothDampAngle 专门处理角度插值，避免360度旋转问题
        float newRotationX = Mathf.SmoothDampAngle(transform.localEulerAngles.x, targetX, ref _currentVelocityX, currentSmoothTime);
        float newRotationZ = Mathf.SmoothDampAngle(transform.localEulerAngles.z, targetZ, ref _currentVelocityZ, currentSmoothTime);

        // 5. 应用旋转
        // 我们保留物体原本的Y轴旋转，只改变X和Z
        transform.localRotation = Quaternion.Euler(newRotationX, transform.localEulerAngles.y, newRotationZ);
    }
}