using UnityEngine;
using UnityEngine.UI;
using Shape = WindMark.Shape;
using static WindUI;

/// <summary>
/// 跑动时将数值、祝福与展翼压在画面边缘。所有计时取游戏时间，暂停时一并冻结。
/// </summary>
public sealed class WindHud
{
    private static readonly Color Blue = new Color32(149,224,255,255);
    private static readonly Color Lilac = new Color32(245,189,255,255);

    private sealed class Status
    {
        private readonly RectTransform root;
        private readonly WindMark meter;
        private readonly Text amount;
        private readonly CanvasGroup arrival;
        private int lastSecond = -1;
        private bool active;
        private float appeared;

        public Status(WindUI ui,Transform parent,WindPrint glyph,string name,Color color)
        {
            root = Box(parent,name,0,0,365,74);
            arrival = root.gameObject.AddComponent<CanvasGroup>();
            arrival.blocksRaycasts = false;
            Print(root,WindPrint.BlessingBar,-1,0,316,76);
            Print(root,WindPrint.Jewel,-122,0,68,68);
            Print(root,glyph,-122,0,43,43,color);
            ui.Label(root,name,-22,8,123,44,26,Cream,true);
            amount = ui.Label(root,"",90,8,80,44,25,color,true);
            var baseLine = Mark(root,Shape.Panel,21,-18,202,5,Alpha(Cream,.26f));
            meter = Mark(baseLine.transform,Shape.Panel,0,0,202,5,color);
            meter.rectTransform.pivot = new Vector2(0,.5f);
            meter.rectTransform.anchoredPosition = new Vector2(-101,0);
            root.gameObject.SetActive(false);
        }

        public void Show(ref int row,float seconds,float max)
        {
            bool visible = seconds > 0;
            if (visible!=active)
            {
                root.gameObject.SetActive(active=visible);
                appeared = Time.time;
            }
            if (!visible) return;
            float t = Mathf.SmoothStep(0,1,(Time.time-appeared)/.22f);
            // 进入时保留屏幕安全边距，徽章从左缘内侧浮现。
            if (!Mathf.Approximately(arrival.alpha,t)) arrival.alpha = t;
            var pos = new Vector2(184-(1-t)*13,-173-row++*80);
            if (root.anchoredPosition != pos) root.anchoredPosition = pos;
            int count = Mathf.CeilToInt(seconds);
            if (count != lastSecond)
            {
                amount.text = max <= 0 ? "1 次" : count + " 秒";
                lastSecond = count;
            }
            float ratio = max > 0 ? Mathf.Clamp01(seconds/max) : 1;
            meter.rectTransform.localScale = new Vector3(ratio,1,1);
        }
    }

    public readonly Text coins;
    public readonly RectTransform root;
    private readonly Text distance, guide, notification, region;
    private readonly Image guidePlate, coinMark;
    private readonly Status feather, shield, twins;
    private readonly WindUI ui;
    private TrialClock clock;
    private readonly RunnerGlide glider;
    private readonly FlightGauge flightGauge;
    private readonly CommissionRibbon assignment;
    private readonly GiftRibbon gifts;
    private readonly CanvasGroup flash, arrival;
    private readonly PlayerControlScript player;
    private readonly WindBlessings effects;
    private readonly RectTransform scoreGroup, toast, location, bottom;
    private readonly bool touch;
    private int metres = -1;
    private float fadeAt = -10, pickupTime = -10, arrivedAt = -10;
    private string hint;

