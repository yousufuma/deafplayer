using UnityEngine;

[ExecuteInEditMode]
public class OffAxisCamera : MonoBehaviour {
    public Transform targetPlane; // 屏幕 Quad
    public Transform headTracker; // 追踪器

    [Header("防穿模")]
    public float nearClip = 0.01f;

    private Camera cam;

    void Start() => cam = GetComponent<Camera>();

    void LateUpdate() {
        if (!targetPlane || !headTracker) return;

        // 1. 位置同步
        transform.position = headTracker.position;
        
        // 2. 【关键】旋转死锁：必须和屏幕平行！
        // 真正的"旋转"效果是由下面的矩阵计算产生的
        transform.rotation = targetPlane.rotation;

        // 3. 矩阵计算
        Vector3 eyePos = transform.position;
        Vector3 pa = targetPlane.TransformPoint(new Vector3(-0.5f, -0.5f, 0));
        Vector3 pb = targetPlane.TransformPoint(new Vector3(0.5f, -0.5f, 0));
        Vector3 pc = targetPlane.TransformPoint(new Vector3(-0.5f, 0.5f, 0));

        Vector3 va = pa - eyePos;
        Vector3 vb = pb - eyePos;
        Vector3 vc = pc - eyePos;

        Vector3 vr = targetPlane.right;
        Vector3 vu = targetPlane.up;
        Vector3 vn = targetPlane.forward;

        // 使用绝对值防止拉伸
        float d = Mathf.Abs(Vector3.Dot(va, vn));
        if (d < nearClip) d = nearClip;

        float n = nearClip;
        float f = 1000.0f;

        float l = Vector3.Dot(vr, va) * n / d;
        float r = Vector3.Dot(vr, vb) * n / d;
        float b = Vector3.Dot(vu, va) * n / d;
        float t = Vector3.Dot(vu, vc) * n / d;

        cam.projectionMatrix = Matrix4x4.Frustum(l, r, b, t, n, f);
    }
}