/// <summary>
/// 竞速使用独立的固定种子和委托组合。场景只提供同一套 13 段跑道，
/// 同一赛程的道路、星币、祝福和障碍不会因衣装、上局进度或特效随机数而改变。
/// </summary>
public sealed class TimeTrialCourse
{
    public readonly string Name;
    public readonly Commission[] Stops;
    public readonly FestivalArt Icon;
    public readonly int Seed, SilverMs, GoldMs;
    public const int Length=CircuitGifts.Lap;

    private TimeTrialCourse(string name,FestivalArt icon,int seed,int silver,int gold,params Commission[] stops)
    {
        Name=name;
        Icon=icon;
        Seed=seed;
        SilverMs=silver;
        GoldMs=gold;
        Stops=stops;
    }

    public static readonly TimeTrialCourse[] All =
    {
        new TimeTrialCourse("风铃回廊",FestivalArt.Peal,25117,45000,41000,
            Commission.Chimes,Commission.Updraft,Commission.Gates),
        new TimeTrialCourse("花海飞信",FestivalArt.Letter,41339,45500,41000,
            Commission.Post,Commission.Blossom,Commission.Descent),
        new TimeTrialCourse("葡萄星火",FestivalArt.Grape,67771,44500,40500,
            Commission.Caravan,Commission.Firefly,Commission.Crystal)
    };

    public int Medal(int ms) => ms<=0 ? 0 : ms<=GoldMs ? 3 : ms<=SilverMs ? 2 : 1;
}
