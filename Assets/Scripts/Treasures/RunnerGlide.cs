using System;
using UnityEngine;

/// <summary>晨风翼。收集实体星币蓄能，起飞后按飞行时间采样高度，车道仍由原控制器处理。</summary>
[RequireComponent(typeof(PlayerControlScript))]
public sealed class RunnerGlide : MonoBehaviour
{
    [Min(1)] public int cost = 24;
    [Min(2.5f)] public float seconds = 5.2f;
    [Min(2.5f)] public float height = 2.68f;
    public BreezeWings wingPrefab;
    public TreasurePickup starPrefab;

    public int Charge { get; private set; }
    public const int RushCost=12;
    public float RushDuration { get; set; } = 2.15f;
    public float RushRemaining { get; private set; }
    public bool Rushing => RushRemaining>0;
    public bool RushReady => !Rushing && !Flying && !landing && request<=0 && Charge>=RushCost;
    public float RushStrength { get; private set; }
    public int ObstaclesCleared { get; private set; }
    public bool Ready => Charge >= cost && !Flying && !landing && !Rushing;
    public event Action Rushed;
    private GaleStream wake;
    public bool Flying { get; private set; }
    public bool Protected => Flying || landing || Rushing || grace > 0;
    private float currentStart, currentEnd, currentZ;
    public bool Riding => Flying && currentEnd>0;
    public float Remaining => Riding ? (currentEnd-currentZ)/pilot.Speed : Flying ? seconds-elapsed : 0;
    public float Fraction => Riding ? Mathf.InverseLerp(currentEnd,currentStart,currentZ) : Remaining/seconds;
    public float AnimationPhase => elapsed/1.60f;
    public event Action Charged;
    public event Action Launched;

    private const int RouteLength = 21;
    private readonly TreasurePickup[] route = new TreasurePickup[RouteLength];
    private PlayerControlScript pilot;
    private BreezeWings wings;
    private Transform cache;
    private bool landing;
    private float request, grace, departureY, elapsed, openness;

    private void Awake()
    {
        pilot = GetComponent<PlayerControlScript>();
        wake = new GaleStream(transform);
        wings = Instantiate(wingPrefab,transform,false);
        wings.gameObject.SetActive(false);
    }

    private void Start()
    {
        // 只分配一组空中星币，不改变地面路段的回收队列。
        cache = new GameObject("Glide Route").transform;
        for (int i = 0; i < route.Length; i++)
        {
            route[i] = Instantiate(starPrefab,cache,false);
            route[i].gameObject.SetActive(false);
        }
    }

    public void Dye(WindItem finish) => wings.Dye(finish);

    // 赠送的能量只补到指定值，不能冲掉玩家已经攒好的能量。
    public void ChargeAtLeast(int amount)
    {
        int before=Charge;
        Charge=Mathf.Clamp(amount,before,cost);
        if (Charge==cost && before<cost) Charged?.Invoke();
    }

    public void Collect(int energy=1)
    {
        // 展翼、落地和破风中不回充，无法用本次飞行捡到的星币循环触发下一次飞行。
        if (Flying || landing || Rushing || Charge >= cost) return;
        // 逐风祝福可一次越过 23 点，封顶并且只派发一次就绪事件。
        ChargeAtLeast(Charge+energy);
    }

    /// <summary>两种能力共享实体星币。破风耗一半，留在地面可以继续换道和完成技巧动作。</summary>
    public void Rush()
    {
        var game=GameManager.Instance;
        if (!game || game.isGameOver || game.isPaused || game.Trial?.Finished==true || !RushReady) return;
        Charge-=RushCost;
        RushRemaining=RushDuration;
        Rushed?.Invoke();
    }

    public void BreakThrough(Collider obstacle)
    {
        if (!Rushing || !obstacle.gameObject.activeInHierarchy) return;
        // 障碍仍由原路段持有，回收时与普通物件走同一条路径。一次冲刺不重复计同一件。
        Vector3 contact=obstacle.ClosestPoint(transform.position+Vector3.up);
        obstacle.gameObject.SetActive(false);
        ++ObstaclesCleared;
        var game=GameManager.Instance;
        game.AddImpact(contact);
    }

    public void Request()
    {
        var game = GameManager.Instance;
        if (!game || game.isGameOver || game.isPaused || game.Trial?.Finished==true) return;
        if (Flying) { pilot.Down(); return; }
        if (Ready) request = 1.2f;
    }

    /// <summary>林间风场按路程而非秒数计时。接住已经在飞的玩家，收起旧星币串并保留已有能量。</summary>
    public void Ride(Vector3 from,float endZ)
    {
        foreach (var coin in route) coin.gameObject.SetActive(false);
        departureY=from.y;
        currentStart=currentZ=from.z;
        currentEnd=endZ;
        elapsed=request=RushRemaining=0;
        landing=false;
        Flying=true;
        wings.gameObject.SetActive(true);
        Launched?.Invoke();
    }

