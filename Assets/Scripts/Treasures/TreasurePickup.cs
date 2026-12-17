using UnityEngine;

public enum TreasureKind { StarCoin, WindFeather, CrystalWard, TwinStars }

/// <summary>保持拾取范围稳定，仅让美术子节点悬浮。每段跑道回收时由原对象池复用。</summary>
[DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
public sealed class TreasurePickup : MonoBehaviour
{
    public TreasureKind kind;
    public Transform art;
    private bool IsCoin => kind == TreasureKind.StarCoin;

    private Transform collector;
    private Vector3 start;
    private Rigidbody body;
    private float duration;
    private double attractedAt;

    // 发光片在 56 米外已由 Glow.shader 淡出。给斜视和相机跟随留出余量再停更远景。
    private const float StillRange = 76, FullRange = 56;
    private Renderer halo;
    private float nextLook;

    private void Awake()
    {
        if (!IsCoin || !art) return;
        var glow = art.Find("Halo");
        if (glow) halo = glow.GetComponent<Renderer>();
    }

    private void OnEnable()
    {
        collector = null;
        body = null;
        nextLook = 0;
        art.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(10,0,0));
        if (halo) halo.enabled = true;
    }

    public void Attract(Transform destination,Rigidbody driver=null)
    {
        if (collector || !IsCoin) return;
        collector = destination;
        // 磁吸和复用不受上一次远景采样时刻影响。
        nextLook = 0;
        if (halo) halo.enabled = true;
        body = driver;
        start = art.position;
        attractedAt = Time.fixedTimeAsDouble;
        // 只用静态锚点和物理位置决定到达时间。显示节点的悬浮和相机帧率不参与计分。
        duration = Mathf.Clamp(Vector3.Distance(transform.position,Target)*.052f,.08f,.26f);
    }

    private Vector3 Target => body ? body.position : collector.position;

    private void FixedUpdate()
    {
        if (!collector || Time.fixedTimeAsDouble-attractedAt+1e-6<duration) return;
        var game=GameManager.Instance;
        if (!game || game.isPaused || game.isGameOver || game.Trial?.Finished==true) return;
        // 主角如果已直接捡到，整枚星币已停用，不会再次进入这里。
        Vector3 point=Target+Vector3.up*.76f;
        gameObject.SetActive(false);
        game.AddCoin(point);
    }

    private void Fly()
    {
        // 只插值外观，静态触发器和对象池的锚点仍留在原位置。
        float flight=Mathf.Clamp01((float)(Time.timeAsDouble-attractedAt)/duration);
        Vector3 destination=collector.position+Vector3.up*.76f;
        art.position=Vector3.Lerp(start,destination,flight*flight)
                    +Vector3.up*(Mathf.Sin(flight*Mathf.PI)*.31f);
    }

    private void Update()
    {
        // 暂停指令可能在本帧早于吸币到达。先冻结飞行进度，防止物件已经隐藏、计分却被拒绝。
        var game = GameManager.Instance;
        if (game && (game.isPaused || game.isGameOver)) return;
        float now = Time.time;
        if (now < nextLook) return;
        float z = transform.position.z;
        float swing = 1;
        if (IsCoin && !collector && game && game.Player)
        {
            float ahead = z - game.Player.transform.position.z;
            if (ahead > StillRange)
            {
                // 远处保持正面轮廓，触发器仍照常工作。按高于最大跑速的 30 米/秒预留唤醒时间。
                if (halo && halo.enabled) halo.enabled = false;
                nextLook = now + Mathf.Min(.8f,(ahead-StillRange)/30f);
                return;
            }
            if (halo && !halo.enabled) halo.enabled = true;
            swing = Mathf.SmoothStep(0,1,Mathf.InverseLerp(StillRange,FullRange,ahead));
        }
        // 全部近景由同一时钟定相，软启动摆幅，没有从对象池里带回的陈旧朝向。
        float phase = now * 3.5f + z * .42f;
        var spin = Quaternion.Euler(10f,(IsCoin ? 32f : 18f)*swing*Mathf.Sin(phase*.68f),0);
        if (collector)
        {
            Fly();
            art.localRotation = spin;
        }
        else
        {
            float lift = (IsCoin ? .054f : .11f)*swing*Mathf.Sin(phase);
            art.SetLocalPositionAndRotation(Vector3.up*lift,spin);
        }
    }
}
