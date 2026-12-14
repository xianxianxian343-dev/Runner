using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static WindUI;
using Shape = WindMark.Shape;

/// <summary>出发前可随时查看的操作与道具说明，不占用第一次跑酷的反应时间。</summary>
public sealed class FieldGuide
{
    public readonly GameObject screen;
    private readonly RectTransform card;
    private readonly WindUI ui;

    public FieldGuide(WindUI style,Transform root,UnityAction run)
    {
        ui = style;
        var shade = Scrim(root,"Field Guide",.71f);
        screen = shade.gameObject;
        card = Panel(shade.transform,"Guide Card",0,0,1268,810,new Color32(22,45,67,254),34).rectTransform;
        Mark(card,Shape.Border,0,0,1240,782,Alpha(Edge,.42f),21,1.5f);
        Icon(card,"Close Guide",557,326,67,Shape.Close,Close);
        ui.Label(card,"跑酷指南",0,307,470,81,54,Cream).fontStyle = FontStyle.Bold;
        Rule(card,248,644,Gold);
        Mark(card,Shape.Panel,0,0,2,424,Alpha(Edge,.26f));

        var left = Box(card,"Controls",-295,0,535,458);
        ui.Label(left,"奔跑与闪避",0,189,450,57,36,Gold);
        ActionRow(left,110,"A / D","左右换道");
        ActionRow(left,37,"空格 / W","跳跃，越过矮栏");
        ActionRow(left,-36,"S","下滑翻滚，穿过低门");
        ActionRow(left,-109,"空中按 S","快速下降，落地翻滚");
        ActionRow(left,-182,"Tab / Esc","切换衣装 / 暂停");

        var right = Box(card,"Blessings",299,0,564,458);
        ui.Label(right,"风的祝福",0,189,430,57,36,Gold);
        Treasure(right,106,Shape.Wing,Jade,"引风之羽","8 秒内吸取附近星币");
        Treasure(right,15,Shape.Shield,new Color32(151,215,255,255),"晶风护盾","抵挡一次碰撞");
        Treasure(right,-76,Shape.Twin,new Color32(240,190,255,255),"双倍星辉","10 秒内星币收益翻倍");
        Treasure(right,-167,Shape.Star,Gold,"晨风翼","拾取 24 枚后按 F 展翼");

        ui.Label(card,"也可用方向键或滑动操作，滑翔时可左右换道或按 S 提前降落。",0,-259,1160,51,27,Alpha(Cream,.90f));
        ui.Action(card,"Guide Start","出 发",0,-333,335,80,()=>{ Close(); run(); },true,34);
        Close();
    }

    public void Open()
    {
        screen.SetActive(true);
        card.localScale = Vector3.one*Mathf.Min(1,((RectTransform)screen.transform).rect.width/1320);
    }

    public void Close() => screen.SetActive(false);

    private void ActionRow(Transform left,float y,string key,string description)
    {
        Panel(left,"Key",-153,y,177,54,new Color32(45,80,99,255),14,false);
        ui.Label(left,key,-153,y,175,53,27,Jade);
        ui.Label(left,description,111,y,292,53,28,Cream,false,TextAnchor.MiddleLeft);
    }

    private void Treasure(Transform right,float y,Shape glyph,Color color,string name,string effect)
    {
        var seal = Mark(right,Shape.Panel,-200,y,69,69,Alpha(color,.13f));
        Mark(seal.transform,glyph,0,0,44,44,color);
        ui.Label(right,name,70,y+18,387,38,28,color,false,TextAnchor.MiddleLeft);
        ui.Label(right,effect,70,y-18,387,38,26,Cream,false,TextAnchor.MiddleLeft);
    }
}
