using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>触屏和鼠标共用单次滑动判定。越过阈值立即响应，无需等松手。</summary>
public sealed class RunnerSwipe
{
    private Vector2 origin;
    private float threshold2;
    private bool tracking;
    private int finger;

    public void Reset() => tracking = false;

    public void Begin(int pointer, Vector2 position, float shortEdge)
    {
        float threshold = Mathf.Clamp(shortEdge * .056f,22,112);
        threshold2 = threshold * threshold;
        origin = position;
        tracking = true;
        finger = pointer;
    }

    // 最长轴决定方向，短点击、第二根手指和同一次拖动的余程不重复发令。
    public Vector2Int Read(int pointer, Vector2 position)
    {
        if (!tracking || pointer != finger) return Vector2Int.zero;
        Vector2 delta = position - origin;
        if (delta.sqrMagnitude < threshold2) return Vector2Int.zero;
        tracking = false;
        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            return delta.x < 0 ? Vector2Int.left : Vector2Int.right;
        return delta.y < 0 ? Vector2Int.down : Vector2Int.up;
    }

    private void TryBegin(int pointer,Vector2 position)
    {
        Reset();
        if (EventSystem.current && EventSystem.current.IsPointerOverGameObject(pointer)) return;
        Begin(pointer,position,Mathf.Min(Screen.width,Screen.height));
    }

    public Vector2Int Poll()
    {
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Began) TryBegin(t.fingerId,t.position);
            if (t.phase == TouchPhase.Canceled) { Reset(); return Vector2Int.zero; }
            Vector2Int command = Read(t.fingerId,t.position);
            if (t.phase == TouchPhase.Ended) Reset();
            return command;
        }
        // 有真实触摸事件时不再处理 Unity 模拟出的鼠标事件。
        if (Input.GetMouseButtonDown(0)) TryBegin(-1,Input.mousePosition);
        if (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))
            return Read(-1,Input.mousePosition);
        Reset();
        return Vector2Int.zero;
    }
}
