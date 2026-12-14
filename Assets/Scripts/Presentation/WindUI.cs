using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Shape = WindMark.Shape;

/// <summary>主页与对局共用的配色、文字和矢量控件。尺寸以 1080 设计高度为基准。</summary>
public sealed class WindUI
{
    public static readonly Color Cream = new Color32(255,246,218,255);
    public static readonly Color Gold = new Color32(255,218,146,255);
    public static readonly Color Jade = new Color32(147,255,220,255);
    public static readonly Color Ink = new Color32(30,52,75,255);
    public static readonly Color Glass = new Color32(19,43,65,221);
    public static readonly Color Edge = new Color32(255,235,183,175);
    public readonly Font font;

    public WindUI(Font bodyFont) => font = bodyFont;

    public static Color Alpha(Color c, float a) => new Color(c.r,c.g,c.b,a);

    public static RectTransform Box(Transform parent, string id, float x, float y, float w, float h,
                                    float anchorX=.5f, float anchorY=.5f)
    {
        var rt = new GameObject(id, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(anchorX,anchorY);
        rt.anchoredPosition = new Vector2(x,y);
        rt.sizeDelta = new Vector2(w,h);
        return rt;
    }

    public static RectTransform Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static WindMark Mark(Transform parent, Shape shape, float x, float y, float w, float h,
                                Color color, float radius = -1, float stroke = 2)
    {
        var g = Box(parent, shape.ToString(),x,y,w,h).gameObject.AddComponent<WindMark>();
        g.shape = shape;
        g.color = color;
        g.radius = radius;
        g.stroke = stroke;
        g.raycastTarget = false;
        return g;
    }

    public static WindMark Panel(Transform parent, string name, float x, float y, float w, float h,
                                Color background, float radius=-1, bool border=true)
    {
        var g = Mark(parent,Shape.Panel,x,y,w,h,background,radius);
        g.name = name;
        if (border) Mark(g.transform,Shape.Border,0,0,w-8,h-8,Edge,radius<0 ? -1 : Mathf.Max(0,radius-4),1.7f);
        return g;
    }

    public Text Label(Transform parent, string value, float x, float y, float w, float h, int size,
                      Color color, bool shadow = false, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        var t = Box(parent,"Text",x,y,w,h).gameObject.AddComponent<Text>();
        t.text = value;
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = alignment;
        t.supportRichText = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        if (shadow)
        {
            var shade = t.gameObject.AddComponent<Shadow>();
            shade.effectColor = Alpha(Ink,.82f);
            shade.effectDistance = new Vector2(1,-Mathf.Max(2,size*.046f));
        }
        return t;
    }

    public static Button Click(Graphic target, UnityAction action, bool light=false)
    {
        target.raycastTarget = true;
        var b = target.gameObject.AddComponent<Button>();
        b.targetGraphic = target;
        var palette = b.colors;
        palette.normalColor = Color.white;
        palette.highlightedColor = light ? new Color(1,.925f,.78f) : new Color(1.45f,1.62f,1.5f);
        palette.pressedColor = new Color(.80f,.81f,.86f);
        palette.selectedColor = Color.white;
        palette.fadeDuration = .10f;
        b.colors = palette;
        // 方向键用于切换服装和移动，不让事件系统把焦点移动到其他按钮。
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.onClick.AddListener(action);
        return b;
    }

    public static Button Icon(Transform parent, string id, float x, float y, float diameter,
                              Shape shape, UnityAction action)
    {
        var panel = Panel(parent,id,x,y,diameter,diameter,Glass);
        Mark(panel.transform,shape,0,0,diameter*.48f,diameter*.48f,Cream);
        return Click(panel,action);
    }

    public Button Action(Transform parent, string id, string value, float x, float y, float w, float h,
                         UnityAction action, bool primary = false, int size = 34)
    {
        var panel = Panel(parent,id,x,y,w,h,primary ? Cream : Glass,-1,!primary);
        if (primary)
        {
            Mark(panel.transform, Shape.Border, 0,0,w-11,h-11,new Color32(194,153,85,218),-1,2);
            for(int s=-1; s<=1; s+=2)
                Mark(panel.transform,Shape.Star,s*(w*.5f-h*.5f),0,h*.31f,h*.31f,new Color32(190,143,71,255));
        }
        var label = Label(panel.transform,value,0,1,w-16,h,size,primary ? Ink : Cream);
        if (primary) label.fontStyle = FontStyle.Bold;
        return Click(panel,action,primary);
    }

    public static void Rule(Transform parent, float y, float width, Color color)
    {
        Mark(parent,Shape.Star,0,y,27,27,color);
        for (int i=-1; i<=1; i+=2)
        {
            Mark(parent,Shape.Diamond,22*i,y,8,8,color);
            Mark(parent,Shape.Panel,i*(width*.25f+17),y,width*.5f-34,2,color);
        }
    }

    public static WindMark Scrim(Transform parent, string name, float opacity=.66f)
    {
        var bg = Mark(parent,Shape.Panel,0,0,1,1,Alpha(new Color32(12,29,53,255),opacity),0);
        bg.name = name;
        bg.raycastTarget = true;
        Stretch(bg.rectTransform);
        return bg;
    }
}
