using UnityEngine;
using UnityEngine.UI;
using Shape = WindMark.Shape;
using static WindUI;

/// <summary>暂停与结算用同一张旅行纪念卡。换装预览只更新肖像，跑道由暂停状态锁定。</summary>
public sealed class WindPanels
{
    public readonly GameObject view;
    private readonly RectTransform card;
    private readonly TravelerWardrobe wardrobe;
    private readonly WindPortrait portrait;
    private readonly Text title,outfit,score,length,record,footer,message,primaryText;
    private readonly Button primary,swap,again;
    private readonly Graphic home;
    private readonly CanvasGroup fade;
    private float appeared;
    private bool finished;

    public WindPanels(Transform canvas,WindUI ui,PlayerControlScript runner)
    {
        var scrim = Scrim(canvas,"Traveler Summary",.61f);
        view = scrim.gameObject;
        card = Panel(scrim.transform,"Travel Card",0,0,1210,782,new Color32(23,44,65,251),35).rectTransform;
        Mark(card,Shape.Border,0,0,1180,752,Alpha(Edge,.39f),22,1.6f);
        fade = card.gameObject.AddComponent<CanvasGroup>();
        var left = Box(card,"Traveler",-321,0,512,702);
        Panel(left,"Backdrop",0,0,512,700,new Color32(31,88,108,255),22,false);
        Mark(left,Shape.Panel,0,56,488,488,new Color32(71,153,162,255));
        Mark(left,Shape.Border,0,56,466,466,Edge);
        Mark(left,Shape.Diamond,0,62,451,533,Alpha(Jade,.24f));
        for(int i=-1;i<=1;i+=2)
        {
            Mark(left,Shape.Star,i*173,186-i*68,34,52,Gold);
            Mark(left,Shape.Star,i*201,134-i*68,15,26,Cream);
        }
        var raw = Box(left,"Portrait",0,-4,506,674).gameObject.AddComponent<RawImage>();
        raw.raycastTarget = false;
        portrait = raw.gameObject.AddComponent<WindPortrait>();
        Mark(left,Shape.Border,0,0,514,702,Edge,22);
        var identity = Panel(left,"Outfit",0,-290,500,104,Alpha(Ink,.96f),16,false);
        outfit = ui.Label(identity.transform,"",0,0,394,74,34,Cream);
        wardrobe = runner.GetComponent<TravelerWardrobe>();
        swap = Icon(identity.transform,"ChangeOutfit",191,0,68,Shape.Arrow,()=>wardrobe.Cycle(1));
        wardrobe.Changed += Dress;

        var info = Box(card,"Journey",264,0,597,690);
        title = ui.Label(info,"",0,270,550,92,59,Cream);
        title.fontStyle = FontStyle.Bold;
        for (int s=-1;s<=1;s+=2)
        {
            var wing=Mark(info,Shape.Wing,197*s,268,50,50,Gold);
            wing.transform.localScale=new Vector3(-s,1,1);
        }
        Rule(info,205,500,Gold);
        Mark(info,Shape.Coin,-198,126,47,47,Gold);
        score = ui.Label(info,"",-92,126,165,66,52,Gold);
        Mark(info,Shape.Diamond,0,128,10,14,Edge);
        length = ui.Label(info,"",137,126,225,67,47,Cream);
        record = ui.Label(info,"",0,52,570,55,27,Alpha(Cream,.79f));
        message = ui.Label(info,"",0,-15,570,60,31,Jade);

        primary = ui.Action(info,"Primary","",0,-113,502,92,MainAction,true,38);
        primaryText = primary.GetComponentInChildren<Text>();
        again = ui.Action(info,"Retry","重新开始",-131,-219,242,79,()=>GameManager.Instance.RestartGame(),false,30);
        var exit = ui.Action(info,"Home","返回主页",131,-219,242,79,()=>GameManager.Instance.ReturnToStartScene(),false,30);
        home = exit.targetGraphic;
        footer = ui.Label(info,"",0,-310,580,55,25,Alpha(Cream,.82f));
        view.SetActive(false);
    }

    public void Open(bool result)
    {
        var game = GameManager.Instance;
        finished = result;
        title.text = result ? "旅途结算" : "旅途暂歇";
        score.text = game.Coins.ToString();
        length.text = game.Metres + " m";
        record.text = "最高星币 " + game.BestCoins + "     最远距离 " + game.BestMetres + " m";
        message.text = result ? (game.NewRecord ? "刷新个人纪录" : "风还在吹，再试一次吧") : "Tab  切换衣装";
        primaryText.text = result ? "再跑一局" : "继续跑酷";
        footer.text = result ? "R  快速重开" : "Esc  继续    ·    R  重开";
        again.gameObject.SetActive(!result);
        swap.gameObject.SetActive(!result);
        outfit.rectTransform.anchoredPosition = new Vector2(result ? 0 : -24,0);
        home.rectTransform.anchoredPosition = new Vector2(result ? 0 : 131,-219);
        appeared = Time.unscaledTime;
        view.SetActive(true);
        Dress();
        Animate();
    }

    private void Dress()
    {
        if (!view.activeSelf) return;
        outfit.text = "荧 · " + wardrobe.Current.displayName;
        portrait.Dress(wardrobe.outfits[wardrobe.Index]);
    }

    public void Animate()
    {
        if (!view.activeSelf) return;
        float t = Mathf.SmoothStep(0,1,(Time.unscaledTime-appeared)/.19f);
        fade.alpha = .35f + .65f*t;
        card.localScale = Vector3.one * ((.94f+.06f*t) * Mathf.Min(1,((RectTransform)view.transform).rect.width/1270f));
    }

    private void MainAction()
    {
        if (finished) GameManager.Instance.RestartGame();
        else GameManager.Instance.ResumeGame();
    }

    public void Dispose()
    {
        if (wardrobe) wardrobe.Changed -= Dress;
    }
}
