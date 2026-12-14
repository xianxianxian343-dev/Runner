using UnityEngine;

/// <summary>翼骨绕肩胛展开，角色侧倾由整个翼架跟随。两翼在滑翔中保留轻微弹性起伏。</summary>
public sealed class BreezeWings : MonoBehaviour
{
    public Transform left, right;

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
