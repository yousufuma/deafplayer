using UnityEngine;

public class FaceCamera : MonoBehaviour
{
    [Header("设置")]
    [Tooltip("如果不填，自动找主摄像机")]
    public Transform targetCamera;

    [Header("方向修正")]
    [Tooltip("如果你是Plane(平面)，通常勾选这个(加90度)")]
    public bool fixPlaneOrientation = true;

    [Tooltip("如果物体背对着你，勾选这个(转180度)")]
    public bool fixBackwards = false;

    [Tooltip("是否锁定Y轴？(勾选后物体只会左右转，不会抬头低头)")]
    public bool lockYAxis = false;

    void Start()
    {
        if (targetCamera == null) targetCamera = Camera.main.transform;
    }

    void Update()
    {
        if (targetCamera == null) return;

        // 1. 计算朝向向量
        Vector3 direction = targetCamera.position - transform.position;

        // 2. 如果锁定了Y轴（类似广告牌效果）
        if (lockYAxis)
        {
            direction.y = 0;
        }

        // 3. 基础朝向 (让 Z 轴指向摄像机)
        if (direction != Vector3.zero)
        {
            Quaternion lookRot = Quaternion.LookRotation(direction);

            // 4. 应用修正
            // 修正平面 (X轴转90度)
            if (fixPlaneOrientation) lookRot *= Quaternion.Euler(90f, 0f, 0f);
            // 修正背面 (Y轴转180度)
            if (fixBackwards) lookRot *= Quaternion.Euler(0f, 180f, 0f);

            transform.rotation = lookRot;
        }
    }
}