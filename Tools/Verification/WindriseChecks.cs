#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// 由 RunChecks.ps1 注入临时工程，使用隔离产品名保护玩家的衣装和分数。
/// 跑道回收使用独立里程标记。其余流程均由实际按钮、跑道碰撞和角色动作驱动。
/// </summary>
[InitializeOnLoad]
public static partial class WindriseChecks
{
    private const string Running = "WindriseChecks.Active";
    private const string Product = "WindriseVerification";
    private enum Stage
    {
        Choose, FirstRun, Paused, WaitForCollision, Retry, NewRun, RushStarted, RushPause, Rush,
        Home, Shop, PracticeLoad, PracticeRun, Journal, Official, Receipt, RaceLoad, Racing, RacePaused, CourseList
    }
    private static Stage stage;
    private static int frame = -1, ticks, instance;
    private static double start;
    private static float pausedZ, pausedWind, pausedRush;
    private static int balance;
    private static RenderTexture portrait;
    private static bool dive, roll, loading;
    private static string fault;

    static WindriseChecks()
    {
        if (SessionState.GetBool(Running,false)) Subscribe();
    }

    public static void Run()
    {
        Check(Application.isBatchMode && Application.productName == Product,
              "使用 Tools/Verification/RunChecks.ps1 创建隔离工程");
        WindRunnerBuild.Validate();
        EditorSceneManager.OpenScene("Assets/Scenes/StartScene.unity");
        // 独立产品也可能有上次检查留下的记录。只重置本套用例会用到的键。
        PlayerPrefs.DeleteKey(FestivalLedger.Key);
        PlayerPrefs.DeleteKey(SettingsManager.HIGH_SCORE_KEY);
        PlayerPrefs.DeleteKey(GameManager.BestDistanceKey);
        PlayerPrefs.SetInt(TravelerWardrobe.Preference,0);
        PlayerPrefs.SetFloat(SettingsManager.VOLUME_KEY,0);
        PlayerPrefs.SetFloat(SettingsManager.MUSIC_KEY,1);
        PlayerPrefs.Save();
        SessionState.SetBool(Running,true);
        Subscribe();
        EditorApplication.EnterPlaymode();
    }

    private static void Subscribe()
    {
        // 支持不同的重载设置，避免进入 Play 后重复订阅或丢失进度。
        start = EditorApplication.timeSinceStartup;
        EditorApplication.update -= Step;
        EditorApplication.update += Step;
        Application.logMessageReceived -= Observe;
        Application.logMessageReceived += Observe;
    }

    private static void Observe(string text,string trace,LogType kind)
    {
        if (fault == null && (kind == LogType.Exception || kind == LogType.Error || kind == LogType.Assert))
            fault = text + "\n" + trace;
    }

    private static void Check(bool condition,string issue)
    {
        if (!condition) throw new InvalidOperationException(issue);
    }

    private static void Finish(bool pass,string note)
    {
        Application.logMessageReceived -= Observe;
        EditorApplication.update -= Step;
        SessionState.EraseBool(Running);
        Time.captureDeltaTime = 0;
        Time.timeScale = 1;
        if (pass) Debug.Log("WINDRISE PASS " + note);
        else Debug.LogError($"WINDRISE FAIL {stage} / {ticks} · {note}");
        EditorApplication.Exit(pass ? 0 : 1);
    }

    private static void Step()
    {
        try
        {
            Check(fault == null,fault);
            Check(EditorApplication.timeSinceStartup - start < 480,"进入游戏或等待场景超时");
            if (!EditorApplication.isPlaying || !Application.isPlaying || frame == Time.frameCount) return;
            frame = Time.frameCount;
            // 保留旧动作测试的 60 帧节奏。后续按里程操控，30 帧采样可缩短九次练习的开销。
            Time.captureDeltaTime = stage >= Stage.Home ? 1f/30 : 1f/60;
            Check(++ticks < (stage==Stage.Racing ? 1850 : 1200),"流程未进入下一阶段");
            switch (stage)
            {
                case Stage.Choose:
                case Stage.Home:
                case Stage.Journal:
                case Stage.Receipt:
                case Stage.CourseList:
                    CheckMenu();
                    break;
                case Stage.Shop:
                    Trade();
                    break;
                default:
                    CheckGame();
                    break;
            }
        }
        catch (Exception e) { Finish(false,e.ToString()); }
    }

    private static void Next(Stage value) { stage = value; ticks = 0; }

