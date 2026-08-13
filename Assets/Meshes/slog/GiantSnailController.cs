using UnityEngine;

public class GiantSnailController : MonoBehaviour
{
    [Header("基础控制")]
    public KeyCode triggerKey = KeyCode.Space; // 按键
    public Animator snailAnimator;             // 动画控制器
    public string animBoolName = "IsStanding"; // 动画机里的 Bool 参数名

    [Header("注视目标")]
    public Transform targetObj;      // 那个吸引蜗牛注意力的物体
    public Transform leftEyeBone;    // 左眼骨骼
    public Transform rightEyeBone;   // 右眼骨骼
    
    [Header("平滑参数")]
    public float lookSpeed = 10f;    // 眼睛转动的速度

    // 使用 LateUpdate 非常重要！
    // 它可以确保我们在动画系统播放完动画“之后”再修正骨骼朝向。
    // 这样当你松手时，动画系统就能重新完全掌控骨骼，实现“复位”。
    void LateUpdate()
    {
        // 1. 获取按键状态
        bool isKeyPressed = Input.GetKey(triggerKey);

        // 2. 同步动画状态
        if (snailAnimator != null)
        {
            snailAnimator.SetBool(animBoolName, isKeyPressed);
        }

        // 3. 只有在按下按键（站立）时，才去干涉骨骼
        if (isKeyPressed)
        {
            TrackTarget(leftEyeBone);
            TrackTarget(rightEyeBone);
        }
        // else: 如果没按键，我们什么都不做，完全交给 Animator，骨骼自然就复位了。
    }

    void TrackTarget(Transform eye)
    {
        if (eye == null || targetObj == null) return;

        // 计算目标方向
        Vector3 direction = targetObj.position - eye.position;

        if (direction != Vector3.zero)
        {
            // 计算“看向目标”需要的旋转
            // 注意：默认假设骨骼的 Z 轴是正面。如果你的眼球看歪了，可能需要在这里乘一个偏移，例如 * Quaternion.Euler(90, 0, 0)
            Quaternion targetRotation = Quaternion.LookRotation(direction);

            // 平滑地转过去
            // 这里的 eye.rotation 每一帧其实都是动画原本的朝向（因为在 LateUpdate 里）
            // 我们在“动画原本朝向”和“目标朝向”之间做插值
            eye.rotation = Quaternion.Slerp(eye.rotation, targetRotation, Time.deltaTime * lookSpeed);
        }
    }
}