using UnityEngine;
using UnityEngine.UI;
using Shape = WindMark.Shape;
using static WindUI;

/// <summary>风起蒙德 · 标题页。画面中的荧与游戏内使用同一套预制体、骨架和持久化选择。</summary>
public sealed class WindTitle : MonoBehaviour
{
    public Canvas canvas;
    public Camera stage;
    public Transform painting;
    public TravelerWardrobe wardrobe;
    public Font font;

    private SceneLoadManager loader;
    private LoginManager login;
    private SettingsManager settings;
    private RectTransform root, identity, selector, particles;
    private WindMark[] pips;
    private Text outfitName;
    private float elapsed, lastAspect;
    private WardrobeTurntable turntable;
    private WindUI ui;
    private FieldGuide guide;
    private Font calligraphy;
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
        turntable.Initialize(stage,wardrobe);

        BuildTitle();
        BuildSelector();
        var top = Box(root,"Options",-168,-70,260,78,1,1);
        Icon(top,"LocalLogin",-94,0,73,Shape.User,login.OpenLoginPanel);
        Icon(top,"Settings",0,0,73,Shape.Gear,settings.OpenSettingsPanel);
        Icon(top,"Exit",94,0,73,Shape.Leave,loader.OnQuitGameClicked);
        ui.Action(top,"Help","玩法指南",-246,0,186,69,()=>guide.Open(),false,28);
        guide = new FieldGuide(ui,root,StartRun);
        WindDialogs.Style(ui, settings, login, loader);
        wardrobe.Changed += ShowOutfit;
        ShowOutfit();
        FrameStage();
    }

    private void BuildTitle()
    {
        identity = Box(root,"Title",0,12,680,670,.218f,.5f);
        // 装饰字优先选用本机楷体，缺少中文系统字体时仍有工程内的黑体可用。
        calligraphy = Font.CreateDynamicFontFromOSFont(new[] {"KaiTi","STKaiti","Kaiti SC","SimSun"},136);
        var name = ui.Label(identity,"风起蒙德",0,132,695,210,149,Cream,true);
        if(calligraphy && calligraphy.HasCharacter('蒙')) name.font = calligraphy;
        name.fontStyle = FontStyle.Bold;
        name.rectTransform.localEulerAngles = new Vector3(0,0,3.25f);
        ui.Label(identity,"M O N D S T A D T",0,11,500,48,32,Cream,true);
        for(int s=-1;s<=1;s+=2)
        {
            Mark(identity,Shape.Panel,s*207,12,91,2,Edge);
            Mark(identity,Shape.Diamond,s*258,12,10,10,Gold);
            var wing=Mark(identity,Shape.Wing,s*55,283,85,85,Gold);
            wing.rectTransform.localScale = new Vector3(-s,1,1);
        }
        Mark(identity,Shape.Star,0,281,62,92,Cream);
        Mark(identity,Shape.Diamond,0,337,10,14,Gold);
        int best = PlayerPrefs.GetInt(SettingsManager.HIGH_SCORE_KEY,0);
        var records = Box(identity,"Record",0,-96,460,56);
        int metres = PlayerPrefs.GetInt(GameManager.BestDistanceKey,0);
        Mark(records,Shape.Crown,-190,0,38,38,Gold);
        ui.Label(records,"最佳  " + best + " 星币 · " + metres + " m",34,0,438,54,31,Cream,true);
        Mark(identity,Shape.Panel,0,-210,482,111,Alpha(Ink,.52f));
        ui.Action(identity,"StartRun","开 始 跑 酷",0,-203,482,111,StartRun,true,42);
        ui.Label(identity,"空格键出发",0,-309,420,46,26,Cream,true);
    }

    private void BuildSelector()
    {
        selector = Box(root,"SelectOutfit",0,86,560,133,FootX,0);
        var plate = Panel(selector,"Wardrobe",0,5,388,81,Glass);
        outfitName = ui.Label(plate.transform,"",0,0,365,78,35,Cream);
        Click(plate,()=>wardrobe.Cycle(1));
        for(int s=-1;s<=1;s+=2)
        {
            int direction = s;
            var b = Icon(selector,s<0 ? "Previous" : "Next",s*247,5,80,Shape.Arrow,()=>wardrobe.Cycle(direction));
            if (s<0) b.transform.localScale = new Vector3(-1,1,1);
        }
        pips = new WindMark[wardrobe.outfits.Length];
        for(int i=0;i<pips.Length;i++)
            pips[i] = Mark(selector,Shape.Diamond,(i-(pips.Length-1)*.5f)*29,-55,15,15,Cream);
        var hint = Box(root,"Rotate",0,48,520,72,.217f,0);
        ui.Label(hint,"Q / E 换装  ·  拖动旋转  ·  双击远近",0,0,490,60,25,Cream,true);
    }

    private void ShowOutfit()
    {
        outfitName.text = "荧 · " + wardrobe.Current.displayName;
        elapsed = 0;
        wardrobe.Current.transform.localRotation = Quaternion.identity;
        wardrobe.Current.Sample(TravelerMotion.Showcase,0,0,0);
        turntable.Reveal();
        for(int i=0;i<pips.Length;i++)
        {
            pips[i].color = i == wardrobe.Index ? Gold : Glass;
            pips[i].rectTransform.localScale = Vector3.one * (i == wardrobe.Index ? 1.22f : .88f);
        }
    }

    private void StartRun()
    {
        if (loader.loadingPanel.activeSelf || wardrobe.Locked) return;
        wardrobe.LockSelection();
        loader.OnStartGameClicked();
    }

    private void FrameStage()
    {
        float aspect = lastAspect = stage.aspect;
        turntable.FrameLens();
        float height = 14f * Mathf.Tan(stage.fieldOfView*Mathf.Deg2Rad*.5f);
        painting.position = stage.ViewportToWorldPoint(new Vector3(.5f,.5f,7));
        painting.localScale = new Vector3(height * aspect * 1.001f,height * 1.001f,1);
        identity.localScale = Vector3.one * Mathf.Clamp(aspect / 1.655f,.60f,1);
        selector.localScale = Vector3.one * Mathf.Clamp(aspect / 1.19f,.65f,1);
    }

    private void Update()
    {
        if (!Mathf.Approximately(lastAspect,stage.aspect)) FrameStage();
        float t = Time.unscaledTime;
        elapsed += Time.unscaledDeltaTime;
        var suit = wardrobe.Current;
        suit.Sample(TravelerMotion.Showcase, elapsed / suit.clips[(int)TravelerMotion.Showcase].length,
                    Time.unscaledDeltaTime);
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
        if(loader.loadingPanel.activeSelf) return;
        if (guide.screen.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.H)) guide.Close();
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
        if(Input.GetKeyDown(KeyCode.H)) { guide.Open(); return; }
        if(Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Q)) wardrobe.Cycle(-1);
        else if(Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Tab)) wardrobe.Cycle(1);
        if(Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) StartRun();
    }

    private void OnDestroy()
    {
        if(wardrobe) wardrobe.Changed -= ShowOutfit;
        if(calligraphy) Destroy(calligraphy);
    }
}
