using UnityEngine;
using Mediapipe.Unity.Sample.FaceDetection; 
using FaceDetectionResult = Mediapipe.Tasks.Components.Containers.DetectionResult;

public class FaceOrbitCamera : MonoBehaviour
{
    [Header("1. 连接")]
    public MyFaceDetectorRunner runner; // 识别器
    public Transform targetObject;      // 那个 Cube

    [Header("2. 观察距离")]
    [Tooltip("离物体多远 (米)")]
    public float distance = 0.6f;
    
    [Tooltip("基础高度偏移 (米) - 如果想默认俯视一点点，设为 0.1")]
    public float heightOffset = 0.0f;

    [Header("3. 水平旋转 (X轴位移 -> Y轴旋转)")]
    [Tooltip("左右旋转灵敏度。建议 120")]
    public float sensitivityX = 120.0f;
    public bool invertX = true; // 反转左右

    [Header("4. 垂直旋转 (Y轴位移 -> X轴旋转)")]
    [Tooltip("微弱的上下旋转灵敏度。建议 15~30 (不要太大)")]
    public float sensitivityY = 20.0f; 
    
    [Tooltip("安全范围：上下最多偏转多少度？建议 15度，非常安全")]
    public float limitAngleY = 15.0f;
    
    public bool invertY = true; // 反转上下

    [Header("5. 平滑")]
    public float smoothTime = 0.15f;

    // 内部平滑变量
    private float _currentRotY; // 水平角度
    private float _currentRotX; // 垂直角度
    private float _velY;
    private float _velX;
    private float _centerX = 0.5f;
    private float _centerY = 0.5f;

    void Start()
    {
        // 【关键修复】强制重置透视矩阵，防止之前的 OffAxis 脚本残留导致物体变扁
        var cam = GetComponent<Camera>();
        if (cam != null) cam.ResetProjectionMatrix();
    }

    void Update()
    {
        if (runner == null || targetObject == null) return;

        // 目标角度
        float targetRotY = 0f;
        float targetRotX = 0f;

        // 1. 获取人脸数据
        var result = runner.CurrentResult;
        if (result.detections != null && result.detections.Count > 0)
        {
            var detection = result.detections[0];
            if (detection.keypoints != null && detection.keypoints.Count >= 3)
            {
                // 获取鼻尖 (0.0 ~ 1.0)
                float noseX = detection.keypoints[2].x;
                float noseY = detection.keypoints[2].y; // 新增 Y 轴读取
                
                // --- 计算水平旋转 (Yaw) ---
                float offX = noseX - _centerX;
                float dirX = invertX ? -1f : 1f;
                targetRotY = offX * sensitivityX * dirX;

                // --- 计算垂直旋转 (Pitch) ---
                float offY = noseY - _centerY;
                float dirY = invertY ? 1f : -1f; // 注意 Y 轴通常上是小下是大，可能需要反转
                targetRotX = offY * sensitivityY * dirY;

                // 【安全锁】限制垂直角度，防止翻车
                targetRotX = Mathf.Clamp(targetRotX, -limitAngleY, limitAngleY);
            }
        }

        // 2. 平滑插值
        _currentRotY = Mathf.SmoothDampAngle(_currentRotY, targetRotY, ref _velY, smoothTime);
        _currentRotX = Mathf.SmoothDampAngle(_currentRotX, targetRotX, ref _velX, smoothTime);

        // 3. 核心数学：双轴轨道旋转
        // 先算旋转：水平转 + 垂直转
        Quaternion rotation = Quaternion.Euler(_currentRotX, _currentRotY, 0);
        
        // 再算位置：从物体中心向后退 distance 距离
        // 这里的 Vector3.back 是关键，它会被上面的 rotation 旋转
        Vector3 negDistance = new Vector3(0.0f, heightOffset, -distance);
        Vector3 position = rotation * negDistance + targetObject.position;

        // 4. 应用变换
        transform.position = position;
        
        // 5. 强制盯着物体中心 (LookAt 会处理剩余的微调)
        transform.LookAt(targetObject);
    }
}