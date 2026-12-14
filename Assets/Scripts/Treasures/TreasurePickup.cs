using UnityEngine;

public enum TreasureKind { StarCoin, WindFeather, CrystalWard, TwinStars }

/// <summary>保持拾取范围稳定，仅让美术子节点悬浮。每段跑道回收时由原对象池复用。</summary>
[DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
public sealed class TreasurePickup : MonoBehaviour
{
    public TreasureKind kind;
    public Transform art;
    private bool IsCoin => kind == TreasureKind.StarCoin;

    private void Update()
    {
        if (GameManager.Instance && GameManager.Instance.isGameOver) return;
        float phase = Time.time * 3.5f + transform.position.z * .42f;
        art.localPosition = Vector3.up * ((IsCoin ? .054f : .11f) * Mathf.Sin(phase));
        // 控制摆幅，避免硬币侧对玩家时完全看不见。
        art.localRotation = Quaternion.Euler(10f, (IsCoin ? 32f : 18f)*Mathf.Sin(phase*.68f),0);
    }
}
