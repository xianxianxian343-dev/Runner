using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 把分区编排转成可回收的实际物件。编排的随机数流只在进入一段时推进，
/// 摄像机、音效与特效的随机采样不会改变后面的路障。
/// </summary>
public partial class TrackContentGenerator : MonoBehaviour
{
    /// <summary>
    /// 记录单个已生成的实例及其来源预制体，供回收跑道时精准归还对象池。
    /// </summary>
    public struct SpawnedItem
    {
        public GameObject prefab;
        public GameObject instance;

        public SpawnedItem(GameObject sourcePrefab, GameObject spawnedInstance)
        {
            prefab = sourcePrefab;
            instance = spawnedInstance;
        }
    }

    private RoadScore score;
    private System.Random variation;
    private static readonly float[] RampDepth = {-1.65f,-.36f,.93f,2.22f,3.51f,4.8f,6.09f};
    private static readonly float[] RampHeight = {.91f,1.36f,1.87f,2.39f,2.64f,2.68f,2.38f};

    [Header("核心引用")]
    [Tooltip("玩家 Transform（用于绑定给迎面移动篷车）")]
    public Transform player;

    [Tooltip("金币预制体（Tag 应为 Coin）")]
    public GameObject coinPrefab;

    [Header("风之祝福 · 每段开头一个，首段固定为引风之羽")]
    public TreasurePickup[] blessings;
    private int segmentNumber;
    private int[] rewardOrder;

    [Header("单道可跳矮障碍")]
    [Tooltip("可跳过的单道低矮障碍：Obstacle_LowBarricade、Obstacle_HayBale")]
    public GameObject[] lowObstacles;

    [Header("单道不可跳高/长障碍")]
    [Tooltip("不可跳过的单道障碍：Obstacle_Barrels、Obstacle_CrateStack、Obstacle_Cart")]
    public GameObject[] tallObstacles;

    [Header("特殊玩法障碍")]
    [Tooltip("双道宽幅低矮木路障（宽 3.6m，放 X=-1 封左中道或 X=+1 封中右道）")]
    public GameObject wideLowBarrierPrefab;

    [Tooltip("木质斜坡跳台（低端上坡口朝向 -Z）")]
    public GameObject woodenRampPrefab;

    [Tooltip("迎面移动商队篷车（车头灯朝向 -Z，挂有 MovingCarriage）")]
    public GameObject movingCarriagePrefab;

    [Tooltip("低门木牌坊，站立碰撞，翻滚通过")]
    public GameObject overheadBeamPrefab;

    [Tooltip("启用翻滚低门，同时在首段安排一次可绕行的教学组合")]
    [SerializeField] private bool enableOverheadBeam = true;

    [Header("跑道与生成参数")]
    [Tooltip("相邻两条跑道中心线间距（与 PlayerControlScript.laneWidth 保持一致）")]
    [Min(0.1f)] public float laneWidth = 2f;

    [Tooltip("地面引导金币的生成高度")]
    public float groundCoinY = 0.8f;

    [Tooltip("单段 40 米跑道触发迎面移动篷车的概率（开局第 1 段强制不生成）")]
    [Range(0f, 1f)] public float movingCarriageChance = 0.4f;

    [Tooltip("迎面移动篷车在 40 米跑道内的初始 Z 坐标")]
    [Range(30f, 36f)] public float movingCarriageSpawnZ = 34f;

    // 按源预制体分类的对象池，及防重复入队校验集合
    private readonly Dictionary<GameObject, Queue<GameObject>> pools = new Dictionary<GameObject, Queue<GameObject>>();
    private readonly HashSet<GameObject> pooledInstances = new HashSet<GameObject>();
    private WindCity city;
    private Transform poolRoot;
    public int NextSection => segmentNumber;

    /// <summary>对象池累计创建的实例总数（用于验证池容量稳定不泄漏）。</summary>
    public int TotalCreatedCount { get; private set; }

