using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 在同一张动态网格上画视线引导、立体路标、投影和拾取星芒。四个目标共用材质与顶点缓存。
/// 路标没有碰撞体，命中窗口统一由物理步判定。
/// </summary>
public sealed partial class CommissionLights
{
    private readonly Mesh mesh;
    private readonly MeshRenderer view;
    private readonly List<Vector3> positions=new List<Vector3>(2600);
    private readonly List<Color32> tints=new List<Color32>(2600);
    private readonly List<Vector3> uv=new List<Vector3>(2600);
    private readonly List<int> faces=new List<int>(3900);
    private static readonly Rect Full=new Rect(0,0,1,1);
    private static readonly Color Sea=new Color32(15,211,198,255);
    private static readonly Color Sky=new Color32(132,250,241,255);
    private static readonly Color Yellow=new Color32(255,205,85,255);
    private static readonly Color Milk=new Color32(255,252,209,255);
    private static readonly Color Deep=new Color32(10,82,102,255);
    private float time, burstTime=-5;
    private Vector3 origin;

    public CommissionLights(Transform parent)
    {
        var obj=new GameObject("委托 · 风花路标",typeof(MeshFilter),typeof(MeshRenderer));
        obj.transform.SetParent(parent,true);
        mesh=new Mesh { name="委托指引" };
        mesh.MarkDynamic();
        obj.GetComponent<MeshFilter>().sharedMesh=mesh;
        view=obj.GetComponent<MeshRenderer>();
        view.sharedMaterial=Resources.Load<Material>("Signet");
        var data=new MaterialPropertyBlock();
        data.SetTexture("_MainTex",FestivalIcons.Texture);
        view.SetPropertyBlock(data);
        view.shadowCastingMode=ShadowCastingMode.Off;
        view.receiveShadows=false;
        view.enabled=false;
    }

    public void Release()
    {
        Object.Destroy(mesh);
        if (view) Object.Destroy(view.gameObject);
    }

    private static Color Fade(Color c,float alpha) => new Color(c.r,c.g,c.b,c.a*Mathf.Clamp01(alpha));

    private void Vertex(Vector3 p,Color ink,float u,float v,float mode)
    {
        positions.Add(p);
        tints.Add(ink);
        uv.Add(new Vector3(u,v,mode));
    }

