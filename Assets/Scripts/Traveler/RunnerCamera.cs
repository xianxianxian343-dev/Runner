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
    private RunnerGlide glider;
    private PlayerControlScript player;
    private float flying, originalFov;

    private void Start()
    {
        lens = GetComponent<Camera>();
        glider = target.GetComponent<RunnerGlide>();
        player = target.GetComponent<PlayerControlScript>();
        originalFov=lens.fieldOfView;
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
        // 短促拉开视场增强加速感，保持路面中央清晰稳定。
        float fov=originalFov+Mathf.Max(glider ? 4.6f*glider.RushStrength : 0, player ? 3.4f*player.Tailwind : 0);
        if (!Mathf.Approximately(lens.fieldOfView,fov)) lens.fieldOfView=fov;
        x = Mathf.Lerp(x, Mathf.Lerp(center, p.x, followLane), blend);
        // 展翼时抬升并拉远，保持翼尖、星币路线和落点都在取景框内。
        flying = Mathf.MoveTowards(flying,glider && glider.Flying ? 1f : 0f,Time.deltaTime*1.88f);
        float soar = Mathf.SmoothStep(0,1,flying);
        y = Mathf.Lerp(y, Mathf.Lerp(trackY,p.y,Mathf.Lerp(followJump,1,soar)), blend * .73f);
        // 窄屏自动拉远以容纳左右边道，横屏不改变原来的构图。
        float pullBack = Mathf.Clamp(2.05f / Mathf.Max(.4f, lens.aspect) - 1.85f, 0, 2.6f);
        transform.SetPositionAndRotation(
            new Vector3(x, height + y + .42f*pullBack + .5f*soar, p.z - distance - pullBack - 1.34f*soar),
            Quaternion.Euler(pitch, 0, 0));
    }
}
