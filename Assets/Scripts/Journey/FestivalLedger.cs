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

    public bool Owns(WindItem item) => item == WindItem.Breeze || (owned & (1 << (int)item))!=0;
    public bool Wearing(WindItem item) => WindGoods.IsFinish(item) ? wing==item : relic==item;

    /// <summary>购买与装备在同一次存档内完成。已拥有的装备只切换状态，扣款不受渲染状态影响。</summary>
    public bool Exchange(int slot)
    {
        if (slot<0 || slot>=WindGoods.Shelf.Length) return false;
        WindGoods item = WindGoods.Shelf[slot];
        if (!Owns(item.Id))
        {
            if (balance<item.Price) return false;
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
        if (!WindGoods.IsFinish(book.wing) || book.wing>WindItem.Frost || !book.Owns(book.wing))
            book.wing=WindItem.Breeze;
        if (book.relic<WindItem.Pin || book.relic>WindItem.Compass || !book.Owns(book.relic))
            book.relic=WindItem.Breeze;
        return book;
    }

    public void Deposit(int seals)
    {
        balance += Mathf.Clamp(seals,0,int.MaxValue-balance);
        Save();
    }

    private void Save()
    {
        PlayerPrefs.SetString(Key,JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }
}
