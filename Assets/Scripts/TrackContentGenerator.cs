using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 跑道内容动态随机生成器（对象池化）：
/// 管理全部障碍物与金币的对象池，并按防死局、防穿模的安全切片模板，
/// 为每段 40 米跑道动态铺设差异化的障碍物组合与配套引导金币。
/// </summary>
public class TrackContentGenerator : MonoBehaviour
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

    private enum SlicePattern
    {
        SingleLowJumpArc,
        DualLowJumpChoice,
        WideLowWithSideCoins,
        WideLowWithJumpArc,
        DoubleTallNarrowGap,
        TallAndLowMix,
        RampLaunchCoins,
        WeaveSlalomCoins,
        SingleTallWithGuide,
        OverheadBeamGate
    }

    private const int NoLane = -99;
    private static readonly float[] SlotZPositions = { 10f, 20f, 30f };
    private static readonly int[] AllLanes = { -1, 0, 1 };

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
    private readonly List<SlicePattern> candidatePatterns = new List<SlicePattern>(12);
    private readonly List<int> candidateWeights = new List<int>(12);
    private readonly List<int> tempLanes = new List<int>(3);

    private WindCity city;
    private Transform poolRoot;
    private SlicePattern? lastPattern;
    private int lastGuideLane = 0;

    /// <summary>对象池累计创建的实例总数（用于验证池容量稳定不泄漏）。</summary>
    public int TotalCreatedCount { get; private set; }

    /// <summary>当前正处于跑道上活跃借出状态的实例数。</summary>
    public int ActiveSpawnedCount { get; private set; }

    /// <summary>当前正处于对象池内待命复用的实例数。</summary>
    public int PooledCount => pooledInstances.Count;

    private void Awake()
    {
        city = GetComponent<WindCity>();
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

    /// <summary>
    /// 为一段刚激活的 40 米跑道动态铺设障碍物与配套金币。
    /// </summary>
    /// <param name="trackRoot">跑道段根节点 Transform</param>
    /// <param name="spawnedBuffer">该跑道专属的生成记录列表（复用缓存，零 GC）</param>
    /// <param name="isFirstTrack">是否为开局第 1 段安全跑道</param>
    public void PopulateTrack(Transform trackRoot, List<SpawnedItem> spawnedBuffer, bool isFirstTrack)
    {
        if (trackRoot == null || spawnedBuffer == null) return;
        EnsurePoolRoot();

        // 防呆：如果该段上次遗留未清理项，先安全回收
        if (spawnedBuffer.Count > 0)
        {
            ClearTrack(spawnedBuffer);
        }

        Transform obstaclesParent = trackRoot.Find("Obstacles");
        if (obstaclesParent == null) obstaclesParent = trackRoot;

        Transform coinsParent = trackRoot.Find("Coins");
        if (coinsParent == null) coinsParent = trackRoot;

        // 1. 决定本段是否生成迎面移动篷车（开局第 1 段强制不生成；每段最多 1 辆）
        int carriageLane = NoLane;
        if (!isFirstTrack && movingCarriagePrefab != null && UnityEngine.Random.value < movingCarriageChance)
        {
            carriageLane = AllLanes[UnityEngine.Random.Range(0, AllLanes.Length)];
            GameObject carriageObj = SpawnFromPool(
                movingCarriagePrefab,
                obstaclesParent,
                new Vector3(carriageLane * laneWidth, 0f, movingCarriageSpawnZ),
                spawnedBuffer
            );
            MovingCarriage carriage = carriageObj.GetComponent<MovingCarriage>();
            if (carriage != null)
            {
                carriage.Initialize(ResolvePlayer());
            }
        }

        // 放在切片之间的空档，衔接前一条星币路线，并避开整段预留的篷车道。
        if (isFirstTrack) segmentNumber = 0;
        if (blessings != null && blessings.Length > 0)
        {
            var prop = NextBlessing();
            int lane = isFirstTrack ? 0 : lastGuideLane;
            if (lane == carriageLane) lane = lane == 0 ? 1 : 0;
            if (prop) SpawnFromPool(prop.gameObject, coinsParent,
                new Vector3(lane * laneWidth, .97f, isFirstTrack ? 8.9f : 3f), spawnedBuffer);
        }
        segmentNumber++;

        // 2. 逐个切片槽位（Z = 10, 20, 30）生成合法组合；追踪斜坡落地清空车道
        int rampBlockedLane = NoLane;
        for (int slotIndex = 0; slotIndex < SlotZPositions.Length; slotIndex++)
        {
            float slotZ = SlotZPositions[slotIndex];

            // 开局第一组星币让出中央位置，避免羽毛与星币重叠。
            if (isFirstTrack && slotIndex == 0)
            {
                SpawnGroundCoinLine(coinsParent, spawnedBuffer, 0, 5.3f, 7.1f, 2);
                SpawnGroundCoinLine(coinsParent, spawnedBuffer, 0, 10.7f, 14.3f, 3);
                lastGuideLane = 0;
                continue;
            }

            // 首段用金币弧线教跳跃、低位直线教翻滚。两条边道全程可绕行。
            if (isFirstTrack && enableOverheadBeam && overheadBeamPrefab && HasValidArray(lowObstacles))
            {
                if (slotIndex == 1)
                {
                    SpawnFromPool(PickRandomPrefab(lowObstacles), obstaclesParent,
                        new Vector3(0, 0, slotZ), spawnedBuffer);
                    SpawnJumpArcCoins(coinsParent, spawnedBuffer, 0, slotZ);
                }
                else
                {
                    const float gateZ = 32f;
                    SpawnFromPool(overheadBeamPrefab, obstaclesParent, new Vector3(0, 0, gateZ), spawnedBuffer);
                    SpawnGroundCoinLine(coinsParent, spawnedBuffer, 0, gateZ - 3, gateZ + 3, 5, .48f);
                    lastPattern = SlicePattern.OverheadBeamGate;
                }
                lastGuideLane = 0;
                continue;
            }

            // 收集当前槽位允许放置静态障碍物的合法车道（排除篷车专属车道与上个槽位斜坡的落地车道）
            CollectAvailableLanes(carriageLane, rampBlockedLane, tempLanes);

            // 若当前仅剩 0 条可用车道，直接铺设引导金币
            if (tempLanes.Count == 0)
            {
                int safeLane = PickSafeWalkLane(carriageLane);
                SpawnGroundCoinLine(coinsParent, spawnedBuffer, safeLane, slotZ - 3f, slotZ + 3f, 4);
                rampBlockedLane = NoLane;
                continue;
            }

            bool allowRamp = slotIndex < SlotZPositions.Length - 1; // 仅在 Z=10 或 Z=20 放斜坡，确保同段后一槽位留空落地
            SlicePattern chosen = PickWeightedPattern(carriageLane, rampBlockedLane, tempLanes.Count, allowRamp);
            lastPattern = chosen;

            // 执行切片生成，并返回本槽位是否产生新的斜坡落地保护车道
            int nextRampBlockedLane = ExecutePattern(
                chosen,
                slotZ,
                carriageLane,
                rampBlockedLane,
                obstaclesParent,
                coinsParent,
                spawnedBuffer
            );
            rampBlockedLane = nextRampBlockedLane;
        }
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
                int other = UnityEngine.Random.Range(0,j+1);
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

    private void CollectAvailableLanes(int carriageLane, int rampBlockedLane, List<int> results)
    {
        results.Clear();
        for (int i = 0; i < AllLanes.Length; i++)
        {
            int lane = AllLanes[i];
            if (lane == carriageLane || lane == rampBlockedLane) continue;
            results.Add(lane);
        }
    }

    private int PickSafeWalkLane(int carriageLane)
    {
        if (carriageLane == NoLane) return lastGuideLane;
        for (int i = 0; i < AllLanes.Length; i++)
        {
            if (AllLanes[i] != carriageLane) return AllLanes[i];
        }
        return 0;
    }

    private bool HasValidArray(GameObject[] arr)
    {
        if (arr == null || arr.Length == 0) return false;
        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] != null) return true;
        }
        return false;
    }

    private GameObject PickRandomPrefab(GameObject[] arr)
    {
        if (arr == null || arr.Length == 0) return null;
        int start = UnityEngine.Random.Range(0, arr.Length);
        for (int i = 0; i < arr.Length; i++)
        {
            GameObject candidate = arr[(start + i) % arr.Length];
            if (candidate != null) return candidate;
        }
        return null;
    }

    private bool CanPlaceWideBarrier(int carriageLane, int rampBlockedLane, out int centerOffsetSign)
    {
        // WideLowBarrier 放在 X = -1 覆盖车道 (-1, 0)，放在 X = +1 覆盖车道 (0, +1)
        bool leftMidValid = carriageLane != -1 && carriageLane != 0 && rampBlockedLane != -1 && rampBlockedLane != 0;
        bool midRightValid = carriageLane != 0 && carriageLane != 1 && rampBlockedLane != 0 && rampBlockedLane != 1;

        if (leftMidValid && midRightValid)
        {
            centerOffsetSign = UnityEngine.Random.value < 0.5f ? -1 : 1;
            return true;
        }
        if (leftMidValid)
        {
            centerOffsetSign = -1;
            return true;
        }
        if (midRightValid)
        {
            centerOffsetSign = 1;
            return true;
        }
        centerOffsetSign = 0;
        return false;
    }

    private SlicePattern PickWeightedPattern(int carriageLane, int rampBlockedLane, int availCount, bool allowRamp)
    {
        candidatePatterns.Clear();
        candidateWeights.Clear();

        bool hasLow = HasValidArray(lowObstacles);
        bool hasTall = HasValidArray(tallObstacles);
        bool hasWide = wideLowBarrierPrefab != null && CanPlaceWideBarrier(carriageLane, rampBlockedLane, out _);
        bool hasRamp = allowRamp && woodenRampPrefab != null && availCount >= 1;
        bool hasBeam = enableOverheadBeam && overheadBeamPrefab != null && availCount >= 1;
        bool hasCarriage = carriageLane != NoLane;

        // 1. 单道矮障碍 + 跳跃抛物线金币
        if (hasLow && availCount >= 1) AddCandidate(SlicePattern.SingleLowJumpArc, 15);
        // 2. 双道可跳矮障碍（需至少 2 条可用道，且保留 1 条安全道）
        if (hasLow && availCount >= 2 && (!hasCarriage || availCount >= 2)) AddCandidate(SlicePattern.DualLowJumpChoice, 10);
        // 3. 双道宽矮路障 + 空道直线金币
        if (hasWide) AddCandidate(SlicePattern.WideLowWithSideCoins, 14);
        // 4. 双道宽矮路障 + 跳跃抛物线金币
        if (hasWide) AddCandidate(SlicePattern.WideLowWithJumpArc, 12);
        // 5. 双道高障碍窄通道（仅在无篷车占用车道且 3 道皆可用时启用，严禁堵死仅剩安全道）
        if (hasTall && !hasCarriage && availCount == 3) AddCandidate(SlicePattern.DoubleTallNarrowGap, 15);
        // 6. 高低混搭（一道高 + 一道矮 + 一道全空，无篷车时 3 道齐全；有篷车时降级为不封死剩余道）
        if (hasTall && hasLow && !hasCarriage && availCount >= 2) AddCandidate(SlicePattern.TallAndLowMix, 15);
        // 7. 斜坡飞跃奖励（仅 Z=10 或 Z=20 槽位）
        if (hasRamp) AddCandidate(SlicePattern.RampLaunchCoins, 14);
        // 8. 换道蛇形引导金币段
        if ((hasLow || hasTall) && availCount >= 1) AddCandidate(SlicePattern.WeaveSlalomCoins, 11);
        // 9. 单道高障碍 + 清晰安全道引导金币（有篷车时极佳，绝不造成死局）
        if (hasTall && availCount >= 1 && (availCount >= 2 || !hasCarriage)) AddCandidate(SlicePattern.SingleTallWithGuide, hasCarriage ? 18 : 10);
        // 10. 低门，留一条不用翻滚的绕行车道。
        if (hasBeam) AddCandidate(SlicePattern.OverheadBeamGate, 12);

        if (candidatePatterns.Count == 0)
        {
            return SlicePattern.WeaveSlalomCoins;
        }

        // 尽量避免连续两个槽位抽到完全相同的模板
        int totalWeight = 0;
        for (int i = 0; i < candidatePatterns.Count; i++)
        {
            if (candidatePatterns.Count > 1 && lastPattern.HasValue && candidatePatterns[i] == lastPattern.Value)
            {
                candidateWeights[i] = 0;
            }
            totalWeight += candidateWeights[i];
        }

        if (totalWeight <= 0)
        {
            return candidatePatterns[UnityEngine.Random.Range(0, candidatePatterns.Count)];
        }

        int roll = UnityEngine.Random.Range(0, totalWeight);
        int acc = 0;
        for (int i = 0; i < candidatePatterns.Count; i++)
        {
            acc += candidateWeights[i];
            if (roll < acc) return candidatePatterns[i];
        }
        return candidatePatterns[candidatePatterns.Count - 1];
    }

    private void AddCandidate(SlicePattern pattern, int weight)
    {
        candidatePatterns.Add(pattern);
        candidateWeights.Add(weight);
    }

    private int ExecutePattern(
        SlicePattern pattern,
        float slotZ,
        int carriageLane,
        int rampBlockedLane,
        Transform obstaclesParent,
        Transform coinsParent,
        List<SpawnedItem> record)
    {
        switch (pattern)
        {
            case SlicePattern.SingleLowJumpArc:
            {
                int lane = tempLanes[UnityEngine.Random.Range(0, tempLanes.Count)];
                SpawnFromPool(PickRandomPrefab(lowObstacles), obstaclesParent, new Vector3(lane * laneWidth, 0f, slotZ), record);
                SpawnJumpArcCoins(coinsParent, record, lane, slotZ);
                lastGuideLane = lane;
                return NoLane;
            }

            case SlicePattern.DualLowJumpChoice:
            {
                int idxA = UnityEngine.Random.Range(0, tempLanes.Count);
                int laneA = tempLanes[idxA];
                int laneB = tempLanes[(idxA + 1) % tempLanes.Count];
                // 避免有篷车时两条剩余道都放障碍（确保至少一条非篷车无障碍道）
                if (carriageLane != NoLane)
                {
                    SpawnFromPool(PickRandomPrefab(lowObstacles), obstaclesParent, new Vector3(laneA * laneWidth, 0f, slotZ), record);
                    SpawnJumpArcCoins(coinsParent, record, laneA, slotZ);
                    SpawnGroundCoinLine(coinsParent, record, laneB, slotZ - 2.5f, slotZ + 2.5f, 3);
                    lastGuideLane = laneB;
                    return NoLane;
                }

                SpawnFromPool(PickRandomPrefab(lowObstacles), obstaclesParent, new Vector3(laneA * laneWidth, 0f, slotZ), record);
                SpawnFromPool(PickRandomPrefab(lowObstacles), obstaclesParent, new Vector3(laneB * laneWidth, 0f, slotZ), record);
                SpawnJumpArcCoins(coinsParent, record, laneA, slotZ);
                lastGuideLane = laneA;
                return NoLane;
            }

            case SlicePattern.WideLowWithSideCoins:
            {
                if (CanPlaceWideBarrier(carriageLane, rampBlockedLane, out int sign))
                {
                    // sign = -1 -> X = -1 (封 -1, 0，空 +1)；sign = +1 -> X = +1 (封 0, +1，空 -1)
                    float centerX = sign * (laneWidth * 0.5f);
                    int freeLane = -sign;
                    SpawnFromPool(wideLowBarrierPrefab, obstaclesParent, new Vector3(centerX, 0f, slotZ), record);
                    if (freeLane != carriageLane)
                    {
                        SpawnGroundCoinLine(coinsParent, record, freeLane, slotZ - 3f, slotZ + 3f, 4);
                        lastGuideLane = freeLane;
                    }
                    else
                    {
                        int jumpLane = sign < 0 ? -1 : 1;
                        SpawnJumpArcCoins(coinsParent, record, jumpLane, slotZ);
                        lastGuideLane = jumpLane;
                    }
                }
                return NoLane;
            }

            case SlicePattern.WideLowWithJumpArc:
            {
                if (CanPlaceWideBarrier(carriageLane, rampBlockedLane, out int sign))
                {
                    float centerX = sign * (laneWidth * 0.5f);
                    SpawnFromPool(wideLowBarrierPrefab, obstaclesParent, new Vector3(centerX, 0f, slotZ), record);
                    // 在被封的两条跑道中随机选一条生成 5 颗跳跃抛物线金币
                    int jumpLane = UnityEngine.Random.value < 0.5f ? 0 : sign;
                    SpawnJumpArcCoins(coinsParent, record, jumpLane, slotZ);
                    lastGuideLane = jumpLane;
                }
                return NoLane;
            }

            case SlicePattern.DoubleTallNarrowGap:
            {
                // 严禁三道全封：选 1 条唯一安全空道，其余 2 道放高障碍
                int safeLane = AllLanes[UnityEngine.Random.Range(0, AllLanes.Length)];
                for (int i = 0; i < AllLanes.Length; i++)
                {
                    int lane = AllLanes[i];
                    if (lane == safeLane) continue;
                    SpawnFromPool(PickRandomPrefab(tallObstacles), obstaclesParent, new Vector3(lane * laneWidth, 0f, slotZ), record);
                }
                SpawnGroundCoinLine(coinsParent, record, safeLane, slotZ - 3f, slotZ + 3f, 4);
                lastGuideLane = safeLane;
                return NoLane;
            }

            case SlicePattern.TallAndLowMix:
            {
                int tallIdx = UnityEngine.Random.Range(0, tempLanes.Count);
                int tallLane = tempLanes[tallIdx];
                int lowLane = tempLanes[(tallIdx + 1) % tempLanes.Count];
                SpawnFromPool(PickRandomPrefab(tallObstacles), obstaclesParent, new Vector3(tallLane * laneWidth, 0f, slotZ), record);
                SpawnFromPool(PickRandomPrefab(lowObstacles), obstaclesParent, new Vector3(lowLane * laneWidth, 0f, slotZ), record);

                // 找出全空安全道，随机奖励矮障跳币或空道直线币
                int openLane = 0;
                for (int i = 0; i < AllLanes.Length; i++)
                {
                    if (AllLanes[i] != tallLane && AllLanes[i] != lowLane)
                    {
                        openLane = AllLanes[i];
                        break;
                    }
                }
                if (UnityEngine.Random.value < 0.6f)
                {
                    SpawnJumpArcCoins(coinsParent, record, lowLane, slotZ);
                    lastGuideLane = lowLane;
                }
                else
                {
                    SpawnGroundCoinLine(coinsParent, record, openLane, slotZ - 2.5f, slotZ + 2.5f, 3);
                    lastGuideLane = openLane;
                }
                return NoLane;
            }

            case SlicePattern.RampLaunchCoins:
            {
                int rampLane = tempLanes[UnityEngine.Random.Range(0, tempLanes.Count)];
                SpawnFromPool(woodenRampPrefab, obstaclesParent, new Vector3(rampLane * laneWidth, 0f, slotZ), record);
                SpawnRampLaunchCoins(coinsParent, record, rampLane, slotZ);

                // 若当前无篷车且仍有至少 2 条其余可用道，可在另一道搭配 1 个单道高障碍增加节奏感
                if (carriageLane == NoLane && HasValidArray(tallObstacles) && tempLanes.Count >= 3)
                {
                    for (int i = 0; i < tempLanes.Count; i++)
                    {
                        if (tempLanes[i] != rampLane)
                        {
                            SpawnFromPool(PickRandomPrefab(tallObstacles), obstaclesParent, new Vector3(tempLanes[i] * laneWidth, 0f, slotZ), record);
                            break;
                        }
                    }
                }

                lastGuideLane = rampLane;
                // 通知下一槽位保持该车道清空，确保斜坡飞跃落地安全
                return rampLane;
            }

            case SlicePattern.WeaveSlalomCoins:
            {
                // 1. 优先从可用车道中选择边道（-1 或 +1）放置障碍物，把相邻的两条安全车道留出来
                int obstacleLane = PickPreferredSideLane(tempLanes);
                GameObject prefab = HasValidArray(tallObstacles) && UnityEngine.Random.value < 0.5f
                    ? PickRandomPrefab(tallObstacles)
                    : PickRandomPrefab(lowObstacles);
                if (prefab != null)
                {
                    SpawnFromPool(prefab, obstaclesParent, new Vector3(obstacleLane * laneWidth, 0f, slotZ), record);
                }
                else
                {
                    obstacleLane = NoLane;
                }

                // 2. 严格检查是否存在相邻且均未被障碍物与移动篷车占用的两条空闲车道 (-1, 0) 或 (0, +1)
                bool leftFree = -1 != obstacleLane && -1 != carriageLane;
                bool midFree  =  0 != obstacleLane &&  0 != carriageLane;
                bool rightFree = 1 != obstacleLane &&  1 != carriageLane;

                bool leftMidFree = leftFree && midFree;
                bool midRightFree = midFree && rightFree;

                if (leftMidFree || midRightFree)
                {
                    int laneA, laneB;
                    if (leftMidFree && midRightFree)
                    {
                        bool chooseLeftMid = lastGuideLane < 0 || (lastGuideLane == 0 && UnityEngine.Random.value < 0.5f);
                        laneA = chooseLeftMid ? -1 : 0;
                        laneB = chooseLeftMid ? 0 : 1;
                    }
                    else if (leftMidFree)
                    {
                        laneA = -1;
                        laneB = 0;
                    }
                    else
                    {
                        laneA = 0;
                        laneB = 1;
                    }

                    // 起点尽量衔接 lastGuideLane；若上一引导道不在该相邻空道对中，则从中道 0 向空闲边道过渡
                    int startLane;
                    int targetLane;
                    if (lastGuideLane == laneA)
                    {
                        startLane = laneA;
                        targetLane = laneB;
                    }
                    else if (lastGuideLane == laneB)
                    {
                        startLane = laneB;
                        targetLane = laneA;
                    }
                    else
                    {
                        startLane = 0;
                        targetLane = (laneA == 0) ? laneB : laneA;
                    }

                    SpawnDiagonalCoinTrail(coinsParent, record, startLane, targetLane, slotZ - 3.2f, slotZ + 3.2f, 5);
                    lastGuideLane = targetLane;
                }
                else
                {
                    // 中道被占导致无相邻空道：退回在单条安全车道铺设直线金币，严禁斜穿中道障碍或移动篷车
                    int safeLane = (lastGuideLane != obstacleLane && lastGuideLane != carriageLane)
                        ? lastGuideLane
                        : PickDistinctSafeLane(obstacleLane, carriageLane);
                    SpawnGroundCoinLine(coinsParent, record, safeLane, slotZ - 3f, slotZ + 3f, 4);
                    lastGuideLane = safeLane;
                }
                return NoLane;
            }

            case SlicePattern.SingleTallWithGuide:
            {
                int tallLane = tempLanes[UnityEngine.Random.Range(0, tempLanes.Count)];
                SpawnFromPool(PickRandomPrefab(tallObstacles), obstaclesParent, new Vector3(tallLane * laneWidth, 0f, slotZ), record);
                int guideLane = PickDistinctSafeLane(tallLane, carriageLane);
                SpawnGroundCoinLine(coinsParent, record, guideLane, slotZ - 3f, slotZ + 3f, 4);
                lastGuideLane = guideLane;
                return NoLane;
            }

            case SlicePattern.OverheadBeamGate:
            {
                int beamLane = tempLanes[UnityEngine.Random.Range(0, tempLanes.Count)];
                SpawnFromPool(overheadBeamPrefab, obstaclesParent, new Vector3(beamLane * laneWidth, 0f, slotZ), record);
                SpawnGroundCoinLine(coinsParent, record, beamLane, slotZ - 2.4f, slotZ + 2.4f, 4, .48f);

                if (carriageLane == NoLane && HasValidArray(tallObstacles) && tempLanes.Count >= 3)
                {
                    for (int i = 0; i < tempLanes.Count; i++)
                    {
                        if (tempLanes[i] != beamLane)
                        {
                            SpawnFromPool(PickRandomPrefab(tallObstacles), obstaclesParent, new Vector3(tempLanes[i] * laneWidth, 0f, slotZ), record);
                            break;
                        }
                    }
                }
                lastGuideLane = beamLane;
                return NoLane;
            }
        }

        return NoLane;
    }

    private int PickPreferredSideLane(List<int> lanes)
    {
        bool hasLeft = false;
        bool hasRight = false;
        for (int i = 0; i < lanes.Count; i++)
        {
            if (lanes[i] == -1) hasLeft = true;
            else if (lanes[i] == 1) hasRight = true;
        }
        if (hasLeft && hasRight) return UnityEngine.Random.value < 0.5f ? -1 : 1;
        if (hasLeft) return -1;
        if (hasRight) return 1;
        return lanes[UnityEngine.Random.Range(0, lanes.Count)];
    }

    private int PickDistinctSafeLane(int blockedLaneA, int blockedLaneB)
    {
        for (int i = 0; i < AllLanes.Length; i++)
        {
            int lane = AllLanes[i];
            if (lane != blockedLaneA && lane != blockedLaneB)
            {
                return lane;
            }
        }
        return 0;
    }

    /// <summary>在指定跑道生成一条直线地面引导金币。</summary>
    private void SpawnGroundCoinLine(Transform coinsParent, List<SpawnedItem> record, int lane, float zStart, float zEnd, int count, float customY = -1f)
    {
        if (coinPrefab == null || count <= 0) return;
        float x = lane * laneWidth;
        float y = customY > 0f ? customY : groundCoinY;
        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0.5f : (float)i / (count - 1);
            float z = Mathf.Lerp(zStart, zEnd, t);
            SpawnFromPool(coinPrefab, coinsParent, new Vector3(x, y, z), record);
        }
    }

    /// <summary>在矮障碍上方生成 5 颗跳跃抛物线金币（高度从 1.0 升至 2.1 再回落至 1.0）。</summary>
    private void SpawnJumpArcCoins(Transform coinsParent, List<SpawnedItem> record, int lane, float centerZ)
    {
        if (coinPrefab == null) return;
        float x = lane * laneWidth;
        const float halfSpan = 2.25f;
        for (int i = -2; i <= 2; i++)
        {
            float t = i * 0.5f; // -1, -0.5, 0, 0.5, 1
            float y = 2.1f - 1.1f * t * t; // 1.0 -> 1.825 -> 2.1 -> 1.825 -> 1.0
            float z = centerZ + halfSpan * t;
            SpawnFromPool(coinPrefab, coinsParent, new Vector3(x, y, z), record);
        }
    }

    /// <summary>沿斜坡坡面攀升并在坡顶腾空生成 7 颗高空飞跃奖励金币（Y 从 0.9 升至 2.7 再回落）。</summary>
    private void SpawnRampLaunchCoins(Transform coinsParent, List<SpawnedItem> record, int lane, float rampCenterZ)
    {
        if (coinPrefab == null) return;
        float x = lane * laneWidth;
        // 相对斜坡中心 Z 的 (dz, y) 采样点：覆盖坡口(-1.4) -> 坡顶(+1.9) -> 腾空最高点(+3.1, Y=2.7) -> 下落(+5.4)
        float[] dZs = { -1.4f, -0.3f, 0.8f, 1.9f, 3.1f, 4.3f, 5.4f };
        float[] ys  = {  0.90f, 1.45f, 2.00f, 2.45f, 2.70f, 2.40f, 1.75f };
        for (int i = 0; i < dZs.Length; i++)
        {
            SpawnFromPool(coinPrefab, coinsParent, new Vector3(x, ys[i], rampCenterZ + dZs[i]), record);
        }
    }

    /// <summary>生成斜向换道引导金币串（从 startLane 平滑过渡到 targetLane）。</summary>
    private void SpawnDiagonalCoinTrail(Transform coinsParent, List<SpawnedItem> record, int startLane, int targetLane, float zStart, float zEnd, int count)
    {
        if (coinPrefab == null || count <= 0) return;
        float x0 = startLane * laneWidth;
        float x1 = targetLane * laneWidth;
        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0.5f : (float)i / (count - 1);
            float x = Mathf.Lerp(x0, x1, t);
            float z = Mathf.Lerp(zStart, zEnd, t);
            SpawnFromPool(coinPrefab, coinsParent, new Vector3(x, groundCoinY, z), record);
        }
    }
}
