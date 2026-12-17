using UnityEngine;
using UnityEngine.UI;
using Shape = WindMark.Shape;
using static WindUI;

/// <summary>风起蒙德 · 标题页。画面中的荧与游戏内使用同一套预制体、骨架和持久化选择。</summary>
public sealed class WindTitle : MonoBehaviour
{
    public Canvas canvas;
    public Camera stage;
    public LakesideStage lookout;
    public TravelerWardrobe wardrobe;
    public Font font;

    private SceneLoadManager loader;
    private LoginManager login;
    private SettingsManager settings;
    private RectTransform root, particles;
    private WindFront front;
    private float elapsed, lastAspect;
    private bool pageOpen;
    private WardrobeTurntable turntable;
    private WindUI ui;
    private FieldGuide guide;
    private FestivalShop shop;
    private CommissionJournal journal;
    private TrialMenu races;
    private FestivalLedger ledger;
    private const float FootX = .734f;

    private void Start()
    {
        loader = GetComponent<SceneLoadManager>();
        settings = GetComponent<SettingsManager>();
        login = GetComponent<LoginManager>();
        ui = new WindUI(font);
        root = Stretch(Box(canvas.transform,"Windrise",0,0,1,1));
        root.SetAsFirstSibling();
        particles = Stretch(Box(root,"Wind seeds",0,0,1,1));
        for(int i=0;i<25;i++)
        {
            float size = 5 + (i*17) % 16;
            Mark(particles, i%3==0 ? Shape.Star : Shape.Panel,0,0,size,size*(i%3==0 ? 1 : .34f),Cream);
        }
        var region = Mark(root,Shape.Panel,0,0,1,1,Color.clear);
        region.rectTransform.anchorMin = new Vector2(.5f,.14f);
        region.rectTransform.anchorMax = new Vector2(.98f,.98f);
        region.raycastTarget = true;
        turntable = region.gameObject.AddComponent<WardrobeTurntable>();
        lookout.Prepare(stage);
        turntable.Initialize(stage,wardrobe,lookout);

        ledger = FestivalLedger.Load();
        front = new WindFront(ui,root,wardrobe,settings,login,loader,StartRun,()=>guide.Open(),ledger,()=>shop.Open(),()=>journal.Open(),()=>races.Open(),FootX);
        journal = new CommissionJournal(ui,root,ledger,Begin,()=>shop.OpenReward(()=>journal.Open()));
        shop = new FestivalShop(ui,root,ledger);
        races = new TrialMenu(ui,root,ledger,index=>BeginRun(Commission.None,index));
        guide = new FieldGuide(ui,root,StartRun);
        WindDialogs.Style(ui, settings, login, loader);
        wardrobe.Changed += ShowOutfit;
        ShowOutfit();
        FrameStage();
        Commission page=PracticeTicket.ReturnPage();
        int race=PracticeTicket.ReturnTrial();
        if (race>=0) races.Open(race);
        else if (page!=Commission.None) journal.Open(page);
    }

    private void ShowOutfit()
    {
        front.ShowOutfit();
        lookout.Focus(wardrobe.Current,wardrobe.Index);
        elapsed = 0;
        wardrobe.Current.transform.localRotation = Quaternion.identity;
        wardrobe.Current.Sample(TravelerMotion.Showcase,0,0,0);
        turntable.Reveal();
    }

    private void StartRun() => Begin(Commission.None);

    private void Begin(Commission kind) => BeginRun(kind,-1);

    private void BeginRun(Commission kind,int course)
    {
        if (loader.loadingPanel.activeSelf || wardrobe.Locked) return;
        PracticeTicket.Launch(kind,course);
        wardrobe.LockSelection();
        loader.OnStartGameClicked();
        // 加载页为不透明的独立画布，收起三维舞台与菜单，避免在它下方继续渲染城镇、水面和星芒。
        root.gameObject.SetActive(false);
        lookout.gameObject.SetActive(false);
        wardrobe.Current.gameObject.SetActive(false);
        stage.clearFlags = CameraClearFlags.SolidColor;
        stage.backgroundColor = Ink;
    }

