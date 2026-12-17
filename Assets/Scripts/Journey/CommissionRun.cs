using UnityEngine;

/// <summary>
/// 委托的一局状态。只有实际的物理步能改变进度。美术、提示和计分读取同一状态，
/// 渲染帧率、暂停、吸币、预铺或回收路段都不会代替玩家触发目标。
/// </summary>
public sealed class CommissionRun
{
    public const int Reward=12, PerfectBonus=6, Discovery=6;
    public readonly CommissionSchedule Schedule;
    public CommissionRoute Route { get; private set; }
    public bool Practice { get; }
    public TimeTrialRun Trial { get; }
    private bool Adventure => !Practice && Trial==null;
    public CircuitGifts Gifts { get; private set; }
    public bool Available { get; private set; }
    public bool Announced => Route.Kind!=Commission.None && Position>=-18;
    public int Bonus { get; private set; }
    // 暂停只预览离场时的保底所得，继续游戏还能把普通完成提升为完美。
    public int SecuredBonus => Bonus + (Adventure && !Done ? Payment(Grade()) : 0);
    public int Completions { get; private set; }
    public int PerfectCount { get; private set; }
    public int Earned { get; private set; }
    public bool FirstStamp { get; private set; }
    public bool UnlockedLaureate { get; private set; }
    public bool Done { get; private set; }
    public Commendation Result { get; private set; }
    public float Position { get; private set; }
    public float Width => player.laneWidth;
    // 飞行镜头约半秒完成抬升。空中同样要看清三枚图章，地面的选道投影保留原位。
    public float GiftLift => Mathf.SmoothStep(0,3.3f,flight);
    private float flight;
    public int Score { get; private set; }
    public float FeedbackAt { get; private set; } = -20;
    private readonly PlayerControlScript player;
    private readonly FestivalLedger book;
    private readonly CommissionLights lights;
    private bool entered;
    private float tracked;
    private bool refilled;
    public int Combo { get; private set; }
    public float Draft => Route.Kind==Commission.Gates ? Combo*.25f*Mathf.SmoothStep(1,0,(Position-72)/13) : 0;
    public bool Tracking { get; private set; }
    private int resolved, success, rung, preparedTile=int.MinValue;

    public CommissionRun(FestivalLedger ledger,PlayerControlScript pilot,Transform parent,Commission exercise,TimeTrialRun trial=null)
    {
        book=ledger;
        player=pilot;
        Practice=exercise!=Commission.None;
        Trial=trial;
        Schedule=new CommissionSchedule(book,exercise,trial?.Course);
        lights=new CommissionLights(parent);
    }

    // 只在三地 13 段的完整行程启用。单独预览一座桥或调试自定义长度时继续用常规道路。
    public void Enable()
    {
        if (Available) return;
        Available=true;
        if (Adventure) Gifts=new CircuitGifts();
    }
    public void Release() => lights.Release();
    public void Draw() => lights.Draw(this);
    public bool Taken(int i) => (success & (1<<i))!=0;
    public bool Passed(int i) => (resolved & (1<<i))!=0;
    public bool WillLift(float depth) => !entered && Route.Kind==Commission.Updraft && depth>=Route.Start;

    private void Prepare(float z)
    {
        var route=Schedule.Nearby(z);
        if (route.Start==Route.Start && route.Kind==Route.Kind) return;
        Route=route;
        resolved=success=rung=Score=Earned=0;
        Result=Commendation.None;
        FirstStamp=entered=Done=Tracking=false;
        tracked=0;
        refilled=false;
        Combo=0;
        FeedbackAt=-20;
    }

    public void Step(Vector3 p)
    {
        if (!Available) return;
        if (Gifts!=null)
        {
            Gifts.Step(p,Width,GameManager.Instance.Blessings);
            flight=Mathf.MoveTowards(flight,player.Glider && player.Glider.Flying ? 1 : 0,1.88f*Time.fixedDeltaTime);
        }
        int tile=Mathf.FloorToInt((p.z+54)/CommissionRoute.Tile);
        if (tile!=preparedTile || (Route.Kind!=Commission.None && p.z>Route.Start+102))
        {
            preparedTile=tile;
            Prepare(p.z);
        }
        if (Route.Kind==Commission.None) return;
        float previous=Position;
        Position=p.z-Route.Start;
        if (Done || Position<0) return;
        if (!entered)
        {
            entered=true;
            if (Adventure) book.Visit(Route.Region);
            if (Route.Kind==Commission.Updraft) player.RideCurrent(p,Route.Start+76);
            if (Route.Kind==Commission.Crystal) player.Glider.ChargeAtLeast(RunnerGlide.RushCost);
            if (AudioManager.Instance) AudioManager.Instance.BeginCommission();
        }

        if (Route.Kind==Commission.Crystal && Position>=39 && !refilled)
        {
            refilled=true;
            player.Glider.ChargeAtLeast(RunnerGlide.RushCost);
        }
        if (Route.Kind==Commission.Firefly)
        {
            Follow(p,previous);
            if (Position>=76) Finish();
            return;
        }
        for (int i=0;i<4;i++)
        {
            if (Passed(i)) continue;
            float offset=Position-Route.Depth(i);
            if (Route.Kind==Commission.Descent)
            {
                if (offset < -3.45f) break;
                var point=player.LastDivePoint;
                float dz=point.z-Route.Start-Route.Depth(i);
                if (dz>=-3.45f && dz<=2.7f && Mathf.Abs(point.x-Route.Lane(i)*Width)<=1.04f) Hit(i);
                else if (offset>2.7f) resolved |= 1<<i;
                continue;
            }
            if (Route.Kind==Commission.Chimes)
            {
                // 到达钟心时记录姿势。等身体完全越过路障再响钟，期间撞上木栏会取消本次候选。
                if (offset<0) break;
                if (offset<.44f && Mathf.Abs(p.x-Route.Lane(i)*Width)<=.87f && PoseFits(i,p.y))
                    rung|=1<<i;
                if (offset<.82f) break;
                if ((rung & (1<<i))!=0) Hit(i);
                else resolved|=1<<i;
                continue;
            }
            if (offset < -1.2f) break;
            if (offset>1.4f)
            {
                resolved |= 1<<i;
                Combo=0;
                continue;
            }
            if (Mathf.Abs(p.x-Route.Lane(i)*Width)>.87f || !PoseFits(i,p.y)) continue;
            Hit(i);
        }
        if (Position>=76) Finish();
    }

