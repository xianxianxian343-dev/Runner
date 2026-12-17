using UnityEngine;

/// <summary>按地区顺序固定编号。扩充时给旧印章保留原有位次，避免改变收藏记录。</summary>
public enum Commission { None, Post, Chimes, Caravan, Updraft, Firefly, Blossom, Crystal, Descent, Gates }
public enum Commendation { None, Completed, Perfect }

/// <summary>同一份委托定义用于物件排布、判定、场景标志和旅行手册。</summary>
public readonly struct WindCommission
{
    public readonly Commission Kind;
    public readonly FestivalArt Icon;
    public readonly string Name, Hint, Rules;
    public readonly int Goal, Full, Perfect;

    private WindCommission(Commission kind,FestivalArt icon,string name,string hint,string rules,
                           int goal=3,int full=4,int perfect=4)
    {
        Kind=kind;
        Icon=icon;
        Name=name;
        Hint=hint;
        Rules=rules;
        Goal=goal;
        Full=full;
        Perfect=perfect;
    }

    public static readonly WindCommission[] Book =
    {
        new WindCommission(Commission.Post,FestivalArt.Letter,"风花速递","接住两封信，再送到红邮筒",
            "沿发光的信封换道，接住至少两封信。\n最后要经过红邮筒才算送达。\n送达三封信可获完美印章。"),
        new WindCommission(Commission.Chimes,FestivalArt.Peal,"钟楼回响","跳起敲高钟，翻滚敲低钟",
            "越过矮栏敲响高钟，翻滚通过低门。\n四座钟中敲响三座即可。\n沿侧道绕开也能安全通过。"),
        new WindCommission(Commission.Caravan,FestivalArt.Grape,"酒庄巡游","避让迎面篷车，收取三串葡萄",
            "车队分两批迎面驶来。\n在车旁的金色路标收取葡萄。\n收取三串即可，集齐四串获得完美。"),
        new WindCommission(Commission.Updraft,FestivalArt.Updraft,"蒲公英风场","自动展翼，左右穿过三个风环",
            "林口的风场会托起你，不消耗能量。\n左右换道，穿过至少三个风环。\n可提前收翼，落地后继续前行。"),
        new WindCommission(Commission.Firefly,FestivalArt.Firefly,"萤灯引路","沿光带追随萤灯，累计 36 米",
            "跟随发光的萤灯，在光带上奔跑。\n偏离光带会暂停累积，回来可继续。\n全长 60 米，跟上 51 米即为完美。",36,60,51),
        new WindCommission(Commission.Blossom,FestivalArt.Blossom,"白花迷径","避开紫蝶，摘取三朵白花",
            "每一排都藏着一朵白花。\n留意花瓣与蝶翼的形状，沿花径换道。\n四朵中采到三朵即可。"),
        new WindCommission(Commission.Crystal,FestivalArt.Crystal,"碎晶突围","破风撞碎水晶，每组补能至 12",
            "水晶分两组，每组前补足一次破风。\n按破风冲过第一颗，再换道撞第二颗。\n击碎三颗就能完成，错过不会受伤。"),
        new WindCommission(Commission.Descent,FestivalArt.Fall,"坠星封印","沿星币起跳，再速降踩中法阵",
            "跟随弧形星币跳起，在空中速降。\n脚落在法阵内才能点亮封印。\n单纯翻滚无效，点亮三座即可。"),
        new WindCommission(Commission.Gates,FestivalArt.Gate,"逐风回廊","沿箭头穿过移动的门，连续加速",
            "留意石门前的箭头，判断最终位置。\n从门内穿过，连续命中会叠加顺风。\n穿过三座门即可，漏过则失去加速。")
    };

    public static WindCommission Info(Commission kind) => kind==Commission.None ? default : Book[(int)kind-1];
}

