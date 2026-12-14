using UnityEngine;

/// <summary>沿原模型的叶轮中心转动，使用游戏时间，暂停时风车也停止。</summary>
public sealed class WindmillSails : MonoBehaviour
{
    [Range(0,80)] public float degreesPerSecond = 31;
    private void Update()
    {
        if (GameManager.Instance && GameManager.Instance.isGameOver) return;
        transform.Rotate(0,0,degreesPerSecond * Time.deltaTime,Space.Self);
    }
}
