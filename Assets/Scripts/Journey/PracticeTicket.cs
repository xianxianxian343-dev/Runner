using UnityEngine;

/// <summary>
/// 练习和竞速共用的一次性场景参数。进游戏或回主页时消费一次，不写入 PlayerPrefs。
/// 重新启动、正常出发以及关闭域重载的编辑器再次播放，都不会继承上次练习。
/// </summary>
public static class PracticeTicket
{
    private static Commission queued, page;
    private static int course=-1, racePage=-1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        queued=page=Commission.None;
        course=racePage=-1;
    }

    public static void Launch(Commission kind,int trial=-1)
    {
        course=(uint)trial<TimeTrialCourse.All.Length ? trial : -1;
        queued=course>=0 ? Commission.None : kind;
    }
    public static int EnterTrial()
    {
        int chosen=course;
        course=-1;
        return chosen;
    }
    public static void BookmarkTrial(int index) => racePage=index;
    public static int ReturnTrial()
    {
        int index=racePage;
        racePage=-1;
        return index;
    }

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
