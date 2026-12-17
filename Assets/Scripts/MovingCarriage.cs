using UnityEngine;

/// <summary>
/// 迎面移动商队篷车控制器：
/// 当玩家接近到激活距离内时沿世界 -Z 方向迎面驶来，同时驱动前后车轮向前滚动；
/// 响应游戏暂停/结束刹停，驶过玩家身后一定距离后自动隐藏，并支持对象池复用重置。
/// </summary>
public class MovingCarriage : MonoBehaviour
{
    [Header("移动设置")]
    [Tooltip("沿世界 -Z 方向迎面驶来的速度（m/s）")]
    [Min(0f)] public float moveSpeed = 6f;

    [Tooltip("玩家与篷车 Z 轴距离小于等于该值时才开始发动（防止远处跑道刚生成就提前开走）")]
    [Min(0f)] public float activationDistance = 42f;

    [Tooltip("驶过玩家身后超过该距离后自动停止移动并隐藏")]
    [Min(0f)] public float despawnBehindDistance = 15f;

    [Header("车轮设置")]
    [Tooltip("车轮在场景中的滚动半径（米）")]
    [Min(.02f)] public float wheelRadius = .42f;

    [Tooltip("前轮子物体（留空时自动查找 Wheels_Front）")]
    public Transform wheelsFront;

    [Tooltip("后轮子物体（留空时自动查找 Wheels_Rear）")]
    public Transform wheelsRear;

    private Transform player;
    private Rigidbody chassis, runner;
    private float axleOrigin;
    // 活动区的车只在本小节驶出。回收后重新绑定时一并恢复预制体的普通激活距离。
    private float wakeAt;
    private bool hasActivated;
    private bool hasDespawned;

    /// <summary>当前是否已进入行驶激活状态（只读，便于调试与测试）。</summary>
    public bool HasActivated => hasActivated;

    /// <summary>是否已驶过玩家身后并自动停用（只读，便于调试与测试）。</summary>
    public bool HasDespawned => hasDespawned;

    private void Awake()
    {
        CacheWheelReferences();
        // 独立的运动学刚体负责碰撞，渲染时再与角色用同样的插值。只在首次取用预制体时创建。
        if (!TryGetComponent(out chassis)) chassis=gameObject.AddComponent<Rigidbody>();
        chassis.useGravity=false;
        chassis.isKinematic=true;
        chassis.interpolation=RigidbodyInterpolation.Interpolate;
        axleOrigin=transform.position.z;
    }

    /// <summary>
    /// 对象池复用重置接口：绑定玩家引用并恢复待机未激活状态。
    /// </summary>
    public void Initialize(Transform playerTransform,float localActivation=0)
    {
        CacheWheelReferences();
        player = playerTransform;
        runner = player ? player.GetComponent<Rigidbody>() : null;
        // 出池前先按新路段重新定位。避免把上一趟的坐标插值到新路段去。
        axleOrigin=transform.position.z;
        if (chassis) chassis.position=transform.position;
        wakeAt=localActivation>0 ? localActivation : activationDistance;
        hasActivated = false;
        hasDespawned = false;

        if (wheelsFront != null)
        {
            wheelsFront.localRotation = Quaternion.identity;
        }
        if (wheelsRear != null)
        {
            wheelsRear.localRotation = Quaternion.identity;
        }
    }

    private void CacheWheelReferences()
    {
        if (wheelsFront == null)
        {
            wheelsFront = transform.Find("Wheels_Front");
        }
        if (wheelsRear == null)
        {
            wheelsRear = transform.Find("Wheels_Rear");
        }
    }

    private void FixedUpdate()
    {
        // 游戏暂停或结束时立即刹停移动与车轮滚动
        if (GameManager.Instance != null && (GameManager.Instance.isGameOver || GameManager.Instance.isPaused))
        {
            return;
        }

        if (hasDespawned)
        {
            return;
        }

        // 若未通过 Initialize 绑定玩家，兜底查找一次场景中的玩家对象
        if (player == null)
        {
            PlayerControlScript controller = FindObjectOfType<PlayerControlScript>();
            if (controller != null)
            {
                player = controller.transform;
                runner = controller.GetComponent<Rigidbody>();
            }
            else
            {
                return;
            }
        }

        // 同一个固定步决定起步、会车和回收，低帧率时多次物理步之间也保持每秒六米的车速。
        float deltaZ = chassis.position.z - (runner ? runner.position.z : player.position.z);

        // 尚未发动：等待玩家接近到 activationDistance 以内再启动
        if (!hasActivated)
        {
            if (deltaZ <= (wakeAt>0 ? wakeAt : activationDistance) && deltaZ >= -despawnBehindDistance)
            {
                hasActivated = true;
            }
            else
            {
                return;
            }
        }

        // 已驶过玩家身后超过安全回收距离：停止移动并隐藏（等待所属跑道统一回收到对象池）
        if (-deltaZ > despawnBehindDistance)
        {
            hasDespawned = true;
            gameObject.SetActive(false);
            return;
        }

        chassis.MovePosition(chassis.position+Vector3.back*(moveSpeed*Time.fixedDeltaTime));
    }

    private void LateUpdate()
    {
        if (!hasActivated || hasDespawned) return;
        // 车轮随画面上实际插值后的里程转动。用绝对角度避免浮点误差在多帧内累积。
        float angle=(transform.position.z-axleOrigin)/Mathf.Max(.02f,wheelRadius)*Mathf.Rad2Deg;
        Quaternion spin=Quaternion.AngleAxis(angle,Vector3.right);
        if (wheelsFront) wheelsFront.localRotation=spin;
        if (wheelsRear) wheelsRear.localRotation=spin;
    }
}
