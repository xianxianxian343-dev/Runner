using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 预览镜头的焦点由角色自身决定。以右侧展示区为光心，保留手朝镜头伸出的透视，
/// 旋转时围绕胸口取景，拉远后回到整套衣装的重心位置。
/// </summary>
public sealed class WardrobeTurntable : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
                                        IScrollHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    private float angle, spin, targetZoom, zoom, zoomRate, showTime;
    private const int NoPointer = int.MinValue;
    private int pointer = NoPointer, tap = NoPointer;
    private bool dragging, lastWasTouch;
    private float downAt, lastTap = -1;
    private Vector2 lastPoint;
    private Transform pivot;
    private Camera lens;
    private LakesideStage overlook;
    private TravelerWardrobe wardrobe;
    private const float PortX = .734f;

    public void Initialize(Camera stage, TravelerWardrobe rack, LakesideStage scenery)
    {
        lens = stage;
        overlook = scenery;
        wardrobe = rack;
        pivot = wardrobe.transform;
        lens.orthographic = false;
        lens.fieldOfView = 46;
        lens.nearClipPlane = .045f;
        Reveal();
    }

    public void Reveal()
    {
        // 主界面换装初始朝向不同。清掉上一次拖动的惯性，保留用户选择的远近。
        CancelGesture();
        angle = 0;
        showTime = Time.unscaledTime;
        Pose();
    }

    public void FrameLens()
    {
        // 这里使用离轴投影，荧与背景共享一台相机。宽屏时光心仍在角色面部附近。
        var projection = Matrix4x4.Perspective(lens.fieldOfView, lens.aspect,
                                               lens.nearClipPlane, lens.farClipPlane);
        projection.m02 = 1 - 2 * PortX;
        lens.projectionMatrix = projection;
        Pose();
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left) return;
        // 仅跟随最先按下的指针。第二根手指落下也会取消本次双击候选。
        if (pointer != NoPointer)
        {
            lastTap = -1;
            tap = NoPointer;
            return;
        }
        pointer = tap = e.pointerId;
        downAt = Time.unscaledTime;
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (pointer != e.pointerId) return;
        if (!dragging) pointer = NoPointer;
        if (Time.unscaledTime-downAt > .38f) tap = NoPointer;
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (pointer != e.pointerId || e.button != PointerEventData.InputButton.Left) return;
        // UGUI 可能在同一节点先分派点击再结束拖动，开始旋转时即清掉点击。
        lastTap = -1;
        tap = NoPointer;
        dragging = true;
        spin = 0;
    }

    public void OnDrag(PointerEventData e)
    {
        if (!dragging || pointer != e.pointerId) return;
        float delta = -e.delta.x * 385 / Mathf.Max(1,Screen.height);
        angle += delta;
        spin = Mathf.Clamp(delta / Mathf.Max(.01f,Time.unscaledDeltaTime), -255, 255);
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (pointer != e.pointerId) return;
        pointer = NoPointer;
        dragging = false;
    }

    public void OnScroll(PointerEventData e) =>
        targetZoom = Mathf.Clamp01(targetZoom - e.scrollDelta.y*.22f);
    public void OnPointerClick(PointerEventData e)
    {
        if (tap != e.pointerId || dragging || e.button != PointerEventData.InputButton.Left) return;
        tap = NoPointer;
        // 触控抬手后 UGUI 会回收事件数据，下一次短按可能使用不同的手指编号。
        // 仅沿用点击时间、输入类型和屏幕位置，避免依赖跨触摸的 clickCount。
        bool touch = e.pointerId >= 0;
        float now = Time.unscaledTime;
        float radius = touch ? Mathf.Max(24,Screen.height*.052f) : Mathf.Max(12,Screen.height*.025f);
        if (now-lastTap <= .34f && touch == lastWasTouch && (e.position-lastPoint).sqrMagnitude <= radius*radius)
        {
            targetZoom = targetZoom > .5f ? 0 : 1;
            lastTap = -1;
            return;
        }
        lastTap = now;
        lastPoint = e.position;
        lastWasTouch = touch;
    }

    private void CancelGesture()
    {
        pointer = tap = NoPointer;
        lastTap = -1;
        dragging = false;
        spin = 0;
    }

    private void OnApplicationFocus(bool focus) { if (!focus) CancelGesture(); }
    private void OnDisable() => CancelGesture();

    public void Tick()
    {
        float dt = Time.unscaledDeltaTime;
        if (!dragging)
        {
            angle += spin * dt;
            spin *= Mathf.Exp(-10*dt);
        }
        zoom = Mathf.SmoothDamp(zoom, targetZoom, ref zoomRate, .17f, 8, dt);
        Pose();
    }

    private void Pose()
    {
        bool gold = wardrobe.Index == 1;
        float t = Time.unscaledTime - showTime;
        float ease = Mathf.SmoothStep(1, 0, Mathf.Clamp01(t / .65f));
        float turn = Mathf.Abs(Mathf.DeltaAngle(0, angle));
        float side = Mathf.SmoothStep(0, 1, Mathf.Min(1, turn / 75));
        // 背面观察时缩小前探手臂的透视，不让头发或流苏被近裁剪面切掉。
        float distant = Mathf.Max(zoom, side*.18f);
        float pitch = Mathf.Lerp(gold ? -3f : 6.2f, -1.35f, distant) + .65f*Mathf.Sin(t*.92f);
        float yaw = (gold ? -8 : 0) + (gold ? -13 : 16)*ease + 1.6f*Mathf.Sin(t*.84f);
        float roll = Mathf.Lerp(gold ? -3 : -8, 0, distant);
        var local = Quaternion.Inverse(Quaternion.Euler(pitch,yaw,roll)) * Quaternion.Euler(0,180+angle,0);

        // 从 Blender 中相应的展示镜头转换轴向。镜头对准上身，远景留出下方衣装名的位置。
        var target = gold ? new Vector3(-.14f,1.178f,.042f) : new Vector3(.059f,1.192f,.159f);
        var focus = Vector3.Lerp(target, new Vector3(0,.765f,0),distant);
        float aspect = Mathf.Clamp(1.73f/lens.aspect,1,1.95f);
        float distance = Mathf.Lerp(gold ? 1.09f : .91f,2.73f,distant);
        distance *= Mathf.Lerp(aspect,1,distant) + .13f*ease + .011f*Mathf.Sin(t*1.7f);
        float height = Mathf.Lerp(-.02f,.036f,distant) * distance;
        Vector3 offset = new Vector3(0,height,distance) - local * focus;
        pivot.SetPositionAndRotation(lens.transform.TransformPoint(offset), lens.transform.rotation * local);
        overlook.Glow?.Align(lens,pivot,zoom,turn,t);
    }
}
