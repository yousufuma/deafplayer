using UnityEngine;
using Mediapipe.Unity.Sample.FaceDetection; // 引用你的 Runner
using FaceDetectionResult = Mediapipe.Tasks.Components.Containers.DetectionResult;

public class RealWorldTracker : MonoBehaviour
{
    [Header("核心连接")]
    public MyFaceDetectorRunner runner; // 拖入你的识别器
    public Transform headTracker;       // 拖入 HeadTracker 空物体

    [Header("物理参数 (单位: 米)")]
    [Tooltip("用尺子量你的显示器宽度，填在这里")]
    public float physicalScreenWidth = 0.53f; // 默认 24寸屏幕宽约 0.53米

    [Tooltip("摄像头能看到的水平宽度 (估算值)")]
    // 通常普通 Webcam 在 60cm 距离下，能看到的水平范围大约是 0.8 到 1.0 米
    // 如果你移动头时感觉画面动得太快，就把这个值改大；动得太慢，就改小。
    public float webcamViewWidth = 1.0f; 

    [Tooltip("你离屏幕的固定距离 (米)")]
    public float fixedDistanceZ = 0.6f;

    [Header("平滑去抖 (值越大越稳，但会有延迟)")]
    [Range(0.01f, 0.5f)]
    public float smoothTime = 0.08f; // 0.08 是一个平衡点，0.2 会很稳但像在水里

    private Vector3 _targetPos;
    private Vector3 _currentVelocity;

    void Update()
    {
        if (runner == null || headTracker == null) return;

        // 1. 获取数据
        var result = runner.CurrentResult;
        if (result.detections == null || result.detections.Count == 0) return;

        var detection = result.detections[0];
        if (detection.keypoints == null || detection.keypoints.Count < 3) return;

        // 2. 获取鼻尖 (0~1 的归一化坐标)
        var nose = detection.keypoints[2];

        // 3. 物理映射计算 (核心算法)
        
        // Step A: 算出头在摄像头视野中的相对位置 (单位: 米)
        // (nose.x - 0.5) 把坐标原点从左上角移到中间
        // 乘以 -1 是因为镜子效应
        float headX_Meters = -(nose.x - 0.5f) * webcamViewWidth;
        
        // Step B: Y 轴同理，假设摄像头宽高比是 4:3 (0.75)
        float webcamViewHeight = webcamViewWidth * 0.75f; 
        float headY_Meters = -(nose.y - 0.5f) * webcamViewHeight;

        // Step C: 加上 Z 轴偏移
        // 注意：HeadTracker 的 Z 必须是负数 (在屏幕前)
        _targetPos = new Vector3(headX_Meters, headY_Meters, -fixedDistanceZ);

        // 4. 高级平滑 (SmoothDamp 是最适合做跟随算法的)
        headTracker.position = Vector3.SmoothDamp(
            headTracker.position, 
            _targetPos, 
            ref _currentVelocity, 
            smoothTime
        );
    }
}