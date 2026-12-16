using UnityEngine;
using UnityEngine.UI;
using static WindUI;
using Shape=WindMark.Shape;

/// <summary>委托进度挂在画面上沿。报幕、玩法和结算共用一处位置，不覆盖远方障碍。</summary>
public sealed class CommissionRibbon
{
    private readonly RectTransform box, measure;
    private readonly CanvasGroup group;
    private readonly Text title, hint, count;
    private readonly Image icon;
    private readonly WindMark[] ticks=new WindMark[4];
    private int last=-1, score=-1;
    private bool done;

    public CommissionRibbon(WindUI ui,RectTransform root)
    {
        box=Box(root,"Commission",0,-92,662,135,.5f,1);
        group=box.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts=false;
        Print(box,WindPrint.Notice,0,0,649,123);
        Print(box,WindPrint.Jewel,-241,0,119,119);
        icon=FestivalIcons.Draw(box,FestivalArt.Letter,-241,0,97);
        title=ui.Title(box,"",-81,23,236,49,34,Cream,true);
        for(int i=0;i<ticks.Length;i++)
            ticks[i]=Mark(box,Shape.Diamond,60+i*23,22,16,22,Gold);
        count=ui.Label(box,"",199,24,110,49,26,Gold,true);
        hint=ui.Label(box,"",31,-18,459,42,25,Jade,true);
        Mark(box,Shape.Panel,23,-46,427,4,Alpha(Cream,.28f),2);
        measure=Mark(box,Shape.Panel,23,-46,427,4,Gold,2).rectTransform;
        measure.pivot=new Vector2(0,.5f);
        measure.anchoredPosition=new Vector2(23-213.5f,-46);
        box.gameObject.SetActive(false);
    }

    public bool Tick(CommissionRun run,float width)
    {
        if (run==null || !run.Announced)
        {
            if (box.gameObject.activeSelf) box.gameObject.SetActive(false);
            return false;
        }

        var route=run.Route;
        float p=run.Position;
        if (!box.gameObject.activeSelf || last!=route.Start)
        {
            box.gameObject.SetActive(true);
            last=route.Start;
            done=false;
            score=-1;
            title.text=route.Info.Name;
            title.color=Cream;
            icon.sprite=FestivalIcons.Get(route.Info.Icon);
            hint.text=route.Info.Hint;
            hint.color=Jade;
        }
        float size=Mathf.Clamp(width/1840f,.55f,1);
        float inset=Mathf.Max(0,Mathf.Clamp(width/1710,.62f,1)*555+size*323-width*.5f);
        float alpha=Mathf.SmoothStep(0,1,(p+18)/3)*Mathf.SmoothStep(0,1,(102-p)/6);
        box.anchoredPosition=new Vector2(inset,-17-73*size+(1-alpha)*17);
        box.localScale=Vector3.one*size;
        group.alpha=alpha;
        measure.localScale=new Vector3(Mathf.Clamp01(p/76),1,1);
        float pulse=Mathf.Max(0,1-(Time.time-run.FeedbackAt)*4.25f);
        icon.rectTransform.localScale=Vector3.one*(1+.23f*pulse);
        if (score!=run.Score)
        {
            score=run.Score;
            count.text=route.Kind==Commission.Firefly ? score+" m" : score+" / "+route.Info.Full;
        }
        for (int i=0;i<ticks.Length;i++)
        {
            Color tint=run.Taken(i) ? Gold : run.Passed(i) ? new Color32(205,134,128,255) : Alpha(Cream,.42f);
            if (ticks[i].color!=tint) ticks[i].color=tint;
        }
        if (route.Kind==Commission.Firefly && !run.Done && p>=10 && p<70)
        {
            hint.text=!run.Tracking ? "左右换道，回到光带上" :
                score<route.Info.Goal ? "紧跟萤灯    ·    累计 36 米" :
                score<route.Info.Perfect ? "已经跟上    ·    满 51 米可获完美" : "完美跟随    ·    继续前进";
            hint.color=run.Tracking ? Jade : Gold;
        }
        if (run.Done && !done)
        {
            done=true;
            if (run.Result!=Commendation.None)
            {
                title.text=run.Result==Commendation.Perfect ? "完美达成" : "委托完成";
                title.color=Gold;
                icon.sprite=FestivalIcons.Get(FestivalArt.Perfect);
                hint.text=(run.FirstStamp ? "初次完成   ·   " : "")+"风印  +"+run.Earned;
            }
            else
            {
                title.text="委托结束";
                hint.color=Cream;
                hint.text=route.Kind==Commission.Post && !run.Taken(3) ? "错过了红邮筒" : "本次未达成";
            }
        }
        return true;
    }
}
