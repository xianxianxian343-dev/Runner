using UnityEngine;

/// <summary>存档只记录固定编号，调整柜台的陈列顺序不会把已购信物变成别的装备。</summary>
public enum WindItem { Breeze = 0, Pin = 1, Chime = 2, Plume = 3, Compass = 4, Dusk = 5, Lilac = 6, Frost = 7, Laureate = 8 }

public readonly struct WindGoods
{
    public readonly WindItem Id;
    public readonly FestivalArt Art;
    public readonly string Name, Detail;
    public readonly int Price;
    public bool IsWing => IsFinish(Id);
    public static bool IsFinish(WindItem id) => id==WindItem.Breeze || id>=WindItem.Dusk && id<=WindItem.Laureate;

    private WindGoods(WindItem id,FestivalArt art,string name,int price,string detail)
    {
        Id=id;
        Art=art;
        Name=name;
        Price=price;
        Detail=detail;
    }

    // 先陈列能改变跑法的信物。下排的染色随时可以免费换回晨风原色。
    public static readonly WindGoods[] Shelf =
    {
        new WindGoods(WindItem.Pin,FestivalArt.Pin,"守望勋章",18,"每局出发时获得一面晶风护盾。\n可抵挡一次碰撞。"),
        new WindGoods(WindItem.Chime,FestivalArt.Chime,"拾风铃",28,"引风之羽的持续时间延长 2 秒，\n吸取半径增加 1.4 米。"),
        new WindGoods(WindItem.Plume,FestivalArt.Plume,"启程双羽",36,"每局额外获得 12 点初始能量。\n起步就能破风，也可攒满后展翼。"),
        new WindGoods(WindItem.Compass,FestivalArt.Compass,"逐风罗盘",48,"每次破风延长 0.7 秒。\n看准时机，沿途连续撞开路障。"),
        new WindGoods(WindItem.Breeze,FestivalArt.Breeze,"晨风初绿",0,"湖面上的第一缕风吹过羽梢。\n恢复晨风翼原有的青绿与碧蓝。"),
        new WindGoods(WindItem.Dusk,FestivalArt.Dusk,"落日余晖",34,"钟声渐远，屋顶泛起橙红微光。\n羽翼染上烛火与琥珀的颜色。"),
        new WindGoods(WindItem.Lilac,FestivalArt.Lilac,"暮色鸢尾",52,"林中的花瓣沾着夜露。\n紫罗兰与薄荷绿在羽尖交织。"),
        new WindGoods(WindItem.Frost,FestivalArt.Frost,"雪山晴空",72,"从远山白雪间俯冲而下。\n霜白的羽尖划过澄澈的蓝天。"),
        new WindGoods(WindItem.Laureate,FestivalArt.Laureate,"九章花冠",0,"九瓣风花缀上蔷薇色翼片。\n在正式跑酷中集齐九枚委托印章。")
    };

    public static string EquippedName(WindItem id)
    {
        foreach (var item in Shelf) if (item.Id==id) return item.Name;
        return string.Empty;
    }

    /// <summary>在所有 Awake 完成之后应用一次，只改本局实例，不写入预制体。</summary>
    public static void Prepare(FestivalLedger book,WindBlessings blessings,RunnerGlide glider)
    {
        if (glider) glider.Dye(book.Wing);
        switch (book.Relic)
        {
            case WindItem.Pin:
                if (blessings) blessings.GrantWard();
                break;
            case WindItem.Chime:
                if (blessings)
                {
                    blessings.windSeconds += 2;
                    blessings.windRadius += 1.4f;
                }
                break;
            case WindItem.Plume:
                if (glider) glider.ChargeAtLeast(RunnerGlide.RushCost);
                break;
            case WindItem.Compass:
                if (glider) glider.RushDuration += .7f;
                break;
        }
    }
}
