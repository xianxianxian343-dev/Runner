using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 以真实时间响应指针，暂停期间仍有悬停高光与按压反馈。
/// 图案缩放时反向补偿射线边界，按下后的边缘仍然能接到抬手。
/// </summary>
[RequireComponent(typeof(Button))]
public sealed class WindButton : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private Vector3 home;
    private float scale = 1;
    private bool over, down;
    private Button control;
    private Graphic surface;
    private Image gleam;
    private float started = -10;

    private void Awake()
    {
        home = transform.localScale;
        control = GetComponent<Button>();
        surface = control.targetGraphic;
    }

    // 只为宽按钮添加沿镶边滑过的高光，圆形控件仅反馈按压力度。
    public void Gild()
    {
        gleam = WindUI.Print(transform,WindPrint.Sunbeam,0,0,54,54);
        gleam.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        over = down = false;
        scale = 1;
        started = -10;
        transform.localScale = home;
        if (surface) surface.raycastPadding = Vector4.zero;
        if (gleam) gleam.gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData data)
    {
        over = true;
        if (gleam) started = Time.unscaledTime;
    }

    public void OnPointerExit(PointerEventData data) => over = false;

    public void OnPointerDown(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left) down = true;
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left) down = false;
    }

    private void Update()
    {
        if (!control.IsInteractable()) return;
        float target = down ? .955f : over ? 1.04f : 1;
        if (scale != target)
        {
            scale = Mathf.MoveTowards(scale,target,Time.unscaledDeltaTime*.84f);
            transform.localScale = home*scale;
            // UGUI 的射线内边距使用本地单位。以悬停时的最大面积覆盖整个点击过程。
            Rect area = surface.rectTransform.rect;
            float delta = 1 - 1.04f/scale;
            surface.raycastPadding = new Vector4(-area.xMin,-area.yMin,area.xMax,area.yMax)*delta;
        }
        if (!gleam) return;
        float u = (Time.unscaledTime-started)/.61f;
        if (u >= 1)
        {
            if (gleam.gameObject.activeSelf) gleam.gameObject.SetActive(false);
            return;
        }
        if (!gleam.gameObject.activeSelf) gleam.gameObject.SetActive(true);
        Rect r = ((RectTransform)transform).rect;
        gleam.rectTransform.anchoredPosition = new Vector2((u-.5f)*r.width*.68f,r.height*.4f);
        gleam.rectTransform.localScale = Vector3.one*Mathf.Sin(u*Mathf.PI);
    }
}

