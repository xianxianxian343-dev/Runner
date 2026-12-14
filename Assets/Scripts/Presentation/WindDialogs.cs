using UnityEngine;
using UnityEngine.UI;
using Shape = WindMark.Shape;
using static WindUI;

/// <summary>保留原有面板的开关、登录和读档逻辑，统一标题页弹窗的排版。</summary>
public static class WindDialogs
{
    private static Transform Frame(GameObject panel, float height)
    {
        Stretch((RectTransform)panel.transform);
        foreach (Transform child in panel.transform) child.gameObject.SetActive(false);
        panel.GetComponent<Image>().color = new Color32(10,28,45,184);
        var card = Panel(panel.transform,"WindCard",0,0,760,height,new Color32(23,48,69,249),30).transform;
        Mark(card,Shape.Border,0,0,734,height-26,Alpha(Edge,.4f),20,1);
        return card;
    }

    public static void Style(WindUI ui, SettingsManager settings, LoginManager login, SceneLoadManager loader)
    {
        Transform options = Frame(settings.settingsPanel,510);
        ui.Label(options,"设  置",0,156,540,76,52,Cream);
        Rule(options,99,516,Gold);
        settings.highScoreText = ui.Label(options,"",0,39,570,60,35,Gold);
        settings.volumeValueText = ui.Label(options,"",0,-34,570,60,32,Cream);
        settings.volumeSlider = Track(options,-108,520,true);
        settings.volumeSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(SettingsManager.VOLUME_KEY,1f));
        settings.volumeSlider.onValueChanged.AddListener(settings.OnVolumeChanged);
        settings.OnVolumeChanged(settings.volumeSlider.value);
        Icon(options,"Close",306,184,62,Shape.Close,settings.CloseSettingsPanel);
        ui.Label(options,"Esc  返回",0,-185,520,50,25,Alpha(Cream,.84f));

        Transform account = Frame(login.loginPanel,670);
        ui.Label(account,"本地登录",0,233,520,72,48,Cream);
        Rule(account,179,500,Gold);
        Icon(account,"Close",306,262,62,Shape.Close,login.CloseLoginPanel);
        PlaceField(account,login.usernameInput,100);
        PlaceField(account,login.passwordInput,1);
        login.passwordInput.contentType = InputField.ContentType.Password;
        login.tipText = ui.Label(account,"",0,-80,630,54,26,Gold);
        ui.Action(account,"Register","注册",-145,-159,270,80,login.OnRegisterClicked);
        ui.Action(account,"LogIn","登 录",145,-159,270,80,login.OnLoginClicked,true);
        ui.Label(account,"账号仅保存在本机，请勿使用常用密码",0,-252,670,55,25,Alpha(Cream,.87f));

        Transform loading = Frame(loader.loadingPanel,300);
        loader.progressText = ui.Label(loading,"",0,55,560,70,38,Cream);
        loader.progressBar = Track(loading,-39,535,false);
    }

    // 使用旧输入框，保留原工程的输入光标和中文输入法设置。
    private static void PlaceField(Transform parent, InputField field, float y)
    {
        var r = (RectTransform)field.transform;
        r.SetParent(parent,false);
        r.localScale = Vector3.one;
        r.anchorMin = r.anchorMax = r.pivot = Vector2.one*.5f;
        r.anchoredPosition = new Vector2(0,y);
        r.sizeDelta = new Vector2(560,78);
        field.textComponent.color = Ink;
        field.textComponent.fontSize = 31;
        field.textComponent.supportRichText = false;
        field.characterLimit = 32;
        var hint = (Text)field.placeholder;
        hint.color = Alpha(Ink,.62f);
        hint.fontSize = 30;
        hint.fontStyle = FontStyle.Normal;
        field.gameObject.SetActive(true);
    }

    private static Slider Track(Transform parent, float y, float width, bool adjustable)
    {
        var hit = Mark(parent,Shape.Panel,0,y,width,58,Color.clear);
        hit.raycastTarget = adjustable;
        var rail = Mark(hit.transform,Shape.Panel,0,0,width,13,Alpha(Cream,.24f));
        var fill = Mark(rail.transform,Shape.Panel,0,0,0,0,Jade);
        Stretch(fill.rectTransform);
        var s = hit.gameObject.AddComponent<Slider>();
        s.interactable = adjustable;
        s.transition = Selectable.Transition.None;
        s.navigation = new Navigation { mode = Navigation.Mode.None };
        s.fillRect = fill.rectTransform;
        if (adjustable)
        {
            var knob = Mark(hit.transform,Shape.Diamond,0,0,36,36,Gold);
            s.handleRect = knob.rectTransform;
        }
        return s;
    }
}
