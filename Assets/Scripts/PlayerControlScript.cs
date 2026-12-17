using UnityEngine;

/// <summary>
/// 跑道坐标和腾空运动由固定物理帧统一推进，渲染帧负责读输入与混合荧的原地动作。
/// 角色的位移由物理驱动，骨骼负责视觉姿态。
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public sealed class PlayerControlScript : MonoBehaviour
{
    [Header("跑道")]
    [Tooltip("保留原工程的速度量纲，实际米速为此值的一半")]
    [Min(1)] public float speedMove = 20f;
    [Min(.1f)] public float laneWidth = 2f;
    [Tooltip("开局两段维持原速，之后按里程平滑提速")]
    [Range(1,1.35f)] public float topPace = 1.28f;
    [Min(160)] public float fullSpeedMetres = 800;
    [Min(.05f)] public float laneChangeDuration = .30f;

    [Header("腾空与地面")]
    [Min(1)] public float jumpForce = 7.35f;
    [Min(1)] public float gravity = 18f;
    public LayerMask groundLayer = 1 << 3;

    [Header("下滑与速降")]
    [Min(.3f)] public float rollDuration = .70f;
    [Min(.3f)] public float rollHeight = .94f;
    [Min(1f)] public float diveSpeed = 10f;

    [Header("主角")]
    public TravelerModel traveler;

    private readonly RunnerSwipe swipe = new RunnerSwipe();
    private Rigidbody driver;
    private WindBlessings blessings;
    public RunnerGlide Glider { get; private set; }
    public float LaneCenter => centerX + Lane * laneWidth;
    private float centerX, startZ;
    private int direction;
    private float laneOrigin, laneElapsed;
    private float verticalSpeed, jumpBuffer, airTime;
    private float landTime, runPhase, endTime;
    private bool wasOnRamp, downRequested;
    private float rollTime, diveTime;
    private BoxCollider hitBox;
    private Vector3 standingSize, standingCenter;
    private readonly Collider[] headHits = new Collider[16];

    public bool Rolling { get; private set; }
    public bool Diving { get; private set; }
    public Vector3 LastDivePoint { get; private set; } = Vector3.back*100;

    public int Lane { get; private set; }
    public bool Grounded { get; private set; } = true;
    // 破风加速与原里程加速共用空间尺度，跳跃、换道的落点不会被额外速度拉长。
    private float RoadPace => Mathf.SmoothStep(1,topPace,Mathf.InverseLerp(80,fullSpeedMetres,Distance));
    public float Pace => RoadPace * (1f+TrialWind+(Glider && Glider.Rushing ? .34f : .32f*Tailwind));
    // 即将消失的风门加成不参加预估。长串空中星币按整次飞行都能保持的速度铺设。
    public float CruiseSpeed => speedMove*.5f*RoadPace*(1f+TrialWind);
    private float TrialWind => GameManager.Instance ? GameManager.Instance.Trial?.Wind ?? 0 : 0;
    public float Tailwind => GameManager.Instance ? GameManager.Instance.Journey?.Draft ?? 0 : 0;
    public float Speed => speedMove * .5f * Pace;
    public float Distance => driver ? Mathf.Max(0, driver.position.z - startZ) : 0;
    public float VerticalSpeed => verticalSpeed;
    private bool Running => GameManager.Instance && !GameManager.Instance.isGameOver &&
                            !GameManager.Instance.isPaused && GameManager.Instance.Trial?.Finished!=true;
    private float LaneProgress => Mathf.Clamp01(laneElapsed / laneChangeDuration);

    private void Awake()
    {
        driver = GetComponent<Rigidbody>();
        blessings = GetComponent<WindBlessings>();
        Glider = GetComponent<RunnerGlide>();
        hitBox = GetComponent<BoxCollider>();
        standingSize = hitBox.size;
        standingCenter = hitBox.center;
        centerX = laneOrigin = driver.position.x;
        startZ = driver.position.z;
        laneElapsed = laneChangeDuration;
        driver.isKinematic = true;
        driver.useGravity = false;
        driver.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private bool launchTap, dashTap;

    // 按钮点击只登记意图。帧末与按键合并，触屏和键盘同时按同一能力也只触发一次。
    public void TapGlide()
    {
        if (GameManager.Instance && GameManager.Instance.AcceptsControls) launchTap=true;
    }

    public void TapRush()
    {
        if (GameManager.Instance && GameManager.Instance.AcceptsControls) dashTap=true;
    }

    private void ReadControls(GameManager game)
    {
        bool launch=launchTap, dash=dashTap;
        launchTap=dashTap=false;
        if (!game || !game.AcceptsControls) { swipe.Reset(); return; }
        if (Glider && (launch || Input.GetKeyDown(KeyCode.F))) Glider.Request();
        if (Glider && (dash || Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))) Glider.Rush();
        var gesture = swipe.Poll();
        bool left = gesture.x < 0 || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
        bool right = gesture.x > 0 || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
        if (left != right) ChangeLane(left ? -1 : 1);
        if (gesture.y > 0 || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) ||
            Input.GetKeyDown(KeyCode.UpArrow)) Jump();
        if (gesture.y < 0 || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) Down();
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

    /// <summary>地面下滑，空中速降。输入只登记一次，在物理帧里处理。</summary>
    public void Down()
    {
        if (Running && !Diving && !Rolling) downRequested = true;
    }

    private void BeginRoll()
    {
        Diving = false;
        Rolling = true;
        if (AudioManager.Instance) AudioManager.Instance.Roll();
        rollTime = landTime = 0;
        float height = Mathf.Min(rollHeight, standingSize.y);
        // 固定碰撞盒下边缘，避免缩放整个角色，亦避免丢失地面金币。
        hitBox.size = new Vector3(standingSize.x, height, standingSize.z);
        hitBox.center = standingCenter - Vector3.up * ((standingSize.y - height) * .5f);
    }

    private bool CanStand()
    {
        // 只测即将恢复的上半部分。障碍是触发器，路面和金币不能阻止起身。
        float half = (standingSize.y - hitBox.size.y) * .5f;
        Vector3 center = driver.position + standingCenter + Vector3.up * (hitBox.size.y * .5f);
        int count = Physics.OverlapBoxNonAlloc(center,
            new Vector3(standingSize.x * .5f, half, standingSize.z * .5f + .025f),
            headHits, Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; ++i)
            if (headHits[i].CompareTag("Obstacle")) return false;
        return true;
    }

    private void UpdateRoll(float dt)
    {
        if (downRequested)
        {
            downRequested = false;
            jumpBuffer = 0;
            if (Grounded) BeginRoll();
            else
            {
                Diving = true;
                diveTime = 0;
                verticalSpeed = Mathf.Min(verticalSpeed, -diveSpeed);
            }
        }
        if (Diving) diveTime += dt;
        if (!Rolling) return;
        rollTime += dt;
        bool wantsJump = jumpBuffer > 0 && rollTime > .33f;
        if (rollTime < rollDuration * .83f && !wantsJump) return;
        if (!CanStand())
        {
            // 在门下可以多保持片刻。离开后再接起身动作。
            rollTime = Mathf.Min(rollTime, rollDuration * .83f);
            return;
        }
        if (rollTime < rollDuration && !wantsJump) return;
        Rolling = false;
        hitBox.size = standingSize;
        hitBox.center = standingCenter;
        runPhase = 0;
    }

    private void FixedUpdate()
    {
        if (!Running)
        {
            // 终点后仍跟随收步，位置只作用于演出，不再采样或拾取。
            var game=GameManager.Instance;
            if (game && !game.isGameOver && game.Trial?.Finished==true && !game.isPaused)
            {
                var end=driver.position;
                end.z+=Time.fixedDeltaTime*Speed*(1-game.Trial.Coast);
                if (!Grounded && !(Glider && Glider.Flying)) MoveVertically(ref end,Time.fixedDeltaTime*Pace);
                driver.MovePosition(end);
            }
            return;
        }
        // 加速后以行进距离推进跨步、抛物线和翻滚，避免跳跃窗口漂离引导星币。
        // 道具、滑翔与保护持续时间则始终采用真实的游戏秒。
        float seconds = Time.fixedDeltaTime;
        float dt = seconds * Pace;
        laneElapsed = Mathf.Min(laneElapsed + dt, laneChangeDuration);
        landTime = Mathf.Max(0, landTime - dt);
        var p = driver.position;
        p.x = Mathf.SmoothStep(laneOrigin, centerX + Lane * laneWidth, LaneProgress);
        p.z += Speed * seconds;
        if (Glider && Glider.Step(ref p,seconds,downRequested))
        {
            Grounded = wasOnRamp = false;
            verticalSpeed = jumpBuffer = landTime = 0;
            airTime = .44f;
            CommitPosition(p);
            return;
        }
        GuardRampSide(ref p);
        UpdateRoll(dt);
        if (jumpBuffer > 0 && Grounded && !Rolling)
        {
            verticalSpeed = jumpForce;
            if (AudioManager.Instance) AudioManager.Instance.Jump();
            jumpBuffer = 0;
            Grounded = false;
            airTime = 0;
        }
        jumpBuffer = Mathf.Max(0, jumpBuffer - dt);
        MoveVertically(ref p, dt);
        CommitPosition(p);
    }

    // 在物理轨迹上采样委托目标，避免靠插值后的渲染位置漏掉窄门。
    private void CommitPosition(Vector3 p)
    {
        driver.MovePosition(p);
        GameManager.Instance.Journey?.Step(p);
        GameManager.Instance.Trial?.Step(p,Time.fixedDeltaTime);
    }

    /// <summary>被上升气流托起时恢复站立碰撞盒，避免地面翻滚带进空中。</summary>
    public void RideCurrent(Vector3 p,float endZ)
    {
        if (!Glider || !Running) return;
        Rolling=Diving=downRequested=Grounded=wasOnRamp=false;
        hitBox.size=standingSize;
        hitBox.center=standingCenter;
        verticalSpeed=jumpBuffer=landTime=0;
        Glider.Ride(p,endZ);
    }

    // 跳台侧壁比普通踏步高，贴近时直接横切会钻到斜板下面。
    // 保留玩家想去的车道，在板侧短暂直行，越过末端或跃上坡面后继续平滑换道。
    // 正面跑上跳台仍使用下方贴地采样，空中高于板面的动作也不受限。
    private void GuardRampSide(ref Vector3 p)
    {
        var previous = driver.position;
        float dx = p.x - previous.x;
        if (wasOnRamp || Mathf.Abs(dx)<.0001f) return;
        const float rise=2.2f;
        // 侧边还要给摆动的手臂和裙摆留出余量。
        Vector3 edge=p + Vector3.right * (Mathf.Sign(dx)*(hitBox.size.x*.5f+.22f));
        if (!Physics.Raycast(edge+Vector3.up*rise,Vector3.down,out var hit,rise-.30f,
            groundLayer,QueryTriggerInteraction.Ignore) || hit.normal.z>=-.15f || hit.normal.y<=.55f) return;
        p.x = laneOrigin = previous.x;
        laneElapsed = 0;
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
            if (Glider) Glider.TouchDown();
            if (Diving)
            {
                // 只在空中速降真正触地时记录。普通滚动以及在法阵上方掠过都不算命中。
                LastDivePoint = new Vector3(p.x,hit.point.y,p.z);
                BeginRoll();
            }
            else if (!Grounded) landTime = .16f;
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
        ReadControls(game);
        if (!game || game.isPaused || !traveler) return;
        float dt = Time.deltaTime;
        float step = LaneProgress;
        float bank = !Grounded && step < 1 ? direction * Mathf.Sin(step * Mathf.PI) : 0;
        traveler.transform.localRotation = Quaternion.Euler(0, 14 * bank, -12 * bank);
        if (Glider) Glider.Pose(traveler.transform.localRotation,dt);
        runPhase = Mathf.Repeat(runPhase + dt * Speed / 4.9f, 1);
        if (game.isGameOver || game.Trial?.Coast>.48f)
        {
            endTime += dt;
            if (game.Trial!=null && game.Trial.Finished && Glider && Glider.Flying)
                traveler.Sample(TravelerMotion.Glide,endTime/1.6f,dt,.16f);
            else if (game.Practicing && game.Journey.Done || game.Trial!=null && game.Trial.Finished)
                traveler.Sample(TravelerMotion.Idle,endTime/3.2f,dt,.18f);
            else traveler.Sample(TravelerMotion.Stumble,endTime / .867f,dt,.1f);
        }
        else if (Glider && Glider.Flying)
        {
            traveler.Sample(TravelerMotion.Glide,Glider.AnimationPhase,dt,.16f);
        }
        else if (Rolling)
        {
            traveler.Sample(TravelerMotion.Roll, rollTime / rollDuration, dt, .045f);
        }
        else if (Diving)
        {
            traveler.Sample(TravelerMotion.Dive, diveTime / .135f, dt, .032f);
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
            GameManager.Instance.Journey?.ObstructedAt(other.bounds.center.z);
            if (Glider && Glider.Rushing) { Glider.BreakThrough(other); return; }
            if (Glider && Glider.Protected) return;
            if (!blessings || !blessings.Protect()) GameManager.Instance.GameOver();
        }
        else if (other.CompareTag("Coin") && other.gameObject.activeInHierarchy)
        {
            other.gameObject.SetActive(false);
            GameManager.Instance.AddCoin(other.transform.position);
        }
    }
}
