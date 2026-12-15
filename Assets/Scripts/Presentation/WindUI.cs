using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Shape = WindMark.Shape;

/// <summary>风起蒙德的控件与色彩。所有布局以 1080 为设计高度，图案使用双倍像素。</summary>
public sealed class WindUI
{
    public static readonly Color Cream = new Color32(255,248,222,255);
    public static readonly Color Gold = new Color32(255,218,141,255);
    public static readonly Color Jade = new Color32(150,255,223,255);
    public static readonly Color Ink = new Color32(35,53,75,255);
    public static readonly Color Glass = new Color32(19,43,65,221);
    public static readonly Color Edge = new Color32(255,235,183,175);
    public static readonly Color Bronze = new Color32(145,94,46,255);
    public static readonly Color Muted = new Color32(100,85,73,255);
    public static readonly Color Green = new Color32(22,104,107,255);
    public static readonly Color Rim = new Color32(198,164,107,255);
    public readonly Font font;
    private static Font heading, body;

    public WindUI(Font fallback)
    {
        // 正文优先采用本地中文 UI 字体。没有对应字库时使用工程自带的中文字体。
        if (!body) body = Font.CreateDynamicFontFromOSFont(
            new[] {"Microsoft YaHei UI","Microsoft YaHei","PingFang SC","Noto Sans CJK SC"},32);
        if (!heading) heading = Font.CreateDynamicFontFromOSFont(
            new[] {"Noto Serif SC","STKaiti","KaiTi","Kaiti SC","SimSun"},52);
        font = body && body.HasCharacter('风') ? body : fallback;
    }

    public static Color Alpha(Color c, float a) => new Color(c.r,c.g,c.b,a);

    public static RectTransform Box(Transform parent, string id, float x, float y, float w, float h,
                                    float anchorX=.5f, float anchorY=.5f)
    {
        var rt = new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent,false);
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

    // 图集上的文字与图案默认只做装饰，让所有点击落在持有操作的父节点。
    public static Image Print(Transform parent,WindPrint id,float x,float y,float w,float h,Color? color=null)
    {
        var image = Box(parent,id.ToString(),x,y,w,h).gameObject.AddComponent<Image>();
        WindAtlas.Apply(image,id);
        image.color = color ?? Color.white;
        image.raycastTarget = false;
        return image;
    }

    public static WindWash Wash(Transform parent,WindWash.From edge,Color tint,float fraction,float hold=0)
    {
        var rt = Stretch(Box(parent,"Vignette",0,0,1,1));
        switch (edge)
        {
            case WindWash.From.Bottom: rt.anchorMax = new Vector2(1,fraction); break;
            case WindWash.From.Top: rt.anchorMin = new Vector2(0,1-fraction); break;
            case WindWash.From.Left: rt.anchorMax = new Vector2(fraction,1); break;
            case WindWash.From.Right: rt.anchorMin = new Vector2(1-fraction,0); break;
        }
        var wash = rt.gameObject.AddComponent<WindWash>();
        wash.edge = edge;
        wash.hold = hold;
        wash.color = tint;
        wash.raycastTarget = false;
        return wash;
    }

    public static WindMark Mark(Transform parent,Shape shape,float x,float y,float w,float h,
                                Color color,float radius=-1,float stroke=2)
    {
        var g = Box(parent,shape.ToString(),x,y,w,h).gameObject.AddComponent<WindMark>();
        g.shape = shape;
        g.color = color;
        g.radius = radius;
        g.stroke = stroke;
        g.raycastTarget = false;
        return g;
    }

    public static WindMark Panel(Transform parent,string name,float x,float y,float w,float h,
                                Color background,float radius=-1,bool border=true)
    {
        var g = Mark(parent,Shape.Panel,x,y,w,h,background,radius);
        g.name = name;
        if (border) Mark(g.transform,Shape.Border,0,0,w-8,h-8,Edge,radius<0 ? -1 : Mathf.Max(0,radius-4),1.7f);
        return g;
    }

