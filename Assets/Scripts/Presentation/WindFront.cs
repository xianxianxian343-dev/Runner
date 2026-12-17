using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static WindUI;

/// <summary>
/// 标题页叠印。只管理控件、原画与提示，镜头、动作和读档仍由 WindTitle 统一控制。
/// </summary>
public sealed class WindFront
{
    private readonly WindUI ui;
    private readonly TravelerWardrobe wardrobe;
    private readonly RectTransform identity, selector, top, footer;
    private readonly Image[] pips;
    private readonly Text outfit, balance;
    private readonly FestivalLedger ledger;
    private int shownBalance = -1;
    private readonly Image crest, sparkle, glint;
    private readonly bool touch;
    private float swap = -10;

    public WindFront(WindUI style,RectTransform root,TravelerWardrobe actor,SettingsManager settings,
                     LoginManager login,SceneLoadManager loader,UnityAction start,UnityAction help,
                     FestivalLedger book,UnityAction shop,UnityAction journal,UnityAction race,float actorX=.734f)
    {
        ui = style;
        wardrobe = actor;
        ledger = book;
        touch = Input.touchSupported && Application.isMobilePlatform;

        // 左侧略压亮度，给中景的风车和右侧人物留出无色遮挡的空间。
        var vignette = Stretch(Box(root,"Lettering shade",0,0,1,1));
        vignette.SetAsFirstSibling();
        Wash(vignette,WindWash.From.Left,new Color32(8,43,64,221),.491f,.406f);
        Wash(vignette,WindWash.From.Bottom,new Color32(9,30,54,201),.214f,.06f);

        identity = Box(root,"Title",0,0,666,802,.203f,.5f);
        crest = Print(identity,WindPrint.Crest,0,307,196,94);
        Print(identity,WindPrint.Wordmark,0,165,612,173);
        Print(identity,WindPrint.City,0,52,258,26);
        for (int s=-1;s<=1;s+=2)
            Print(identity,WindPrint.Fold,202*s,52,117,25,Gold).rectTransform.localScale =
                new Vector3(-s,1,1);
        sparkle = Print(identity,WindPrint.Sunbeam,255,115,92,92);
        BuildRecord();

        var depart = ui.Depart(identity,"StartRun","开始跑酷",0,-188,470,111,start,48);
        glint = Print(depart.transform,WindPrint.Sunbeam,-177,3,77,77);
        if (!touch)
        {
            ui.Key(identity,"空格",-67,-290,84,42,22);
            ui.Label(identity,"快速出发",49,-288,154,45,25,Cream,true);
        }

        var store=Print(identity,WindPrint.Silk,-145,-393,352,84);
        store.name="Market";
        Click(store,shop);
        FestivalIcons.Draw(store.transform,FestivalArt.Market,-111,1,63);
        ui.Title(store.transform,"商店",-47,0,73,49,27,Cream,true);
        if (!touch) ui.Key(store.transform,"B",7,0,34,33,20);
        FestivalIcons.Draw(store.transform,FestivalArt.Mark,54,1,40);
        balance=Fit(ui.Label(store.transform,"",106,1,67,43,24,Gold,true),13);
        var diary=Print(identity,WindPrint.Silk,179,-393,286,84);
        diary.name="Open Journal";
        Click(diary,journal);
        FestivalIcons.Draw(diary.transform,FestivalArt.Diary,-76,0,65);
        ui.Title(diary.transform,"委托簿",touch ? 22 : 7,0,112,48,27,Cream,true);
        if (!touch) ui.Key(diary.transform,"J",74,0,34,33,20);

        // 菜单贴右上角呈书签形。窄屏等比收拢，避让右侧近景的头发和手势。
        top = Box(root,"Options",0,0,0,0,1,1);
        Tab("Time Trial","竞速",-415,WindPrint.Compass,race);
        Tab("Help","指南",-326,WindPrint.Guide,help);
        Tab("LocalLogin","登录",-237,WindPrint.Profile,login.OpenLoginPanel);
        Tab("Settings","设置",-148,WindPrint.Gear,settings.OpenSettingsPanel);
        Tab("Exit","退出",-59,WindPrint.Quit,loader.OnQuitGameClicked);

        selector = Box(root,"SelectOutfit",0,102,604,142,actorX,0);
        var nameBar = Print(selector,WindPrint.Silk,0,1,414,80);
        nameBar.name = "Wardrobe";
        outfit = ui.Title(nameBar.transform,"",0,1,309,68,38,Cream,true);
        Click(nameBar,()=>wardrobe.Cycle(1));
        Arrow(-1);
        Arrow(1);
        pips = new Image[wardrobe.outfits.Length];
        for (int i=0;i<pips.Length;i++)
            pips[i] = Print(selector,WindPrint.Gem,(i-(pips.Length-1)*.5f)*35,-57,25,25);
        footer = Box(root,"Rotate",0,52,720,68,.203f,0);
        BuildTips();
    }

