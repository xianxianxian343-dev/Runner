using UnityEngine;
using UnityEngine.UI;
using Shape = WindMark.Shape;
using static WindUI;

/// <summary>跑动界面。只刷新变化的整数和计时条，提示动画统一以游戏时间为准。</summary>
public sealed class WindHud
{
    private static readonly Color Blue = new Color32(143,218,255,255);
    private static readonly Color Lilac = new Color32(244,178,255,255);

    private sealed class Status
    {
        public RectTransform root;
        public WindMark meter;
        public Text amount;
        public int lastSecond = -1;
        private bool active;

        public Status(WindUI ui,Transform parent,Shape glyph,string name,Color color)
        {
            root = Panel(parent,name,0,0,311,73,Alpha(Glass,.92f),36,false).rectTransform;
            Mark(root,glyph,-115,0,44,44,color);
            ui.Label(root,name,-10,7,150,42,28,Cream);
            amount = ui.Label(root,"",93,7,92,42,27,color);
            Mark(root,Shape.Panel,23,-18,215,5,Alpha(Cream,.23f));
            meter = Mark(root,Shape.Panel,23,-18,215,5,color);
            meter.rectTransform.pivot = new Vector2(0,.5f);
            meter.rectTransform.anchoredPosition = new Vector2(-84,-18);
            root.gameObject.SetActive(false);
        }

        public void Show(ref int row, float seconds, float max)
        {
            bool visible = seconds > 0;
            if(visible != active) root.gameObject.SetActive(active = visible);
            if(!visible) return;
            var pos = new Vector2(-56,-100-row++*84);
            if(root.anchoredPosition != pos) root.anchoredPosition = pos;
            int t = Mathf.CeilToInt(seconds);
            if (t != lastSecond)
            {
                amount.text = max <= 0 ? "1次" : t + "s";
                lastSecond = t;
            }
            float ratio = max > 0 ? Mathf.Clamp01(seconds/max) : 1;
            meter.rectTransform.localScale = new Vector3(ratio,1,1);
        }
    }

    public readonly Text coins;
    public readonly RectTransform root;
    private readonly Text distance, guide, notification;
    private readonly WindMark guidePlate;
    private readonly WindMark coinMark;
    private readonly Status feather,shield,twins;
    private readonly RunnerGlide glider;
    private readonly FlightGauge flightGauge;
    private readonly CanvasGroup flash;
    private readonly PlayerControlScript player;
    private readonly WindBlessings effects;
    private readonly TravelerWardrobe wardrobe;
    private int metres = -1;
    private float fadeAt = -10, pickupTime = -10;
    private string hint;

    public WindHud(Transform parent,WindUI ui,PlayerControlScript traveler)
    {
        player = traveler;
        effects = player.GetComponent<WindBlessings>();
        wardrobe = player.GetComponent<TravelerWardrobe>();
        root = Stretch(Box(parent,"Wind HUD",0,0,1,1));
        root.SetAsFirstSibling();
        glider = player.GetComponent<RunnerGlide>();
        if (glider)
        {
            flightGauge = new FlightGauge(ui,root,glider);
            glider.Charged += OnReady;
            glider.Launched += OnLaunch;
        }

        var top = Box(root,"Run",278,-81,464,89,0,1);
        Panel(top,"Score",0,0,437,86,Glass);
        coinMark = Mark(top,Shape.Coin,-164,0,52,52,Gold);
        coins = ui.Label(top,"0",-72,1,132,68,43,Gold);
        coins.fontStyle = FontStyle.Bold;
        Mark(top,Shape.Diamond,4,0,9,12,Edge);
        distance = ui.Label(top,"0 m",110,1,185,64,39,Cream);
        var right = Box(root,"Controls",-82,-81,92,92,1,1);
        Icon(right,"Pause",0,0,86,Shape.Pause,()=>GameManager.Instance.PauseGame());

        feather = new Status(ui,top,Shape.Wing,"引风之羽",Jade);
        shield = new Status(ui,top,Shape.Shield,"晶风护盾",Blue);
        twins = new Status(ui,top,Shape.Twin,"双倍星辉",Lilac);

        var bottom = Box(root,"Tip",0,54,620,76,.5f,0);
        guidePlate = Panel(bottom,"Guide",0,0,546,70,Alpha(Glass,.91f),-1,false);
        guide = ui.Label(guidePlate.transform,"",0,1,510,64,30,Cream);
        Mark(guidePlate.transform,Shape.Diamond,-244,0,10,10,Gold);
        Mark(guidePlate.transform,Shape.Diamond,244,0,10,10,Gold);
        var head = Box(root,"Notifications",0,-82,526,78,.54f,1);
        flash = head.gameObject.AddComponent<CanvasGroup>();
        flash.blocksRaycasts = false;
        flash.alpha = 0;
        var plate = Panel(head,"Status",0,0,447,66,Alpha(Glass,.945f),-1,false);
        notification = ui.Label(plate.transform,"",0,0,421,62,31,Cream);

        if(effects)
        {
            effects.Picked += OnPickup;
            effects.Shattered += OnBreak;
        }
        if(wardrobe) wardrobe.Changed += OnOutfit;
    }

