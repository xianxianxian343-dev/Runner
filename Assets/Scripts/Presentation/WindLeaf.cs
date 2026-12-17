using UnityEngine;

/// <summary>手记弹页沿装订方向轻轻抬起。窗口变化时重新计算可用宽度与高度。</summary>
[RequireComponent(typeof(CanvasGroup))]
public sealed class WindLeaf : MonoBehaviour
{
    private CanvasGroup fade;
    private RectTransform sheet, viewport;
    private Vector2 rest;
    private float appeared;
    private float last = -1;
    // 子画面的渲染分辨率按动画结束时的实际尺寸计算，不随翻页缩放逐帧重建。
    public float PageScale { get; private set; } = 1;

    private void Awake()
    {
        fade = GetComponent<CanvasGroup>();
        sheet = (RectTransform)transform;
        viewport = (RectTransform)transform.parent;
        rest = sheet.anchoredPosition;
    }

    private void OnEnable()
    {
        appeared = Time.unscaledTime;
        last = -1;
        LateUpdate();
    }

    private void LateUpdate()
    {
        float t = Mathf.SmoothStep(0,1,(Time.unscaledTime-appeared)/.22f);
        PageScale = Mathf.Min(1,Mathf.Min(viewport.rect.width/(sheet.rect.width+64),
                                                viewport.rect.height/(sheet.rect.height+46)));
        float scale = (.965f+.035f*t)*PageScale;
        if (Mathf.Approximately(scale,last) && t >= 1) return;
        last = scale;
        sheet.localScale = Vector3.one*scale;
        sheet.anchoredPosition = rest+Vector2.down*(19*(1-t));
        fade.alpha = .52f+.48f*t;
    }
}