    /// <summary>当前正处于跑道上活跃借出状态的实例数。</summary>
    public int ActiveSpawnedCount { get; private set; }

    /// <summary>当前正处于对象池内待命复用的实例数。</summary>
    public int PooledCount => pooledInstances.Count;

    private void Awake()
    {
        city = GetComponent<WindCity>();
        int seed=UnityEngine.Random.Range(0,int.MaxValue);
        variation=new System.Random(seed);
        score=new RoadScore(seed ^ 0x4397);
        EnsurePoolRoot();
    }

    private void EnsurePoolRoot()
    {
        if (poolRoot != null) return;
        GameObject rootObj = new GameObject("_TrackContentPool");
        rootObj.transform.SetParent(transform, false);
        poolRoot = rootObj.transform;
    }

    private Transform ResolvePlayer()
    {
        if (player != null) return player;
        PlayerControlScript controller = FindObjectOfType<PlayerControlScript>();
        if (controller != null)
        {
            player = controller.transform;
        }
        return player;
    }

    /// <summary>每段 40 米。把预先保留的无障碍路线与更丰厚的技巧线一同铺下。</summary>
    public void PopulateTrack(Transform trackRoot, List<SpawnedItem> spawnedBuffer, bool isFirstTrack,
                              TrackManager.District district = TrackManager.District.City)
    {
        if (!trackRoot || spawnedBuffer == null) return;
        EnsurePoolRoot();
        if (spawnedBuffer.Count > 0) ClearTrack(spawnedBuffer);

        Transform props=trackRoot.Find("Obstacles") ?? trackRoot;
        Transform coins=trackRoot.Find("Coins") ?? trackRoot;
        if (isFirstTrack)
        {
            segmentNumber=0;
            var trial=GameManager.Instance ? GameManager.Instance.Trial : null;
            if (trial!=null)
            {
                // 所有 Awake 结束后才读取参赛参数，避免初始化顺序影响首轮布置。
                variation=new System.Random(trial.Course.Seed);
                score=new RoadScore(trial.Course.Seed ^ 0x4397);
            }
            score.Rejoin(0);
        }
        int part=segmentNumber;
        var game=GameManager.Instance;
        // 竞速终点仍能看见远处城镇，终点后不再生成看似可拾取的道具。
        if (game && game.Trial!=null && part>=CommissionRoute.LapSections) return;
        if (game && game.Practicing)
        {
            segmentNumber++;
            if (isFirstTrack) Trail(coins,spawnedBuffer,0,6,30,12);
            else PlaceCommission(part,props,coins,spawnedBuffer);
            return;
        }
        var prop=blessings!=null && blessings.Length>0 ? NextBlessing() : null;
        segmentNumber++;
        if (prop)
        {
            var spot = new Vector3(score.Exit*laneWidth,.97f,isFirstTrack ? 8.9f : 2.55f);
            if (game && game.Journey!=null && game.Journey.Available)
            {
                var route=game.Journey.Schedule.OnSection(part,out int half);
                // 风场后半段仍在空中。祝福插在前后两枚飞行星币之间，不必提前收翼。
                if (route.Kind==Commission.Updraft && half==1)
                {
                    spot.x=route.LineAt(CommissionRoute.Tile+spot.z)*laneWidth;
                    spot.y=WindwayHeight;
                }
            }
            SpawnFromPool(prop.gameObject,coins,spot,spawnedBuffer);
        }

        if (isFirstTrack)
        {
            // 第一组障碍始终可以从两边走过，跟中线则学会先跳后滚。
            Trail(coins,spawnedBuffer,0,5.3f,7.1f,2);
            Trail(coins,spawnedBuffer,0,10.7f,14.3f,3);
            SpawnFromPool(Pick(lowObstacles),props,new Vector3(0,0,20),spawnedBuffer);
            Arc(coins,spawnedBuffer,0,20);
            if (enableOverheadBeam && overheadBeamPrefab)
            {
                SpawnFromPool(overheadBeamPrefab,props,new Vector3(0,0,32),spawnedBuffer);
                Trail(coins,spawnedBuffer,0,29,35,5,.48f);
            }
            return;
        }

        if (PlaceCommission(part,props,coins,spawnedBuffer)) return;

        // 城镇商队多，林间少，废墟更依赖石阵的节奏。
        float density=district==TrackManager.District.City ? 1.2f :
                      district==TrackManager.District.Forest ? .46f : .21f;
        score.Write(district, part, movingCarriagePrefab ? movingCarriageChance*density : 0,
                    enableOverheadBeam && overheadBeamPrefab, woodenRampPrefab);
        if (score.Coach!=RoadScore.Empty)
        {
            var coach=SpawnFromPool(movingCarriagePrefab,props,
                new Vector3(score.Coach*laneWidth,0,movingCarriageSpawnZ),spawnedBuffer);
            if (coach.TryGetComponent(out MovingCarriage carriage)) carriage.Initialize(ResolvePlayer());
        }
        foreach (var beat in score.beats)
            PlayBeat(beat,props,coins,spawnedBuffer);
    }

