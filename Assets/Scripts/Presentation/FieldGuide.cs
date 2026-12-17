using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static WindUI;
using Shape = WindMark.Shape;

/// <summary>操作与成长规则分成两页，图章和奖励数值都与跑动界面共用。</summary>
public sealed class FieldGuide
{
    public readonly GameObject screen;
    private readonly WindUI ui;
    private readonly RectTransform moves, journey;
    private readonly Image basicTab, journeyTab;

    public FieldGuide(WindUI style,Transform root,UnityAction run)
    {
        ui = style;
        var shade = Scrim(root,"Field Guide",.69f);
        screen = shade.gameObject;
        var card = Paper(shade.transform,"Guide Card",1430,869);
        Badge(card,"Close Guide",603,327,72,WindPrint.Close,Close);
        Print(card,WindPrint.Compass,-560,327,67,67,Green);
        ui.Title(card,"跑酷指南",-377,325,303,85,53,Ink);
        basicTab=ui.Action(card,"Core Guide","操作与道具",65,326,275,83,()=>Page(false),false,29).GetComponent<Image>();
        journeyTab=ui.Action(card,"Journey Guide","委托与祈愿",361,326,275,83,()=>Page(true),false,29).GetComponent<Image>();
        Rule(card,263,1256,Rim);
        Mark(card,Shape.Panel,0,4,1.6f,440,Alpha(Rim,.72f),0);
        for (int s=-1;s<=1;s+=2) Print(card,WindPrint.Fleur,0,4+s*220,12,19,Bronze);

        moves=Box(card,"基础操作",0,0,1260,570);
        var left = Box(moves,"Controls",-308,0,536,484);
        Print(left,WindPrint.Compass,-126,198,44,44,Green);
        ui.Title(left,"奔跑与闪避",18,198,436,62,37,Green);
        // 在触控设备上直接标出滑动方向与屏幕按钮，避免让玩家去找键盘快捷键。
        bool touch=Input.touchSupported && Application.isMobilePlatform;
        if (touch)
        {
            Control(left,116,"左右滑动",null,"向左或向右换道");
            Control(left,55,"上滑",null,"跳起，越过矮栏");
            Control(left,-6,"下滑",null,"地面翻滚，空中速降");
            Control(left,-67,"点破风",null,"消耗 12 点冲刺");
            Control(left,-128,"点展翼",null,"消耗 24 点飞行");
            Control(left,-189,"点暂停",null,"在右上角，暂停后可重开");
        }
        else
        {
            Control(left,116,"A","D","向左或向右换道");
            Control(left,55,"空格","W","跳起，越过矮栏");
            Control(left,-6,"S",null,"翻滚，空中按下速降");
            Control(left,-67,"Shift",null,"消耗 12 点破风冲刺");
            Control(left,-128,"F",null,"消耗 24 点展翼飞行");
            Control(left,-189,"Esc","R","暂停，暂停后可重开");
        }

        var right = Box(moves,"Blessings",310,0,574,484);
        Print(right,WindPrint.Glide,-114,198,52,52,Green);
        ui.Title(right,"风的祝福",21,198,436,62,37,Green);
        Treasure(right,109,WindPrint.Feather,Jade,"引风之羽","吸取星币 8 秒，带拾风铃延长至 10 秒");
        Treasure(right,17,WindPrint.Shield,new Color32(154,223,255,255),"晶风护盾","抵挡一次碰撞，破裂后短暂无敌");
        Treasure(right,-75,WindPrint.Twins,new Color32(238,193,255,255),"双倍星辉","10 秒内双倍星币，竞速时双倍充能");
        Treasure(right,-167,WindPrint.Glide,Gold,"晨风翼",touch ? "下滑或再点右下角的羽翼收翼" : "飞行时按 S 或再次按 F 收翼");

        string tip=touch ? "右下角点按技能。每枚星币通常充能 1 点，破风和飞行中不充能。主页右上角可选竞速。" :
                           "方向键或滑动也可操作。每枚星币通常充能 1 点，破风和飞行中不充能。按 T 进入竞速。";
        ui.Label(moves,tip,0,-268,1200,48,25,Muted);

        journey=Box(card,"纪行收藏",0,0,1260,570);
        var work=Box(journey,"委托与商店",-311,0,547,484);
        var gifts=Box(journey,"换道祈愿",315,0,547,484);
        ui.Title(work,"三地委托",0,196,423,63,38,Green);
        ui.Title(gifts,"换道祈愿",0,196,423,63,38,Green);
        Entry(work,97,FestivalArt.Diary,touch ? "委托簿" : "委托簿    J","每区轮换三项委托。\n可单项练习，练习不计奖励。");
        Entry(work,-34,FestivalArt.Market,touch ? "风花商店" : "风花商店    B","每 "+FestivalLedger.Rate+" 枚星币结算 1 枚风印。\n可装备一件信物和一种翼色。");
        Entry(work,-165,FestivalArt.Laureate,"九章花冠","完成九项不同的正式委托，\n即可免费装备限定翼色。");
        Entry(gifts,97,FestivalArt.Plume,"左路    ·    逐风","每枚星币充能 2 点。\n适合连续破风或频繁展翼。");
        Entry(gifts,-34,FestivalArt.Pin,"中路    ·    守护","进入每个区域时补一面护盾。\n已有护盾时不叠加。");
        Entry(gifts,-165,FestivalArt.Mark,"右路    ·    丰收","每完成一项正式委托，\n额外获得 "+CircuitGifts.ExtraSeals+" 枚风印。");
        ui.Label(journey,"每圈 "+CircuitGifts.Lap+" 米。离开废墟前，穿过任意祈愿台为下一圈选择祝福，飞行时也能选。",0,-268,1240,48,25,Muted);
        if (!touch)
        {
            ui.Key(card,"Tab",-526,-343,89,46,24);
            ui.Label(card,"翻页",-432,-343,90,50,25,Muted);
            ui.Key(card,"Esc",435,-343,89,46,24);
            ui.Label(card,"返回",529,-343,90,50,25,Muted);
        }
        ui.Action(card,"Guide Start","出 发",0,-343,312,85,()=>{ Close(); run(); },true,34);
        Close();
    }

    private void Entry(Transform parent,float y,FestivalArt icon,string title,string lines)
    {
        Print(parent,WindPrint.Chart,-210,y,111,111,Alpha(Bronze,.36f));
        FestivalIcons.Draw(parent,icon,-210,y,91);
        ui.Label(parent,title,65,y+37,393,44,29,Ink,false,TextAnchor.MiddleLeft).fontStyle=FontStyle.Bold;
        ui.Label(parent,lines,65,y-19,393,78,24,Muted,false,TextAnchor.MiddleLeft);
    }

    private void Page(bool advanced)
    {
        moves.gameObject.SetActive(!advanced);
        journey.gameObject.SetActive(advanced);
        WindAtlas.Apply(basicTab,advanced ? WindPrint.Action : WindPrint.Confirm);
        WindAtlas.Apply(journeyTab,advanced ? WindPrint.Confirm : WindPrint.Action);
    }

    public void Open()
    {
        Page(false);
        screen.SetActive(true);
    }

    public void Flip()
    {
        Page(!journey.gameObject.activeSelf);
        if (AudioManager.Instance) AudioManager.Instance.TurnPage(true);
    }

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
        Fit(ui.Label(parent,effect,73,y-19,404,41,24,Muted,false,TextAnchor.MiddleLeft),20);
    }
}
