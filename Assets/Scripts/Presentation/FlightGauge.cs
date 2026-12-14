using UnityEngine;
using UnityEngine.UI;
using Shape = WindMark.Shape;
using static WindUI;

/// <summary>飞行准备度与剩余时间共用一个按键，既可点击也可按 F。</summary>
public sealed class FlightGauge
{
    private readonly RunnerGlide glider;
    private readonly Text name, value;
    private readonly WindMark dial, frame, feather;
    private int lastCharge = -1;
    private bool flying;
    private int second;

    public FlightGauge(WindUI ui,RectTransform root,RunnerGlide ability)
    {
        glider = ability;
        var corner = Box(root,"Glide",-194,95,300,98,1,0);
        frame = Panel(corner,"Launch",0,0,288,95,Glass);
        Click(frame,glider.Request);
        var icon = Mark(frame.transform,Shape.Panel,-92,0,74,74,Ink);
        Mark(icon.transform,Shape.Border,0,0,74,74,Alpha(Cream,.2f),-1,5);
        dial = Mark(icon.transform,Shape.Trail,0,0,74,74,Jade,-1,5);
        feather = Mark(icon.transform,Shape.Wing,0,0,45,45,Cream);
        name = ui.Label(frame.transform,"晨风翼",36,18,188,41,30,Cream);
        value = ui.Label(frame.transform,"",36,-19,175,36,24,Jade);
    }

    public void Tick()
    {
        float ratio = glider.Flying ? glider.Remaining/glider.seconds : glider.Charge/(float)glider.cost;
        if (!Mathf.Approximately(dial.fill,ratio))
        {
            dial.fill = Mathf.Clamp01(ratio);
            dial.SetVerticesDirty();
        }
        if (glider.Flying!=flying || lastCharge!=glider.Charge)
        {
            flying = glider.Flying;
            lastCharge = glider.Charge;
            second = -1;
            bool ready = glider.Ready;
            frame.color = ready ? new Color32(16,103,102,245) : Glass;
            feather.color = ready ? Gold : Cream;
            name.text = flying ? "滑翔中" : ready ? "F  展翼" : "晨风翼";
            value.text = ready ? "准备就绪" : lastCharge + " / " + glider.cost;
        }
        if (flying && second != Mathf.CeilToInt(glider.Remaining))
        {
            second = Mathf.CeilToInt(glider.Remaining);
            value.text = second + "s  ·  速降";
        }
        float pulse = glider.Ready ? 1.025f + .025f*Mathf.Sin(Time.time*5) : 1;
        frame.rectTransform.localScale = Vector3.one*pulse;
    }
}