    private void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color ink,Rect area=default,int style=0)
    {
        int start=positions.Count;
        Vertex(a,ink,area.xMin,area.yMin,style);
        Vertex(b,ink,area.xMax,area.yMin,style);
        Vertex(c,ink,area.xMax,area.yMax,style);
        Vertex(d,ink,area.xMin,area.yMax,style);
        faces.Add(start); faces.Add(start+1); faces.Add(start+2);
        faces.Add(start); faces.Add(start+2); faces.Add(start+3);
    }

    private void Panel(Vector3 p,Vector3 x,Vector3 y,Color ink,int mode,Rect region) =>
        Quad(p-x-y,p+x-y,p+x+y,p-x+y,ink,region,mode);

    private void Disc(Vector3 p,float radius,Color ink,int mode,float roll=0)
    {
        var x=new Vector3(Mathf.Cos(roll),Mathf.Sin(roll),0)*radius;
        Panel(p,x,new Vector3(-x.y,x.x,0),ink,mode,Full);
    }

    private void Icon(Vector3 p,float radius,FestivalArt icon,float alpha)
    {
        Panel(p,Vector3.right*radius,Vector3.up*radius,Fade(Color.white,alpha),1,FestivalIcons.UV(icon));
    }

    private void Spark(Vector3 p,float size,Color ink)
    {
        Vector3 w=Vector3.right*size, h=Vector3.up*size;
        Quad(p-h,p+w*.18f,p+h,p-w*.18f,ink);
        Quad(p-w,p+h*.21f,p+w,p-h*.21f,ink);
    }

    private static float Height(CommissionRoute route,int i)
    {
        if (route.Kind==Commission.Updraft) return 3.48f;
        if (route.Kind==Commission.Descent) return .16f;
        if (route.Kind==Commission.Chimes) return route.Upper(i) ? 2.04f : .49f;
        return 1.25f;
    }

    public void Burst(CommissionRoute route,int i,float width)
    {
        burstTime=Time.time;
        origin=new Vector3(route.Lane(i)*width,Height(route,i),route.Start+route.Depth(i));
    }

    private void Scatter()
    {
        float t=(time-burstTime)/.52f;
        if (t<0 || t>=1) return;
        for(int k=0;k<12;k++)
        {
            float a=k*Mathf.PI/6+.56f*t;
            var ray=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
            Vector3 p=origin+ray*(.54f+t*(1.14f+.32f*(k%3)))+Vector3.up*t*.62f;
            p.z+=t*(3.6f+k%3);
            Spark(p,(.08f+.07f*(k%3))*(1-t),Fade((k&1)==0 ? Milk : Sky,1-t*t));
        }
    }

    private void Floor(Vector3 p,Color tone,float a)
    {
        p.y=.047f;
        var x=Vector3.right;
        var z=Vector3.forward;
        Panel(p,x*1.02f,z*2.24f,Fade(tone,.38f*a),2,Full);
        Panel(p,x*.64f,z*.83f,Fade(tone,.93f*a),3,Full);
        for(int j=0;j<2;j++)
        {
            var c=p-z*(.97f+.41f*j);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 t=c+side*.43f*x-.22f*z;
                Quad(c,t,t-z*.14f,c-z*.14f,Fade(j==0 ? Milk : tone,.92f*a));
            }
        }
    }

    private void Medal(CommissionRoute route,int i,Vector3 p,float a)
    {
        bool drop=route.Kind==Commission.Post && i==3;
        bool low=route.Kind==Commission.Chimes && !route.Upper(i);
        float r=low ? .47f : drop ? .87f : .78f;
        Color tint=drop ? new Color32(222,88,64,255) : route.Kind==Commission.Caravan ? Yellow : Sea;
        Floor(p,tint,a);
        // 宝石在路面投影正上方轻轻起伏。低钟贴近门洞下缘，避免被横梁挡住。
        if (route.Kind==Commission.Chimes) p.z-=.53f;
        p.y+=Mathf.Sin(time*2.95f+i)*r*.094f;
        Disc(p,r*1.67f,Fade(tint,.72f*a),2);
        Disc(p,r,Fade(tint,.91f*a),3,time*.6f+i);
        Icon(p,r*.78f,drop ? FestivalArt.Post : route.Info.Icon,a);
        for(int k=0;k<6;k++)
        {
            float turn=k*1.047198f+time*.84f;
            var pt=p+new Vector3(Mathf.Cos(turn)*1.09f,Mathf.Sin(turn),Mathf.Sin(turn)*.36f)*r;
            Spark(pt,r*(.092f+.055f*Mathf.Cos(2*turn)),Fade(Milk,a));
        }
    }

    public void Draw(CommissionRun run)
    {
        var route=run.Route;
        var gifts=run.Gifts;
        bool offering=gifts!=null && gifts.Ahead<=40 && gifts.Ahead>=-9.9f && (gifts.Ahead>0 || gifts.Age<.46f);
        var trial=run.Trial;
        float remaining=TimeTrialCourse.Length-(trial?.Distance ?? 0);
        bool racing=trial!=null && (trial.HasGhost || remaining<=55);
        if (!offering && !racing && (route.Kind==Commission.None || run.Done))
        {
            if (view.enabled) view.enabled=false;
            return;
        }
        time=Time.time;
        positions.Clear();
        tints.Clear();
        uv.Clear();
        faces.Clear();
        // 在上一项委托尚未消失时即可提前看到远处三色祈愿台。
        if (offering) GiftSteles(gifts.Depth,run.Width,gifts.Selected,
            Mathf.SmoothStep(0,1,(40-gifts.Ahead)/7),gifts.Ahead>0 ? -1 : Mathf.Clamp01(gifts.Age/.46f),run.GiftLift);
        if (racing && remaining<=55)
            FinishArch(trial.FinishZ,run.Width,Mathf.SmoothStep(0,1,(55-remaining)/12),trial.Finished ? trial.Coast : -1);
        if (route.Kind!=Commission.None && !run.Done) DrawCommission(run,route);
        if (racing && trial.HasGhost)
        {
            // 风燕是最佳路线的视觉提示。重叠时变浅，落到镜头后方前淡出。
            var point=trial.Pace(trial.Seconds,out float bank);
            float ahead=point.z-trial.Distance;
            float opacity=Mathf.InverseLerp(-3.8f,-.4f,ahead)*Mathf.InverseLerp(40,29,ahead)*
                Mathf.Lerp(.34f,.91f,Mathf.InverseLerp(.5f,3,Mathf.Abs(ahead)))*(1-trial.Coast);
            point.z+=trial.Start;
            if (opacity>.002f) PaceSwallow(point,trial.Seconds,bank,opacity);
        }
        if (positions.Count==0) { view.enabled=false; return; }
        mesh.Clear();
        mesh.SetVertices(positions);
        mesh.SetColors(tints);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(faces,0);
        if (!view.enabled) view.enabled=true;
    }

    private void DrawCommission(CommissionRun run,CommissionRoute route)
    {
        // 由远到近写入，使半透明图章在同一条直线上也有清楚的前后关系。
        if (route.Kind==Commission.Firefly) WispPath(run);
        if (route.Kind==Commission.Updraft) WindLift(run);
        for (int i=route.Kind==Commission.Firefly ? -1 : 3;i>=0;i--)
        {
            if (run.Passed(i)) continue;
            float delta=route.Depth(i)-run.Position;
            float alpha=Mathf.InverseLerp(-1.45f,.45f,delta)*Mathf.InverseLerp(64,47,delta);
            if (alpha<=0) continue;
            Vector3 p=new Vector3(route.Lane(i)*run.Width,Height(route,i),route.Start+route.Depth(i));
            if (route.Kind==Commission.Updraft) Hoop(p,alpha);
            else if (route.Kind==Commission.Blossom) FlowerBed(run,i,p,alpha);
            else if (route.Kind==Commission.Crystal) Shard(p,alpha);
            else if (route.Kind==Commission.Descent) Seal(p,alpha,delta);
            else if (route.Kind==Commission.Gates) Gateway(route,i,p,delta,alpha);
            else Medal(route,i,p,alpha);
        }
        if (route.Kind==Commission.Crystal) Splinters();
        Scatter();
    }
}
