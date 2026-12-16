using UnityEngine;

/// <summary>
/// 先写一整段的节奏，再把音符译成物件。每一拍同时记录可步行的绕行道、星币指向的
/// 挑战道和侧面的障碍。两个相邻安全点之间最多横移一次，追踪星币也不用直接横跨两道。
/// </summary>
public sealed class RoadScore
{
    public enum Step { Turn, Fork, Leap, Roll, Bank, Ramp, Rest }

    public readonly struct Beat
    {
        public readonly Step action;
        public readonly int lane, bypass, wall;
        public readonly float z;

        public Beat(Step move, int guide, int safe, int extra, float depth)
        {
            action=move;
            lane=guide;
            bypass=safe;
            wall=extra;
            z=depth;
        }
    }

    public const int Empty=9;
    public readonly Beat[] beats = new Beat[3];
    public int Coach { get; private set; } = Empty;
    public int Entry { get; private set; }
    public int Exit => guide;
    public int Phrase { get; private set; } = -1;
    public int Side { get; private set; }
    private int bypass, guide;
    private readonly System.Random random;

    // 城镇街巷多转折，林间靠跳台和高低起伏，遗迹用柱列收紧路线。跳台后留白供调整落点。
    private static readonly Step[,] Phrases =
    {
        {Step.Turn, Step.Leap, Step.Roll},
        {Step.Roll, Step.Turn, Step.Fork},
        {Step.Bank, Step.Roll, Step.Turn},
        {Step.Leap, Step.Ramp, Step.Rest},
        {Step.Ramp, Step.Rest, Step.Leap},
        {Step.Leap, Step.Turn, Step.Bank},
        {Step.Turn, Step.Ramp, Step.Rest},
        {Step.Roll, Step.Bank, Step.Leap},
        {Step.Fork, Step.Turn, Step.Fork},
        {Step.Leap, Step.Roll, Step.Fork},
        {Step.Bank, Step.Turn, Step.Roll},
        {Step.Ramp, Step.Rest, Step.Fork}
    };

    public RoadScore(int seed) { random = new System.Random(seed); }

    // 事件结束与普通路面衔接时回到这条明示的开放车道。
    public void Rejoin(int lane)
    {
        guide=bypass=Mathf.Clamp(lane,-1,1);
        Coach=Empty;
        Phrase=-1;
    }

    private int Neighbour(int from,int avoid)
    {
        if (from!=0) return 0;
        return avoid!=Empty ? -avoid : Side;
    }

    private int OpenBeside(int target, int previous)
    {
        // 中道为技巧线时留出与上一条安全道相邻的侧道。若篷车占用它，本段的
        // 首拍先让两条路线汇回中道，确保玩家不必横穿车流。
        if (target!=0) return 0;
        if (Coach!=Empty) return -Coach;
        return previous!=0 ? previous : Side;
    }

    public void Write(TrackManager.District area,int section,float coachChance,bool canRoll,bool canRamp)
    {
        Entry=guide;
        Side=random.Next(2)==0 ? -1 : 1;
        // 篷车只有独占的一条外侧车道，物件、接驳星币和绕行道都不会横切它。
        Coach=Empty;
        if (section>1 && random.NextDouble()<coachChance)
        {
            int outside=Entry!=0 ? -Entry : bypass!=0 ? -bypass : Side;
            if (outside!=Entry && outside!=bypass) Coach=outside;
        }
        int first=(int)area*4;
        int motif=first+random.Next(4);
        if (motif==Phrase) motif=first+(motif-first+1+random.Next(3))%4;
        Phrase=motif;
        int offset=random.Next(-1,2);
        for (int i=0;i<3;++i)
        {
            var step=Phrases[Phrase,i];
            if (step==Step.Roll && !canRoll) step=Step.Leap;
            if (step==Step.Ramp && !canRamp) step=Step.Leap;
            if (step==Step.Bank && Coach!=Empty) step=Step.Leap;
            if (step==Step.Rest && (i==0 || beats[i-1].action!=Step.Ramp)) step=Step.Turn;
            float z=9+11*i+(i==1 ? -offset : offset);
            if (step==Step.Ramp) z=Mathf.Min(z,20f);
            int target=guide, safe=bypass, wall=Empty;

            if (step==Step.Rest)
            {
                // 跳台后的整拍保持畅通，靠星币指明落地后的转向。
                target=safe=0;
            }
            else if (step==Step.Turn || step==Step.Fork)
            {
                target=Neighbour(guide,Coach);
                if (Mathf.Abs(target-bypass)>1) target=0;
                safe=target;
                wall=target==0 ? (guide==0 ? -Side : guide) : 0;
                if (wall==Coach) wall=-Coach;
                if (step==Step.Fork && Coach!=Empty) step=Step.Turn;
            }
            else
            {
                // 技巧道和绕行道并排布局。跨段先处理前一次跳跃的落脚空间。
                if (random.Next(4)==0) target=Neighbour(guide,Coach);
                safe=OpenBeside(target,bypass);
                if (Mathf.Abs(safe-bypass)>1)
                {
                    target=-Coach;
                    safe=0;
                }
                if (step==Step.Bank)
                {
                    // 宽栏总是覆盖中道和一侧。绕行道在另一侧。
                    int open=bypass!=0 ? bypass : target!=0 ? -target : Side;
                    if (target==open) target=0;
                    safe=open;
                }
                else if (Coach==Empty && section>1 && random.Next(4)!=0)
                    wall= -target-safe;
            }
            beats[i]=new Beat(step,target,safe,wall,z);
            guide=target;
            bypass=safe;
            Side= -Side;
        }
    }
}
