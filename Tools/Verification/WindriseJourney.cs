#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static partial class WindriseChecks
{
    // 按商品编号操作，不依赖陈列位置或柜台容量。重复点击和稍后重新装备是两条不同的路径。
    private static readonly WindItem[] Trades =
    {
        WindItem.Plume, WindItem.Plume, WindItem.Plume,
        WindItem.Frost, WindItem.Breeze, WindItem.Frost
    };
    private static int trade, page, bestScore, bestDistance, stop;
    // 跑完一项，再分别从三个容易漏结算或误结算的时点离场。
    private static readonly Commission[] Jobs =
        { Commission.Post, Commission.Chimes, Commission.Caravan, Commission.Post };
    private static float lastTrade = -1;
    private static string snapshot;
    private static int acted, dives, bursts;
    private static bool retried, jumped, launched;

    private static int Price(WindItem id) => WindGoods.Shelf.Single(item => item.Id == id).Price;

    private static void CheckEmptyPurse()
    {
        var book = FestivalLedger.Load();
        int slot = Array.FindIndex(WindGoods.Shelf,item => item.Id == WindItem.Plume);
        Press("Market");
        Press("Offer_" + WindItem.Plume);
        Check(slot >= 0 && book.Balance == 0 && !FindButton("Exchange").IsInteractable() &&
              !book.Exchange(slot) && !book.Owns(WindItem.Plume),"余额不足仍可购买");
        Press("Close Market");
    }

    private static void Trade()
    {
        if (Time.unscaledTime - lastTrade < .4f) return;
        lastTrade = Time.unscaledTime;
        WindItem id = Trades[trade];
        Press("Offer_" + id);
        var before = FestivalLedger.Load();
        if (!before.Owns(id)) balance -= Price(id);
        Press("Exchange");
        if (trade == 0) Press("Exchange"); // 连按不得把刚买到的信物立刻卸下。
        var after = FestivalLedger.Load();
        bool equipped = WindGoods.IsFinish(id) || !before.Wearing(id);
        Check(after.Balance == balance && after.Owns(id) && after.Wearing(id) == equipped,
              "购买、换用或扣款异常 " + id);
        if (WindGoods.IsFinish(id))
            Check(after.Relic == WindItem.Plume && !FindButton("Exchange").IsInteractable(),
                  "翼色覆盖了信物或允许重复装备");
        if (++trade < Trades.Length) return;
        Press("Close Market");
        Debug.Log($"WINDRISE MARKET 余额不足、连按、卸装、免费换色，余 {balance} 枚风印");
        snapshot = PlayerPrefs.GetString(FestivalLedger.Key);
        bestScore = PlayerPrefs.GetInt(SettingsManager.HIGH_SCORE_KEY);
        bestDistance = PlayerPrefs.GetInt(GameManager.BestDistanceKey);
        Press("Open Journal");
        LaunchPractice();
    }

    private static void LaunchPractice()
    {
        acted = dives = bursts = 0;
        Press("Stamp_" + WindCommission.Book[page].Kind);
        Press("Practice");
        Next(Stage.PracticeLoad);
    }

    private static void CheckSavedGame()
    {
        Check(snapshot == PlayerPrefs.GetString(FestivalLedger.Key) &&
              bestScore == PlayerPrefs.GetInt(SettingsManager.HIGH_SCORE_KEY) &&
              bestDistance == PlayerPrefs.GetInt(GameManager.BestDistanceKey),
              "练习改写了账本、印章、轮换或正式纪录");
    }

    private static void Practice(GameManager game)
    {
        var entry = WindCommission.Book[page];
        var run = game.Journey;
        if (stage == Stage.PracticeLoad)
        {
            if (game.GetInstanceID() == instance || game.Metres < 3) return;
            CheckSavedGame();
            Check(game.Exercise == entry.Kind && run.Practice && run.Available && run.Route.Kind == entry.Kind,
                  "练习没有进入指定委托 " + entry.Name);
            Check(game.Ledger.Wing == WindItem.Frost && game.Ledger.Relic == WindItem.Plume &&
                  game.Player.Glider.Charge >= RunnerGlide.RushCost,"所购装备未在下一局生效");
            CheckMusic((TrackManager.District)run.Route.Region);
            if (!retried)
            {
                // 只有首次练习额外重开一次，核对练习票和场景状态都能正确交接。
                retried = true;
                instance = game.GetInstanceID();
                Press("Pause");
                Press("Retry");
                Next(Stage.PracticeLoad);
                return;
            }
            Next(Stage.PracticeRun);
        }
        if (!game.isGameOver)
        {
            Drive(game.Player,run);
            return;
        }
        Check(run.Done && run.Position >= 90 && run.Result == Commendation.Perfect &&
              run.PerfectCount == 1 && run.Completions == 1 && run.Score >= entry.Perfect,
              $"{entry.Name} 未正常完成，位置 {run.Position:F1}，成绩 {run.Score}/{entry.Full}");
        Check(game.Seals == 0 && !game.NewRecord && run.Bonus == 0 && !run.FirstStamp &&
              game.Ledger.Stamp(entry.Kind) == Commendation.None,"练习产生了正式奖励 " + entry.Name);
        CheckSavedGame();
        Debug.Log($"WINDRISE PRACTICE {entry.Name} 完美 {run.Score}/{entry.Full}");
        Press("Home");
        Next(Stage.Journal);
    }

    private static void ReturnToJournal()
    {
        CheckSavedGame();
        var entry = WindCommission.Book[page];
        Check(GameObject.Find("Journal") && Object.FindObjectsOfType<Text>().Any(t => t.text == entry.Rules),
              "从练习返回后未定位原委托 " + entry.Name);
        if (++page < WindCommission.Book.Length) { LaunchPractice(); return; }
        Press("Close Journal");
        Press("StartRun");
        Next(Stage.Official);
    }

    // 按前方目标的实际米数发出动作。无需瞬移、代写分数或直接调用委托命中方法。
    private static void Drive(PlayerControlScript player, CommissionRun run)
    {
        float z = run.Position;
        var route = run.Route;
        int i = 0;
        while (i < 3 && z >= route.Depth(i) + 5.6f) ++i;
        // 萤灯沿正弦曲线移动，提前约半次换道对准下一段光带。
        int lane = route.Kind == Commission.Firefly ? Mathf.RoundToInt(route.LineAt(z + 1.55f)) : route.Lane(i);
        if (player.Lane != lane) player.ChangeLane(Math.Sign(lane - player.Lane));

        float ahead = route.Depth(i) - z;
        switch (route.Kind)
        {
            case Commission.Chimes:
                if (i != acted || ahead > (route.Upper(i) ? 4.17f : 3.1f)) break;
                if (route.Upper(i)) player.Jump();
                else player.Down();
                ++acted;
                break;
            case Commission.Updraft:
                if (z > 8 && z < 72) Check(player.Glider.Riding,"未搭乘林间风场");
                break;
            case Commission.Crystal:
                if (bursts >= 2 || z < 2 + 40 * bursts) break;
                player.Glider.Rush();
                Check(player.Glider.Rushing,"碎晶前没有补能或未启动破风");
                ++bursts;
                break;
            case Commission.Descent:
                if (i == acted && ahead < CommissionRoute.JumpLead - .2f) { player.Jump(); ++acted; }
                if (i == dives && ahead < 2.62f) { player.Down(); ++dives; }
                break;
        }
    }

    private static void Official(GameManager game)
    {
        if (game.Metres < 2) return;
        var run = game.Journey;
        var pilot = game.Player;
        Check(!game.Practicing && !run.Practice && (!game.isGameOver || stop==2),
              "正式出发沿用了练习或提前碰撞");
        // 用启程双羽和教学段星币蓄满晨风翼，从首个矮栏跳起，再飞过第二段。
        float z = pilot.transform.position.z;
        if (z < 16) return;
        if (!jumped) { pilot.Jump(); jumped = true; }
        if (z < 27) return;
        if (!launched)
        {
            Check(pilot.Glider.Ready,"启程双羽和教学段星币没有蓄满能量");
            Press("Launch");
            launched = true;
            return;
        }
        if (z < 75)
        {
            if (z > 30) Check(pilot.Glider.Flying,"正式局展翼失败");
            return;
        }
        Check(run.Route.Kind == Jobs[stop],"练习或重开改变了正式委托轮换");
        if (stop==2 && run.Position>56)
        {
            // 只拿三串葡萄。第四排主动迎向篷车，确认自然撞停也能结算已经拿到的印章。
            int target=run.Route.CartLane(3);
            if (!game.isGameOver && pilot.Lane!=target) pilot.ChangeLane(Math.Sign(target-pilot.Lane));
        }
        else Drive(pilot,run);

        const int first=CommissionRun.Reward+CommissionRun.Discovery;
        int reward=stop==0 ? first+CommissionRun.PerfectBonus : stop==3 ? 0 : first;
        if (stop==0)
        {
            if (!run.Done) return;
            Check(run.Result==Commendation.Perfect && run.FirstStamp && run.Bonus==reward,
                  "首次正式完美没有正确奖励");
        }
        else if (stop==2)
        {
            Check(run.Position<76,"没有在委托结算线前迎面撞车");
            if (!game.isGameOver) return;
            Check(run.Score==3 && run.Result==Commendation.Completed && run.Bonus==reward &&
                  run.Completions==1,"集齐三串后撞停未结清委托");
        }
        else
        {
            if (run.Position<53) return;
            Check(run.Score==3 && !run.Done && !run.Taken(3) && run.Bonus==0,
                  "还未到第四个目标，提前结束委托");
        }
        Check(game.Seals==game.Coins/FestivalLedger.Rate+reward,"保底奖励预估有误");
        balance+=game.Seals;
        if (!game.isGameOver)
        {
            Press("Pause");
            Check(game.isPaused && FestivalLedger.Load().Balance==balance-game.Seals,
                  "暂停提前入账");
        }
        Press("Home");
        Next(Stage.Receipt);
    }

    private static void VerifyReceipt()
    {
        var book = FestivalLedger.Load();
        Check(book.Balance==balance && book.Stamp(Commission.Post)==Commendation.Perfect &&
              book.Turn(0)==stop+1 && book.Turn(1)==0 && book.Turn(2)==0 &&
              book.Stamps==Math.Min(stop+1,3) && book.Relic==WindItem.Plume && book.Wing==WindItem.Frost,
              "正式委托结算、轮换或装备存档异常");
        Press("Open Journal");
        var next=WindCommission.Book[(stop+1)%3].Kind;
        Check(FindButton("Stamp_" + next).transform.Find("Next"),"手册未指向下次委托");
        Debug.Log($"WINDRISE REWARD 第{stop+1}次 {Jobs[stop]}，{book.Stamps} 枚章，余 {book.Balance} 枚风印");
        if (++stop<Jobs.Length)
        {
            jumped=launched=false;
            acted=0;
            Press("Close Journal");
            Press("StartRun");
            Next(Stage.Official);
            return;
        }
        bestScore=PlayerPrefs.GetInt(SettingsManager.HIGH_SCORE_KEY);
        bestDistance=PlayerPrefs.GetInt(GameManager.BestDistanceKey);
        Press("Close Journal");
        Press("Time Trial");
        LaunchCourse();
    }
}
#endif
