using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>触屏和鼠标共用单次滑动判定。越过阈值立即响应，无需等松手。</summary>
public sealed class RunnerSwipe
{
    private Vector2 origin;
    private float threshold2;
    private bool tracking;
    private int finger;
    private EventSystem system;
    private PointerEventData ray;
    private readonly List<RaycastResult> hits=new List<RaycastResult>(8);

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
        // 从实际起点射线判断，触点即使只在按钮上停留一帧也不会带动角色。
        if (EventSystem.current)
        {
            if (system!=EventSystem.current || ray==null)
            {
                system=EventSystem.current;
                ray=new PointerEventData(system);
            }
            ray.Reset();
            ray.pointerId=pointer;
            ray.position=position;
            system.RaycastAll(ray,hits);
            bool onUI=hits.Count>0 && hits[0].module is GraphicRaycaster;
            hits.Clear();
            if (onUI) return;
        }
        Begin(pointer,position,Mathf.Min(Screen.width,Screen.height));
    }

    public Vector2Int Poll()
    {
        int count=Input.touchCount;
        if (count>0)
        {
            // 数组下标会随抬手改变。按 fingerId 跟踪当前滑动，不让按住技能图标的另一指抢占。
            Vector2Int command=Vector2Int.zero;
            if (tracking)
            {
                bool present=false;
                for (int i=0;i<count;i++)
                {
                    Touch t=Input.GetTouch(i);
                    if (t.fingerId!=finger || t.phase==TouchPhase.Began) continue;
                    present=true;
                    if (t.phase!=TouchPhase.Canceled) command=Read(finger,t.position);
                    if (t.phase==TouchPhase.Canceled || t.phase==TouchPhase.Ended) Reset();
                    break;
                }
                if (!present) Reset();
            }
            for (int i=0;i<count && !tracking;i++)
            {
                Touch t=Input.GetTouch(i);
                if (t.phase==TouchPhase.Began) TryBegin(t.fingerId,t.position);
            }
            return command;
        }
        // 有真实触摸事件时不再处理 Unity 模拟出的鼠标事件。
        if (Input.GetMouseButtonDown(0))
        {
            Reset();
            TryBegin(-1,Input.mousePosition);
        }
        var gesture=tracking && finger==-1 ? Read(-1,Input.mousePosition) : Vector2Int.zero;
        if (!Input.GetMouseButton(0) || finger!=-1) Reset();
        return gesture;
    }
}
