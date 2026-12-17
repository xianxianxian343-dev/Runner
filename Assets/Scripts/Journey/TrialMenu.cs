using UnityEngine;
using UnityEngine.UI;
using static WindUI;
using Shape = WindMark.Shape;

/// <summary>
/// 追风竞速的选线手记。左页比较同一存档的三条纪录，右页按行进次序预览委托和奖章条件。
/// 选线和浏览只读取存档，是否发奖由终点结算负责。
/// </summary>
public sealed class TrialMenu
{
    private static readonly string[] Districts = { "蒙德城", "低语森林", "风龙废墟" };
    private static readonly string[] Medals = { "", "铜章", "银章", "金章" };
    private static readonly Color[] Metal =
    {
        Alpha(Cream,.36f), new Color32(255,181,139,255), new Color32(199,232,255,255), Gold
    };

    private readonly GameObject screen;
    private readonly FestivalLedger book;
    private readonly System.Action<int> start;
    private readonly Image[] cards = new Image[TimeTrialCourse.All.Length];
    private readonly Image[] crowns = new Image[TimeTrialCourse.All.Length];
    private readonly Text[] records = new Text[TimeTrialCourse.All.Length];
    private readonly Text[] ranks = new Text[TimeTrialCourse.All.Length];
    private readonly int[] earned = new int[TimeTrialCourse.All.Length];
    private readonly Image[] stops = new Image[3];
    private readonly Text[] names = new Text[3];
    private readonly Text[] targets = new Text[3];
    private readonly Text[] receipts = new Text[3];
    private readonly Text count, boost, swallow;
    private readonly RectTransform pointer;
    private int selected, closed = -1, selectedFrame = -1, launched = -1;
    private float changed;
    private bool animating;

    public bool Visible => screen.activeSelf;

    public TrialMenu(WindUI ui, Transform root, FestivalLedger ledger, System.Action<int> play)
    {
        start = play;
        book = ledger;
        screen = Scrim(root,"Time Trials",.72f).gameObject;
        var paper = Paper(screen.transform,"Trial Card",1576,930);
        FestivalIcons.Draw(paper,FestivalArt.Compass,-633,353,99);
        ui.Title(paper,"追风竞速",-455,353,265,69,52,Ink);
        ui.Label(paper,"单圈 "+TimeTrialCourse.Length+" 米   ·   固定赛道   ·   无祈愿",-64,352,493,62,26,Green);
        Print(paper,WindPrint.Crown,327,353,53,53,Bronze);
        count = ui.Label(paper,"",459,352,192,58,29,Bronze);
        Badge(paper,"Close Trial",657,353,74,WindPrint.Close,Close);
        Rule(paper,290,1380,Rim);

        BuildCards(ui,paper);
        // 箭头与选中牌的底色一起变化，方便在低饱和度屏幕上辨识当前路线。
        pointer = Print(paper,WindPrint.Back,-718,172,29,35,Green).rectTransform;
        var path = Box(paper,"沿途委托",280,0,820,510);
        BuildStops(ui,path);
        boost = ui.Label(path,"",0,29,798,42,24,Green);
        BuildMedals(ui,path);
        Rule(paper,-255,1380,Rim);

        // 页脚按开始、结算、再次挑战的顺序说明规则，避免只有初次游玩时才看得到。
        var note = Box(paper,"竞速规则",-219,-341,904,130);
        ui.Label(note,"起步携带 12 点翼能和护盾。保留衣装与翼色，商店信物不生效。",
                 0,45,904,42,25,Muted,false,TextAnchor.MiddleLeft);
        ui.Label(note,"星币只充能，星辉使充能翻倍。首次获得金章可一次领齐三档奖励。",
                 0,0,904,42,25,Muted,false,TextAnchor.MiddleLeft);
        Print(note,WindPrint.Glide,-430,-47,41,41,Green);
        swallow = ui.Label(note,"",27,-45,850,42,24,Green,false,TextAnchor.MiddleLeft);

        bool touch = Input.touchSupported && Application.isMobilePlatform;
        ui.Action(paper,"Trial Start","开始竞速",444,touch ? -338 : -316,371,87,Launch,true,34);
        if (!touch) ui.Label(paper,"方向键选线   回车出发   T / Esc 返回",444,-388,470,44,22,Green);
        screen.SetActive(false);
    }

    private void BuildCards(WindUI ui,Transform paper)
    {
        for (int i=0; i<cards.Length; ++i)
        {
            int slot = i;
            var course = TimeTrialCourse.All[i];
            var face = cards[i] = Print(paper,WindPrint.Action,-427,172-i*161,536,148);
            face.name = "Trial_" + i;
            Click(face,()=>Select(slot)).GetComponent<WindButton>().Gild();
            var tile = face.transform;
            Print(tile,WindPrint.Chart,-163,1,118,118,Alpha(Gold,.47f));
            FestivalIcons.Draw(tile,course.Icon,-163,2,97);
            ui.Title(tile,course.Name,14,24,220,54,35,Cream,true).alignment = TextAnchor.MiddleLeft;
            records[i] = ui.Label(tile,"",20,-22,232,43,24,Cream,true,TextAnchor.MiddleLeft);
            crowns[i] = Print(tile,WindPrint.Crown,183,20,47,47);
            ranks[i] = ui.Label(tile,"",183,-21,79,42,23,Gold,true);
        }
    }