    public Text Label(Transform parent,string value,float x,float y,float w,float h,int size,
                      Color color,bool shadow=false,TextAnchor alignment=TextAnchor.MiddleCenter)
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
            shade.effectColor = Alpha(new Color32(7,24,44,255),.83f);
            shade.effectDistance = new Vector2(1,-Mathf.Max(2,size*.05f));
        }
        return t;
    }

    public Text Title(Transform parent,string value,float x,float y,float w,float h,int size,Color color,bool shadow=false)
    {
        var title = Label(parent,value,x,y,w,h,size,color,shadow);
        if (heading && heading.HasCharacter('德')) title.font = heading;
        title.alignByGeometry = true;
        title.fontStyle = FontStyle.Bold;
        return title;
    }

    // 仅给长度无法提前确定的纪录、账号反馈使用，固定正文不参与求解。
    public static Text Fit(Text label,int min)
    {
        label.resizeTextMinSize = min;
        label.resizeTextMaxSize = label.fontSize;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.resizeTextForBestFit = true;
        return label;
    }


    public static Button Click(Graphic target,UnityAction action,bool light=false)
    {
        target.raycastTarget = true;
        var b = target.gameObject.AddComponent<Button>();
        b.targetGraphic = target;
        var palette = b.colors;
        palette.normalColor = Color.white;
        palette.highlightedColor = light ? new Color(1,.98f,.89f) : new Color(.91f,1,1);
        palette.pressedColor = new Color(.77f,.81f,.86f);
        palette.selectedColor = Color.white;
        palette.fadeDuration = .08f;
        b.colors = palette;
        // 方向键控制换装与换道，不让事件系统移动到别的按钮。
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.onClick.AddListener(action);
        target.gameObject.AddComponent<WindButton>();
        return b;
    }

    public static Button Badge(Transform parent,string id,float x,float y,float diameter,WindPrint icon,UnityAction action)
    {
        var button = Print(parent,WindPrint.Jewel,x,y,diameter,diameter);
        button.name = id;
        Print(button.transform,icon,0,1,diameter*.46f,diameter*.46f,Cream);
        return Click(button,action);
    }

    public static Button Icon(Transform parent,string id,float x,float y,float diameter,Shape shape,UnityAction action)
    {
        var panel = Panel(parent,id,x,y,diameter,diameter,Glass);
        Mark(panel.transform,shape,0,0,diameter*.48f,diameter*.48f,Cream);
        return Click(panel,action);
    }

    public Button Action(Transform parent,string id,string value,float x,float y,float w,float h,
                         UnityAction action,bool primary=false,int size=34)
    {
        var plate = Print(parent,primary ? WindPrint.Confirm : WindPrint.Action,x,y,w,h);
        plate.name = id;
        var label = Label(plate.transform,value,0,3,w-62,h,size,Cream,true);
        label.alignByGeometry = true;
        if (primary) label.fontStyle = FontStyle.Bold;
        var button = Click(plate,action);
        button.GetComponent<WindButton>().Gild();
        return button;
    }

    public Button Depart(Transform parent,string id,string value,float x,float y,float w,float h,
                         UnityAction action,int size)
    {
        var plate = Print(parent,WindPrint.Depart,x,y,w,h);
        plate.name = id;
        Title(plate.transform,value,0,4,w-174,h,size,Ink);
        var button = Click(plate,action,true);
        button.GetComponent<WindButton>().Gild();
        return button;
    }

    public static RectTransform Paper(Transform parent,string id,float w,float h)
    {
        var paper = Print(parent,WindPrint.Paper,0,0,w,h);
        paper.name = id;
        paper.gameObject.AddComponent<WindLeaf>();
        return paper.rectTransform;
    }

    public static void Rule(Transform parent,float y,float width,Color color)
    {
        Print(parent,WindPrint.Rule,0,y,width,29,color);
        Print(parent,WindPrint.Gem,0,y,29,29);
    }

    public void Key(Transform parent,string key,float x,float y,float w=54,float h=48,int size=23)
    {
        var plate = Print(parent,WindPrint.Key,x,y,w,h);
        var label = Label(plate.transform,key,0,2,w,h,size,Ink);
        label.alignByGeometry = true;
        label.fontStyle = FontStyle.Bold;
    }

    public static WindMark Scrim(Transform parent,string name,float opacity=.66f)
    {
        var bg = Mark(parent,Shape.Panel,0,0,1,1,Alpha(new Color32(12,29,53,255),opacity),0);
        bg.name = name;
        bg.raycastTarget = true;
        Stretch(bg.rectTransform);
        return bg;
    }
}

