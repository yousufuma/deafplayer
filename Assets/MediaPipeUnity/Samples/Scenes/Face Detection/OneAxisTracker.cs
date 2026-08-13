using UnityEngine;
using Mediapipe.Unity.Sample.FaceDetection; 
using FaceDetectionResult = Mediapipe.Tasks.Components.Containers.DetectionResult;

public class OneAxisTracker : MonoBehaviour
{
    [Header("连接设置")]
    public MyFaceDetectorRunner runner;
    public Transform headTracker;

    [Header("暴力参数")]
    [Tooltip("水平移动放大倍数 (建议 2.0 ~ 3.0，越大越能看到侧面)")]
    public float movementScaleX = 2.5f; 

    [Tooltip("固定深度 (米)。正数表示人在屏幕前多少米")]
    public float fixedDistanceZ = 0.6f;

    [Tooltip("反转左右 (如果移动方向反了就勾选)")]
    public bool invertX = true;

    [Header("平滑")]
    public float smoothTime = 0.1f;

    private Vector3 _currentVelocity;
    
    // 校准用的中心点
    private float _centerX = 0.5f; 

    void Update()
    {
        if (runner == null || headTracker == null) return;

        // 1. 获取数据
        var result = runner.CurrentResult;
        if (result.detections == null || result.detections.Count == 0) return;
        var detection = result.detections[0];
        if (detection.keypoints == null || detection.keypoints.Count < 3) return;

        // 2. 只取鼻尖 X 坐标
        float noseX = detection.keypoints[2].x;

        // 3. 计算水平位移 (相对于中心 0.5)
        // 原始偏移量 (-0.5 ~ 0.5)
        float rawOffset = noseX - _centerX;

        // 4. 暴力放大 & 方向处理
        // 如果 invertX 为 true，则反转方向
        float finalX = rawOffset * movementScaleX * (invertX ? -1f : 1f);

        // 5. 锁定 Y 和 Z
        // Y 永远是 0 (平视)
        // Z 永远是负的固定值 (屏幕前)
        Vector3 targetPos = new Vector3(finalX, 0, -fixedDistanceZ);

        // 6. 平滑应用
        headTracker.position = Vector3.SmoothDamp(
            headTracker.position, 
            targetPos, 
            ref _currentVelocity, 
            smoothTime
        );
    }
}