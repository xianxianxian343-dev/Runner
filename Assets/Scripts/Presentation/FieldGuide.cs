using UnityEngine;
using UnityEngine.Events;
using static WindUI;
using Shape = WindMark.Shape;

/// <summary>出发前的旅行手记。把按键和宝物各排一页，图章与跑动界面共用。</summary>
public sealed class FieldGuide
{
    public readonly GameObject screen;
    private readonly WindUI ui;

    public FieldGuide(WindUI style,Transform root,UnityAction run)
    {
        ui = style;
        var shade = Scrim(root,"Field Guide",.69f);
        screen = shade.gameObject;
        var card = Paper(shade.transform,"Guide Card",1330,854);
        Badge(card,"Close Guide",554,327,72,WindPrint.Close,Close);
        ui.Title(card,"跑酷指南",0,325,522,85,57,Ink);
        Rule(card,263,575,Rim);
        Mark(card,Shape.Panel,0,4,1.6f,440,Alpha(Rim,.72f),0);
        for (int s=-1;s<=1;s+=2) Print(card,WindPrint.Fleur,0,4+s*220,12,19,Bronze);

        var left = Box(card,"Controls",-308,0,536,484);
        Print(left,WindPrint.Compass,-126,198,44,44,Green);
        ui.Title(left,"奔跑与闪避",18,198,436,62,37,Green);
        Control(left,116,"A","D","向左或向右换道");
        Control(left,55,"空格","W","跳起，越过矮栏");
        Control(left,-6,"S",null,"翻滚，空中按下速降");
        Control(left,-67,"Shift",null,"消耗 12 点破风冲刺");
        Control(left,-128,"F",null,"消耗 24 点展翼飞行");
        Control(left,-189,"Esc","R","暂停，暂停后可重开");

        var right = Box(card,"Blessings",310,0,574,484);
        Print(right,WindPrint.Glide,-114,198,52,52,Green);
        ui.Title(right,"风的祝福",21,198,436,62,37,Green);
        Treasure(right,109,WindPrint.Feather,Jade,"引风之羽","8 秒内吸取附近的星币");
        Treasure(right,17,WindPrint.Shield,new Color32(154,223,255,255),"晶风护盾","抵挡一次碰撞，破裂后短暂无敌");
        Treasure(right,-75,WindPrint.Twins,new Color32(238,193,255,255),"双倍星辉","10 秒内获得双倍星币");
        Treasure(right,-167,WindPrint.Glide,Gold,"晨风翼","飞行时按 S 或再次按 F 收翼");

        ui.Label(card,"方向键与滑动同样有效。每枚星币充能 1 点，破风和展翼期间只得分。",0,-268,1150,48,25,Muted);
        ui.Action(card,"Guide Start","出 发",0,-343,312,85,()=>{ Close(); run(); },true,34);
        Close();
    }

    public void Open() => screen.SetActive(true);
    public void Close() => screen.SetActive(false);

    private void Control(Transform parent,float y,string first,string second,string description)
    {
        if (second == null) ui.Key(parent,first,-159,y,first.Length>1 ? 153 : 63,52,25);
        else
        {
            ui.Key(parent,first,-201,y,75,52,24);
            ui.Key(parent,second,-116,y,75,52,24);
        }
        ui.Label(parent,description,120,y,334,53,27,Ink,false,TextAnchor.MiddleLeft);
    }

    private void Treasure(Transform parent,float y,WindPrint glyph,Color tint,string title,string effect)
    {
        var seal = Print(parent,WindPrint.Jewel,-196,y,77,77);
        Print(seal.transform,glyph,0,1,47,47,tint);
        ui.Label(parent,title,73,y+19,404,43,28,Ink,false,TextAnchor.MiddleLeft).fontStyle=FontStyle.Bold;
        ui.Label(parent,effect,73,y-19,404,41,24,Muted,false,TextAnchor.MiddleLeft);
    }
}