    private void FrameStage()
    {
        float aspect = lastAspect = stage.aspect;
        turntable.FrameLens();
        front.Frame(aspect);
    }

    private void Update()
    {
        // 加载面板已覆盖整个主页，进度、音量和星盘分别有自己的更新逻辑。
        if (loader.loadingPanel.activeSelf) return;
        if (!Mathf.Approximately(lastAspect,stage.aspect)) FrameStage();
        float t = Time.unscaledTime;
        front.Tick(t);
        elapsed += Time.unscaledDeltaTime;
        var suit = wardrobe.Current;
        suit.Sample(TravelerMotion.Showcase, elapsed / suit.clips[(int)TravelerMotion.Showcase].length,
                    Time.unscaledDeltaTime);
        lookout.Pan(stage,Time.unscaledDeltaTime);
        turntable.Tick();
        for(int i=0;i<particles.childCount;i++)
        {
            var p = (RectTransform)particles.GetChild(i);
            float a = t*(.61f + .035f*i)+4*i;
            float x = Mathf.Repeat(i*.4381f + t * (.045f+.0013f*i),1.1f) - .05f;
            float y = Mathf.Repeat(.239f*i+t*.017f,1.1f)-.05f;
            p.anchoredPosition = new Vector2((x-.5f)*root.rect.width,(y-.5f)*root.rect.height + Mathf.Sin(a)*24);
            p.localEulerAngles = new Vector3(0,0,24+Mathf.Cos(a)*31);
            p.localScale = Vector3.one*(.67f+.32f*Mathf.Cos(a*.8f));
        }
    }

    private bool PageVisible => shop.Visible || journal.Visible || races.Visible || guide.screen.activeSelf ||
                                settings.settingsPanel.activeSelf || login.loginPanel.activeSelf;

    private void Navigate()
    {
        if (shop.Tick() || journal.Tick() || races.Tick()) return;
        if (guide.screen.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.H)) guide.Close();
            else if (Input.GetKeyDown(KeyCode.J)) { guide.Close(); journal.Open(); }
            else if (Input.GetKeyDown(KeyCode.B)) { guide.Close(); shop.Open(); }
            else if (Input.GetKeyDown(KeyCode.T)) { guide.Close(); races.Open(); }
            else if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow))
                guide.Flip();
            else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                guide.Close();
                StartRun();
            }
            return;
        }
        if(settings.settingsPanel.activeSelf || login.loginPanel.activeSelf)
        {
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(settings.settingsPanel.activeSelf) settings.CloseSettingsPanel();
                else login.CloseLoginPanel();
            }
            return;
        }
        if(Input.GetKeyDown(KeyCode.T)) { races.Open(); return; }
        if(Input.GetKeyDown(KeyCode.H)) { guide.Open(); return; }
        if(Input.GetKeyDown(KeyCode.J)) { journal.Open(); return; }
        if(Input.GetKeyDown(KeyCode.B)) { shop.Open(); return; }
        if(Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Q)) wardrobe.Cycle(-1);
        else if(Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Tab)) wardrobe.Cycle(1);
        if(Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) StartRun();
    }

    private void LateUpdate()
    {
        // 统一在键盘和鼠标响应后判断弹页状态，从指南直接出发时只响出发声。
        if (loader.loadingPanel.activeSelf) return;
        // EventSystem 已处理完本帧点击。刚打开的商店不能吃到上一页的回车，
        // 点关闭的一帧也不能把同帧空格传给主页的出发按钮。
        if (pageOpen==PageVisible) Navigate();
        if (loader.loadingPanel.activeSelf) return;
        bool shown=PageVisible;
        if (pageOpen == shown) return;
        pageOpen = shown;
        if (AudioManager.Instance) AudioManager.Instance.TurnPage(shown);
    }

    private void OnDestroy()
    {
        if(wardrobe) wardrobe.Changed -= ShowOutfit;
    }
}
