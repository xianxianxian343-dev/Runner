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

    private void OnEnable()
    {
        collector = null;
        body = null;
        art.localPosition = Vector3.zero;
    }

    public void Attract(Transform destination,Rigidbody driver=null)
    {
        if (collector || !IsCoin) return;
        collector = destination;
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
        float phase = Time.time * 3.5f + transform.position.z * .42f;
        if (collector) Fly();
        else art.localPosition = Vector3.up * ((IsCoin ? .054f : .11f) * Mathf.Sin(phase));
        // 控制摆幅，避免硬币侧对玩家时完全看不见。
        art.localRotation = Quaternion.Euler(10f, (IsCoin ? 32f : 18f)*Mathf.Sin(phase*.68f),0);
    }
}
