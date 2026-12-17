using UnityEngine;
using UnityEngine.UI;
using Shape = WindMark.Shape;
using static WindUI;

/// <summary>暂停与结算共用旅行手记及当前衣装的只读肖像，右页根据对局状态切换操作。</summary>
public sealed class WindPanels
{
    public readonly GameObject view;
    private readonly TravelerWardrobe wardrobe;
    private readonly WindPortrait portrait;
    private readonly Text title,outfit,score,length,seals,record,message,primaryText,sealLabel,homeKey,pauseHome;
    private readonly Button again,home;
    private readonly RectTransform pausedTip,finishedTip;
    private readonly Image recordSeal,scoreSymbol;
    private readonly Text scoreLabel;
    private RectTransform watch;
    private bool finished;

    public WindPanels(Transform canvas,WindUI ui,PlayerControlScript runner)
    {
        wardrobe = runner.GetComponent<TravelerWardrobe>();
        var scrim = Scrim(canvas,"Traveler Summary",.68f);
        view = scrim.gameObject;
        var card = Paper(scrim.transform,"Travel Card",1296,824);
        var left = Box(card,"Traveler",-311,0,516,686);
        var binding = Print(left,WindPrint.Insert,0,0,516,686);
        binding.name = "Backdrop";
        Print(left,WindPrint.Sunbeam,0,79,432,432,Alpha(Jade,.48f));
        var ring = Print(left,WindPrint.Chart,0,78,466,466,Alpha(Gold,.51f));
        ring.gameObject.AddComponent<WindCompass>().speed = 2.6f;
        for (int i=0;i<16;i++)
        {
            float x = (i%2==0 ? 1 : -1)*(115+(i*23)%108);
            float y = Mathf.Repeat(i*.618f,1)*479-224;
            float size = 7+(i%4)*4;
            Print(left,WindPrint.Fleur,x,y,size,size*1.37f,i%3==0 ? Gold : Cream);
        }
        var raw = Box(left,"Portrait",0,40,486,648).gameObject.AddComponent<PortraitFrame>();
        raw.raycastTarget = false;
        portrait = raw.gameObject.AddComponent<WindPortrait>();
        var silk = Print(left,WindPrint.Silk,0,-275,494,85);
        silk.name = "Outfit";
        outfit = ui.Title(silk.transform,"",0,1,382,64,36,Cream,true);

        var info = Box(card,"Journey",265,0,585,698);
        for (int s=-1;s<=1;s+=2)
        {
            var flour = Print(info,WindPrint.Fold,s*206,275,134,30,Rim);
            flour.rectTransform.localScale = new Vector3(-s,1,1);
        }
        title = ui.Title(info,"",0,275,403,83,55,Ink);
        Rule(info,214,520,Rim);

        // 分数与距离各有独立宽度；屏幕变窄时先整体缩放，再适配超长纪录。
        for (int s=-1;s<=1;s+=2) Mark(info,Shape.Panel,s*96,121,1.5f,94,Rim,0);
        scoreSymbol = Print(info,WindPrint.Coin,-228,156,43,43);
        scoreLabel = ui.Label(info,"星币",-169,158,93,51,27,Bronze);
        Print(info,WindPrint.Compass,-36,156,42,42,Green);
        ui.Label(info,"距离",23,158,93,51,27,Green);
        FestivalIcons.Draw(info,FestivalArt.Mark,156,156,52);
        sealLabel = ui.Label(info,"风印",215,158,93,51,27,Green);
        score = Fit(ui.Label(info,"",-192,87,174,76,46,Ink),20);
        length = Fit(ui.Label(info,"",0,87,181,76,44,Ink),20);
        seals = Fit(ui.Label(info,"",192,87,174,76,46,Green),20);
        score.alignByGeometry = length.alignByGeometry = seals.alignByGeometry = true;
        score.fontStyle = length.fontStyle = seals.fontStyle = FontStyle.Bold;
        record = Fit(ui.Label(info,"",0,16,559,55,26,Muted),18);
        message = ui.Label(info,"",0,-37,570,57,29,Green);
        message.alignByGeometry = true;
        recordSeal = Print(info,WindPrint.Crown,-125,-38,41,41,Bronze);

        var primary = ui.Action(info,"Primary","",0,-126,502,97,MainAction,true,38);
        primaryText = primary.GetComponentInChildren<Text>();
        again = ui.Action(info,"Retry","重新开始",-131,-222,238,79,()=>GameManager.Instance.RestartGame(),false,30);
        home = ui.Action(info,"Home","返回主页",131,-222,238,79,()=>GameManager.Instance.ReturnToStartScene(),false,30);

        pausedTip = Box(info,"Pause Keys",0,-311,450,60);
        ui.Key(pausedTip,"Esc",-182,0,72,43,22);
        ui.Label(pausedTip,"继续",-105,2,78,46,24,Muted);
        ui.Key(pausedTip,"R",-22,0,49,43,22);
        ui.Label(pausedTip,"重开",43,2,78,46,24,Muted);
        ui.Key(pausedTip,"H",117,0,49,43,22);
        pauseHome = ui.Label(pausedTip,"主页",182,2,78,46,24,Muted);
        finishedTip = Box(info,"Record Keys",0,-311,408,60);
        ui.Key(finishedTip,"R",-130,0,49,43,22);
        ui.Label(finishedTip,"重开",-65,2,88,46,24,Muted);
        ui.Key(finishedTip,"Esc",45,0,76,43,22);
        homeKey = Fit(ui.Label(finishedTip,"返回主页",153,2,134,46,24,Muted),21);
        view.SetActive(false);
    }

