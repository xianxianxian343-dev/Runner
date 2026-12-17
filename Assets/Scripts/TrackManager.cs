using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 每轮依次经过城镇、低语森林、风龙废墟。每个预制体只创建一次，动态内容单独归还对象池。
/// </summary>
public sealed class TrackManager : MonoBehaviour
{
    public enum District { City, Forest, Ruins }
    private static readonly string[] RegionNames = { "蒙德城", "低语森林", "风龙废墟" };

    [Header("路线与生成器")]
    public Transform player;
    [Tooltip("依次放入城镇、森林、废墟。第一段为开局商业街。")]
    public GameObject[] trackPrefabs;
    [Tooltip("与城内五段同序，花架、旗帜和水岸装饰不参与碰撞。")]
    public GameObject[] streetDecorations;
    public TrackContentGenerator contentGenerator;
    [Min(1)] public int forestStart = 5;
    [Min(2)] public int ruinsStart = 9;

    [Header("视距与回收")]
    [Min(2)] public int activeTrackCount = 7;
    [Tooltip("离开上一段后保留一段距离，让跟拍镜头通过。")]
    [Min(0)] public float recycleBuffer = 12f;

    // 清单只由 PlayerSceneryBuild 写入构建场景副本。编辑器与自定义跑道默认没有条目。
    [SerializeField, HideInInspector] private Mesh[] playerScenery;
#if UNITY_EDITOR
    public void SetPlayerSceneryForBuild(Mesh[] meshes) => playerScenery = meshes;
#endif

    private sealed class TrackUnit
    {
        public GameObject road;
        public Transform endPoint;
        public District area;
        public readonly List<TrackContentGenerator.SpawnedItem> contents = new List<TrackContentGenerator.SpawnedItem>(52);
    }

    private readonly Queue<TrackUnit> live = new Queue<TrackUnit>(8);
    private readonly List<TrackUnit> itinerary = new List<TrackUnit>(13);
    private int next;
    private int capacity;
    private float nextCrossing = float.NegativeInfinity;
    private Vector3 front;

    public int ActiveTrackUnits => live.Count;
    public District CurrentRegion { get; private set; }

    private void Start()
    {
        var city = GetComponent<WindCity>();
        if (!contentGenerator) contentGenerator = GetComponent<TrackContentGenerator>();
        if (!player || trackPrefabs == null || trackPrefabs.Length == 0)
        {
            Debug.LogError("跑道管理器需要角色与跑道预制体",this);
            return;
        }

        // 预制体顺序确定区域归属。道路与其装饰一起移动，不反复生成景观。
        for (int i=0; i<trackPrefabs.Length; i++)
        {
            var source = trackPrefabs[i];
            if (!source || !source.transform.Find("EndPoint"))
            {
                Debug.LogError($"第 {i+1} 段缺少预制体或 EndPoint",this);
                continue;
            }
            var obj = Instantiate(source, Vector3.zero, Quaternion.identity, transform);
            if (city) city.Dress(obj);
            if (streetDecorations != null && i < streetDecorations.Length && streetDecorations[i])
                Instantiate(streetDecorations[i],obj.transform,false);
            obj.SetActive(false);
            itinerary.Add(new TrackUnit
            {
                road = obj,
                endPoint = obj.transform.Find("EndPoint"),
                area = i<forestStart ? District.City : i<ruinsStart ? District.Forest : District.Ruins
            });
        }
        if (itinerary.Count == 0) return;
        // 13 段会反复移动，景观风动完全由着色器完成。仅在整条路线装配完毕后
        // 放弃静态网格的 CPU 副本，保留原有 GPU 数据、包围盒与共享引用。
        if (!Application.isEditor && playerScenery != null && itinerary.Count == CommissionRoute.LapSections)
            foreach (var mesh in playerScenery)
                if (mesh && mesh.isReadable) mesh.UploadMeshData(true);

        capacity = Mathf.Clamp(activeTrackCount,1,itinerary.Count);
        if (contentGenerator && GameManager.Instance && forestStart==5 && ruinsStart==9 &&
            itinerary.Count==CommissionRoute.LapSections &&
            itinerary.TrueForAll(u=>(u.endPoint.position-Vector3.forward*CommissionRoute.Tile).sqrMagnitude<.001f))
            GameManager.Instance.Journey?.Enable();
        ArrangeLap(true);
        var game=GameManager.Instance;
        if (game && game.Practicing && game.Journey.Available)
        {
            // 练习不瞬移角色。从该地区的准备段开始，再依次铺两段委托和减速路面。
            int district=((int)game.Exercise-1)/CommissionRoute.RegionKinds;
            next=district==0 ? 1 : district==1 ? forestStart : ruinsStart;
        }
        for (int i=0; i<capacity; i++) LayTrack(i==0);
        FollowPlayer();
    }

