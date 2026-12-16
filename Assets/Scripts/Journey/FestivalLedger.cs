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