    public void Open(bool result)
    {
        var game = GameManager.Instance;
        finished = result;
        title.text = result ? "旅途结算" : "旅途暂歇";
        score.text = game.Coins.ToString();
        seals.text = "+"+game.Seals;
        length.text = game.Metres+" m";
        record.text = "最高星币 "+game.BestCoins+"     最远距离 "+game.BestMetres+" m";
        bool newBest = result && game.NewRecord;
        recordSeal.gameObject.SetActive(newBest);
        // 只在结算时显示本局评语，暂停时保留纪录和操作区之间的留白。
        message.gameObject.SetActive(result);
        message.text = result ? (newBest ? "刷新个人纪录" : "风还在吹，再试一次吧") : string.Empty;
        message.color = newBest ? Bronze : Green;
        if (result && game.Journey!=null && game.Journey.UnlockedLaureate)
        {
            recordSeal.gameObject.SetActive(false);
            message.text = "已集齐九章，去商店装备九章花冠";
            message.color = Bronze;
        }
        primaryText.text = result ? "再跑一局" : "继续跑酷";
        if (game.Practicing) ShowExercise(game,result);
        else if (game.Trial!=null) ShowTrial(game.Trial,result);
        again.gameObject.SetActive(!result);
        home.targetGraphic.rectTransform.anchoredPosition = new Vector2(result ? 0 : 131,-222);
        home.targetGraphic.rectTransform.sizeDelta = new Vector2(result ? 312 : 238,79);
        bool keyboard = !Input.touchSupported || !Application.isMobilePlatform;
        pausedTip.gameObject.SetActive(keyboard && !result);
        finishedTip.gameObject.SetActive(keyboard && result);
        view.SetActive(true);
        outfit.text = "荧  ·  "+wardrobe.Current.displayName;
        portrait.Dress(wardrobe.outfits[wardrobe.Index]);
    }

    private void ShowExercise(GameManager game,bool result)
    {
        var info=WindCommission.Info(game.Exercise);
        var run=game.Journey;
        title.text=result ? "练习小结" : "练习暂停";
        sealLabel.text="进度";
        seals.text=run.Score+(info.Kind==Commission.Firefly ? " m" : "/"+info.Full);
        record.text=info.Name+"    ·    练习不影响正式成绩";
        message.color=run.Result==Commendation.Perfect ? Bronze : Green;
        if (result)
            message.text=run.Result==Commendation.Perfect ? "完美达成" :
                run.Result==Commendation.Completed ? "练习达成" : "再试试吧";
        primaryText.text=result ? "再练一次" : "继续练习";
        home.GetComponentInChildren<Text>().text="返回委托簿";
        homeKey.text="返回委托簿";
        pauseHome.text="委托";
    }

    private void ShowTrial(TimeTrialRun trial,bool result)
    {
        // 撞停或中途离场保留计时作参考，不会领取奖章、登记纪录。
        title.text=!result ? "竞速暂歇" : trial.Finished ? "抵达终点" : "未能完赛";
        scoreSymbol.gameObject.SetActive(false);
        if (!watch) watch=TrialClock.Watch(scoreSymbol.transform.parent,-228,156,44,Bronze);
        scoreLabel.text="用时";
        score.text=TimeTrialRecord.Clock(trial.ElapsedMs)+" s";
        length.text=Mathf.FloorToInt(trial.Distance)+" m";
        int best=trial.NewBest ? trial.ElapsedMs : trial.PreviousMs;
        record.text=trial.Course.Name+"    ·    "+(best>0 ? "最佳 "+TimeTrialRecord.Format(best) : "尚未完赛")+
                    "    ·    命中 "+trial.Hits+" / 12";
        if (result)
        {
            string medal=trial.Medal==3 ? "金章" : trial.Medal==2 ? "银章" : "铜章";
            string note=trial.PreviousMs==0 ? "初次完赛" : trial.NewBest ? "刷新纪录" :
                trial.ElapsedMs==best ? "追平纪录" : "落后 "+TimeTrialRecord.Format(trial.ElapsedMs-best);
            message.text=trial.Finished ? medal+"    ·    "+note : "再出发，试试破风冲刺";
            message.color=trial.NewBest ? Bronze : Green;
        }
        primaryText.text=result ? "再赛一场" : "继续竞速";
        home.GetComponentInChildren<Text>().text="返回赛程";
        homeKey.text="返回赛程";
        pauseHome.text="赛程";
    }

    private void MainAction()
    {
        if (finished) GameManager.Instance.RestartGame();
        else GameManager.Instance.ResumeGame();
    }
}