/// <summary>
/// 每项委托占连续两段，各段两个目标。顺序只由开局时的存档快照和圈数决定。
/// 同时预铺多圈也不会推进收藏，只有角色进入区间才会记下一次到访。
/// </summary>
public readonly struct CommissionRoute
{
    public const int LapSections=13, Length=80, Tile=40;
    public const int RegionKinds=3;
    // 动作曲线依行进距离采样。用同一组米数安排上升币弧、提示和法阵变色。
    public const float JumpLead=7.3f, DiveLead=3.9f;
    public readonly Commission Kind;
    public readonly int Start, Side;
    public int Region => ((int)Kind-1)/RegionKinds;
    public WindCommission Info => WindCommission.Info(Kind);

    public CommissionRoute(Commission kind,int at,int side)
    {
        Kind=kind;
        Start=at;
        Side=side;
    }

    public float Depth(int i)
    {
        if (Kind==Commission.Crystal) return 11+(i/2)*40+(i%2)*12;
        return (Kind==Commission.Descent ? 12 : 10)+20*i;
    }

    // 跑道的道号用 -1、0、1 表示。返回真实车道，不通过吸币效果或预判的输入代替脚下位置。
    public int Lane(int i)
    {
        switch (Kind)
        {
            case Commission.Post: return i==1 ? Side : i==3 ? -Side : 0;
            case Commission.Chimes: return i<2 ? 0 : Side;
            case Commission.Caravan:
            case Commission.Blossom: return i==0 ? -Side : i==2 ? Side : 0;
            case Commission.Descent: return i<2 ? 0 : Side;
            case Commission.Gates: return i==0 ? Side : i==2 ? -Side : 0;
            case Commission.Crystal:
            case Commission.Updraft: return i==1 ? Side : i==3 ? -Side : 0;
            default: return 0;
        }
    }
    /// <summary>单位为车道间距。逐段星币与渲染光带都按同一条曲线取样。</summary>
    public float LineAt(float z)
    {
        if (Kind==Commission.Firefly)
            return Side*Mathf.Sin(Mathf.Clamp(z-10,0,60)*Mathf.PI/20);
        float u=Mathf.Clamp((z-Depth(0))/20,0,3);
        int a=Mathf.Min(2,Mathf.FloorToInt(u));
        return Mathf.SmoothStep(Lane(a),Lane(a+1),Mathf.InverseLerp(.32f,.68f,u-a));
    }

    public int CartLane(int i) => i==1 ? Side : i==3 ? -Side : 0;
    public bool Upper(int i) => (i&1)==0;
}

public sealed class CommissionSchedule
{
    private readonly int[] visits = new int[3];
    private readonly Commission exercise;
    private readonly TimeTrialCourse race;
    public CommissionSchedule(FestivalLedger book,Commission practice=Commission.None,TimeTrialCourse course=null)
    {
        exercise=practice;
        race=course;
        for (int d=0;d<visits.Length;d++) visits[d]=book.Turn(d);
    }

    public CommissionRoute OnSection(int section,out int half)
    {
        half=0;
        if (section<0) return default;
        if (exercise!=Commission.None)
        {
            if (section!=1 && section!=2) return default;
            half=section-1;
            return new CommissionRoute(exercise,CommissionRoute.Tile,1);
        }
        int n=section%CommissionRoute.LapSections;
        // 0、1 段留给起步。城内第 3、4 段；森林和废墟各自的中段留给委托。
        int region=n/4;
        if (region>=visits.Length || (n&3)<2 || n>=12) return default;
        if (race!=null)
        {
            // 竞速是单圈。关卡不从收藏读取轮换，重复参赛可以比较同一套动作。
            if (section>=CommissionRoute.LapSections) return default;
            half=n&1;
            return new CommissionRoute(race.Stops[region],(section-half)*CommissionRoute.Tile,1);
        }
        int turn=visits[region]+section/CommissionRoute.LapSections;
        int index=region*CommissionRoute.RegionKinds+turn%CommissionRoute.RegionKinds;
        if (index>=WindCommission.Book.Length) return default;
        half=n&1;
        return new CommissionRoute(WindCommission.Book[index].Kind,(section-half)*CommissionRoute.Tile,
                                   turn%2==0 ? 1 : -1);
    }

    public CommissionRoute Nearby(float z)
    {
        // 最早在前方 54 米准备图标，驶过后留出 22 米显示印章。相邻两项至少间隔 160 米。
        int tile=Mathf.FloorToInt((z+54)/CommissionRoute.Tile);
        while(tile>=0)
        {
            var route=OnSection(tile,out _);
            if (route.Kind!=Commission.None && z<=route.Start+CommissionRoute.Length+22) return route;
            if (z-tile*CommissionRoute.Tile>=102) break;
            --tile;
        }
        return default;
    }
}
