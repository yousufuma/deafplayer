using UnityEngine;
using UnityEngine.AI;

public class NavMeshCharacterCtrl : MonoBehaviour
{
    [Header("核心设置")]
    public Transform targetPoint;           // 目标点
    public KeyCode actionKey = KeyCode.Space; // 触发按键
    
    [Header("移动参数")]
    [Range(1f, 10f)]
    public float moveSpeed = 3.5f;          // 1. 公开的可调节移动速度
    public float rotateSpeed = 5f;          // 转身面向摄像机的速度
    public float stopDistance = 0.5f;       // 判定到达的距离容差

    private NavMeshAgent agent;
    private Animator animator;
    private Vector3 startPosition;
    private bool isKeyPressed = false;
    private Camera mainCamera;              // 缓存主摄像机

    private enum State { Sitting, MovingToTarget, Dancing, Returning }
    [Header("调试信息")]
    [SerializeField] // 让 private 变量也能在面板看到，方便调试
    private State currentState = State.Sitting;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        mainCamera = Camera.main; // 获取主摄像机
        startPosition = transform.position;

        // 初始化设置
        agent.speed = moveSpeed;
        agent.stoppingDistance = stopDistance;
        agent.isStopped = true;
    }

    void Update()
    {
        // 1. 实时更新速度（方便你在运行游戏时在 Inspector 调节测试）
        agent.speed = moveSpeed; 

        HandleInput();
        ProcessState();
        UpdateAnimation();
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
                    currentState = State.MovingToTarget;
                    MoveTo(targetPoint.position);
                }
                break;

            case State.MovingToTarget:
                // 中途松手逻辑
                if (!isKeyPressed)
                {
                    currentState = State.Returning;
                    MoveTo(startPosition);
                    break;
                }

                // 2. 修复到达判定的逻辑
                // 必须同时满足：路径计算完成 + 剩余距离小于设定值
                if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
                {
                    // 双重保险：有时候 NavMesh 会有微小误差，强制检查一下物理距离
                    if (Vector3.Distance(transform.position, targetPoint.position) <= stopDistance + 0.5f) 
                    {
                        StartDancing();
                    }
                }
                break;

            case State.Dancing:
                // 3. 自动面向摄像机
                FaceCamera();

                if (!isKeyPressed)
                {
                    animator.SetBool("IsDancing", false);
                    currentState = State.Returning;
                    MoveTo(startPosition);
                }
                break;

            case State.Returning:
                // 回程时也可以重新触发
                if (isKeyPressed)
                {
                    currentState = State.MovingToTarget;
                    MoveTo(targetPoint.position);
                    break;
                }

                if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
                {
                    currentState = State.Sitting;
                    StopMoving();
                    // 回到座位后，如果需要摆正身体方向，可以在这里加类似的旋转逻辑
                }
                break;
        }
    }

    void MoveTo(Vector3 destination)
    {
        agent.isStopped = false;
        agent.SetDestination(destination);
        // 移动时让 Agent 接管旋转
        agent.updateRotation = true; 
    }

    void StopMoving()
    {
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
    }

    void StartDancing()
    {
        currentState = State.Dancing;
        StopMoving();
        animator.SetBool("IsDancing", true);
        
        // 停止 Agent 的自动旋转，交给我们自己的脚本控制
        agent.updateRotation = false; 
    }

    // 面向摄像机的核心逻辑
    void FaceCamera()
    {
        if (mainCamera == null) return;

        // 计算目标方向：摄像机位置 - 当前位置
        Vector3 direction = mainCamera.transform.position - transform.position;
        
        // 重要：把 Y 轴设为 0，防止角色抬头仰望天空，只在水平面旋转
        direction.y = 0; 

        if (direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            // Slerp 实现平滑旋转
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotateSpeed);
        }
    }

    void UpdateAnimation()
    {
        // 只有在非跳舞状态且有速度时，才播放走路动画
        bool moving = agent.velocity.magnitude > 0.1f && !agent.isStopped;
        animator.SetBool("IsMoving", moving);
    }
}