using UnityEngine;

/// <summary>翼骨绕肩胛展开，角色侧倾由整个翼架跟随。两翼在滑翔中保留轻微弹性起伏。</summary>
public sealed class BreezeWings : MonoBehaviour
{
    public Transform left, right;

    /// <summary>只有这两只翅膀采用染色参数，场景里共用切面材质的星币和道具保持原色。</summary>
    public void Dye(WindItem finish)
    {
        if (finish==WindItem.Breeze) return;
        var ink = new MaterialPropertyBlock();
        ink.SetFloat("_Dye",1 + (int)finish - (int)WindItem.Dusk);
        foreach (Renderer piece in GetComponentsInChildren<Renderer>(true))
            piece.SetPropertyBlock(ink);
    }

    public void Pose(float open, float phase, Quaternion tilt)
    {
        float flap = 3.4f * Mathf.Sin(phase * Mathf.PI * 2 + .5f);
        float fold = 1 - open;
        transform.localRotation = tilt;
        transform.localPosition = new Vector3(0,1.146f + .026f * Mathf.Cos(phase * Mathf.PI * 2),.009f);
        transform.localScale = Vector3.one * Mathf.Lerp(.15f,1,open);
        left.localRotation = Quaternion.Euler(0,-fold * 48,fold * 39 - flap);
        right.localRotation = Quaternion.Euler(0,fold * 48,-fold * 39 + flap);
    }
}
