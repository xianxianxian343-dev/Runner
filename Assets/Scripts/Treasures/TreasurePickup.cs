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
    private float flight, duration;

    private void OnEnable()
    {
        collector = null;
        art.localPosition = Vector3.zero;
    }

    public void Attract(Transform destination)
    {
        if (collector || !IsCoin) return;
        collector = destination;
        flight = 0;
        start = art.position;
        duration = Mathf.Clamp(Vector3.Distance(start,destination.position) * .052f,.08f,.26f);
    }

    private void Fly()
    {
        // 只移动显示节点，静态触发器和对象池的锚点仍留在原位置。
        flight = Mathf.Min(1,flight + Time.deltaTime / duration);
        Vector3 destination = collector.position + .76f * Vector3.up;
        art.position = Vector3.Lerp(start,destination,flight*flight)
                     + Vector3.up * (Mathf.Sin(flight * Mathf.PI)*.31f);
        if (flight < 1) return;
        gameObject.SetActive(false);
        GameManager.Instance.AddCoin(destination);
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