    private void PlayBeat(RoadScore.Beat beat, Transform props, Transform coins, List<SpawnedItem> items)
    {
        int lane=beat.lane;
        float z=beat.z;
        var origin=new Vector3(lane*laneWidth,0,z);
        if (beat.wall!=RoadScore.Empty)
            SpawnFromPool(Pick(tallObstacles),props,new Vector3(beat.wall*laneWidth,0,z),items);

        switch(beat.action)
        {
            case RoadScore.Step.Fork:
                // 一个足够提前看清的窄口，前后拍都只需要一次变道。
                SpawnFromPool(Pick(tallObstacles),props,new Vector3((-lane-beat.wall)*laneWidth,0,z),items);
                Trail(coins,items,lane,z-3.25f,z+3.25f,5);
                break;
            case RoadScore.Step.Bank:
                SpawnFromPool(wideLowBarrierPrefab,props,new Vector3(-beat.bypass*laneWidth*.5f,0,z),items);
                Arc(coins,items,lane,z);
                break;
            case RoadScore.Step.Leap:
                SpawnFromPool(Pick(lowObstacles),props,origin,items);
                Arc(coins,items,lane,z);
                break;
            case RoadScore.Step.Roll:
                SpawnFromPool(overheadBeamPrefab,props,origin,items);
                Trail(coins,items,lane,z-3.13f,z+3.13f,6,.46f);
                break;
            case RoadScore.Step.Ramp:
                SpawnFromPool(woodenRampPrefab,props,origin,items);
                for(int i=0;i<RampDepth.Length;++i)
                    SpawnFromPool(coinPrefab,coins,new Vector3(origin.x,RampHeight[i],z+RampDepth[i]),items);
                break;
            case RoadScore.Step.Rest:
                // 冲上台后给大约十米完整净空，星币在落地一侧重新出现。
                Trail(coins,items,lane,z,z+3.1f,3);
                break;
            default:
                Trail(coins,items,lane,z-2.8f,z+2.8f,4);
                break;
        }
        // 直走支路的回报较少。穿门和跨栏的密串星币同时提示姿势与时机。
        if (lane!=beat.bypass) Trail(coins,items,beat.bypass,z-1.48f,z+1.48f,2);
    }

    /// <summary>
    /// 回收某段跑道上的全部动态生成障碍物与金币（含已被吃掉而 SetActive(false) 的金币），
    /// 安全归还各自的对象池，防止重复入队。
    /// </summary>
    public void ClearTrack(List<SpawnedItem> spawnedBuffer)
    {
        if (spawnedBuffer == null || spawnedBuffer.Count == 0) return;
        EnsurePoolRoot();

        for (int i = 0; i < spawnedBuffer.Count; i++)
        {
            SpawnedItem item = spawnedBuffer[i];
            ReturnToPool(item.prefab, item.instance);
        }

        spawnedBuffer.Clear();
    }