    private void ArrangeLap(bool firstLap)
    {
        // 每轮每段只走一次。林口、风起地古树与废墟首尾固定，城内和区域中段洗牌。
        // 任意一个路段在两轮间最少间隔 N-(分组长度-1) 段。自定义短路线空间
        // 不足时保持该组顺序，避免将玩家脚下的路段提前调往远端。
        next = 0;
        var trial=GameManager.Instance ? GameManager.Instance.Trial : null;
        var courseOrder=trial==null ? null : new System.Random(trial.Course.Seed ^ 0x591B);
        int begin = 0;
        while (begin < itinerary.Count)
        {
            var district = itinerary[begin].area;
            int end = begin+1;
            while (end < itinerary.Count && itinerary[end].area == district) end++;
            bool urban = district == District.City;
            int left = begin + (urban && !firstLap ? 0 : 1);
            int right = end - (urban ? 0 : 1);
            if (itinerary.Count-(end-begin-1) >= capacity)
            {
                for (int i=right-1; i>left; --i)
                {
                    int j = courseOrder!=null ? courseOrder.Next(left,i+1) : Random.Range(left,i+1);
                    var swap = itinerary[j];
                    itinerary[j] = itinerary[i];
                    itinerary[i] = swap;
                }
            }
            begin = end;
        }
    }

    private void LayTrack(bool entry)
    {
        if (next == itinerary.Count) ArrangeLap(false);
        var unit = itinerary[next++];
        unit.road.transform.SetPositionAndRotation(front,Quaternion.identity);
        unit.road.SetActive(true);
        if (contentGenerator) contentGenerator.PopulateTrack(unit.road.transform,unit.contents,entry,unit.area);
        live.Enqueue(unit);
        front = unit.endPoint.position;
    }

    /// <summary>读取角色前后各一段距离内的地区。地名仍在角色真正越界时切换。</summary>
    public void Surroundings(float radius, out District before, out District after, out float blend)
    {
        before = after = CurrentRegion;
        blend = 0;
        if (!player || live.Count == 0) return;
        // 回收缓冲保证相机和身后的地区仍在场。半径小于半段，范围内至多有一道边界。
        float span = Mathf.Min(radius,recycleBuffer);
        if (span <= 0) return;
        float z = player.position.z;
        // 单圈计时结束后保留远景，但终点前不交叉淡入下一圈的音乐与环境声。
        if (GameManager.Instance && GameManager.Instance.Trial!=null && z+span>=TimeTrialCourse.Length) return;
        float boundary = 0;
        bool found = false;
        foreach (var unit in live)
        {
            float end = unit.endPoint.position.z;
            if (end <= z-span) continue;
            if (!found)
            {
                found = true;
                before = after = unit.area;
                boundary = end;
                if (end >= z+span) return;
                continue;
            }
            after = unit.area;
            if (before != after) blend = Mathf.InverseLerp(boundary-span,boundary+span,z);
            return;
        }
    }

    private void FollowPlayer()
    {
        // 通知按角色脚下的分界点触发，与提前铺路和相机的回收缓冲均无关。
        float z = player.position.z;
        if (z < nextCrossing || GameManager.Instance && GameManager.Instance.Trial!=null && z>=TimeTrialCourse.Length) return;
        foreach (var unit in live)
        {
            float end = unit.endPoint.position.z;
            if (z >= end) continue;
            if (float.IsNegativeInfinity(nextCrossing) || CurrentRegion != unit.area)
            {
                CurrentRegion = unit.area;
                if (UIManager.Instance) UIManager.Instance.EnterRegion(RegionNames[(int)CurrentRegion]);
            }
            nextCrossing = end;
            break;
        }
    }

    private void Update()
    {
        var match = GameManager.Instance;
        if ((match && (match.isPaused || match.isGameOver)) || live.Count == 0 || !player) return;
        // 先归还上一段的星币和机关，让远端的新段能立即复用它们。
        if (player.position.z > live.Peek().endPoint.position.z + recycleBuffer)
        {
            var old = live.Dequeue();
            if (contentGenerator) contentGenerator.ClearTrack(old.contents);
            old.road.SetActive(false);
            LayTrack(false);
        }
        FollowPlayer();
    }
}
