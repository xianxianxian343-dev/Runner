using UnityEngine;
using UnityEngine.UI;
using Shape = WindMark.Shape;
using static WindUI;

/// <summary>右下角的羽翼罗盘。拾取时蓄能，起飞后同一圈刻度改为剩余时间。</summary>
public sealed class FlightGauge
{
    private readonly RunnerGlide glider;
    private readonly Text name, value, dashLabel;
    private readonly Image dashLight;
    private readonly WindMark dashDial;
    private int dashDisplay=int.MinValue;
    private readonly Image feather, radiance;
    private readonly WindMark dial;
    private readonly RectTransform dialRoot,dash;
    private int lastCharge = -1;
    private bool flying, riding, ready;
    private int second;
    private readonly bool touch;

    public FlightGauge(WindUI ui,RectTransform root,RunnerGlide ability)
    {
        glider = ability;
        touch = Input.touchSupported && Application.isMobilePlatform;
        var corner = Box(root,"Glide",-198,106,333,149,1,0);
        var frame = Mark(corner,Shape.Panel,0,0,314,141,Color.clear,0);
        frame.name = "Launch";
        var controls=ability.GetComponent<PlayerControlScript>();
        Click(frame,controls.TapGlide);
        Print(frame.transform,WindPrint.FlightTag,-48,1,241,94);
        dialRoot = Box(frame.transform,"Dawn compass",90,0,150,150);
        radiance = Print(dialRoot,WindPrint.Sunbeam,0,0,198,198);
        Print(dialRoot,WindPrint.Halo,0,0,145,145);
        dial = Mark(dialRoot,Shape.Trail,0,0,110,110,Jade,-1,7);
        feather = Print(dialRoot,WindPrint.Glide,0,0,72,72,Cream);
        name = ui.Label(frame.transform,"晨风翼",-54,18,174,43,29,Cream,true);
        name.alignByGeometry = true;
        value = ui.Label(frame.transform,"",-55,-16,173,42,22,Jade,true);
        value.alignByGeometry = true;

        // 冲刺按钮位于羽翼上方，两个热区留有间隔，窄屏也不占用角色脚下区域。
        dash=Box(root,"Rush",-198,248,330,118,1,0);
        var hit=Mark(dash,Shape.Panel,0,0,330,110,Color.clear,0);
        hit.name="Dash";
        Click(hit,controls.TapRush);
        Print(hit.transform,WindPrint.FlightTag,-42,0,243,83);
        dashLight=Print(hit.transform,WindPrint.Sunbeam,90,0,149,149);
        Print(hit.transform,WindPrint.Jewel,90,0,114,114);
        dashDial=Mark(hit.transform,Shape.Trail,90,0,91,91,Jade,-1,5);
        Print(hit.transform,WindPrint.Back,80,0,43,46,Jade);
        Print(hit.transform,WindPrint.Back,99,0,43,46,Cream);
        dashLabel=ui.Label(hit.transform,"",-40,1,155,53,25,Cream,true);
        dashLabel.alignByGeometry=true;
    }

    public void Tick()
    {
        if (dash.gameObject.activeSelf==glider.Flying) dash.gameObject.SetActive(!glider.Flying);
        int shown=glider.Rushing ? 100+Mathf.CeilToInt(glider.RushRemaining*10) :
            glider.RushReady ? -1 : Mathf.Min(RunnerGlide.RushCost,glider.Charge);
        if (shown!=dashDisplay)
        {
            dashDisplay=shown;
            dashLight.gameObject.SetActive(shown==-1 || shown>100);
            dashLabel.text=shown>100 ? "破风 "+((shown-100)*.1f).ToString("0.0")+"s" :
                shown==-1 ? (touch ? "点击破风" : "Shift  破风") : "破风 "+shown+"/12";
            dashLabel.color=shown==-1 ? Gold : shown>100 ? Jade : Cream;
            dashDial.color=shown==-1 ? Gold : Jade;
        }
        float rush=glider.Rushing ? glider.RushRemaining/glider.RushDuration :
            Mathf.Clamp01(glider.Charge/(float)RunnerGlide.RushCost);
        if (!Mathf.Approximately(dashDial.fill,rush))
        {
            dashDial.fill=rush;
            dashDial.SetVerticesDirty();
        }
        float ratio = glider.Flying ? glider.Fraction : glider.Charge/(float)glider.cost;
        if (!Mathf.Approximately(dial.fill,ratio))
        {
            dial.fill = Mathf.Clamp01(ratio);
            dial.SetVerticesDirty();
        }
        // 自主展翼可以无缝进入风场，Flying 和能量都不一定改变。
        if (glider.Flying!=flying || glider.Riding!=riding || lastCharge!=glider.Charge || glider.Ready!=ready)
        {
            flying = glider.Flying;
            riding = glider.Riding;
            lastCharge = glider.Charge;
            second = -1;
            ready = glider.Ready;
            radiance.gameObject.SetActive(ready);
            feather.color = ready ? Gold : flying ? Jade : Cream;
            dial.color = ready ? Gold : Jade;
            name.text = riding ? "乘风中" : flying ? "滑翔中" : ready ? (touch ? "点击展翼" : "F  展翼") : "晨风翼";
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