    public void Dispose()
    {
        if(effects)
        {
            effects.Picked -= OnPickup;
            effects.Shattered -= OnBreak;
        }
        if(wardrobe) wardrobe.Changed -= OnOutfit;
        if(glider)
        {
            glider.Charged -= OnReady;
            glider.Launched -= OnLaunch;
        }
    }

    public void Count(int value)
    {
        coins.text = value.ToString();
        pickupTime = Time.time;
    }

    public void Tick()
    {
        if(!root.gameObject.activeSelf) return;
        flightGauge?.Tick();
        int current = Mathf.FloorToInt(player.Distance);
        if(metres!=current)
        {
            metres = current;
            distance.text = metres + " m";
            // 只在开局出现，提示不拦截触控，允许直接换道绕过。
            bool touch = Input.touchSupported && Application.isMobilePlatform;
            string line = metres < 8 ? (touch ? "左右滑动    切换车道" : "A / D    左右换道") :
                          metres < 19 ? (touch ? "上滑    跳过矮栏" : "空格    跳过矮栏") :
                          metres < 31 ? (touch ? "下滑    翻滚穿过低门" : "S    翻滚穿过低门") :
                          metres < 42 ? (touch ? "空中下滑    速降翻滚" : "空中按 S    速降翻滚") :
                          metres < 55 ? (touch ? "暂停后可切换衣装" : "Tab    切换衣装") : null;
            if(glider && glider.Flying) line = null;
            if(hint!=line)
            {
                guidePlate.gameObject.SetActive(line!=null);
                guide.text = hint = line;
            }
        }
        if(effects)
        {
            int row=0;
            shield.Show(ref row,effects.Shielded?1:0,0);
            feather.Show(ref row,effects.WindRemaining,effects.windSeconds);
            twins.Show(ref row,effects.TwinRemaining,effects.twinSeconds);
        }
        coinMark.rectTransform.localScale = Vector3.one * (1 + .19f*Mathf.Clamp01(1-(Time.time-pickupTime)*6));
        float alpha = Mathf.Clamp01((fadeAt-Time.time)*3.3f);
        if(flash.alpha!=alpha) flash.alpha = alpha;
    }

    private void OnPickup(TreasureKind kind)
    {
        switch(kind)
        {
            case TreasureKind.WindFeather: Announce("风羽  ·  自动吸取星币",Jade); break;
            case TreasureKind.CrystalWard: Announce("晶盾  ·  抵挡一次碰撞",Blue); break;
            case TreasureKind.TwinStars: Announce("星辉  ·  星币收益翻倍",Lilac); break;
        }
    }

    private void OnReady() => Announce("晨风翼就绪  ·  按 F 起飞",Gold);
    private void OnLaunch() => Announce("乘风滑翔  ·  S 提前速降",Jade);
    private void OnBreak() => Announce("护盾破裂  ·  短暂保护",Blue);
    private void OnOutfit() => Announce("荧  ·  "+wardrobe.Current.displayName,Gold);

    private void Announce(string value, Color color)
    {
        notification.text = value;
        notification.color = color;
        fadeAt = Time.time + 1.46f;
    }
}
