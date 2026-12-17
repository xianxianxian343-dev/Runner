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
        Settings(ui,settings);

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
        ui.Label(account,"本机账号共用进度。登录仅供演示，请勿使用真实密码。",0,-242,702,54,24,Muted);

        // 加载仍使用真实异步进度。星盘只随时间转动，不参与切场景与换装判断。
        var loading = Frame(loader.loadingPanel,255);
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

    private static void Settings(WindUI ui, SettingsManager settings)
    {
        var sheet = Paper(Frame(settings.settingsPanel),"WindCard",1260,832);
        var seal = Print(sheet,WindPrint.Jewel,-503,306,77,77);
        Print(seal.transform,WindPrint.Music,0,0,39,39,Cream);
        ui.Title(sheet,"设 置",-367,306,165,69,52,Ink);
        Print(sheet,WindPrint.Crown,119,306,45,45,Bronze);
        settings.highScoreText = Fit(ui.Label(sheet,"",305,306,302,55,28,Bronze,false,TextAnchor.MiddleLeft),20);
        Badge(sheet,"Close",513,306,69,WindPrint.Close,settings.CloseSettingsPanel);
        Rule(sheet,246,1080,Rim);

        // 两个设置复用加载页的宝石滑轨，扩大抓取区，百分比靠右对齐。
        Slider Row(string id,string caption,float y,out Text percent)
        {
            ui.Label(sheet,caption,-443,y,160,53,31,Ink,false,TextAnchor.MiddleLeft);
            percent = ui.Label(sheet,"",481,y,96,53,30,Green,false,TextAnchor.MiddleRight);
            var rail = Box(sheet,id+" Row",32,y,730,64);
            var slider = Track(rail,0,720,true);
            slider.name = id;
            return slider;
        }
        settings.volumeSlider = Row("MasterVolume","总音量",179,out settings.volumeValueText);
        settings.musicSlider = Row("MusicVolume","配乐音量",100,out settings.musicValueText);
        settings.volumeSlider.onValueChanged.AddListener(settings.OnVolumeChanged);
        settings.musicSlider.onValueChanged.AddListener(settings.OnMusicChanged);
        settings.SyncControls();

        ui.Title(sheet,"乐曲试听",-453,17,169,54,35,Green);
        Print(sheet,WindPrint.Rule,95,17,866,24,Rim);
        Print(sheet,WindPrint.Gem,95,17,25,25);
        SongCards(ui,sheet,settings);
        if (Input.touchSupported && Application.isMobilePlatform)
        {
            ui.Action(sheet,"Back","返 回",0,-317,236,66,settings.CloseSettingsPanel,false,26);
            return;
        }
        ui.Key(sheet,"1 - 4",-164,-315,91,46);
        ui.Label(sheet,"切换曲目",-48,-313,129,46,24,Muted);
        Mark(sheet,Shape.Diamond,38,-315,9,13,Rim);
        ui.Key(sheet,"Esc",113,-315,77,46);
        ui.Label(sheet,"返回",197,-313,73,46,24,Muted);
    }

    private static void SongCards(WindUI ui, Transform sheet, SettingsManager settings)
    {
        // 地名与图章呼应委托簿。整张卡片都能点，播放状态也用图形和文字标出。
        var songs = new[]
        {
            (tune: WindTune.Morning, title: "湖边的晨信", place: "湖畔 · 主页", icon: FestivalArt.Letter),
            (tune: WindTune.Town, title: "街角乐队", place: "蒙德城", icon: FestivalArt.Parade),
            (tune: WindTune.Grove, title: "树荫下的泉水", place: "低语森林", icon: FestivalArt.Firefly),
            (tune: WindTune.Belfry, title: "风蚀的钟楼", place: "风龙废墟", icon: FestivalArt.Peal)
        };
        var cards = new Image[songs.Length];
        var play = new GameObject[songs.Length];
        var note = new GameObject[songs.Length];
        var status = new Text[songs.Length];
        for (int i=0; i<songs.Length; i++)
        {
            var song = songs[i];
            var plate = cards[i] = Print(sheet,WindPrint.Action,i%2 == 0 ? -271 : 271,-77-i/2*132,522,129);
            plate.name = "Listen_" + song.tune;
            var face = plate.transform;
            FestivalIcons.Draw(face,song.icon,-182,3,85);
            var name = ui.Title(face,song.title,-12,20,230,50,32,Cream,true);
            name.alignment = TextAnchor.MiddleLeft;
            ui.Label(face,song.place,-12,-18,230,38,23,Gold,true,TextAnchor.MiddleLeft);
            play[i] = Mark(face,Shape.Play,116,2,26,26,Cream).gameObject;
            note[i] = Print(face,WindPrint.Music,116,2,33,33,Jade).gameObject;
            status[i] = ui.Label(face,"",174,2,89,40,22,Cream,true);
            Click(plate,()=>settings.SelectTune(song.tune)).GetComponent<WindButton>().Gild();
        }
        settings.TuneChanged += (tune, muted) =>
        {
            for (int i=0; i<songs.Length; i++)
            {
                bool active = songs[i].tune == tune;
                WindAtlas.Apply(cards[i],active ? WindPrint.Confirm : WindPrint.Action);
                play[i].SetActive(!active);
                note[i].SetActive(active);
                status[i].text = active ? muted ? "已静音" : "播放中" : "试听";
                status[i].color = active ? Jade : Cream;
            }
        };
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
