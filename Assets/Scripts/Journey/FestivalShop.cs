using UnityEngine;
using UnityEngine.UI;
using static WindUI;
using Shape = WindMark.Shape;

/// <summary>
/// 风花商店。先选中商品看说明，再确认购买。柜台只显示账本状态，不保存第二份库存。
/// 打开时接管按键，避免在挑选过程中换装或直接出发。
/// </summary>
public sealed class FestivalShop
{
    private sealed class Card
    {
        public readonly Image face, cost, check;
        public readonly Text number;

        public Card(WindUI ui,Transform grid,int slot,UnityEngine.Events.UnityAction choose)
        {
            var item=WindGoods.Shelf[slot];
            // 最后一行只放集章奖励，横向长签保留委托进度，避免将它误读成零元商品。
            if (item.Id==WindItem.Laureate)
            {
                face=Print(grid,WindPrint.Action,0,-213,756,93);
                face.name="Offer_"+item.Id;
                Click(face,choose);
                var strip=face.transform;
                FestivalIcons.Draw(strip,item.Art,-265,3,88);
                ui.Title(strip,item.Name,-117,2,188,48,34,Gold,true);
                Mark(strip,Shape.Diamond,1,0,10,13,Rim);
                number=ui.Label(strip,"",128,2,237,45,26,Cream,true);
                cost=FestivalIcons.Draw(strip,FestivalArt.Closed,271,0,48);
                check=FestivalIcons.Draw(strip,FestivalArt.Perfect,271,0,53);
                return;
            }
            face=Print(grid,WindPrint.Insert,(slot%4-1.5f)*191,slot<4 ? 151 : -56,181,198);
            face.name="Offer_"+item.Id;
            Click(face,choose);
            var tile=face.transform;
            Print(tile,WindPrint.Chart,0,27,110,110,Alpha(Cream,.24f));
            FestivalIcons.Draw(tile,item.Art,0,30,105);
            ui.Title(tile,item.Name,0,-31,172,40,26,Cream,true);
            cost=FestivalIcons.Draw(tile,FestivalArt.Mark,-25,-68,33);
            number=ui.Label(tile,"",0,-68,138,34,22,Gold,true);
            check=FestivalIcons.Draw(tile,FestivalArt.Perfect,59,68,45);
        }

        public void Refresh(FestivalLedger book,int i,bool focus)
        {
            WindGoods item=WindGoods.Shelf[i];
            bool worn=book.Wearing(item.Id);
            bool bought=book.Owns(item.Id);
            face.color=focus ? new Color32(172,255,242,255) : new Color32(202,210,230,255);
            cost.enabled=!bought;
            check.enabled=worn;
            number.color=worn ? Jade : bought ? Cream : Gold;
            if (item.Id==WindItem.Laureate)
            {
                WindAtlas.Apply(face,focus ? WindPrint.Confirm : WindPrint.Action);
                number.text=worn ? "已装备" : bought ? "已集齐   ·   可装备" : "委托印章   "+book.Stamps+" / "+WindCommission.Book.Length;
                return;
            }
            number.rectTransform.anchoredPosition=new Vector2(bought ? 0 : 11,-68);
            number.text=worn ? "已装备" : bought ? "已拥有" : item.Price.ToString();
        }
    }

    private readonly FestivalLedger book;
    private readonly GameObject screen;
    private readonly Card[] cards = new Card[WindGoods.Shelf.Length];
    private readonly Text total, title, description, category, price, action, footer;
    private readonly RectTransform cursor;
    private readonly Button confirm;
    private readonly Image itemIcon;
    private readonly bool touch = Input.touchSupported && Application.isMobilePlatform;
    private int slot, column;
    private System.Action onReturn;
    private int RewardSlot => cards.Length-1;
    private float chosen, lastPress = -1;
    private int closed = -1, selectedFrame=-1;
    public bool Visible => screen.activeSelf;

