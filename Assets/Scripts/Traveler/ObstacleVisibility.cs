using UnityEngine;

/// <summary>荧通过门洞或穿过护盾抵消的高障碍后，避免跟拍镜头钻进模型。</summary>
public sealed class ObstacleVisibility : MonoBehaviour
{
    private Renderer[] parts;
    private Transform runner;
    private BoxCollider obstacle;
    private bool hidden;

    public void Bind(Transform target,BoxCollider box)
    {
        runner = target;
        obstacle = box;
        parts = GetComponentsInChildren<Renderer>(true);
    }

    private void LateUpdate()
    {
        if (hidden || !runner || !obstacle) return;
        float behind = runner.position.z-transform.position.z;
        if (behind < -3 || behind > 7) return;
        Bounds bounds = obstacle.bounds;
        Vector3 p = runner.position;
        // 只处理已穿过近端的同道遮挡物。其它车道、迎面的障碍和所有物理判定保持原样。
        if (p.z < bounds.min.z+.17f || Mathf.Abs(p.x-bounds.center.x) > bounds.extents.x+.37f) return;
        hidden = true;
        foreach (var part in parts) part.forceRenderingOff = true;
    }

    private void OnDisable()
    {
        if (!hidden) return;
        foreach (var part in parts)
            if (part) part.forceRenderingOff = false;
        hidden = false;
    }
}