    private void Launch(Vector3 from)
    {
        Flying = true;
        Charge = 0;
        elapsed = request = 0;
        departureY = from.y;
        wings.gameObject.SetActive(true);
        int lane = pilot.Lane;
        // 相邻两次横移中间留出稳定的跟随区，禁止生成跨越两个车道的瞬移路线。
        int second = lane == 0 ? (GameManager.Instance.Metres/10 % 2 == 0 ? 1 : -1) : 0;
        int third = lane == 0 ? 0 : -lane;
        float x0 = from.x - lane * pilot.laneWidth;
        var game=GameManager.Instance;
        float endZ=game.Trial?.FinishZ ?? float.PositiveInfinity;
        float speed=pilot.CruiseSpeed;
        // 风场自带空中星币，主动起飞的币线只铺到气流入口。提前收翼后已经离开入口则无此限制。
        var journey=game.Journey;
        if (journey!=null && journey.Available)
        {
            int first=Mathf.FloorToInt(from.z/CommissionRoute.Tile);
            int last=Mathf.FloorToInt((from.z+speed*seconds)/CommissionRoute.Tile);
            for (int k=first;k<=last;k++)
            {
                var stop=journey.Schedule.OnSection(k,out _);
                if (stop.Kind==Commission.Updraft && stop.Start>=from.z)
                    endZ=Mathf.Min(endZ,stop.Start);
            }
        }
        for (int i=0; i<route.Length; i++)
        {
            float u = i/(float)(route.Length-1);
            float x = Mathf.SmoothStep(lane,second,Mathf.InverseLerp(.15f,.31f,u));
            x = Mathf.SmoothStep(x,third,Mathf.InverseLerp(.58f,.74f,u));
            float ahead = speed * Mathf.Lerp(.57f, seconds-.27f, u);
            var coin = route[i];
            if (from.z+ahead>endZ-1.55f)
            {
                coin.gameObject.SetActive(false);
                continue;
            }
            coin.transform.position = new Vector3(x0+x*pilot.laneWidth,height+.75f,from.z+ahead);
            coin.gameObject.SetActive(true);
        }
        Launched?.Invoke();
    }

    /// <summary>由玩家在同一物理帧内调用。起飞与提前下落互斥，不与重力争写位置。</summary>
    public bool Step(ref Vector3 position, float dt, bool diveRequested)
    {
        grace = Mathf.Max(0,grace-dt);
        if (Rushing)
        {
            RushRemaining=Mathf.Max(0,RushRemaining-dt);
            if (!Rushing) grace=Mathf.Max(grace,.25f);
        }
        // 同一物理步将由气流接管时，取消手动指令，避免扣能后又立即触发第二次起飞。
        // 同一步内的下滑也取消尚未执行的展翼。翻滚过程中再主动按展翼，仍可预输入。
        if (request>0 && (diveRequested || GameManager.Instance.Journey?.WillLift(position.z)==true)) request=0;
        if (request > 0)
        {
            request = Mathf.Max(0,request-dt);
            if (!diveRequested && !pilot.Rolling && !pilot.Diving && Ready)
            {
                // 切换车道途中也要让奖励落在道路的真实中线上。
                Vector3 origin = position;
                origin.x = pilot.LaneCenter;
                Launch(origin);
            }
        }
        if (!Flying) return false;
        elapsed += dt;
        currentZ=position.z;
        bool expired=Riding ? currentZ>=currentEnd : elapsed>=seconds;
        if (diveRequested || expired)
        {
            Flying = false;
            currentEnd=0;
            landing = true;
            foreach (var coin in route) coin.gameObject.SetActive(false);
            return false;
        }
        float ease = Mathf.SmoothStep(0,1,elapsed/.5f);
        position.y = Mathf.Lerp(departureY,height+.058f*Mathf.Sin(elapsed*3.927f),ease);
        return true;
    }

    public void TouchDown()
    {
        if (!landing) return;
        landing = false;
        // 落点恰好位于车头或低门时，给玩家一点时间换道。
        grace = .56f;
    }

    public void Pose(Quaternion bank,float dt)
    {
        RushStrength=Mathf.MoveTowards(RushStrength,Rushing ? 1 : 0,dt*6.4f);
        wake.Tick(Mathf.Max(RushStrength,pilot.Tailwind*.85f),dt);
        openness = Mathf.MoveTowards(openness,Flying ? 1 : 0,dt*(Flying ? 4.2f : 6.2f));
        if (openness>0) wings.Pose(Mathf.SmoothStep(0,1,openness),AnimationPhase,bank);
        else if (wings.gameObject.activeSelf) wings.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        wake?.Release();
        if (cache) Destroy(cache.gameObject);
    }
}