    private static Button FindButton(string name)
    {
        // Pause 等按钮与其图标同名。按组件筛选，避免场景对象增减后命中装饰子节点。
        var button = Object.FindObjectsOfType<Button>().SingleOrDefault(b => b.name == name && b.isActiveAndEnabled);
        Check(button,"未找到按钮 " + name);
        return button;
    }

    private static void Press(string name)
    {
        var button = FindButton(name);
        Check(button.IsInteractable(),"按钮不可用 " + name);
        button.onClick.Invoke();
    }

    private static void Locked(TravelerWardrobe rack)
    {
        var model = rack.Current;
        rack.Cycle(1);
        Check(rack.Locked && rack.Index == 1 && rack.Current == model &&
              PlayerPrefs.GetInt(TravelerWardrobe.Preference) == 1,"锁定期间发生换装");
    }

    private static void CheckMenu()
    {
        if (ticks < 8 || SceneManager.GetActiveScene().name != "StartScene") return;
        var title = Object.FindObjectOfType<WindTitle>();
        if (!title || !title.wardrobe.Current) return;
        var rack = title.wardrobe;
        Check(!rack.Locked && title.lookout && !title.stage.orthographic &&
              rack.Current.Motion == TravelerMotion.Showcase,"主页透视、展示动作或衣装状态错误");
        if (stage == Stage.CourseList) { CheckCourseList(); return; }
        if (stage == Stage.Journal) { ReturnToJournal(); return; }
        if (stage == Stage.Receipt) { VerifyReceipt(); return; }
        if (stage == Stage.Home)
        {
            Check(rack.Index == 1 && !GameManager.Instance && !Object.FindObjectOfType<WindPortrait>(),
                  "返回主页后衣装或暂停面板未还原");
            Press("Previous");
            Check(rack.Index == 0 && rack.Current.Motion == TravelerMotion.Showcase,"返回主页后不能换装");
            Press("Next");
            Check(FestivalLedger.Load().Balance == balance,"主动回主页未按本局所得结算");
            Press("Market");
            Next(Stage.Shop);
            return;
        }
        Check(rack.Index == 0,"初始衣装有误");
        CheckMusic();
        CheckSchedule();
        CheckCollection();
        CheckGifts();
        CheckRoadScore();
        CheckEmptyPurse();
        Press("Next");
        Check(rack.Index == 1 && rack.Current.Motion == TravelerMotion.Showcase,"第二套衣装未展示");
        UnityEngine.Random.InitState(701);
        Press("StartRun");
        Locked(rack);
        Next(Stage.FirstRun);
    }

