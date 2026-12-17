#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

/// <summary>在正式跑酷已留有纪行进度的情况下，从主页进入三条固定赛程，检查比赛和无尽局相互独立。</summary>
public static partial class WindriseChecks
{
    private static int raceIndex, waitMs, priorTime;
    private static bool rematch, checkedPause;
    private static readonly RoadScore.Beat[][] Lines = new RoadScore.Beat[CommissionRoute.LapSections][];

    private static void LaunchCourse()
    {
        Press("Trial_"+raceIndex);
        Press("Trial Start");
        Next(Stage.RaceLoad);
    }

    private static void PrepareCourse(GameManager game)
    {
        var trial=game.Trial;
        var manager=Object.FindObjectOfType<TrackManager>();
        Check(trial!=null && trial.Index==raceIndex && trial.HasGhost==rematch &&
              !game.Practicing && game.Journey.Available && game.Journey.Gifts==null,
              "没有进入预期赛程或意外出现祈愿台");
        Check(game.Ledger.Balance==balance && game.Blessings.Shielded &&
              game.Player.Glider.Charge==12,"竞速没有统一起点或重复发奖");

        // 按同一份编排选择步行支路。委托则沿用练习的真实动作，碰撞仍由场景本身处理。
        var score=new RoadScore(trial.Course.Seed ^ 0x4397);
        for(int i=1;i<Lines.Length;i++)
        {
            var stop=game.Journey.Schedule.OnSection(i,out int half);
            if(stop.Kind!=Commission.None || CircuitGifts.IsClearing(i))
            {
                score.Rejoin(0);
                Lines[i]=null;
                continue;
            }
            var district=i<manager.forestStart ? TrackManager.District.City :
                         i<manager.ruinsStart ? TrackManager.District.Forest : TrackManager.District.Ruins;
            float density=district==TrackManager.District.City ? 1.2f : district==TrackManager.District.Forest ? .46f : .21f;
            score.Write(district,i,manager.contentGenerator.movingCarriageChance*density,true,true);
            Lines[i]=score.beats.ToArray();
        }
        jumped=roll=false;
        acted=dives=bursts=0;
        Next(Stage.Racing);
    }

    private static void RideCourse(GameManager game)
    {
        var pilot=game.Player;
        var run=game.Journey;
        var trial=game.Trial;
        if(stage==Stage.RaceLoad)
        {
            if(instance!=game.GetInstanceID() && game.Metres>=2) PrepareCourse(game);
            return;
        }
        if(stage==Stage.RacePaused)
        {
            Check(game.isPaused && waitMs==trial.ElapsedMs,"暂停增加了竞速用时");
            if(ticks<10) return;
            Press("Primary");
            Next(Stage.Racing);
            return;
        }
        if(game.isGameOver) { FinishCourse(game); return; }
        if(trial.Finished) return;
        float z=pilot.GetComponent<Rigidbody>().position.z;
        if(z<40)
        {
            if(z>=15.9f && !jumped) { pilot.Jump(); jumped=true; }
            if(z>=28.7f && !roll) { pilot.Down(); roll=true; }
            return;
        }
        if(!checkedPause)
        {
            checkedPause=true;
            waitMs=trial.ElapsedMs;
            Press("Pause");
            Next(Stage.RacePaused);
            return;
        }
        if(run.Route.Kind!=Commission.None && run.Position>=-1 && run.Position<78)
        {
            Check(trial.Course.Stops[run.Route.Region]==run.Route.Kind,"委托与赛程选择页不一致");
            Drive(pilot,run);
            return;
        }
        int section=Mathf.FloorToInt(z/CommissionRoute.Tile);
        var line=section<Lines.Length ? Lines[section] : null;
        if(line==null) return;
        float local=z-section*CommissionRoute.Tile;
        int target=0;
        while(target+1<line.Length && local>line[target].z+4) target++;
        int lane=line[target].bypass;
        if(pilot.Lane!=lane) pilot.ChangeLane(Math.Sign(lane-pilot.Lane));
    }

    private static void FinishCourse(GameManager game)
    {
        var trial=game.Trial;
        Check(trial.Finished && trial.Distance==TimeTrialCourse.Length && trial.Hits==12 &&
              game.Journey.PerfectCount==3 && game.Coins==0 && game.Journey.Bonus==0,
              $"竞速未正常完成 {raceIndex}，里程 {trial.Distance:F1}，目标 {trial.Hits}/12");
        CheckMusic(TrackManager.District.Ruins);
        int level=trial.Course.Medal(trial.ElapsedMs);
        int reward=rematch ? 0 : Enumerable.Range(1,level).Sum(TimeTrialRecord.Reward);
        balance+=reward;
        var saved=FestivalLedger.Load();
        var record=saved.TrialRecord(raceIndex);
        Check(saved.Balance==balance && game.Seals==reward && level==2 &&
              record.Rank==level && (!rematch || Math.Abs(trial.ElapsedMs-priorTime)<=20),
              "奖章档位、首获风印或重开时间有误");
        var replay=new TimeTrialRun(raceIndex,record,Vector3.forward);
        Check(replay.HasGhost && Mathf.Abs(replay.Pace(0,out _).z)<.01f &&
              Mathf.Abs(replay.Pace(90,out _).z-TimeTrialCourse.Length)<.01f &&
              record.BestMs==(rematch ? Math.Min(priorTime,trial.ElapsedMs) : trial.ElapsedMs),
              "保存个人最佳或还原风燕路线有误");
        float before=-1;
        for(int k=0;k<=record.BestMs;k+=17)
        {
            var pos=replay.Pace(.001f*k,out var turn);
            Check(pos.z>=before && Mathf.Abs(pos.x)<=2.01f && Mathf.Abs(turn)<=1,"回放轨迹越界");
            before=pos.z;
        }
        Debug.Log($"WINDRISE RACE {trial.Course.Name} 用时 {TimeTrialRecord.Format(trial.ElapsedMs)}，"+
                  $"命中 {trial.Hits}/12，风印 +{game.Seals}，追赶最佳 {rematch}");
        instance=game.GetInstanceID();
        if(raceIndex==0 && !rematch)
        {
            rematch=true;
            priorTime=trial.ElapsedMs;
            Press("Primary");
            Next(Stage.RaceLoad);
            return;
        }
        rematch=false;
        Press("Home");
        Next(Stage.CourseList);
    }

    private static void CheckCourseList()
    {
        var ledger=FestivalLedger.Load();
        Check(GameObject.Find("Time Trials") && ledger.Balance==balance && ledger.Stamps==3 &&
              ledger.Turn(0)==Jobs.Length && ledger.Turn(1)==0 && ledger.Turn(2)==0 &&
              ledger.Relic==WindItem.Plume && ledger.Wing==WindItem.Frost &&
              bestScore==PlayerPrefs.GetInt(SettingsManager.HIGH_SCORE_KEY) &&
              bestDistance==PlayerPrefs.GetInt(GameManager.BestDistanceKey),"竞速改变了无尽纪录、委托或装备");
        if(++raceIndex<TimeTrialCourse.All.Length) { LaunchCourse(); return; }
        Press("Close Trial");
        Finish(true,$"展示、锁定、暂停、碰撞、重开、速降翻滚、破风、铺路、配乐、商店、{page} 项练习、正式结算与三条竞速");
    }
}
#endif
