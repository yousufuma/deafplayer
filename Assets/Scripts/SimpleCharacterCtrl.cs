using UnityEngine;

public class SimpleCharacterCtrl : MonoBehaviour
{
    [Header("核心设置")]
    public Transform targetPoint;           // 移动目标点
    public Transform lookAtTarget;          // 【新增】看向的目标 (比如拖入 Main Camera)
    public KeyCode actionKey = KeyCode.Space; 

    [Header("参数调节")]
    [Range(1f, 20f)]
    public float moveSpeed = 5.0f;          
    public float rotateSpeed = 10.0f;       
    public float arriveThreshold = 0.2f;    // 到达判定的距离 (稍微调大一点点更稳)

    private Animator animator;
    private Vector3 startPosition;
    private bool isKeyPressed = false;

    private enum State { Sitting, MovingToTarget, Dancing, Returning }
    
    [Header("调试信息")]
    [SerializeField]
    private State currentState = State.Sitting;

    void Start()
    {
        animator = GetComponent<Animator>();
        startPosition = transform.position;

        // 自动防呆：如果没有手动赋值看向的目标，默认设为摄像机
        if (lookAtTarget == null && Camera.main != null)
        {
            lookAtTarget = Camera.main.transform;
        }
    }

    void Update()
    {
        HandleInput();
        ProcessState();
    }

    void HandleInput()
    {
        if (Input.GetKeyDown(actionKey)) isKeyPressed = true;
        else if (Input.GetKeyUp(actionKey)) isKeyPressed = false;
    }

    void ProcessState()
    {
        switch (currentState)
        {
            case State.Sitting:
                if (isKeyPressed)
                {
                    Debug.Log("状态: 开始移动");
                    currentState = State.MovingToTarget;
                    animator.SetBool("IsMoving", true);
                }
                break;

            case State.MovingToTarget:
                if (!isKeyPressed)
                {
                    currentState = State.Returning;
                    break;
                }

                MoveCharacter(targetPoint.position);

                // 【关键修改】只计算水平距离 (忽略 Y 轴高度差)
                // 这样即使目标点悬空或者有点陷入地下，也不会影响到达判定
                if (GetHorizontalDistance(targetPoint.position) <= arriveThreshold)
                {
                    Debug.Log("状态: 到达目标，切换跳舞！");
                    
                    // 1. 强制吸附位置 (保留Y轴，只修X,Z)
                    Vector3 finalPos = targetPoint.position;
                    finalPos.y = transform.position.y; 
                    transform.position = finalPos;

                    // 2. 切换状态
                    currentState = State.Dancing;
                    animator.SetBool("IsMoving", false);
                    animator.SetBool("IsDancing", true);
                }
                break;

            case State.Dancing:
                FaceTarget(lookAtTarget); // 看向 public 的目标

                if (!isKeyPressed)
                {
                    Debug.Log("状态: 松开按键，返回");
                    currentState = State.Returning;
                    animator.SetBool("IsDancing", false);
                    animator.SetBool("IsMoving", true);
                }
                break;

            case State.Returning:
                MoveCharacter(startPosition);

                if (GetHorizontalDistance(startPosition) <= arriveThreshold)
                {
                    Debug.Log("状态: 回到原点坐下");
                    currentState = State.Sitting;
                    animator.SetBool("IsMoving", false);
                    transform.position = startPosition;
                    
                    // 可选：回到原点后是否要看向初始方向？
                    // transform.rotation = Quaternion.identity; 
                }
                break;
        }
    }

    // 辅助函数：计算水平面距离 (忽略 Y)
    float GetHorizontalDistance(Vector3 targetPos)
    {
        Vector3 p1 = transform.position;
        Vector3 p2 = targetPos;
        p1.y = 0;
        p2.y = 0;
        return Vector3.Distance(p1, p2);
    }

    void MoveCharacter(Vector3 target)
    {
        // 移动逻辑
        transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);

        // 朝向移动方向
        Vector3 direction = target - transform.position;
        direction.y = 0;
        if (direction != Vector3.zero)
        {
            Quaternion toRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, toRotation, rotateSpeed * Time.deltaTime);
        }
    }

    void FaceTarget(Transform target)
    {
        if (target == null) return;

        Vector3 direction = target.position - transform.position;
        direction.y = 0; // 锁死Y轴，防止仰头
        if (direction != Vector3.zero)
        {
            Quaternion toRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, toRotation, rotateSpeed * Time.deltaTime);
        }
    }
}