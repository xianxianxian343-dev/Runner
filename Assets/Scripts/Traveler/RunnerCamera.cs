using UnityEngine;

/// <summary>
/// 镜头沿道路轴向前看。横向只跟一部分，腾空时压低跟随量，保留下一排障碍的视野。
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class RunnerCamera : MonoBehaviour
{
    public Transform target;
    [Range(0, 1)] public float followLane = .61f;
    [Range(0, 1)] public float followJump = .34f;
    public float height = 2.76f;
    public float distance = 4.36f;
    public float pitch = 13.5f;

    private float trackY;
    private float center;
    private float x, y;
    private Camera lens;

    private void Start()
    {
        lens = GetComponent<Camera>();
        center = x = target.position.x;
        trackY = y = target.position.y;
        Follow(1);
    }

    private void LateUpdate()
    {
        if (target && Time.deltaTime > 0) Follow(1 - Mathf.Exp(-12 * Time.deltaTime));
    }

    private void Follow(float blend)
    {
        Vector3 p = target.position;
        x = Mathf.Lerp(x, Mathf.Lerp(center, p.x, followLane), blend);
        y = Mathf.Lerp(y, Mathf.Lerp(trackY, p.y, followJump), blend * .73f);
        // 窄屏自动拉远以容纳左右边道，横屏不改变原来的构图。
        float pullBack = Mathf.Clamp(2.05f / Mathf.Max(.4f, lens.aspect) - 1.85f, 0, 2.6f);
        transform.SetPositionAndRotation(
            new Vector3(x, height + y + .42f * pullBack, p.z - distance - pullBack),
            Quaternion.Euler(pitch, 0, 0));
    }
}
