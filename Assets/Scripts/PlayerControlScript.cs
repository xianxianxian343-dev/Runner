using UnityEngine;

/// <summary>
/// 玩家跑酷控制器：负责自动向前奔跑、三跑道切换、地面检测与跳跃，以及障碍物/金币碰撞触发。
/// </summary>
public class PlayerControlScript : MonoBehaviour
{
    // 向前自动奔跑的速度倍率（沿用原 moveInput.z = 0.5f，保持场景 Inspector 中 speedMove 对应的实际手感不变）
    private const float ForwardSpeedScale = 0.5f;

    [Header("奔跑设置")]
    [Tooltip("向前奔跑的基础速度参数（实际前进速度 = speedMove * 0.5）")]
    public float speedMove = 10f;

    [Header("跳跃设置")]
    [Tooltip("起跳时向上的瞬时冲量")]
    public float jumpForce = 5f;
    [Tooltip("脚底地面检测点（挂在角色脚下的空物体）")]
    public Transform groundCheck;
    [Tooltip("脚底地面检测球体的半径")]
    public float groundCheckRadius = 0.2f;
    [Tooltip("被判定为地面的图层（需勾选 Ground 图层）")]
    public LayerMask groundLayer;

    [Header("三跑道移动")]
    [Tooltip("相邻两条跑道中心线之间的距离")]
    [Min(0.1f)] public float laneWidth = 2f;
    [Tooltip("切换一次跑道所需的平滑过渡时间（秒）")]
    [Min(0.01f)] public float laneChangeDuration = 0.35f;

    // 跑道索引：-1 = 左跑道，0 = 中间跑道，1 = 右跑道
    private int targetLane = 0;
    private float centerLaneX;          // 开局时的 X 坐标，作为中间跑道基准线
    private float laneChangeStartX;     // 本次换道开始时的 X 坐标
    private float laneChangeElapsed;    // 本次换道已经过的时间

    // 缓存自身组件，避免每帧重复 GetComponent
    private Rigidbody rb;
    private Animator animator;

    // 跳跃状态标记：在 Update 里检测按键，在 FixedUpdate 里施加物理力
    private bool isGrounded;
    private bool jumpRequested;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();

        // 以角色出生点的 X 坐标作为中间跑道（0 号跑道）的中心位置
        centerLaneX = transform.position.x;
        laneChangeStartX = centerLaneX;
        // 初始置为换道已完成状态，避免开局误触发换道插值
        laneChangeElapsed = laneChangeDuration;
    }

    private void Update()
    {
        // 游戏结束或暂停时，停止移动、换道与跳跃输入响应
        if (GameManager.Instance == null || GameManager.Instance.isGameOver || GameManager.Instance.isPaused)
        {
            return;
        }

        HandleLaneInput();
        UpdateMovement();
        UpdateGroundAndJumpInput();
    }

    /// <summary>
    /// 检测 A / D 键输入并触发左右换道。
    /// </summary>
    private void HandleLaneInput()
    {
        bool leftPressed = Input.GetKeyDown(KeyCode.A);
        bool rightPressed = Input.GetKeyDown(KeyCode.D);

        // 同时按下 A 和 D 时不换道，避免方向冲突
        if (leftPressed != rightPressed)
        {
            ChangeLane(leftPressed ? -1 : 1);
        }
    }

    /// <summary>
    /// 处理角色自动向前奔跑与左右换道的平滑位置插值，并同步动画参数。
    /// </summary>
    private void UpdateMovement()
    {
        // 1. 持续向前自动奔跑（沿自身 Z 轴正方向）
        animator.SetBool("isMoving", true);
        transform.Translate(Vector3.forward * (speedMove * ForwardSpeedScale) * Time.deltaTime);

        // 2. 平滑插值到目标跑道的 X 坐标
        float switchDuration = Mathf.Max(laneChangeDuration, 0.01f);
        laneChangeElapsed = Mathf.Min(laneChangeElapsed + Time.deltaTime, switchDuration);
        float laneProgress = laneChangeElapsed / switchDuration;

        Vector3 lanePosition = transform.position;
        lanePosition.x = Mathf.Lerp(laneChangeStartX, centerLaneX + targetLane * laneWidth, laneProgress);
        transform.position = lanePosition;

        // 同步“正在换道”动画状态
        animator.SetBool("isChangingLane", laneProgress < 1f);
    }

    /// <summary>
    /// 检测角色是否站在地面上，并响应空格键跳跃输入。
    /// </summary>
    private void UpdateGroundAndJumpInput()
    {
        // 在脚底检测点生成一个球体，检查是否与 Ground 图层的非触发器碰撞体接触
        if (groundCheck != null)
        {
            isGrounded = Physics.CheckSphere(
                groundCheck.position,
                groundCheckRadius,
                groundLayer,
                QueryTriggerInteraction.Ignore
            );
        }
        else
        {
            isGrounded = false;
        }

        // 只有在地面上按下空格键，才登记一次跳跃请求（实际施力在 FixedUpdate 中完成）
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            jumpRequested = true;
        }

        // 离地即视为处于跳跃/滞空状态
        animator.SetBool("isJumping", !isGrounded);
    }

    /// <summary>
    /// 切换到相邻跑道（direction = -1 向左，1 向右），并播放对应的侧跳动画。
    /// </summary>
    private void ChangeLane(int direction)
    {
        int nextLane = targetLane + direction;
        // 限制在左(-1)、中(0)、右(1)三条跑道范围内
        if (nextLane < -1 || nextLane > 1)
        {
            return;
        }

        targetLane = nextLane;
        laneChangeStartX = transform.position.x;
        laneChangeElapsed = 0f;

        // 按换道时长动态调整换道动画的播放倍速，使动画与位移同步
        animator.SetFloat("laneChangeSpeed", 1f / Mathf.Max(laneChangeDuration, 0.01f));
        animator.SetBool("isChangingLane", true);
        animator.ResetTrigger("changeLeft");
        animator.ResetTrigger("changeRight");
        animator.SetTrigger(direction < 0 ? "changeLeft" : "changeRight");
    }

    private void FixedUpdate()
    {
        if (GameManager.Instance == null || GameManager.Instance.isGameOver || GameManager.Instance.isPaused)
        {
            return;
        }

        // 刚体受力放在固定物理帧中执行，保证不同帧率下跳跃高度一致
        if (jumpRequested)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            jumpRequested = false;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (GameManager.Instance == null || GameManager.Instance.isGameOver)
        {
            return;
        }

        // 撞到障碍物：通知总管结束本局游戏
        if (other.CompareTag("Obstacle"))
        {
            GameManager.Instance.GameOver();
        }

        // 吃到金币（当前场景中金币预制体使用的 Tag 为 "Enemy"）：加分并隐藏金币以便跑道循环复用
        if (other.CompareTag("Enemy"))
        {
            GameManager.Instance.AddCoin(other.transform.position);
            other.gameObject.SetActive(false);
        }
    }
}