    private static void CheckGame()
    {
        var game = GameManager.Instance;
        if (!game || !game.Player)
        {
            if (stage == Stage.FirstRun)
            {
                var title = Object.FindObjectOfType<WindTitle>();
                if (title && title.GetComponent<SceneLoadManager>().loadingPanel.activeSelf)
                {
                    loading = true;
                    Locked(title.wardrobe);
                }
            }
            return;
        }
        var player = game.Player;
        var rack = player.GetComponent<TravelerWardrobe>();
        Locked(rack);
        Check(rack.Current == player.traveler,"跑道衣装与主页不一致");
        switch (stage)
        {
            case Stage.FirstRun:
                if (game.Metres < 9) return;
                Check(loading && game.Coins > 0 && game.Blessings.WindRemaining > 0,"加载、拾取或风羽异常");
                CheckMusic(TrackManager.District.City);
                Check(player.Glider.Charge < RunnerGlide.RushCost,"初始能量异常");
                player.Glider.Rush();
                Check(!player.Glider.Rushing,"能量不足时启动了破风");
                Press("Pause");
                pausedZ = player.transform.position.z;
                pausedWind = game.Blessings.WindRemaining;
                Next(Stage.Paused);
                break;
            case Stage.Paused:
                Check(game.isPaused && Time.timeScale == 0 && !GameObject.Find("ChangeOutfit") &&
                      player.transform.position.z == pausedZ && game.Blessings.WindRemaining == pausedWind,
                      "暂停没有冻结动作、里程或道具");
                if (ticks < 12) return;
                Check(FestivalLedger.Load().Balance == 0,"暂停时提前入账");
                Check(!Object.FindObjectsOfType<Text>().Any(t => t.text.Contains("返回主页可更换衣装")),
                      "暂停页仍有多余的衣装提示");
                portrait=Object.FindObjectOfType<WindPortrait>().GetComponent<RawImage>().texture as RenderTexture;
                Check(portrait && portrait.IsCreated() && portrait.width*4==portrait.height*3,"暂停肖像未正确绘制");
                Press("Primary");
                Check(!game.isPaused && Time.timeScale == 1,"未恢复游戏");
                Check(!portrait.IsCreated(),"继续后仍保留肖像缓冲");
                Next(Stage.WaitForCollision);
                break;
            case Stage.WaitForCollision:
                // 不闪避，正常经过中道首个矮栏，必须由实际碰撞触发结算。
                Check(game.Metres < 21,"矮栏碰撞未生效");
                if (!game.isGameOver) return;
                Check(game.Metres >= 17 && game.BestMetres >= game.Metres,"过早结算或未保存纪录");
                Check(portrait && portrait.IsCreated() &&
                    Object.FindObjectOfType<WindPortrait>().GetComponent<RawImage>().texture==portrait,
                    "碰撞结算未能重新绘制暂停时的肖像");
                balance = game.Coins / FestivalLedger.Rate;
                Check(balance > 0 && game.Seals == balance && FestivalLedger.Load().Balance == balance,
                      "碰撞结算风印错误");
                // 结算后按钮重开会再次调用 SaveRecords。下一局须仍然只到账一次。
                instance = game.GetInstanceID();
                Press("Primary");
                Next(Stage.Retry);
                break;
            case Stage.Retry:
                if (game.GetInstanceID() == instance || ticks < 4) return;
                Check(!game.isGameOver && game.Metres < 3 && game.Coins == 0 && game.BestMetres >= 17,
                      "重开未正确保留纪录或重置状态");
                Check(game.Ledger.Balance == balance,"重开时重复入账");
                player.ChangeLane(-1);
                Next(Stage.NewRun);
                break;
            case Stage.NewRun:
                if (ticks == 27)
                {
                    Check(player.Lane == -1 && Mathf.Abs(player.transform.position.x + player.laneWidth)<.05f,
                          "左移未到位");
                    player.ChangeLane(1);
                    player.Jump();
                }
                if (ticks == 47)
                {
                    Check(!player.Grounded && player.Lane == 0,"跳跃中未能换回中道");
                    player.Down();
                }
                dive |= player.Diving;
                roll |= player.Rolling;
                if (ticks < 90) return;
                Check(dive && roll && player.Grounded && !game.isGameOver,"空中速降没有接翻滚");
                // 补到满能量，使连续两次按破风在余额上都足够，验证互斥和去重。
                var wings = player.Glider;
                wings.ChargeAtLeast(wings.cost);
                Check(wings.Ready && wings.RushReady,"满能量没有同时开放两种能力");
                Press("Dash");
                Next(Stage.RushStarted);
                break;
            case Stage.RushStarted:
                // 帧末统一处理按钮和键盘，下一帧检查是否确实由点击启动。
                var started=player.Glider;
                Check(started.Rushing,"点击破风没有启动");
                started.Rush();
                started.Request();
                Check(!started.Flying && !started.RushReady && !started.Ready &&
                      started.Charge==started.cost-RunnerGlide.RushCost,"破风重复扣能或未互斥");
                pausedRush=started.RushRemaining;
                Press("Pause");
                Next(Stage.RushPause);
                break;
            case Stage.RushPause:
                Check(game.isPaused && player.Glider.RushRemaining == pausedRush,"暂停消耗了破风时长");
                if (ticks < 12) return;
                Press("Primary");
                Next(Stage.Rush);
                break;
            case Stage.Rush:
                var glide = player.Glider;
                Check(!game.isGameOver && !glide.Flying,"破风保护或展翼互斥失效");
                if (glide.Rushing)
                {
                    Check(glide.Charge == glide.cost - RunnerGlide.RushCost,"破风中回充");
                    return;
                }
                Check(glide.ObstaclesCleared >= 1 && glide.RushReady,"未撞开路障或未恢复破风");
                Debug.Log($"WINDRISE RUSH 破风、暂停、互斥，撞开 {glide.ObstaclesCleared} 处路障");
                AuditRoute(Object.FindObjectOfType<TrackManager>());
                Check(game.Ledger.Turn(0) == 0 && game.Ledger.Balance == balance,"预铺提前推进委托或结算");
                Press("Pause");
                // 仅隔离账本收到这笔测试预算。主动离开时仍须额外结算自然跑出的收益。
                int funds = Price(WindItem.Plume) + Price(WindItem.Frost);
                game.Ledger.Deposit(funds);
                balance += funds + game.Coins / FestivalLedger.Rate;
                Press("Home");
                Next(Stage.Home);
                break;
            case Stage.PracticeLoad:
            case Stage.PracticeRun:
                Practice(game);
                break;
            case Stage.RaceLoad:
            case Stage.Racing:
            case Stage.RacePaused:
                RideCourse(game);
                break;
            case Stage.Official:
                Official(game);
                break;
        }
    }

