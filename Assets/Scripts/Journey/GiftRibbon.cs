using UnityEngine;
using UnityEngine.UI;
using static WindUI;

/// <summary>临近祈愿台时从左到右列出三路效果，当前行走的车道亮起。选定后只保留角落的本圈状态。</summary>
public sealed class GiftRibbon
{
    private static readonly string[] Titles={"逐风","守护","丰收"};
    private static readonly string[] Effects={"星币充能翻倍","每区补一面盾","委托多得 "+CircuitGifts.ExtraSeals+" 风印"};
    private static readonly string[] Short={"充能翻倍","每区补盾","委托 +"+CircuitGifts.ExtraSeals};
    private static readonly FestivalArt[] Art={FestivalArt.Plume,FestivalArt.Pin,FestivalArt.Mark};
    private static readonly Color[] Tint={Jade,new Color32(153,222,255,255),Gold};
    private readonly RectTransform strip, status;
    private readonly Image[] choices=new Image[3];
    private readonly Image badge;
    private readonly Text label, activeTitle, activeEffect;
    private readonly CanvasGroup veil;
    private int focus=-1;
    private CircuitGift last;
    private bool resolved;

    public GiftRibbon(WindUI ui,RectTransform root,RectTransform sidebar)
    {
        status=Box(sidebar,"本圈祝福",184,-173,365,74);
        Print(status,WindPrint.BlessingBar,-1,0,316,76);
        Print(status,WindPrint.Jewel,-122,0,68,68);
        badge=FestivalIcons.Draw(status,Art[0],-122,0,53);
        activeTitle=ui.Title(status,"",-44,1,90,46,27,Cream,true);
        activeEffect=ui.Label(status,"",53,0,119,40,22,Jade,true);
        status.gameObject.SetActive(false);

        strip=Box(root,"换道祈愿",0,70,804,101,.5f,0);
        veil=strip.gameObject.AddComponent<CanvasGroup>();
        veil.blocksRaycasts=false;
        var banner=Print(strip,WindPrint.Notice,0,64,485,50);
        label=ui.Label(banner.transform,"",0,2,404,42,23,Cream,true);
        for(int i=0;i<choices.Length;i++)
        {
            var plate=choices[i]=Print(strip,WindPrint.Action,264*(i-1),0,266,98);
            FestivalIcons.Draw(plate.transform,Art[i],-74,2,69);
            ui.Title(plate.transform,Titles[i],30,18,154,41,29,Tint[i],true);
            ui.Label(plate.transform,Effects[i],30,-15,161,36,21,Cream,true);
        }
        strip.gameObject.SetActive(false);
    }

    public void Tick(CircuitGifts gifts,float width,int row)
    {
        if (gifts==null) return;
        if (last!=gifts.Active)
        {
            last=gifts.Active;
            int j=(int)last-1;
            status.gameObject.SetActive(j>=0);
            if (j>=0)
            {
                badge.sprite=FestivalIcons.Get(Art[j]);
                activeTitle.text=Titles[j];
                activeEffect.text=Short[j];
                activeEffect.color=Tint[j];
            }
        }
        if (last!=CircuitGift.None)
        {
            var pos=new Vector2(184,-173-row*80);
            if (status.anchoredPosition!=pos) status.anchoredPosition=pos;
        }
        bool picked=gifts.Age<1.33f;
        bool show=picked || gifts.Ahead>0 && gifts.Ahead<=37;
        if (strip.gameObject.activeSelf!=show) strip.gameObject.SetActive(show);
        if (!show) return;

        int now=picked ? (int)last-1 : gifts.Selected+1;
        if (focus!=now || resolved!=picked)
        {
            focus=now;
            resolved=picked;
            label.text=picked ? "已选定本圈祝福" : "换道选择下一圈的祝福";
            for(int i=0;i<choices.Length;i++)
            {
                WindAtlas.Apply(choices[i],i==focus ? WindPrint.Confirm : WindPrint.Action);
                choices[i].gameObject.SetActive(!picked || i==focus);
                choices[i].rectTransform.localScale=Vector3.one*(i==focus ? 1.024f : .956f);
                choices[i].rectTransform.anchoredPosition=new Vector2(264*(i-1),0);
            }
        }
        if (picked)
        {
            float slide=Mathf.SmoothStep(1,0,gifts.Age/.33f);
            choices[focus].rectTransform.anchoredPosition=new Vector2(264*(focus-1)*slide,0);
        }
        float alpha=picked ? Mathf.SmoothStep(0,1,(1.33f-gifts.Age)/.34f) :
            Mathf.SmoothStep(0,1,(37-gifts.Ahead)/2.4f);
        veil.alpha=alpha;
        // 为右下角两枚技能按钮留出触控空间。窄屏时向左借用空位，避免挡住角色。
        float scale=Mathf.Clamp((width-440)/820,.56f,1);
        float x=Mathf.Min(0,width*.5f-386-403*scale);
        strip.localScale=Vector3.one*scale;
        strip.anchoredPosition=new Vector2(x,19+52*scale-15*(1-alpha));
    }
}
