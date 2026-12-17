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
    private Rigidbody runner;

    [Header("双倍星辉")]
    [Min(1f)] public float twinSeconds = 10f;
    public float TwinRemaining { get; private set; }
    public int Multiplier => TwinRemaining > 0 ? 2 : 1;

    [Header("晶风护盾")]
    [Min(.1f)] public float protectionSeconds = .94f;
    public Renderer ward;
    private MaterialPropertyBlock block;
    private static readonly int BurstId = Shader.PropertyToID("_Burst");
    public bool Shielded { get; private set; }
    public float Grace { get; private set; }
    public event Action Shattered;

    public float WindRemaining { get; private set; }
    public event Action<TreasureKind> Picked;

    private bool Running => GameManager.Instance && !GameManager.Instance.isPaused && !GameManager.Instance.isGameOver;

    private void Awake()
    {
        runner=GetComponent<Rigidbody>();
        block = new MaterialPropertyBlock();
        if (ward) ward.enabled = false;
    }

    /// <summary>同一时间最多带一面盾。破盾后给通过长车厢、相邻碰撞体留出时间。</summary>
    public bool Protect()
    {
        if (Grace > 0) return true;
        if (!Shielded) return false;
        Shielded = false;
        Grace = protectionSeconds;
        Shattered?.Invoke();
        return true;
    }

    public void GrantWard()
    {
        Shielded = true;
        ShowWard(0);
    }

    private void ShowWard(float burst)
    {
        if (!ward) return;
        ward.enabled = burst < 1;
        block.SetFloat(BurstId, burst);
        ward.SetPropertyBlock(block);
    }

    private void FixedUpdate()
    {
        if (!Running) return;
        TwinRemaining = Mathf.Max(0,TwinRemaining - Time.fixedDeltaTime);
        if (Grace > 0)
        {
            Grace = Mathf.Max(0, Grace - Time.fixedDeltaTime);
            if (!Shielded) ShowWard(Mathf.Clamp01((protectionSeconds-Grace)/.32f));
        }
        if (WindRemaining > 0)
        {
            WindRemaining = Mathf.Max(0, WindRemaining - Time.fixedDeltaTime);
            // 跑道对象池的星币共享标签。只扫描近身范围，避免吸走道具和障碍。
            int count = Physics.OverlapSphereNonAlloc((runner ? runner.position : transform.position) + Vector3.up*.75f,
                windRadius, coins, ~0, QueryTriggerInteraction.Collide);
            for(int i=0;i<count;i++)
            {
                Collider coin = coins[i];
                if (coin.CompareTag("Coin") && coin.TryGetComponent(out TreasurePickup pickup))
                    pickup.Attract(transform,runner);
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
            case TreasureKind.CrystalWard:
                GrantWard();
                break;
            case TreasureKind.TwinStars:
                TwinRemaining = twinSeconds;
                break;
            default: return;
        }
        other.gameObject.SetActive(false);
        Picked?.Invoke(pickup.kind);
    }
}