    public WindHud(Transform parent,WindUI ui,PlayerControlScript traveler)
    {
        this.ui=ui;
        player = traveler;
        effects = player.GetComponent<WindBlessings>();
        touch = Input.touchSupported && Application.isMobilePlatform;
        root = Stretch(Box(parent,"Wind HUD",0,0,1,1));
        root.SetAsFirstSibling();
        glider = player.GetComponent<RunnerGlide>();
        if (glider)
        {
            flightGauge = new FlightGauge(ui,root,glider);
            glider.Charged += OnReady;
            glider.Launched += OnLaunch;
            glider.Rushed += OnRush;
        }

        scoreGroup = Box(root,"Run",0,0,0,0,0,1);
        var score = Print(scoreGroup,WindPrint.ScoreSash,285,-75,531,98);
        score.name = "Score";
        coinMark = Print(scoreGroup,WindPrint.Coin,69,-74,69,69);
        coins = Fit(ui.Label(scoreGroup,"0",175,-73,118,60,38,Gold,true),20);
        coins.fontStyle = FontStyle.Bold;
        coins.alignByGeometry = true;
        Print(scoreGroup,WindPrint.Fleur,246,-75,11,18,Rim);
        Print(scoreGroup,WindPrint.Compass,282,-75,47,47,Cream);
        distance = Fit(ui.Label(scoreGroup,"0 m",390,-74,161,62,35,Cream,true),20);
        distance.alignByGeometry = true;
        var right = Box(root,"Controls",-81,-75,96,96,1,1);
        Badge(right,"Pause",0,0,91,WindPrint.Pause,()=>GameManager.Instance.PauseGame());

        feather = new Status(ui,scoreGroup,WindPrint.Feather,"引风之羽",Jade);
        shield = new Status(ui,scoreGroup,WindPrint.Shield,"晶风护盾",Blue);
        twins = new Status(ui,scoreGroup,WindPrint.Twins,"双倍星辉",Lilac);

        assignment = new CommissionRibbon(ui,root);
        gifts = new GiftRibbon(ui,root,scoreGroup);
        bottom = Box(root,"Tip",0,61,575,78,.5f,0);
        guidePlate = Print(bottom,WindPrint.Notice,0,0,503,66);
        guidePlate.name = "Guide";
        guide = ui.Label(guidePlate.transform,"",0,1,427,62,28,Cream,true);
        guide.alignByGeometry = true;
        guidePlate.gameObject.SetActive(false);
        toast = Box(root,"Notifications",0,-81,510,76,.5f,1);
        flash = toast.gameObject.AddComponent<CanvasGroup>();
        flash.blocksRaycasts = false;
        flash.alpha = 0;
        var plate = Print(toast,WindPrint.Notice,0,0,491,67);
        plate.name = "Status";
        notification = ui.Label(plate.transform,"",0,1,409,62,28,Cream,true);
        notification.alignByGeometry = true;

        location = Box(root,"Region",0,-66,428,96,.5f,1);
        arrival = location.gameObject.AddComponent<CanvasGroup>();
        arrival.blocksRaycasts = false;
        arrival.alpha = 0;
        // 浅色云层和门楼晶体可能恰好位于标题背后，中心加一层较窄的墨色渐隐。
        Print(location,WindPrint.Shade,0,6,357,80,Alpha(Color.white,.86f));
        Print(location,WindPrint.Mist,0,4,488,113);
        region = ui.Title(location,"",0,7,355,75,41,Cream,true);
        Print(location,WindPrint.Rule,0,-24,337,27,Gold);
        Print(location,WindPrint.Fleur,0,-24,17,21,Cream);

        if (effects)
        {
            effects.Picked += OnPickup;
            effects.Shattered += OnBreak;
        }
    }

    public void Dispose()
    {
        if (effects)
        {
            effects.Picked -= OnPickup;
            effects.Shattered -= OnBreak;
        }
        if (glider)
        {
            glider.Charged -= OnReady;
            glider.Launched -= OnLaunch;
            glider.Rushed -= OnRush;
        }
    }

    public void Count(int value)
    {
        coins.text = value.ToString();
        pickupTime = Time.time;
    }

    /// <summary>同一个区域的连续路段不重复报幕。切换区域时重新计时。</summary>
    public void EnterRegion(string name)
    {
        if (string.IsNullOrEmpty(name) || region.text == name) return;
        region.text = name;
        arrivedAt = Time.time;
    }

    public void Tick()
    {
        if (!root.gameObject.activeSelf) return;
        flightGauge?.Tick();
        var trial=GameManager.Instance.Trial;
        // Awake 执行顺序不定，首次显示 HUD 时才读取本局门票。
        if (trial!=null && clock==null)
        {
            coinMark.gameObject.SetActive(false);
            coins.gameObject.SetActive(false);
            clock=new TrialClock(ui,scoreGroup,trial);
        }
        clock?.Tick(trial);
        float progress=trial?.Distance ?? player.Distance;
        int current=Mathf.FloorToInt(progress);
        bool changed=metres!=current;
        if (changed)
        {
            metres=current;
            distance.text=metres+" m";
        }
        // 首组教学多看一次小数里程及角色姿势，防止玩家已经来不及跳时还提示按键。
        if (changed || (trial==null && !GameManager.Instance.Practicing && current<32))
        {
            string line=OpeningTip(progress);
            if (hint!=line)
            {
                guidePlate.gameObject.SetActive(line!=null);
                guide.text = hint = line;
            }
        }
        int row=clock==null ? 0 : 1;
        if (effects)
        {
            shield.Show(ref row,effects.Shielded?1:0,0);
            feather.Show(ref row,effects.WindRemaining,effects.windSeconds);
            twins.Show(ref row,effects.TwinRemaining,effects.twinSeconds);
        }
        gifts.Tick(GameManager.Instance.Journey?.Gifts,root.rect.width,row);
        coinMark.rectTransform.localScale = Vector3.one*(1+.16f*Mathf.Clamp01(1-(Time.time-pickupTime)*6));
        TickCaptions();
    }