    private void Follow(Vector3 p,float previous)
    {
        // 只积累光路覆盖的真实距离，破风、掉帧和切到后台均不凭时间白送进度。
        float distance=Mathf.Clamp(Position,10,70)-Mathf.Clamp(previous,10,70);
        Tracking=distance>0 && Mathf.Abs(p.x-Route.LineAt(Position)*Width)<=1.10f && p.y<1.95f;
        if (!Tracking) return;
        tracked+=distance;
        Score=Mathf.Min(Route.Info.Full,Mathf.FloorToInt(tracked+.001f));
        for (int i=0;i<4;i++)
        {
            int threshold=i==0 ? 12 : i==1 ? 24 : i==2 ? Route.Info.Goal : Route.Info.Perfect;
            if (Score<threshold || Taken(i)) continue;
            resolved|=1<<i;
            success|=1<<i;
            Trial?.Tag();
            FeedbackAt=Time.time;
            if (AudioManager.Instance) AudioManager.Instance.Stamp();
        }
    }

    // 护盾与破风能让玩家继续前进，不能把撞开钟座算成完成跳跃或翻滚。
    public void ObstructedAt(float depth)
    {
        if (Route.Kind!=Commission.Chimes || Done) return;
        for (int i=0;i<4;i++)
            if (Mathf.Abs(depth-Route.Start-Route.Depth(i))<.1f) resolved|=1<<i;
    }

    private bool PoseFits(int i,float y)
    {
        bool flying=player.Glider && player.Glider.Flying;
        switch (Route.Kind)
        {
            case Commission.Crystal: return player.Glider && player.Glider.Rushing && y<1.88f;
            case Commission.Updraft: return flying && y>=1.96f;
            case Commission.Chimes:
                return Route.Upper(i) ? !flying && y>=.85f : player.Grounded && player.Rolling;
            default: return !flying && y<1.92f;
        }
    }

    private void Hit(int index)
    {
        int flag=1<<index;
        success |= flag;
        resolved |= flag;
        ++Score;
        Trial?.Tag();
        if (Route.Kind==Commission.Gates) ++Combo;
        FeedbackAt=Time.time;
        lights.Burst(Route,index,Width);
        if (AudioManager.Instance) AudioManager.Instance.Stamp();
    }

    private Commendation Grade()
    {
        // 送信的前三个目标可以拿满，但没有经过邮筒之前仍不能结算。
        if (!entered || Score<Route.Info.Goal || (Route.Kind==Commission.Post && !Taken(3)))
            return Commendation.None;
        return Score>=Route.Info.Perfect ? Commendation.Perfect : Commendation.Completed;
    }

    private int Payment(Commendation grade)
    {
        if (grade==Commendation.None) return 0;
        int discovery=book.Stamp(Route.Kind)==Commendation.None ? Discovery : 0;
        return Reward+(grade==Commendation.Perfect ? PerfectBonus : 0)+discovery+(Gifts?.Bonus ?? 0);
    }

    // 在计分线前撞停、重开或返回时，已经满足条件的任务仍算完成。
    // 不叠播完成音，避免盖住撞击或切场提示。暂停本身不结束委托。
    public void SettleOnExit()
    {
        if (entered && !Done && Trial==null && Grade()!=Commendation.None) Finish(false);
    }

    private void Finish(bool sound=true)
    {
        if (Done) return;
        Done=true;
        Result=Grade();
        if (Result==Commendation.None) return;
        bool perfect=Result==Commendation.Perfect;
        if (Adventure)
        {
            FirstStamp=book.Stamp(Route.Kind)==Commendation.None;
            Earned=Payment(Result);
            book.Mark(Route.Kind,Result);
            if (FirstStamp && book.Owns(WindItem.Laureate)) UnlockedLaureate=true;
            Bonus+=Earned;
        }
        Completions++;
        if (perfect) PerfectCount++;
        if (sound && AudioManager.Instance) AudioManager.Instance.CompleteCommission(perfect);
    }
}
