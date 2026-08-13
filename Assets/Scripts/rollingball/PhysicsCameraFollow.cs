using UnityEngine;

public class PhysicsCameraFollow : MonoBehaviour
{
    [Header("寻找目标设置")]
    public string targetTag = "Player"; // 在编辑器里填入小球的 Tag
    public Transform target; 

    [Header("位置偏移")]
    public Vector3 offset = new Vector3(0, 5, -7); 

    [Header("跟随设置")]
    public float smoothTime = 0.15f; 
    private Vector3 _currentVelocity = Vector3.zero;

    [Header("碰撞避障")]
    public LayerMask obstacleLayers; 
    public float cameraRadius = 0.25f; 
    public float minDistance = 0.8f; 

    void FixedUpdate()
    {
        // 如果 target 为空，尝试通过 Tag 寻找
        if (target == null)
        {
            GameObject ball = GameObject.FindWithTag(targetTag);
            if (ball != null)
            {
                target = ball.transform;
            }
            else
            {
                // 如果还没出生，就跳过本帧
                return;
            }
        }

        // --- 以下是之前的 SmoothDamp 跟随逻辑 ---
        Vector3 desiredPosition = target.position + offset;
        Vector3 direction = desiredPosition - target.position;
        float distance = direction.magnitude;

        // 避障检测
        if (Physics.SphereCast(target.position, cameraRadius, direction.normalized, out RaycastHit hit, distance, obstacleLayers))
        {
            float clampedDistance = Mathf.Max(hit.distance, minDistance);
            desiredPosition = target.position + direction.normalized * clampedDistance;
        }

        // 平滑移动
        transform.position = Vector3.SmoothDamp(
            transform.position, 
            desiredPosition, 
            ref _currentVelocity, 
            smoothTime, 
            Mathf.Infinity, 
            Time.fixedDeltaTime
        );

        // 视觉朝向
        transform.LookAt(target.position + Vector3.up * 0.5f);
    }
}