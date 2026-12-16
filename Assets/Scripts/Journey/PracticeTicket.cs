using UnityEngine;

/// <summary>
/// 练习用的一次性场景参数。进游戏或回主页时消费一次，不写入 PlayerPrefs。
/// 重新启动、正常出发以及关闭域重载的编辑器再次播放，都不会继承上次练习。
/// </summary>
public static class PracticeTicket
{
    private static Commission queued, page;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => queued=page=Commission.None;

    public static void Launch(Commission kind) => queued=kind;
    public static void Bookmark(Commission kind) => page=kind;
    public static Commission Enter()
    {
        Commission kind=queued;
        queued=Commission.None;
        return kind;
    }
    public static Commission ReturnPage()
    {
        Commission kind=page;
        page=Commission.None;
        return kind;
    }
}
