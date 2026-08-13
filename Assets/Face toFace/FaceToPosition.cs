using UnityEngine;
using Mediapipe.Unity.Sample.FaceDetection;
// 引用结果类型
using FaceDetectionResult = Mediapipe.Tasks.Components.Containers.DetectionResult; 

public class FaceToPosition : MonoBehaviour
{
    // 【修改点】这里引用的改成你的新脚本 MyFaceDetectorRunner
    public MyFaceDetectorRunner runner; 
    public Transform headTracker; 

    public float sensitivityX = 15.0f;
    public float sensitivityY = 10.0f;
    public float distanceZ = 5.0f;
    public float smoothTime = 0.1f;
    private Vector3 _currentVelocity;

    void Update()
    {
        if (runner == null) return;

        // 直接拿数据，舒服！
        var result = runner.CurrentResult;

        if (result.detections == null || result.detections.Count == 0) return;

        var detection = result.detections[0];
        if (detection.keypoints == null || detection.keypoints.Count < 3) return;
        
        var nose = detection.keypoints[2];

        float x = -(nose.x - 0.5f) * sensitivityX;
        float y = -(nose.y - 0.5f) * sensitivityY;

        if (headTracker != null)
        {
            headTracker.position = Vector3.SmoothDamp(
                headTracker.position, 
                new Vector3(x, y, -distanceZ), 
                ref _currentVelocity, 
                smoothTime
            );
        }
    }
}