    private TreasurePickup NextBlessing()
    {
        int n = blessings.Length;
        int k = segmentNumber % n;
        if (rewardOrder == null || rewardOrder.Length != n || segmentNumber == 0)
        {
            // 头三段按图鉴顺序教学。后续每轮各出现一次，避免滑翔周期恰好总跳过同类道具。
            rewardOrder = new int[n];
            for (int j=0; j<n; j++) rewardOrder[j] = j;
        }
        else if (k == 0 && n > 1)
        {
            int previous = rewardOrder[n-1];
            for (int j=n-1; j>0; j--)
            {
                int other = variation.Next(j+1);
                (rewardOrder[j],rewardOrder[other]) = (rewardOrder[other],rewardOrder[j]);
            }
            if (rewardOrder[0] == previous)
                (rewardOrder[0],rewardOrder[1]) = (rewardOrder[1],rewardOrder[0]);
        }
        return blessings[rewardOrder[k]];
    }

    private GameObject SpawnFromPool(GameObject prefab, Transform parent, Vector3 localPos, List<SpawnedItem> record)
    {
        if (prefab == null) return null;

        GameObject instance = null;
        if (pools.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            while (queue.Count > 0 && instance == null)
            {
                instance = queue.Dequeue();
                if (instance != null)
                {
                    pooledInstances.Remove(instance);
                }
            }
        }

        if (instance == null)
        {
            instance = Instantiate(prefab, parent);
            if (city && prefab != coinPrefab && !instance.CompareTag("Item")) city.Dress(instance);
            if (instance.CompareTag("Obstacle") && instance.TryGetComponent(out BoxCollider box)
                && box.center.y + box.size.y * .5f > 1.2f)
                instance.AddComponent<ObstacleVisibility>().Bind(ResolvePlayer(),box);
            TotalCreatedCount++;
        }
        else
        {
            instance.transform.SetParent(parent, false);
        }

        instance.transform.localPosition = localPos;
        instance.transform.localRotation = prefab.transform.localRotation;
        instance.transform.localScale = prefab.transform.localScale;
        instance.SetActive(true);

        ActiveSpawnedCount++;
        record.Add(new SpawnedItem(prefab, instance));
        return instance;
    }

    private void ReturnToPool(GameObject prefab, GameObject instance)
    {
        if (prefab == null || instance == null) return;

        // 严格防重复入队
        if (pooledInstances.Contains(instance))
        {
            return;
        }

        instance.SetActive(false);
        instance.transform.SetParent(poolRoot, false);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;

        if (!pools.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>();
            pools[prefab] = queue;
        }

        queue.Enqueue(instance);
        pooledInstances.Add(instance);
        ActiveSpawnedCount = Mathf.Max(0, ActiveSpawnedCount - 1);
    }

    private GameObject Pick(GameObject[] prefabs)
    {
        if (prefabs==null || prefabs.Length==0) return null;
        int start=variation.Next(prefabs.Length);
        for (int i=0;i<prefabs.Length;i++)
        {
            var candidate=prefabs[(start+i)%prefabs.Length];
            if (candidate) return candidate;
        }
        return null;
    }

    private void Trail(Transform root,List<SpawnedItem> items,int lane,float from,float to,int count,float y=-1)
    {
        for (int i=0;i<count;++i)
        {
            float z=Mathf.Lerp(from,to,i/(float)Mathf.Max(1,count-1));
            SpawnFromPool(coinPrefab,root,new Vector3(lane*laneWidth,y<0 ? groundCoinY : y,z),items);
        }
    }

    // 起跳提前约四米。抛物线按行进距离布点，加速时与玩家物理保持同一量纲。
    private void Arc(Transform root,List<SpawnedItem> items,int lane,float center)
    {
        for (int i=-3;i<=3;++i)
        {
            float u=i/3f;
            var point=new Vector3(lane*laneWidth,2.18f-1.16f*u*u,center+3.6f*u);
            SpawnFromPool(coinPrefab,root,point,items);
        }
    }
}
