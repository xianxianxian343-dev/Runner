using UnityEngine;
using UnityEngine.UI;
using Shape = WindMark.Shape;
using static WindUI;

/// <summary>右下角的羽翼罗盘。拾取时蓄能，起飞后同一圈刻度改为剩余时间。</summary>
public sealed class FlightGauge
{
    private readonly RunnerGlide glider;
    private readonly Text name, value;
    private readonly Image feather, radiance;
    private readonly WindMark dial;
    private readonly RectTransform dialRoot;
    private int lastCharge = -1;
    private bool flying, ready;
    private int second;
    private readonly bool touch;

    public FlightGauge(WindUI ui,RectTransform root,RunnerGlide ability)
    {
        glider = ability;
        touch = Input.touchSupported && Application.isMobilePlatform;
        var corner = Box(root,"Glide",-198,106,333,149,1,0);
        var frame = Mark(corner,Shape.Panel,0,0,314,141,Color.clear,0);
        frame.name = "Launch";
        Click(frame,glider.Request);
        Print(frame.transform,WindPrint.FlightTag,-48,1,241,94);
        dialRoot = Box(frame.transform,"Dawn compass",90,0,150,150);
        radiance = Print(dialRoot,WindPrint.Sunbeam,0,0,198,198);
        Print(dialRoot,WindPrint.Halo,0,0,145,145);
        dial = Mark(dialRoot,Shape.Trail,0,0,110,110,Jade,-1,7);
        feather = Print(dialRoot,WindPrint.Glide,0,0,72,72,Cream);
        name = ui.Label(frame.transform,"晨风翼",-46,18,174,43,29,Cream,true);
        name.alignByGeometry = true;
        value = ui.Label(frame.transform,"",-46,-16,179,42,23,Jade,true);
        value.alignByGeometry = true;
    }

    public void Tick()
    {
        float ratio = glider.Flying ? glider.Remaining/glider.seconds : glider.Charge/(float)glider.cost;
        if (!Mathf.Approximately(dial.fill,ratio))
        {
            dial.fill = Mathf.Clamp01(ratio);
            dial.SetVerticesDirty();
        }
        if (glider.Flying!=flying || lastCharge!=glider.Charge || glider.Ready!=ready)
        {
            flying = glider.Flying;
            lastCharge = glider.Charge;
            second = -1;
            ready = glider.Ready;
            radiance.gameObject.SetActive(ready);
            feather.color = ready ? Gold : flying ? Jade : Cream;
            dial.color = ready ? Gold : Jade;
            name.text = flying ? "滑翔中" : ready ? (touch ? "点击展翼" : "F  展翼") : "晨风翼";
            value.text = ready ? "准备就绪" : lastCharge + " / " + glider.cost;
        }
        if (flying && second != Mathf.CeilToInt(glider.Remaining))
        {
            second = Mathf.CeilToInt(glider.Remaining);
            value.text = second + (touch ? " 秒  ·  速降" : " 秒  ·  S 速降");
        }
        float pulse = ready ? 1.025f + .025f*Mathf.Sin(Time.time*5) : 1;
        dialRoot.localScale = Vector3.one*pulse;
    }
}

