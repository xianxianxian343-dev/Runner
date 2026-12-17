using UnityEngine;

public enum CircuitGift { None, Energy, Shelter, Harvest }

/// <summary>
/// 每一圈从废墟回到城镇前，按穿过祈愿台时的车道选择一份祝福。祝福不进存档，
/// 也不受预铺、回收、星币吸取和滑翔高度影响。练习和非完整行程不创建这个对象。
/// </summary>
public sealed class CircuitGifts
{
    public const int ExtraSeals=8;
    public const int Lap=CommissionRoute.Tile*CommissionRoute.LapSections;
    public const int Gate=Lap-10;
    public static bool IsClearing(int section) => section%CommissionRoute.LapSections==CommissionRoute.LapSections-1;
    public CircuitGift Active { get; private set; }
    public int Selected { get; private set; }
    public int ChoiceCount { get; private set; }
    public float Depth { get; private set; }=Gate;
    public float Ahead { get; private set; }=Gate;
    public float PickedAt { get; private set; }=-100;
    public float Age => Time.time-PickedAt;
    public int Charge => Active==CircuitGift.Energy ? 2 : 1;
    public int Bonus => Active==CircuitGift.Harvest ? ExtraSeals : 0;

    private int chosenLap=-1;
    private int guardedRegion=-1;
    private Vector3 previous;
    private bool sampled;

    public void Step(Vector3 p,float width,WindBlessings blessings)
    {
        int lap=Mathf.Max(0,Mathf.FloorToInt(p.z/Lap));
        float local=p.z-lap*Lap;
        Depth=lap*Lap+Gate;
        Ahead=Depth-p.z;
        if (chosenLap<lap)
        {
            // 换道途中会横跨分界。用前后两个物理位置内插到台面中心，避免帧率左右判定。
            bool crossed=sampled && previous.z<Depth && p.z>=Depth;
            float x=crossed ? Mathf.Lerp(previous.x,p.x,Mathf.InverseLerp(previous.z,p.z,Depth)) : p.x;
            Selected=x<-.5f*width ? -1 : x>.5f*width ? 1 : 0;
            if (crossed)
            {
                chosenLap=lap;
                guardedRegion=-1;
                Active=Selected<0 ? CircuitGift.Energy : Selected>0 ? CircuitGift.Harvest : CircuitGift.Shelter;
                PickedAt=Time.time;
                ChoiceCount++;
                if (AudioManager.Instance) AudioManager.Instance.Stamp();
            }
        }
        previous=p;
        sampled=true;

        // 守护在下一圈的城、林、废墟各补一面盾。已有盾不会叠层，立即撞碎也不会原地再领。
        if (Active!=CircuitGift.Shelter || chosenLap!=lap-1) return;
        int region=local<5*CommissionRoute.Tile ? 0 : local<9*CommissionRoute.Tile ? 1 : 2;
        if (region<=guardedRegion) return;
        guardedRegion=region;
        if (blessings && !blessings.Shielded) blessings.GrantWard();
    }
}