    public FestivalShop(WindUI ui,Transform root,FestivalLedger ledger)
    {
        book=ledger;
        screen=Scrim(root,"Wind Market",.72f).gameObject;
        var sheet=Paper(screen.transform,"Market Card",1550,876);

        FestivalIcons.Draw(sheet,FestivalArt.Market,-611,334,94);
        ui.Title(sheet,"风花商店",-440,335,272,70,51,Ink);
        var counter=Print(sheet,WindPrint.Silk,409,337,340,72);
        FestivalIcons.Draw(counter.transform,FestivalArt.Mark,-108,0,54);
        ui.Label(counter.transform,"风印",-47,1,68,46,25,Cream,true);
        total=Fit(ui.Label(counter.transform,"",59,0,123,48,29,Gold,true),17);
        Badge(sheet,"Close Market",648,337,73,WindPrint.Close,Close);
        Rule(sheet,270,1365,Rim);

        var rack=Box(sheet,"Stock",-295,1,760,473);
        // 选中光边贴合卡片的切角，四角的金菱对齐边框。
        cursor=Print(rack,WindPrint.Insert,0,0,192,209,new Color32(71,255,234,255)).rectTransform;
        for(int sx=-1;sx<=1;sx+=2)
            for(int sy=-1;sy<=1;sy+=2)
            {
                var gem=Mark(cursor,Shape.Panel,78*sx,84*sy,15,15,Green,1);
                gem.rectTransform.localEulerAngles=Vector3.forward*45;
                Mark(gem.transform,Shape.Panel,0,0,9,9,Gold,0);
            }
        for(int i=0;i<cards.Length;i++)
        {
            int index=i;
            cards[i]=new Card(ui,rack,i,()=>Select(index));
        }
        var detail=Box(sheet,"Selected",400,0,514,500);
        Mark(detail,Shape.Panel,-281,0,1.7f,465,Alpha(Rim,.8f),0);
        for(int s=-1;s<=1;s+=2)Print(detail,WindPrint.Fleur,-281,230*s,14,21,Bronze);
        var star=Print(detail,WindPrint.Chart,0,130,205,205,Alpha(Bronze,.50f));
        star.gameObject.AddComponent<WindCompass>().speed=2;
        itemIcon=FestivalIcons.Draw(detail,FestivalArt.Pin,0,133,166);
        for (int side=-1;side<=1;side+=2)
            Print(detail,WindPrint.Fold,side*157,128,110,27,Bronze).rectTransform.localScale=new Vector3(-side,1,1);
        title=ui.Title(detail,"",0,3,479,62,42,Ink);
        category=ui.Label(detail,"",0,-44,505,38,23,Green);
        description=ui.Label(detail,"",0,-104,517,89,26,Muted);
        price=ui.Label(detail,"",0,-168,470,42,24,Bronze);
        confirm=ui.Action(detail,"Exchange","",0,-226,370,80,Exchange,true,31);
        action=confirm.GetComponentInChildren<Text>();

        Rule(sheet,-290,1365,Rim);
        footer=ui.Label(sheet,"",0,-344,1357,50,26,Muted);
        screen.SetActive(false);
    }

    public void Open()
    {
        screen.SetActive(true);
        Select(slot);
    }
    public void OpenReward(System.Action back)
    {
        onReturn=back;
        slot=RewardSlot;
        Open();
    }

    private void Close()
    {
        closed=Time.frameCount;
        screen.SetActive(false);
        var back=onReturn;
        onReturn=null;
        back?.Invoke();
    }

    // 从长签返回两排货架时保留原列，连续按上、下可在三行之间循环。
    private void Row(int delta)
    {
        int next=(slot/4+delta+3)%3;
        Select(next==2 ? RewardSlot : next*4+column);
    }

    /// <summary>返回 true 表示这帧的输入属于商店，包括按钮刚刚关闭弹窗的那一帧。</summary>
    public bool Tick()
    {
        if (!Visible) return closed==Time.frameCount;
        if (selectedFrame==Time.frameCount) return true;
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.B)) { Close(); return true; }
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Select((slot+cards.Length-1)%cards.Length);
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Select((slot+1)%cards.Length);
        else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Row(-1);
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Row(1);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Exchange();

        float t=Time.unscaledTime-chosen;
        float bump=.10f*Mathf.Sin(t*15)*Mathf.Exp(-6*t);
        itemIcon.rectTransform.localScale=Vector3.one*(1+bump);
        itemIcon.rectTransform.anchoredPosition=new Vector2(0,133+3*Mathf.Sin(t*2.1f));
        return true;
    }

    private void Exchange()
    {
        if (!Visible || !confirm.interactable || Time.unscaledTime-lastPress<.32f) return;
        bool bought=book.Owns(WindGoods.Shelf[slot].Id);
        if (!book.Exchange(slot)) return;
        lastPress=Time.unscaledTime;
        if (AudioManager.Instance) AudioManager.Instance.Trade(!bought);
        Select(slot);
    }

    private void Select(int index)
    {
        selectedFrame=Time.frameCount;
        slot=index;
        chosen=Time.unscaledTime;
        for(int i=0;i<cards.Length;i++) cards[i].Refresh(book,i,i==slot);
        bool prize=slot==RewardSlot;
        cursor.gameObject.SetActive(!prize);
        if (!prize)
        {
            column=slot%4;
            cursor.anchoredPosition=cards[slot].face.rectTransform.anchoredPosition;
        }
        var item=WindGoods.Shelf[slot];
        total.text=book.Balance.ToString();
        itemIcon.sprite=FestivalIcons.Get(item.Art);
        title.text=item.Name;
        category.text=prize ? "集章奖励   ·   限定翼色" : item.IsWing ? "翼色   ·   仅改变外观" : "信物   ·   每次可携带一件";
        description.text=item.Detail;
        bool own=book.Owns(item.Id);
        bool equipped=book.Wearing(item.Id);
        bool canBuy=!prize && book.Balance>=item.Price;
        price.text=own ? "永久拥有" : prize ? "还差  "+(WindCommission.Book.Length-book.Stamps)+"  枚不同的委托印章" : canBuy ? "售价  "+item.Price+"  风印" : "还差  "+(item.Price-book.Balance)+"  枚风印";
        action.text=!own ? (prize ? "集章解锁" : canBuy ? "购买并装备" : "风印不足") :
            !equipped ? "装 备" : item.IsWing ? "已装备" : "卸下信物";
        confirm.interactable=own ? !item.IsWing || !equipped : canBuy;
        footer.text=prize ? "在委托簿查看进度    ·    每项委托首次完成可获一枚印章    ·    练习不计入收集" :
            "每 "+FestivalLedger.Rate+" 枚星币结算 1 枚风印     ·     已购商品可免费换用"+
            (touch ? "" : "     ·     方向键选择     回车确认     Esc 返回");
    }
}
