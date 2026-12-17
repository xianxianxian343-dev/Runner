using UnityEngine;
using UnityEngine.UI;
using Shape = WindMark.Shape;
using static WindUI;

/// <summary>
/// 竞速表盘沿用里程的边框。把秒和百分秒分成两块定宽文字，避免每帧生成新字符串或挤动里程。
/// 初次挑战给出金章目标，产生个人路线之后才显示实时距离差。
/// </summary>
public sealed class TrialClock
{
    private readonly Text whole, fraction, boost, gap;
    private readonly RectTransform secondHand;
    private bool reported;
    private int lastSecond=-1, lastFraction=-1, lastHits=-1, lastGap=int.MinValue;
    private static readonly string[] Digits=BuildDigits();

    private static string[] BuildDigits()
    {
        var values=new string[121];
        for(int i=0;i<values.Length;i++) values[i]=i.ToString("00");
        return values;
    }

    // 盘外的按键与菱形整点用同一组向量元件构成，结算页也可使用深色小表盘。
    public static RectTransform Watch(Transform parent,float x,float y,float size,Color ink)
    {
        var face=Box(parent,"秒表",x,y-1,52,52);
        face.localScale=Vector3.one*(size/52);
        Mark(face,Shape.Border,0,-2,42,42,ink,-1,3);
        Mark(face,Shape.Panel,0,22,13,4,ink,1);
        Mark(face,Shape.Panel,0,20,4,6,ink);
        Mark(face,Shape.Panel,16,14,8,4,ink).rectTransform.localRotation=Quaternion.Euler(0,0,-45);
        for (int i=0;i<4;i++)
        {
            float a=i*Mathf.PI*.5f;
            Mark(face,Shape.Diamond,16*Mathf.Cos(a),16*Mathf.Sin(a)-2,3.4f,3.4f,ink);
        }
        Mark(face,Shape.Panel,-4,1,11,2.5f,ink).rectTransform.localRotation=Quaternion.Euler(0,0,-37);
        var hand=Box(face,"秒针",0,-2,32,32);
        Mark(hand,Shape.Panel,0,6,2.8f,15,ink);
        Mark(hand,Shape.Diamond,0,0,7,7,ink);
        hand.localRotation=Quaternion.Euler(0,0,-34);
        return hand;
    }

    public TrialClock(WindUI ui,Transform parent,TimeTrialRun run)
    {
        Print(parent,WindPrint.Jewel,69,-74,70,70);
        secondHand=Watch(parent,69,-74,56,Gold);
        whole=ui.Label(parent,"",142,-72,61,62,39,Gold,true);
        fraction=ui.Label(parent,"",206,-77,53,58,32,Gold,true);
        whole.alignByGeometry=fraction.alignByGeometry=true;
        whole.fontStyle=fraction.fontStyle=FontStyle.Bold;
        Mark(parent,Shape.Diamond,174,-87,7,7,Gold);
        var strip=Print(parent,WindPrint.Silk,225,-169,408,66).transform;
        boost=ui.Label(strip,"",-91,1,140,50,24,Jade,true);
        Print(strip,WindPrint.Fleur,-12,0,10,16,Rim);
        gap=Fit(ui.Label(strip,"",79,1,166,52,24,Gold,true),19);
        if(!run.HasGhost) gap.text="金章 "+TimeTrialRecord.Format(run.Course.GoldMs);
    }

    public void Tick(TimeTrialRun run)
    {
        int ms=run.ElapsedMs;
        int s=Mathf.Min(120,ms/1000), f=(ms/10)%100;
        if (lastSecond!=s) whole.text=Digits[lastSecond=s];
        if (lastFraction!=f)
        {
            fraction.text=Digits[lastFraction=f];
            secondHand.localRotation=Quaternion.Euler(0,0,-6*run.Seconds);
        }
        if (lastHits!=run.Hits)
        {
            lastHits=run.Hits;
            boost.text="提速 +"+(lastHits*TimeTrialRun.BoostPercent)+"%";
        }
        if (!run.HasGhost || reported) return;
        // 风燕到终点后不再前进。过线时用钟差取代米差，避免后到也显示并肩。
        if (run.Finished)
        {
            reported=true;
            int difference=run.PreviousMs-run.ElapsedMs;
            gap.color=difference>0 ? Jade : difference<0 ? new Color32(255,188,153,255) : Cream;
            gap.text=difference==0 ? "追平纪录" : (difference>0 ? "领先 " : "落后 ")+
                TimeTrialRecord.Format(Mathf.Abs(difference));
            return;
        }
        int delta=Mathf.RoundToInt(10*(run.Distance-run.Pace(run.Seconds,out _).z));
        if (delta==lastGap) return;
        lastGap=delta;
        gap.color=delta<0 ? new Color32(255,188,153,255) : delta>0 ? Jade : Cream;
        gap.text=delta==0 ? "与风燕并肩" : (delta>0 ? "领先 " : "落后 ")+
            (Mathf.Abs(delta)*.1f).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+" m";
    }
}