    private void BuildStops(WindUI ui,Transform path)
    {
        for (int i=0; i<stops.Length; ++i)
        {
            float x = (i-1)*250;
            ui.Title(path,Districts[i],x,234,224,52,30,Green);
            var chart = Print(path,WindPrint.Chart,x,156,113,113,Alpha(Bronze,.52f));
            chart.gameObject.AddComponent<WindCompass>().speed = i==1 ? -4 : 4;
            stops[i] = FestivalIcons.Draw(path,FestivalArt.Letter,x,156,88);
            names[i] = ui.Label(path,"",x,81,232,48,27,Ink);
            if (i==0) continue;
            float gap = x-125;
            Mark(path,Shape.Panel,gap-32,156,46,2,Rim,0);
            Mark(path,Shape.Panel,gap+36,156,38,2,Rim,0);
            Print(path,WindPrint.Back,gap,156,29,32,Bronze);
        }
    }

    private void BuildMedals(WindUI ui,Transform path)
    {
        var strip = Print(path,WindPrint.Insert,0,-118,814,211).transform;
        for (int side=-1; side<=1; side+=2)
        {
            Mark(strip,Shape.Panel,125*side,0,1.5f,138,Alpha(Rim,.67f),0);
            Mark(strip,Shape.Diamond,125*side,0,9,14,Gold);
        }
        for (int i=0; i<targets.Length; ++i)
        {
            float x = (i-1)*250;
            int grade = i+1;
            Print(strip,WindPrint.Crown,x-40,50,46,46,Metal[grade]);
            ui.Title(strip,Medals[grade],x+24,50,91,47,30,Metal[grade],true);
            targets[i] = ui.Label(strip,"",x,1,220,49,29,Cream,true);
            FestivalIcons.Draw(strip,FestivalArt.Mark,x-58,-48,42);
            receipts[i] = ui.Label(strip,"",x+22,-48,128,43,23,Gold,true);
        }
    }

    public void Open(int index=0)
    {
        int total = 0;
        // 与同一页的商店共享账本，浏览赛程只读取成绩，不解析最快轨迹。
        for (int i=0; i<cards.Length; ++i)
        {
            var record = book.TrialRecord(i);
            int grade = earned[i] = Mathf.Clamp(record.Rank,0,3);
            total += grade;
            records[i].text = record.BestMs>0 ? "最佳   "+TimeTrialRecord.Format(record.BestMs) : "尚未完赛";
            crowns[i].color = Metal[grade];
            crowns[i].rectTransform.anchoredPosition = new Vector2(183,grade>0 ? 20 : 1);
            ranks[i].text = Medals[grade];
            ranks[i].color = Metal[grade];
        }
        count.text = "奖章   "+total+" / "+cards.Length*targets.Length;
        screen.SetActive(true);
        Select(Mathf.Clamp(index,0,cards.Length-1));
    }

    private void Select(int index)
    {
        selectedFrame=Time.frameCount;
        selected = index;
        pointer.anchoredPosition = new Vector2(-718,cards[index].rectTransform.anchoredPosition.y);
        changed = Time.unscaledTime;
        animating = true;
        for (int i=0; i<cards.Length; ++i)
            WindAtlas.Apply(cards[i],i==index ? WindPrint.Confirm : WindPrint.Action);

        var course = TimeTrialCourse.All[index];
        bool trail = false;
        for (int i=0; i<stops.Length; ++i)
        {
            var info = WindCommission.Info(course.Stops[i]);
            stops[i].sprite = FestivalIcons.Get(info.Icon);
            names[i].text = info.Name;
            if (info.Kind==Commission.Firefly) trail = true;
        }
        boost.text = "每命中一个委托目标提速 "+TimeTrialRun.BoostPercent+"%，最多 12 次"+
                     (trail ? "   ·   萤灯按跟随里程计" : "");
        targets[0].text = "完成一圈";
        targets[1].text = TimeTrialRecord.Format(course.SilverMs)+"内";
        targets[2].text = TimeTrialRecord.Format(course.GoldMs)+"内";
        for (int i=0; i<receipts.Length; ++i)
        {
            bool claimed = i<earned[index];
            receipts[i].color = claimed ? Jade : Gold;
            receipts[i].text = (claimed ? "已获  +" : "首获  +")+TimeTrialRecord.Reward(i+1);
        }
        swallow.text = earned[index]>0 ? "追上青金色风燕，超越自己在这条路线上的最快纪录。"
                                        : "完赛后再次挑战，青金色风燕会沿你的最快路线飞行。";
    }

    private void Launch()
    {
        if (!Visible || launched==Time.frameCount) return;
        launched = Time.frameCount;
        Close();
        start(selected);
    }

    private void Close()
    {
        closed = Time.frameCount;
        screen.SetActive(false);
    }

    public bool Tick()
    {
        // 刚开启或关闭的同一帧也接管按键，避免触发主页换装和出发。
        if (!Visible) return closed==Time.frameCount;
        if (selectedFrame==Time.frameCount) return true;
        if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return true;
        }
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.LeftArrow) ||
            Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.A))
            Select((selected+cards.Length-1)%cards.Length);
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.RightArrow) ||
                 Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.D))
            Select((selected+1)%cards.Length);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            Launch();
            return true;
        }

        // 委托图章沿着路线依次轻弹。停稳后不再触发界面重排。
        if (animating)
        {
            float elapsed = Time.unscaledTime-changed;
            for (int i=0; i<stops.Length; ++i)
            {
                float phase = Mathf.Clamp01((elapsed-i*.065f)/.34f);
                stops[i].rectTransform.localScale = Vector3.one*(1+.14f*Mathf.Sin(phase*Mathf.PI));
            }
            if (elapsed>=.34f+(stops.Length-1)*.065f) animating = false;
        }
        return true;
    }
}
