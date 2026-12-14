using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>仅右侧展示区接收拖动，菜单按钮与滑块不干预角色朝向。</summary>
public sealed class WardrobeTurntable : MonoBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler
{
    private float angle = 196, speed;
    private bool dragging;
    public Transform pivot;

    public void OnBeginDrag(PointerEventData e)
    {
        dragging = true;
        speed = 0;
    }

    public void OnDrag(PointerEventData e)
    {
        float delta = -e.delta.x * 385f / Mathf.Max(1, Screen.height);
        angle += delta;
        speed = Mathf.Clamp(delta / Mathf.Max(.01f,Time.unscaledDeltaTime), -280, 280);
    }

    public void OnEndDrag(PointerEventData e) => dragging = false;

    private void Update()
    {
        if (!dragging)
        {
            angle += speed * Time.unscaledDeltaTime;
            speed = Mathf.Lerp(speed, 0, 9 * Time.unscaledDeltaTime);
        }
        pivot.localRotation = Quaternion.Euler(0,angle,0);
    }
}
