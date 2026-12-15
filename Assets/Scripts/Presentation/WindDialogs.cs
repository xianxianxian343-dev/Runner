using UnityEngine;
using UnityEngine.UI;
using Shape = WindMark.Shape;
using static WindUI;

/// <summary>复用场景的面板开关、输入框和存档逻辑，控件由旅行手记统一排版。</summary>
public static class WindDialogs
{
    private static RectTransform Frame(GameObject panel,byte opacity=181)
    {
        var root = Stretch((RectTransform)panel.transform);
        foreach (Transform child in root) child.gameObject.SetActive(false);
        var shade = panel.GetComponent<Image>();
        shade.sprite = null;
        shade.color = new Color32(12,29,53,opacity);
        shade.raycastTarget = true;
        return root;
    }

    public static void Style(WindUI ui,SettingsManager settings,LoginManager login,SceneLoadManager loader)
    {
        var options = Paper(Frame(settings.settingsPanel),"WindCard",812,594);
        Badge(options,"Close",308,193,62,WindPrint.Close,settings.CloseSettingsPanel);
        ui.Title(options,"设 置",0,194,427,78,53,Ink);
        Rule(options,128,508,Rim);
        Print(options,WindPrint.Crown,-158,64,45,45,Bronze);
        settings.highScoreText = ui.Label(options,"",58,65,373,54,32,Bronze,false,TextAnchor.MiddleLeft);
        Print(options,WindPrint.Music,-158,-6,44,44,Green);
        settings.volumeValueText = ui.Label(options,"",58,-5,373,54,32,Green,false,TextAnchor.MiddleLeft);
        settings.volumeSlider = Track(options,-85,503,true);
        settings.volumeSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(SettingsManager.VOLUME_KEY,1f));
        settings.volumeSlider.onValueChanged.AddListener(settings.OnVolumeChanged);
        ui.Key(options,"Esc",-39,-191,76,46);
        ui.Label(options,"返回",42,-188,99,46,25,Muted);

        var account = Paper(Frame(login.loginPanel),"WindCard",848,704);
        ui.Title(account,"本地登录",0,245,489,79,52,Ink);
        Badge(account,"Close",328,249,62,WindPrint.Close,login.CloseLoginPanel);
        Rule(account,185,537,Rim);
        PlaceField(ui,account,login.usernameInput,109,WindPrint.Profile,"账号");
        PlaceField(ui,account,login.passwordInput,13,WindPrint.Lock,"密码");
        login.passwordInput.contentType = InputField.ContentType.Password;
        login.tipText = Fit(ui.Label(account,"",0,-63,696,48,26,Bronze),16);
        ui.Action(account,"Register","注 册",-151,-142,274,84,login.OnRegisterClicked,false,31);
        ui.Action(account,"LogIn","登 录",151,-142,274,84,login.OnLoginClicked,true,31);
        ui.Label(account,"仅供本机试玩，请勿输入常用密码。",0,-242,660,54,25,Muted);

        // 加载仍使用真实异步进度。星盘只随时间转动，不参与切场景与换装判断。
        var loading = Frame(loader.loadingPanel,254);
        Wash(loading,WindWash.From.Bottom,new Color32(31,110,119,131),.91f);
        Wash(loading,WindWash.From.Top,new Color32(56,79,117,146),.83f);
        for (int i=0;i<26;i++)
        {
            // 星点固定使用等比分布，不消耗跑道生成器的随机数状态。
            float x = Mathf.Repeat(.738f*i+.017f,1f), y = Mathf.Repeat(.173f*i+.081f,1f);
            float size = 6+i%5*2;
            var star = Print(loading,WindPrint.Fleur,0,0,size,size*1.3f,Alpha(Cream,.14f+.09f*(i%5)));
            star.rectTransform.anchorMin = star.rectTransform.anchorMax = new Vector2(x,y);
        }
        var compass = Print(loading,WindPrint.Chart,0,48,682,682,Alpha(Gold,.17f));
        compass.gameObject.AddComponent<WindCompass>();
        Print(loading,WindPrint.Crest,0,131,254,122);
        Print(loading,WindPrint.City,0,33,318,32);
        loader.progressBar = Track(loading,-68,608,false);
        loader.progressText = ui.Label(loading,"",0,-142,547,63,31,Cream,true);
    }

    private static void PlaceField(WindUI ui,Transform parent,InputField field,float y,WindPrint mark,string hint)
    {
        var r = (RectTransform)field.transform;
        r.SetParent(parent,false);
        r.localScale = Vector3.one;
        r.anchorMin = r.anchorMax = r.pivot = Vector2.one*.5f;
        r.anchoredPosition = new Vector2(0,y);
        r.sizeDelta = new Vector2(582,78);
        var backdrop = field.GetComponent<Image>();
        WindAtlas.Apply(backdrop,WindPrint.InsetField);
        backdrop.color = Color.white;
        field.targetGraphic = backdrop;
        field.characterLimit = 32;
        field.lineType = InputField.LineType.SingleLine;
        field.textComponent.supportRichText = false;
        field.textComponent.font = ui.font;
        field.textComponent.fontSize = 29;
        field.textComponent.color = Ink;
        field.textComponent.alignment = TextAnchor.MiddleLeft;
        var tip = (Text)field.placeholder;
        tip.text = hint;
        tip.font = ui.font;
        tip.fontSize = 28;
        tip.fontStyle = FontStyle.Normal;
        tip.color = Alpha(Muted,.77f);
        tip.alignment = TextAnchor.MiddleLeft;
        foreach (var label in new[] {field.textComponent,tip})
        {
            var area = Stretch(label.rectTransform);
            area.offsetMin = new Vector2(98,6);
            area.offsetMax = new Vector2(-28,-3);
        }
        Print(r,mark,-244,0,38,38,Muted);
        Mark(r,Shape.Panel,-211,0,1.5f,40,Rim,0);
        field.gameObject.SetActive(true);
    }

    private static Slider Track(Transform parent,float y,float width,bool adjustable)
    {
        var hit = Mark(parent,Shape.Panel,0,y,width,58,Color.clear);
        hit.raycastTarget = adjustable;
        var outline = Mark(hit.transform,Shape.Panel,0,0,width+8,20,adjustable ? Rim : Gold);
        var bed = Mark(outline.transform,Shape.Panel,0,0,width+4,16,Ink);
        var rail = Mark(bed.transform,Shape.Panel,0,0,width,12,Glass);
        var fill = Mark(rail.transform,Shape.Panel,0,0,0,0,adjustable ? Jade : Gold);
        Stretch(fill.rectTransform);
        for (int s=-1;s<=1;s+=2)
            Print(hit.transform,WindPrint.Fleur,(width*.5f+23)*s,0,17,25,adjustable ? Bronze : Cream);
        var slider = hit.gameObject.AddComponent<Slider>();
        slider.interactable = adjustable;
        slider.transition = Selectable.Transition.None;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.fillRect = fill.rectTransform;
        var channel = Box(hit.transform,"Handle",0,0,width,50);
        var jewel = Print(channel,WindPrint.Gem,0,0,50,0);
        slider.handleRect = jewel.rectTransform;
        return slider;
    }
}

