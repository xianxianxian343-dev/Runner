using UnityEngine;

/// <summary>
/// 跑道坐标和腾空运动由固定物理帧统一推进，渲染帧负责读输入与混合荧的原地动作。
/// 不让动作根节点推动角色，换装也不会修改碰撞、进度或车道。
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public sealed class PlayerControlScript : MonoBehaviour
{
    [Header("跑道")]
    [Tooltip("保留原工程的速度量纲，实际米速为此值的一半")]
    [Min(1)] public float speedMove = 20f;
    [Min(.1f)] public float laneWidth = 2f;
    [Min(.05f)] public float laneChangeDuration = .30f;

    [Header("腾空与地面")]
    [Min(1)] public float jumpForce = 7.35f;
    [Min(1)] public float gravity = 18f;
    public LayerMask groundLayer = 1 << 3;

    [Header("主角")]
    public TravelerModel traveler;

    private Rigidbody driver;
    private float centerX, startZ;
    private int direction;
    private float laneOrigin, laneElapsed;
    private float verticalSpeed, jumpBuffer, airTime;
    private float landTime, runPhase, endTime;
    private bool wasOnRamp;

    public int Lane { get; private set; }
    public bool Grounded { get; private set; } = true;
    public float Speed => speedMove * .5f;
    public float Distance => Mathf.Max(0, driver.position.z - startZ);
    public float VerticalSpeed => verticalSpeed;
    private bool Running => GameManager.Instance && !GameManager.Instance.isGameOver && !GameManager.Instance.isPaused;
    private float LaneProgress => Mathf.Clamp01(laneElapsed / laneChangeDuration);

    private void Awake()
    {
        driver = GetComponent<Rigidbody>();
        centerX = laneOrigin = driver.position.x;
        startZ = driver.position.z;
        laneElapsed = laneChangeDuration;
        driver.isKinematic = true;
        driver.useGravity = false;
        driver.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Update()
    {
        if (!Running) return;
        bool left = Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
        bool right = Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
        if (left != right) ChangeLane(left ? -1 : 1);
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) ||
            Input.GetKeyDown(KeyCode.UpArrow)) Jump();
    }

    /// <summary>允许连续按键和中途反向，过渡起点取当下真实位置。</summary>
    public void ChangeLane(int delta)
    {
        if (!Running || (delta != -1 && delta != 1)) return;
        int next = Mathf.Clamp(Lane + delta, -1, 1);
        if (next == Lane) return;
        Lane = next;
        direction = delta;
        laneOrigin = driver.position.x;
        laneElapsed = 0;
    }

    // 落地前约一成秒按下的跳跃不丢失。离地后不反复施加向上冲量。
    public void Jump()
    {
        if (Running) jumpBuffer = .12f;
    }

    private void FixedUpdate()
    {
        if (!Running) return;
        float dt = Time.fixedDeltaTime;
        laneElapsed = Mathf.Min(laneElapsed + dt, laneChangeDuration);
        landTime = Mathf.Max(0, landTime - dt);
        var p = driver.position;
        p.x = Mathf.SmoothStep(laneOrigin, centerX + Lane * laneWidth, LaneProgress);
        p.z += Speed * dt;
        if (jumpBuffer > 0 && Grounded)
        {
            verticalSpeed = jumpForce;
            jumpBuffer = 0;
            Grounded = false;
            airTime = 0;
        }
        jumpBuffer = Mathf.Max(0, jumpBuffer - dt);
        MoveVertically(ref p, dt);
        driver.MovePosition(p);
    }

    private void MoveVertically(ref Vector3 p, float dt)
    {
        // 从上次脚底位置上方取样，检测距离覆盖一整帧的下降量，避免高速下落穿地。
        float step = .30f;
        float dy = verticalSpeed * dt - .5f * gravity * dt * dt;
        bool floor = Physics.Raycast(p + Vector3.up * step, Vector3.down, out var hit,
            step + Mathf.Max(.10f, -dy + .025f), groundLayer, QueryTriggerInteraction.Ignore);
        if (floor && hit.normal.y > .55f && (Grounded || (verticalSpeed <= 0 && p.y + dy <= hit.point.y + .015f)))
        {
            if (!Grounded) landTime = .16f;
            p.y = hit.point.y;
            Grounded = true;
            wasOnRamp = hit.normal.z < -.15f;
            verticalSpeed = 0;
            airTime = 0;
            return;
        }
        if (Grounded && wasOnRamp)
        {
            // 从斜坡上沿自然抛出。下一切片的落地点由生成器留空。
            verticalSpeed = 3.1f;
            dy = verticalSpeed * dt - .5f * gravity * dt * dt;
            airTime = .24f;
        }
        Grounded = false;
        wasOnRamp = false;
        p.y += dy;
        verticalSpeed -= gravity * dt;
        airTime += dt;
    }

    private void LateUpdate()
    {
        var game = GameManager.Instance;
        if (!game || game.isPaused || !traveler) return;
        float dt = Time.deltaTime;
        float step = LaneProgress;
        float bank = !Grounded && step < 1 ? direction * Mathf.Sin(step * Mathf.PI) : 0;
        traveler.transform.localRotation = Quaternion.Euler(0, 14 * bank, -12 * bank);
        runPhase = Mathf.Repeat(runPhase + dt * Speed / 4.9f, 1);
        if (game.isGameOver)
        {
            endTime += dt;
            traveler.Sample(TravelerMotion.Stumble, endTime / .867f, dt, .1f);
        }
        else if (!Grounded)
        {
            traveler.Sample(TravelerMotion.Jump, airTime * gravity / (2 * jumpForce), dt);
        }
        else if (step < 1)
        {
            traveler.Sample(direction < 0 ? TravelerMotion.Left : TravelerMotion.Right, step, dt, .055f);
            // 与左右跨步最后的支撑腿接上，减轻回到跑步时的脚部滑动。
            runPhase = step * 11f / 16f + (direction < 0 ? .5f : 0);
        }
        else if (landTime > 0)
        {
            traveler.Sample(TravelerMotion.Land, 1 - landTime / .16f, dt, .04f);
            runPhase = .5f + (1 - landTime / .16f) * .18f;
        }
        else traveler.Sample(TravelerMotion.Run, runPhase, dt);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!Running) return;
        if (other.CompareTag("Obstacle"))
        {
            GameManager.Instance.GameOver();
        }
        else if (other.CompareTag("Coin") && other.gameObject.activeInHierarchy)
        {
            other.gameObject.SetActive(false);
            GameManager.Instance.AddCoin(other.transform.position);
        }
    }
}
