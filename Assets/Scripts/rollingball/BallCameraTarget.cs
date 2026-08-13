using UnityEngine;

public class BallCameraTarget : MonoBehaviour
{
    [Header("位置偏移")]
    public Vector3 offset = new Vector3(0, 3f, -5f); // 默认在球的后上方
    
    [Header("平滑度")]
    [Range(0, 20)]
    public float smoothness = 10f;

    private GameObject _cameraAnchor;

    void Start()
    {
        // 创建一个不随球旋转的空物体作为相机目标
        _cameraAnchor = new GameObject("CM_CameraAnchor");
        // 初始化位置
        _cameraAnchor.transform.position = transform.position + offset;
    }

    void FixedUpdate()
    {
        // 每一帧，让锚点平滑地跟随球的位置，但保持 offset 偏移
        Vector3 targetPosition = transform.position + offset;
        _cameraAnchor.transform.position = Vector3.Lerp(_cameraAnchor.transform.position, targetPosition, Time.fixedDeltaTime * smoothness);
        
        // 关键：强制锚点不产生任何旋转，避免 Cinemachine 视角乱晃
        _cameraAnchor.transform.rotation = Quaternion.identity;
    }

    // 提供给外部获取锚点的方法
    public Transform GetAnchor() => _cameraAnchor.transform;
}