    // 出生点 z=1，矮栏与低门中心分别在 19、31 米。两个动作都随里程缩放，
    // 先预告，再在有效的按键窗口亮金，避免玩家一见提示就按、到障碍前已落地或站起。
    private string OpeningTip(float progress)
    {
        guide.color = Cream;
        var game=GameManager.Instance;
        if (game && game.Trial!=null)
        {
            var trial=game.Trial;
            if (metres<17) return "追风竞速    ·    "+trial.Course.Name;
            if (metres<41 && trial.HasGhost) return "追上风燕    超越最佳纪录";
            if (metres<62) return "每命中一个目标    提速 "+TimeTrialRun.BoostPercent+"%";
            if (metres<TimeTrialCourse.Length-32) return null;
            guide.color=Gold;
            return trial.Finished ? "抵达终点" : "冲向终点";
        }
        if (metres>=58 || glider && (glider.Flying || glider.Rushing)) return null;
        if (game && game.Practicing)
            return metres<20 ? "练习    ·    "+WindCommission.Info(game.Exercise).Name : null;
        if (metres<8) return touch ? "左右滑动    切换车道" : "A / D    左右换道";
        if (metres<31)
        {
            if (player.Lane!=0) return "从侧道绕行";
            if (progress<13.2f) return "前方矮栏    准备跳跃";
            // 收起最后一段来不及完成的指令。动作一旦开始也不催促重复输入。
            if (metres<19 && (progress>=16.7f || !player.Grounded)) return null;
            if (metres>=19 && metres<25) return "前方低门    准备翻滚";
            if (metres>=25 && (progress>=29.9f || player.Rolling)) return null;
            guide.color = Gold;
            if (metres<19) return touch ? "现在上滑    跳过矮栏" : "空格    跳过矮栏";
            return touch ? "现在下滑    翻滚穿过低门" : "S    翻滚穿过低门";
        }
        if (metres<44)
        {
            if (glider && !glider.RushReady) return "集齐 12 点能量可破风";
            return touch ? "点击破风    撞开障碍" : "Shift    破风撞开障碍";
        }
        return touch ? "攒满 24 点    点击展翼" : "攒满 24 点    按 F 展翼";
    }

    private void TickCaptions()
    {
        // 祝福提示与地名可能同一帧出现。分行显示，并在地名淡出时平滑回到首行。
        float elapsed = Time.time-arrivedAt-.17f;
        float appear = Mathf.SmoothStep(0,1,elapsed/.28f);
        float remaining = Mathf.SmoothStep(0,1,(2.1f-elapsed)/.51f);
        float alpha = appear*remaining;
        bool quest=assignment.Tick(GameManager.Instance.Journey,root.rect.width);
        if (quest) alpha=0;
        float notice = quest ? 0 : Mathf.Clamp01((fadeAt-Time.time)*3.3f);
        if (flash.alpha != notice) flash.alpha = notice;
        if (arrival.alpha != alpha) arrival.alpha = alpha;
        if (alpha>0)
            location.anchoredPosition = new Vector2(0,-69+15*(1-appear)+8*(1-remaining));
        if (notice>0) toast.anchoredPosition = new Vector2(0,-79-69*remaining);
        // 小窗口里让教学提示稍向左靠，留出展翼按钮的位置，避免覆盖角色的脚。
        float width = root.rect.width;
        if (width > 0)
        {
            float size = Mathf.Clamp((width-412)/503,.58f,1);
            float x = Mathf.Min(0,width*.5f-382-252*size);
            var hintPosition = width < 700 ? new Vector2(0,216) : new Vector2(x,61);
            if (bottom.anchoredPosition != hintPosition) bottom.anchoredPosition = hintPosition;
            if (!Mathf.Approximately(bottom.localScale.x,size)) bottom.localScale = Vector3.one*size;
        }
        float scale = Mathf.Clamp(width/1710,.62f,1);
        if (Mathf.Approximately(scoreGroup.localScale.x,scale)) return;
        scoreGroup.localScale = Vector3.one*scale;
        toast.localScale = location.localScale = Vector3.one*Mathf.Max(.71f,scale);
    }

    private void OnPickup(TreasureKind kind)
    {
        switch (kind)
        {
            case TreasureKind.WindFeather: Announce("风羽  ·  自动吸取星币",Jade); break;
            case TreasureKind.CrystalWard: Announce("晶盾  ·  抵挡一次碰撞",Blue); break;
            case TreasureKind.TwinStars: Announce(GameManager.Instance.Trial!=null ? "星辉  ·  翼能充能翻倍" : "星辉  ·  星币收益翻倍",Lilac); break;
        }
    }

    private void OnReady() => Announce(touch ? "晨风翼就绪  ·  点击展翼" : "晨风翼就绪  ·  按 F 起飞",Gold);
    private void OnRush() => Announce(GameManager.Instance.Trial!=null ? "破风冲刺  ·  撞开障碍" : "破风冲刺  ·  破障额外得 2 星币",Jade);
    private void OnLaunch() => Announce(touch ? "乘风滑翔  ·  下滑速降" : "乘风滑翔  ·  S 提前速降",Jade);
    private void OnBreak() => Announce("护盾破裂  ·  短暂保护",Blue);

    private void Announce(string value,Color color)
    {
        notification.text = value;
        notification.color = color;
        fadeAt = Time.time+1.46f;
    }
}
