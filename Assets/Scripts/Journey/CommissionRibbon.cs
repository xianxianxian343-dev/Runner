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
    private readonly bool touch=Input.touchSupported && Application.isMobilePlatform;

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
        if (!run.Done) Cue(run,route,p);
        if (run.Done && !done)
        {
            done=true;
            if (run.Result!=Commendation.None)
            {
                title.text=run.Result==Commendation.Perfect ? "完美达成" : "委托完成";
                title.color=Gold;
                icon.sprite=FestivalIcons.Get(FestivalArt.Perfect);
                string reward=run.UnlockedLaureate && run.FirstStamp ? "解锁九章花冠" : run.FirstStamp ? "初次完成" : "";
                hint.text=run.Trial!=null ? "赛程提速   +"+run.Trial.Hits*TimeTrialRun.BoostPercent+"%" :
                    run.Practice ? "练习完成" : (reward=="" ? "" : reward+"   ·   ")+"风印  +"+run.Earned;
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

    private static readonly string[] Gust =
    {
        "沿箭头穿过石门，连续加速", "顺风  +8%    ·    继续穿门加速", "顺风  +16%    ·    继续穿门加速",
        "顺风  +24%    ·    继续穿门加速", "顺风  +32%    ·    风门全开"
    };

    // 远处先讲目标，临近动作窗口再提醒操作。优先提示空中玩家如何回到地面。
    private void Cue(CommissionRun run,CommissionRoute route,float p)
    {
        var player=GameManager.Instance.Player;
        var runner=player.Glider;
        string cue=route.Info.Hint;
        Color ink=Jade;
        if (route.Kind!=Commission.Updraft && runner && runner.Flying)
            cue=touch ? "下滑收翼，回到地面参与" : "按 S 收翼，回到地面参与";
        else switch (route.Kind)
        {
            case Commission.Post:
                if (p>=51.5f && !run.Passed(3) && score>=2) cue="经过红邮筒，送出信件";
                break;
            case Commission.Firefly:
                if (p<10) break;
                cue=!run.Tracking && p<70 ? "左右换道，回到光带上" :
                     score<route.Info.Goal ? "紧跟萤灯    ·    累计 36 米" :
                     score<route.Info.Perfect ? "已经跟上    ·    满 51 米可获完美" : "完美跟随    ·    继续前进";
                if (!run.Tracking && p<70) ink=Gold;
                break;
            case Commission.Descent:
                cue=touch ? "沿星币上滑起跳，下滑速降" : "空格起跳，空中按 S 速降";
                for(int i=0;i<4;i++)
                {
                    float distance=route.Depth(i)-p;
                    if (run.Passed(i) || distance<-.8f || distance>CommissionRoute.JumpLead) continue;
                    // 刚离地立刻速降会落在法阵外。位置接近落点时，地面的箭头也同步亮起。
                    if (!player.Grounded && !player.Diving)
                    {
                        if (distance<=CommissionRoute.DiveLead)
                        {
                            cue=touch ? "下滑速降    ·    点亮封印" : "按 S 速降    ·    点亮封印";
                            ink=Gold;
                        }
                        else cue="靠近法阵，等箭头变金";
                    }
                    else if (player.Grounded && distance>CommissionRoute.DiveLead)
                        cue=touch ? "现在上滑跳起" : "空格    ·    现在跳起";
                }
                break;
            case Commission.Gates:
                cue=Gust[run.Combo];
                break;
            case Commission.Crystal:
                cue=runner.Rushing ? "左右换道，撞碎水晶" : p<0 || p>28 && p<39 ?
                    "每组前补足破风能量" : touch ? "点按破风，撞碎水晶" : "按 Shift 破风，撞碎水晶";
                break;
        }
        hint.text=cue;
        if (hint.color!=ink) hint.color=ink;
    }
}
