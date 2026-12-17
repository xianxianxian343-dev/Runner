using UnityEngine;

/// <summary>翼骨绕肩胛展开，角色侧倾由整个翼架跟随。两翼在滑翔中保留轻微弹性起伏。</summary>
public sealed class BreezeWings : MonoBehaviour
{
    public Transform left, right;

    private static readonly int DyeId = Shader.PropertyToID("_Dye");
    private MaterialPropertyBlock ink;

    /// <summary>只写当前双翼。星币、道具和其他试穿实例仍可共用原切面材质。</summary>
    public void Dye(WindItem finish)
    {
        // 落日、鸢尾、雪晴和九章花冠沿用连续色号 1 至 4。切回原色时也要清掉旧染色。
        if (finish != WindItem.Breeze && finish < WindItem.Dusk) return;
        if (finish == WindItem.Breeze && ink == null) return;
        int dye = finish == WindItem.Breeze ? 0 : 1 + (int)finish - (int)WindItem.Dusk;
        if (ink == null) ink = new MaterialPropertyBlock();
        foreach (var piece in GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!piece.sharedMaterial || !piece.sharedMaterial.HasProperty(DyeId)) continue;
            piece.GetPropertyBlock(ink);
            ink.SetFloat(DyeId,dye);
            piece.SetPropertyBlock(ink);
        }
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