    private static void AuditRoute(TrackManager road)
    {
        // 只移动独立的里程标记，不给玩家增加里程。调度器仍使用正式的 Update 和对象池。
        const int length = 40, count = 13, active = 7, laps = 80;
        var pool = road.contentGenerator;
        var tiles = road.transform.Cast<Transform>().Where(t => t.Find("EndPoint")).ToArray();
        Check(tiles.Length == count && road.ActiveTrackUnits == active,"初始路段数量错误");
        var method = typeof(TrackManager).GetMethod("Update",BindingFlags.Instance | BindingFlags.NonPublic);
        var step = (Action)Delegate.CreateDelegate(typeof(Action),road,method);
        var marker = new GameObject("测试里程标记");
        var original = road.player;
        var lap = new HashSet<string>();
        float nearest = float.MaxValue;
        int next = 0;
        try
        {
            road.player = marker.transform;
            for (int first = 0; next < count*laps; ++first)
            {
                var live = tiles.Where(t => t.gameObject.activeInHierarchy).OrderBy(t => t.position.z).ToArray();
                Check(live.Length == active && road.ActiveTrackUnits == active,"回收后在场数量改变");
                Check(pool.TotalCreatedCount == pool.ActiveSpawnedCount + pool.PooledCount,"对象池账目不符");
                for (int i = 0; i < active; ++i)
                {
                    var tile = live[i];
                    var startPoint = Vector3.forward*((first+i)*length);
                    var endPoint = startPoint + Vector3.forward*length;
                    Check((tile.position-startPoint).sqrMagnitude < 1e-5f &&
                          (tile.Find("EndPoint").position-endPoint).sqrMagnitude < 1e-5f,"拼接断开 " + tile.name);
                    if (first+i < next) continue;
                    int number = Array.FindIndex(road.trackPrefabs,p => tile.name == p.name+"(Clone)");
                    int slot = next%count;
                    Check(number >= 0 && (number<5)==(slot<5) && (number<9)==(slot<9) &&
                          lap.Add(tile.name),"地区错序或一轮重复 " + tile.name);
                    if (slot == count-1)
                    {
                        // 圈末选择允许两次横移。三条路都不能被车或静态障碍堵住。
                        Check(tile.Find("Obstacles").childCount==0,"祈愿台前有障碍");
                        var coins=tile.Find("Coins").Cast<Transform>().Where(c=>c.CompareTag("Coin"))
                            .GroupBy(c=>Mathf.Sign(c.localPosition.x)*Mathf.RoundToInt(Mathf.Abs(c.localPosition.x)))
                            .Select(g=>g.Count()).ToArray();
                        Check(coins.Length==3 && coins.Distinct().Count()==1,"圈末三条路线的星币不等量");
                        lap.Clear();
                    }
                    ++next;
                }
                if (next == count*laps) break;
                var old = live[0];
                Vector3 recycle = old.Find("EndPoint").position + Vector3.forward * road.recycleBuffer;
                marker.transform.position = recycle-Vector3.forward*.04f;
                step();
                Check(old.gameObject.activeSelf,"提前回收路段");
                float ahead = live[active-1].Find("EndPoint").position.z-marker.transform.position.z;
                nearest = Mathf.Min(nearest,ahead);
                Check(ahead > RenderSettings.fogEndDistance + 5,"远端余量不足");
                foreach (Transform t in old.Find("Coins")) t.gameObject.SetActive(false);
                marker.transform.position = recycle+Vector3.forward*.04f;
                step();
                Check(!old.gameObject.activeSelf && old.Find("Coins").childCount == 0 &&
                      old.Find("Obstacles").childCount == 0,"旧路段还有借出的对象");
            }
        }
        finally
        {
            road.player = original;
            Object.DestroyImmediate(marker);
        }
        Debug.Log($"WINDRISE ROUTES 模拟铺设 {next} 段，最短前方余量 {nearest:F2} 米");
    }
}
#endif