    private void Tab(string id,string label,float x,WindPrint glyph,UnityAction action)
    {
        var tab = Print(top,WindPrint.Ribbon,x,-57,82,141);
        tab.name = id;
        Print(tab.transform,glyph,0,16,42,42,Cream);
        ui.Label(tab.transform,label,0,-19,74,38,23,Cream,true).alignByGeometry = true;
        Click(tab,action);
    }

    private void Arrow(int step)
    {
        var plate = Print(selector,WindPrint.Floret,step*261,1,92,92);
        plate.name = step<0 ? "Previous" : "Next";
        Print(plate.transform,WindPrint.Back,0,0,45,45,Cream).rectTransform.localScale = new Vector3(step,1,1);
        Click(plate,()=>wardrobe.Cycle(step));
    }

    private void BuildRecord()
    {
        int best = PlayerPrefs.GetInt(SettingsManager.HIGH_SCORE_KEY,0);
        int metres = PlayerPrefs.GetInt(GameManager.BestDistanceKey,0);
        var record = Box(identity,"Record",0,-70,538,65);
        Print(record,WindPrint.Shade,0,0,570,58,Alpha(Color.white,.69f));
        Print(record,WindPrint.Crown,-189,1,37,37,Gold);
        ui.Label(record,"最佳",-134,2,70,57,27,Gold,true);
        Fit(ui.Label(record,best+" 星币",-23,2,146,49,27,Cream,true),18);
        Print(record,WindPrint.Fleur,65,1,11,15,Gold);
        Fit(ui.Label(record,metres+" m",147,2,137,49,27,Cream,true),18);
    }

    private void BuildTips()
    {
        if (touch)
        {
            ui.Label(footer,"点按箭头换装    ·    拖动旋转    ·    双击切换远近",0,0,722,53,25,Cream,true);
            return;
        }
        ui.Key(footer,"Q",-282,0,41,40,22);
        ui.Key(footer,"E",-238,0,41,40,22);
        ui.Label(footer,"换装",-182,1,68,48,23,Cream,true);
        Print(footer,WindPrint.Mouse,-112,1,35,35,Cream);
        ui.Label(footer,"拖动旋转",-40,1,114,48,23,Cream,true);
        Print(footer,WindPrint.Wheel,54,1,35,35,Cream);
        ui.Label(footer,"滚轮缩放",126,1,116,48,23,Cream,true);
        Print(footer,WindPrint.Fleur,195,0,10,14,Gold);
        ui.Label(footer,"双击切换远近",287,1,170,48,23,Cream,true);
    }


    public void ShowOutfit()
    {
        outfit.text = "荧  ·  "+wardrobe.Current.displayName;
        swap = Time.unscaledTime;
        for (int i=0;i<pips.Length;i++)
        {
            bool selected = i == wardrobe.Index;
            pips[i].color = selected ? Color.white : new Color32(154,171,186,204);
            pips[i].rectTransform.localScale = Vector3.one*(selected ? 1.19f : .76f);
        }
    }

    public void Frame(float aspect)
    {
        identity.localScale = Vector3.one*Mathf.Clamp(aspect/1.62f,.48f,.96f);
        selector.localScale = Vector3.one*Mathf.Clamp(aspect/1.39f,.5f,1);
        top.localScale = Vector3.one*Mathf.Clamp(aspect/1.78f,.6f,1);
        footer.localScale = Vector3.one*Mathf.Clamp(aspect/1.78f,.5f,1);
    }

    public void Tick(float time)
    {
        if (shownBalance!=ledger.Balance)
        {
            shownBalance=ledger.Balance;
            balance.text=shownBalance.ToString();
        }
        float reveal = Mathf.Clamp01((time-swap)/.30f);
        float rest = (1-reveal)*(1-reveal);
        outfit.rectTransform.anchoredPosition = new Vector2(0,1-rest*11);
        outfit.color = Alpha(Cream,1-rest*.46f);
        crest.rectTransform.anchoredPosition = new Vector2(0,307+Mathf.Sin(time*1.7f)*3);
        sparkle.rectTransform.localScale = Vector3.one*(.45f+.39f*Mathf.Sin(time*2.8f));
        glint.rectTransform.localScale = Vector3.one*(.65f+.45f*Mathf.Sin(time*2.15f));
    }
}
