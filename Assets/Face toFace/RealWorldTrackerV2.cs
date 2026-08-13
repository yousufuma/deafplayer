using UnityEngine;
using System.Collections.Generic;
using Mediapipe.Unity.Sample.FaceDetection; 
using FaceDetectionResult = Mediapipe.Tasks.Components.Containers.DetectionResult;

public class RealWorldTrackerV2 : MonoBehaviour
{
    [Header("必须连接")]
    public MyFaceDetectorRunner runner;
    public Transform headTracker;

    [Header("视觉调节 (核心)")]
    [Tooltip("水平移动的幅度。如果你觉得看侧面不够明显，调大这个值 (建议 1.0 ~ 2.0)")]
    public float movementScaleX = 1.5f; 
    
    [Tooltip("垂直移动的幅度")]
    public float movementScaleY = 1.2f;

    [Tooltip("Z轴(前后)的灵敏度。如果还是觉得跳，把这个改小 (0.2 ~ 0.5)")]
    public float depthSensitivity = 0.5f;

    [Header("防抖动设置")]
    [Tooltip("数值越小越稳，但会有延迟。建议 0.1")]
    public float smoothTime = 0.1f;
    
    // 内部变量
    private Vector3 _currentVelocity;
    private float _smoothFaceWidth = 0; // 用于平滑 Z 轴计算
    
    // 校准锚点
    private Vector3 _calibratedNosePos;
    private float _calibratedFaceWidth;
    private bool _isCalibrated = false;

    // 你在 Inspector 里点击这个来重置零点
    public bool clickToCalibrate = false;

    void Start()
    {
        // 初始位置设为屏幕正前方 50cm
        headTracker.position = new Vector3(0, 0, -0.5f);
    }

    void Update()
    {
        if (clickToCalibrate)
        {
            Calibrate();
            clickToCalibrate = false;
        }

        if (runner == null || headTracker == null) return;

        // --- 1. 安全获取数据 (防崩溃) ---
        var result = runner.CurrentResult;
        if (result.detections == null || result.detections.Count == 0) return;
        var detection = result.detections[0];
        if (detection.keypoints == null || detection.keypoints.Count < 3) return;

        // 获取原始数据 (0~1)
        var nose = detection.keypoints[2];
        var leftEye = detection.keypoints[1];
        var rightEye = detection.keypoints[0];

        // 计算当前人脸宽度 (用于深度)
        float currentFaceWidth = Mathf.Abs(leftEye.x - rightEye.x);
        if (currentFaceWidth < 0.001f) return;

        // --- 2. 自动初始化 (第一帧) ---
        if (!_isCalibrated)
        {
            Calibrate();
        }

        // --- 3. 核心算法修正 ---

        // A. Z轴防抖处理 (解决“忽远忽近”)
        // 使用 Lerp 缓慢逼近当前宽度，过滤掉瞬间的跳变
        if (_smoothFaceWidth == 0) _smoothFaceWidth = currentFaceWidth;
        _smoothFaceWidth = Mathf.Lerp(_smoothFaceWidth, currentFaceWidth, Time.deltaTime * 5f);

        // B. 计算相对位移 (解决“看不到侧面”)
        // 我们计算相对于“校准点”的偏移量，而不是绝对位置
        // 乘以 2.0 是因为 MediaPipe 的坐标是 0~1，我们需要放大到 -1~1 的区间感觉
        float deltaX = -(nose.x - _calibratedNosePos.x) * 2.0f; 
        float deltaY = -(nose.y - _calibratedNosePos.y) * 1.5f; // Y轴通常短一点

        // C. 应用物理位置
        // X轴: 偏移量 * 缩放系数
        float finalX = deltaX * movementScaleX;
        
        // Y轴: 同理
        float finalY = deltaY * movementScaleY;

        // Z轴: 基于宽度的倒数 (宽=近, 窄=远)
        // 0.5f 是标准距离
        float scaleRatio = _calibratedFaceWidth / _smoothFaceWidth;
        float zOffset = (scaleRatio - 1.0f) * depthSensitivity;
        float finalZ = -0.5f - zOffset; // -0.5 是基础距离

        // 限制 Z 轴最大范围，防止贴脸或飞走
        finalZ = Mathf.Clamp(finalZ, -1.2f, -0.2f);

        // --- 4. 平滑输出 ---
        Vector3 targetPos = new Vector3(finalX, finalY, finalZ);
        
        headTracker.position = Vector3.SmoothDamp(
            headTracker.position, 
            targetPos, 
            ref _currentVelocity, 
            smoothTime
        );
    }

    void Calibrate()
    {
        var result = runner.CurrentResult;
        if (result.detections == null || result.detections.Count == 0) return;
        var detection = result.detections[0];
        
        // 记录当前的鼻尖位置作为 (0,0,0)
        var nose = detection.keypoints[2];
        _calibratedNosePos = new Vector3(nose.x, nose.y, 0);

        // 记录当前人脸宽度作为标准距离
        var leftEye = detection.keypoints[1];
        var rightEye = detection.keypoints[0];
        _calibratedFaceWidth = Mathf.Abs(leftEye.x - rightEye.x);
        _smoothFaceWidth = _calibratedFaceWidth;

        _isCalibrated = true;
        Debug.Log("已校准：坐在正中间，一切归零。");
    }
}