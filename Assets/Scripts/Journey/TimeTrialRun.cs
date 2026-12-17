using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 追风竞速的一圈状态。计时与采样都跟随物理步，暂停不推进时钟，
/// 最后一步内插到终点线。回放仅绘制上一条最佳路径，不创建第二个可碰撞角色。
/// </summary>
public sealed class TimeTrialRun
{
    public const int BoostPercent=2;
    public readonly int Index, PreviousMs;
    public readonly TimeTrialCourse Course;
    public readonly float Start;
    public float FinishZ => Start+TimeTrialCourse.Length;
    public float Wind => Hits*BoostPercent*.01f;
    public int Hits { get; private set; }
    public int Award { get; private set; }
    public bool Finished { get; private set; }
    // 越线即停止计时，保留半秒的前冲、收步和礼花再展开结算页。
    public const float CoastSeconds=.60f;
    private float crossedAt;
    public float Coast => Finished ? Mathf.Clamp01((Time.time-crossedAt)/CoastSeconds) : 0;
    public bool NewBest => Finished && (PreviousMs==0 || ElapsedMs<PreviousMs);
    public int Medal => Finished ? Course.Medal(ElapsedMs) : 0;
    public int ElapsedMs => Mathf.RoundToInt((float)(elapsed*100))*10;
    public float Seconds => (float)elapsed;
    public float Distance => last.z;
    public bool HasGhost => ghost!=null;
    private readonly Vector3[] ghost;
    private readonly List<Vector3> steps=new List<Vector3>(1420);
    private double elapsed;
    private Vector3 last;
    private bool saved;

    public TimeTrialRun(int index,TimeTrialRecord record,Vector3 origin)
    {
        Index=index;
        Course=TimeTrialCourse.All[index];
        PreviousMs=record.BestMs;
        ghost=record.ReadPath();
        Start=origin.z;
        origin.z=0;
        last=origin;
        steps.Add(last);
    }

    public void Tag() => Hits=Mathf.Min(Hits+1,12);

    public void Step(Vector3 position,float dt)
    {
        if (Finished || dt<=0) return;
        position.z-=Start;
        double before=elapsed;
        if (position.z>=TimeTrialCourse.Length)
        {
            float u=Mathf.InverseLerp(last.z,position.z,TimeTrialCourse.Length);
            dt*=u;
            position=Vector3.Lerp(last,position,u);
            position.z=TimeTrialCourse.Length;
            Finished=true;
            crossedAt=Time.time;
        }
        elapsed+=dt;
        while (steps.Count<=elapsed*TimeTrialRecord.Hz)
        {
            double sample=(double)steps.Count/TimeTrialRecord.Hz;
            steps.Add(Vector3.Lerp(last,position,dt>0 ? (float)((sample-before)/dt) : 1));
        }
        last=position;
        if (Finished && steps[steps.Count-1].z<TimeTrialCourse.Length) steps.Add(position);
    }

    public void Settle(FestivalLedger book)
    {
        if (saved || !Finished) return;
        saved=true;
        Award=book.TrialRecord(Index).Save(ElapsedMs,Medal,steps);
        book.Deposit(Award);
    }

    public Vector3 Pace(float time,out float bank)
    {
        bank=0;
        if (!HasGhost) return Vector3.zero;
        if (time>=PreviousMs*.001f) return ghost[ghost.Length-1];
        float k=Mathf.Max(0,time)*TimeTrialRecord.Hz;
        int i=Mathf.Min(Mathf.FloorToInt(k),ghost.Length-2);
        var a=ghost[i];
        var b=ghost[i+1];
        bank=Mathf.Clamp((b.x-a.x)*1.55f,-1,1);
        float span=i==ghost.Length-2 ? Mathf.Max(.01f,PreviousMs*.001f*TimeTrialRecord.Hz-i) : 1;
        return Vector3.Lerp(a,b,(k-i)/span);
    }
}
