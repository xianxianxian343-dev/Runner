using UnityEngine;
using UnityEngine.UI;
using static WindUI;
using Shape=WindMark.Shape;

/// <summary>查看三地委托、下次轮换与最高印章。说明来自跑动时用的同一份委托目录。</summary>
public sealed class CommissionJournal
{
    private static readonly string[] Region={"蒙德城","低语森林","风龙废墟"};
    private static readonly string[] Rank={"未完成","已完成","完美"};
    private readonly FestivalLedger book;
    private readonly GameObject screen;
    private readonly Image[] plates=new Image[WindCommission.Book.Length];
    private readonly Image seal;
    private readonly Text title,district,description,record;
    private readonly System.Action<Commission> practice;
    private readonly bool touch=Input.touchSupported && Application.isMobilePlatform;
    private float appear;
    private int selection, closed=-1, selectedFrame=-1;
    public bool Visible => screen.activeSelf;

    public CommissionJournal(WindUI ui,Transform root,FestivalLedger ledger,System.Action<Commission> launch,System.Action showReward)
    {
        book=ledger;
        practice=launch;
        screen=Scrim(root,"Journal",.72f).gameObject;
        var sheet=Paper(screen.transform,"Commission Book",1570,910);
        FestivalIcons.Draw(sheet,FestivalArt.Diary,-636,344,91);
        ui.Title(sheet,"委托簿",-490,344,202,65,52,Ink);
        ui.Action(sheet,"Collection Reward","集章奖励",-164,345,265,74,()=>
        {
            Close();
            showReward();
        },true,28);
        Badge(sheet,"Close Journal",658,346,74,WindPrint.Close,Close);
        Rule(sheet,281,1380,Rim);

        int finished=0,perfect=0;
        var rack=Box(sheet,"Stamps",-301,0,780,528);
        for(int row=0;row<Region.Length;row++)
        {
            float y=174-row*174;
            ui.Title(rack,Region[row],-322,y+55,152,49,31,Green);
            Print(rack,WindPrint.Rule,81,y+53,602,22,Rim);
            for(int j=0;j<3;j++)
            {
                int index=row*3+j;
                var entry=WindCommission.Book[index];
                var medal=book.Stamp(entry.Kind);
                if (medal!=Commendation.None) finished++;
                if (medal==Commendation.Perfect) perfect++;
                var face=plates[index]=Print(rack,WindPrint.Action,(j-1)*260,y-21,256,112);
                face.name="Stamp_"+entry.Kind;
                Click(face,()=>Choose(index));
                FestivalIcons.Draw(face.transform,entry.Icon,-75,4,77);
                ui.Title(face.transform,entry.Name,29,19,144,46,27,Cream,true);
                ui.Label(face.transform,Rank[(int)medal],29,-15,135,37,21,
                         medal==Commendation.Perfect ? Gold : medal==Commendation.Completed ? Jade : Cream,true);
                if (j==book.Turn(row)%3)
                {
                    var flag=Panel(face.transform,"Next",0,-49,93,31,Green,15,false);
                    ui.Label(flag.transform,"下次",0,1,84,33,19,Cream);
                }
            }
        }

        var tally=Box(sheet,"Collection",334,344,507,68);
        FestivalIcons.Draw(tally,FestivalArt.Perfect,-191,0,61);
        ui.Label(tally,"完成   "+finished+" / 9",-83,0,161,48,27,Green);
        Mark(tally,Shape.Diamond,20,0,11,15,Rim);
        Print(tally,WindPrint.Crown,74,0,45,45,Bronze);
        ui.Label(tally,"完美   "+perfect+" / 9",175,0,146,48,27,Bronze);
        var folio=Print(sheet,WindPrint.Insert,410,0,537,529);
        var detail=folio.transform;
        var star=Print(detail,WindPrint.Chart,0,136,188,188,Alpha(Gold,.52f));
        star.gameObject.AddComponent<WindCompass>().speed=-3.7f;
        seal=FestivalIcons.Draw(detail,FestivalArt.Letter,0,136,154);
        for(int side=-1;side<=1;side+=2)
            Print(detail,WindPrint.Fold,side*162,139,112,24,Gold).rectTransform.localScale=new Vector3(-side,1,1);
        title=ui.Title(detail,"",0,12,446,70,44,Cream,true);
        district=ui.Label(detail,"",0,-40,453,41,24,Jade,true);
        Rule(detail,-78,400,Gold);
        description=ui.Label(detail,"",0,-144,472,114,24,Cream,true);
        record=ui.Label(detail,"",0,-219,445,39,22,Gold,true);
        Rule(sheet,-287,1380,Rim);
        FestivalIcons.Draw(sheet,FestivalArt.Mark,-605,-346,59);
        string rules="委托完成 +"+CommissionRun.Reward+"     ·     完美再得 "+CommissionRun.PerfectBonus+
                     "     ·     首次完成另得 "+CommissionRun.Discovery;
        ui.Label(sheet,rules,-246,-345,638,51,25,Muted);
        ui.Action(sheet,"Practice","练习本项",407,-337,323,76,Launch,true,31);
        ui.Label(sheet,"练习不计纪录、印章与风印",406,-393,435,42,21,Muted);
        if (!touch) ui.Label(sheet,"方向键选择    ·    回车练习    ·    Esc 返回",-271,-392,690,46,22,Green);
        selection=book.Turn(0)%3;
        screen.SetActive(false);
    }

    public void Open(Commission page=Commission.None)
    {
        if (page!=Commission.None) selection=(int)page-1;
        screen.SetActive(true);
        Choose(selection);
    }

    private void Launch()
    {
        if (Visible) practice(WindCommission.Book[selection].Kind);
    }

    private void Close()
    {
        closed=Time.frameCount;
        screen.SetActive(false);
    }

    private void Choose(int index)
    {
        selectedFrame=Time.frameCount;
        selection=index;
        appear=Time.unscaledTime;
        for(int i=0;i<plates.Length;i++)
            WindAtlas.Apply(plates[i],i==index ? WindPrint.Confirm : WindPrint.Action);
        var entry=WindCommission.Book[index];
        seal.sprite=FestivalIcons.Get(entry.Icon);
        title.text=entry.Name;
        district.text=Region[index/3]+"   ·   "+Rank[(int)book.Stamp(entry.Kind)];
        description.text=entry.Rules;
        record.text=index%3==book.Turn(index/3)%3 ? "下次进入此区域时出现" : "进入委托区域后依次轮换";
    }

    public bool Tick()
    {
        if (!Visible) return closed==Time.frameCount;
        if (selectedFrame==Time.frameCount) return true;
        if (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Escape)) { Close(); return true; }
        int direction=Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) ? -1 :
                      Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) ? 1 :
                      Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) ? -3 :
                      Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) ? 3 : 0;
        if (direction!=0) Choose((selection+direction+plates.Length)%plates.Length);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { Launch(); return true; }
        float t=Time.unscaledTime-appear;
        seal.rectTransform.localScale=Vector3.one*(1+.12f*Mathf.Sin(t*17)*Mathf.Exp(-6*t));
        seal.rectTransform.anchoredPosition=new Vector2(0,136+3*Mathf.Sin(t*2.2f));
        return true;
    }
}
