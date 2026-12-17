using System;
using UnityEngine;

/// <summary>
/// 纪行存档与旧的最高分、衣装和音量分开保存。标题与一局游戏各读一次，
/// 同一页面共享同一份账本，防止商店和结算互相覆盖。只使用游戏内所得的风印。
/// </summary>
[Serializable]
public sealed class FestivalLedger
{
    public const string Key = "Windrise.Festival.v1";
    public const int Rate = 5;
    [SerializeField] private int balance;
    public int Balance => balance;
    [SerializeField] private int owned;
    [SerializeField] private WindItem wing, relic;
    public WindItem Wing => wing;
    public WindItem? Relic => relic==WindItem.Breeze ? (WindItem?)null : relic;

    public int Stamps
    {
        get
        {
            int count=0;
            foreach (var job in WindCommission.Book)
                if (Stamp(job.Kind)!=Commendation.None) count++;
            return count;
        }
    }

    // 收集奖励直接由九个不同的印章决定，旧进度读入后也能立即获得。无需额外领取或扣费。
    public bool Owns(WindItem item) => item==WindItem.Laureate ? Stamps==WindCommission.Book.Length :
        item==WindItem.Breeze || (owned & (1 << (int)item))!=0;
    public bool Wearing(WindItem item) => WindGoods.IsFinish(item) ? wing==item : relic==item;

    /// <summary>购买与装备在同一次存档内完成。已拥有的装备只切换状态，扣款不受渲染状态影响。</summary>
    public bool Exchange(int slot)
    {
        if (slot<0 || slot>=WindGoods.Shelf.Length) return false;
        WindGoods item = WindGoods.Shelf[slot];
        if (!Owns(item.Id))
        {
            if (item.Id==WindItem.Laureate || balance<item.Price) return false;
            balance-=item.Price;
            owned|=1 << (int)item.Id;
        }
        if (item.IsWing) wing = item.Id;
        else relic = relic==item.Id ? WindItem.Breeze : item.Id;
        Save();
        return true;
    }

    public static FestivalLedger Load()
    {
        string data = PlayerPrefs.GetString(Key,string.Empty);
        var book = new FestivalLedger();
        if (!string.IsNullOrEmpty(data))
        {
            try { JsonUtility.FromJsonOverwrite(data,book); }
            catch (ArgumentException)
            {
                Debug.LogWarning("风花纪行记录无法读取，已保留原始备份。");
                PlayerPrefs.SetString(Key+".backup",data);
                return new FestivalLedger();
            }
        }
        book.balance = Mathf.Max(0,book.balance);
        if (!WindGoods.IsFinish(book.wing) || !book.Owns(book.wing))
            book.wing=WindItem.Breeze;
        if (book.relic<WindItem.Pin || book.relic>WindItem.Compass || !book.Owns(book.relic))
            book.relic=WindItem.Breeze;
        return book;
    }

    // 每区三位记录轮次（六次一轮，后三次镜像车道），每项委托两位记录最高评价。
    [SerializeField] private int turns, stamps;
    public int Turn(int region) => ((turns>>(3*region))&7)%6;
    public void Visit(int region)
    {
        int shift=3*region;
        turns=(turns&~(7<<shift)) | (((Turn(region)+1)%6)<<shift);
    }

    public Commendation Stamp(Commission kind)
    {
        if (kind==Commission.None) return Commendation.None;
        int value=(stamps>>(2*((int)kind-1)))&3;
        return (Commendation)Mathf.Min(2,value);
    }

    public void Mark(Commission kind, Commendation result)
    {
        if (kind==Commission.None || Stamp(kind)>=result) return;
        int shift=2*((int)kind-1);
        stamps=(stamps&~(3<<shift)) | ((int)result<<shift);
    }

    public void Deposit(int seals)
    {
        balance += Mathf.Clamp(seals,0,int.MaxValue-balance);
        Save();
    }

    // 每赛程只留一份个人最佳轨迹。老存档第一次打开竞速页时才补齐空槽位。
    [SerializeField] private TimeTrialRecord[] trials;
    public TimeTrialRecord TrialRecord(int index)
    {
        if ((uint)index>=TimeTrialCourse.All.Length) throw new ArgumentOutOfRangeException(nameof(index));
        if (trials==null || trials.Length!=TimeTrialCourse.All.Length) Array.Resize(ref trials,TimeTrialCourse.All.Length);
        return trials[index] ?? (trials[index]=new TimeTrialRecord());
    }

    private void Save()
    {
        PlayerPrefs.SetString(Key,JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }
}
