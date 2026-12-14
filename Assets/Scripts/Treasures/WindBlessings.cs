using System;
using UnityEngine;

/// <summary>本局的祝福效果只挂在物理角色上，更换衣装不会重置剩余时间。</summary>
[DisallowMultipleComponent]
public sealed class WindBlessings : MonoBehaviour
{
    [Header("引风之羽")]
    [Min(1)] public float windSeconds = 8f;
    [Min(.5f)] public float windRadius = 5.6f;
    private readonly Collider[] coins = new Collider[64];

    public float WindRemaining { get; private set; }
    public event Action<TreasureKind> Picked;

    private bool Running => GameManager.Instance && !GameManager.Instance.isPaused && !GameManager.Instance.isGameOver;

    private void FixedUpdate()
    {
        if (!Running) return;
        if (WindRemaining > 0)
        {
            WindRemaining = Mathf.Max(0, WindRemaining - Time.fixedDeltaTime);
            // 跑道对象池的星币共享标签。只扫描近身范围，避免吸走道具和障碍。
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up*.75f,
                windRadius, coins, ~0, QueryTriggerInteraction.Collide);
            for(int i=0;i<count;i++)
            {
                Collider coin = coins[i];
                if (coin.CompareTag("Coin") && coin.TryGetComponent(out TreasurePickup pickup))
                    pickup.Attract(transform);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!Running || !other.CompareTag("Item") || !other.gameObject.activeInHierarchy ||
            !other.TryGetComponent(out TreasurePickup pickup)) return;
        switch (pickup.kind)
        {
            case TreasureKind.WindFeather:
                WindRemaining = windSeconds;
                break;
            default: return;
        }
        other.gameObject.SetActive(false);
        Picked?.Invoke(pickup.kind);
    }
}
