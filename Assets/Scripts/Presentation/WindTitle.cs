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
    private RectTransform root, particles;
    private WindFront front;
    private float elapsed, lastAspect;
    private WardrobeTurntable turntable;
    private WindUI ui;
    private FieldGuide guide;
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

        front = new WindFront(ui,root,wardrobe,settings,login,loader,StartRun,()=>guide.Open(),FootX);
        guide = new FieldGuide(ui,root,StartRun);
        WindDialogs.Style(ui, settings, login, loader);
        wardrobe.Changed += ShowOutfit;
        ShowOutfit();
        FrameStage();
    }

    private void ShowOutfit()
    {
        front.ShowOutfit();
        elapsed = 0;
        wardrobe.Current.transform.localRotation = Quaternion.identity;
        wardrobe.Current.Sample(TravelerMotion.Showcase,0,0,0);
        turntable.Reveal();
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
        front.Frame(aspect);
    }

    private void Update()
    {
        if (!Mathf.Approximately(lastAspect,stage.aspect)) FrameStage();
        float t = Time.unscaledTime;
        front.Tick(t);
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
    }
}
