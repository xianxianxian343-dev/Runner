using UnityEngine;

/// <summary>低语森林的风环、追光和花径。环的内孔始终留空，亮边与翅片在三维空间转动。</summary>
public sealed partial class CommissionLights
{
    private static readonly Color Orchid=new Color32(153,86,226,255);
    private static readonly Color Lavender=new Color32(238,180,255,255);

    private static Vector3 Circle(float angle) => new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);

    private void Hoop(Vector3 p,float a)
    {
        Floor(p,Sea,a*.86f);
        for(int j=0;j<52;j++)
        {
            float turn=time*.53f+j*Mathf.PI/26;
            Vector3 u=Circle(turn),v=Circle(turn+Mathf.PI/26);
            Color c=Color.Lerp(Sea,Sky,Mathf.Sin(turn*3+time)*.5f+.5f);
            // 细金边、背侧琉璃切面与外圈向前倾斜的导流片。
            var back=p+Vector3.forward*.13f;
            Quad(p+u*1.25f,p+v*1.25f,back+v*1.47f,back+u*1.47f,Fade(c,a));
            Quad(p+u*1.17f,p+v*1.17f,p+v*1.26f,p+u*1.26f,Fade(Milk,a));
            if (j%13==0)
            {
                Vector3 here=p+u*1.39f;
                Vector3 l=Circle(turn+Mathf.PI*.5f);
                Quad(here+l*.14f,here+u*.43f,here-l*.14f,here-u*.15f,Fade(Yellow,a));
                Spark(here,.17f,Fade(Milk,a));
            }
            else if (j%13<9)
                Quad(p+u*1.53f,p+v*1.53f,p+v*1.58f,p+u*1.58f,Fade(Sky,.82f*a));
        }
        for(int k=0;k<10;k++)
        {
            var edge=p+Circle(-time*1.26f+k*.62832f)*1.38f;
            edge.z-=Mathf.Repeat(time*1.9f+k*.73f,1.6f);
            Spark(edge,.09f,Fade(Milk,.7f*a));
        }
    }

    // 上升气流的三道螺旋从路面卷起，沿前进方向逐渐打开，给人物留出视野。
    private void WindLift(CommissionRun run)
    {
        if (run.Position>7) return;
        float fade=Mathf.InverseLerp(7,0,run.Position)*Mathf.InverseLerp(-54,-35,run.Position);
        for(int k=0;k<3;k++)
        {
            Vector3 last=default;
            for(int j=0;j<=38;j++)
            {
                float t=j/38f;
                float angle=t*5.4f+k*2.0944f-time*2.73f;
                var pt=new Vector3(Mathf.Cos(angle)*(1.55f+t),.13f+3*t,
                    run.Route.Start+Mathf.Sin(angle)*(1.8f+t)+3.6f*t);
                if (j>0)
                {
                    Vector3 rise=Vector3.up*(.054f+.22f*t);
                    Color col=k==1 ? Milk : Sky;
                    Quad(last,pt,pt+rise,last+rise,Fade(col,Mathf.Sin(t*Mathf.PI)*fade*.84f));
                    if (j%7==1) Spark(pt+rise*2,.145f,Fade(Milk,fade));
                }
                last=pt;
            }
        }
    }

    private void WispPath(CommissionRun run)
    {
        var route=run.Route;
        // 每半米一段，曲线和积分都通过 LineAt 取样。顶点只保留在视野范围内的部分。
        Vector3 last=default;
        for(int j=120;j>=0;j--)
        {
            float depth=10+j*.5f;
            float dz=depth-run.Position;
            if (dz< -2) break;
            var pt=new Vector3(route.LineAt(depth)*run.Width,.066f,route.Start+depth);
            if (j<120 && dz<54)
            {
                float a=Mathf.InverseLerp(54,32,dz)*Mathf.InverseLerp(-2,.23f,dz);
                Vector3 span=Vector3.right*1.07f;
                bool lit=run.Tracking && dz<8;
                Quad(last-span,last+span,pt+span,pt-span,Fade(lit ? Yellow : Sea,a*(lit ? .59f : .42f)));
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 edge=span*s;
                    Quad(last+edge,pt+edge,pt+edge*.945f,last+edge*.945f,Fade(lit ? Milk : Sky,a*.98f));
                    if ((j+s*2)%9==0)
                    {
                        var fleck=pt+edge+Vector3.up*(.37f+.23f*Mathf.Sin(time*5+j));
                        Spark(fleck,.09f,Fade(Milk,a));
                    }
                }
            }
            last=pt;
        }
        if (run.Position>70) return;
        float t=Mathf.Clamp(run.Position+4.95f,10,70);
        var wisp=new Vector3(route.LineAt(t)*run.Width,1.57f+.19f*Mathf.Sin(time*5),route.Start+t);
        Butterfly(wisp,.72f,true,Mathf.InverseLerp(-54,-33,run.Position));
    }

    // 每侧两枚独立振翅的菱形膜翼，明暗对折。紫蝶与白花即使在低饱和画面里轮廓也不同。
    private void Butterfly(Vector3 p,float size,bool glowing,float alpha)
    {
        var rim=glowing ? Sea : Orchid;
        var core=glowing ? Milk : Lavender;
        Disc(p,size*1.55f,Fade(rim,.77f*alpha),2);
        float phase=Mathf.Sin(time*13+p.z*.75f);
        for(int s=-1;s<=1;s+=2)
        for(int k=0;k<2;k++)
        {
            var h=new Vector3(s*(.78f+.245f*phase),0,.57f*phase)*size;
            var v=Vector3.up*size*(k==0 ? 1 : -.68f);
            var tip=p+(k==0 ? h : h*.68f)+v*.73f;
            var top=p+h*.34f+v*.58f;
            var side=p+(k==0 ? h*.76f : h*.49f)+v*.02f;
            var ridge=(p+tip)*.5f-Vector3.forward*.085f;
            Quad(p,top,tip,ridge,Fade(core,alpha));
            Quad(p,ridge,tip,side,Fade(rim,alpha));
            Spark(tip,.082f,Fade(Milk,alpha));
        }
        Spark(p,.45f*size,Fade(Yellow,alpha));
        Spark(p,.28f*size,Fade(Milk,alpha));
    }

    private void FlowerBed(CommissionRun run,int index,Vector3 p,float a)
    {
        for (int lane=-1;lane<=1;lane++)
        {
            var here=p;
            here.x=lane*run.Width;
            here.y+=.106f*Mathf.Sin(time*3+p.z+lane);
            bool flower=lane==run.Route.Lane(index);
            Floor(here,flower ? Yellow : Orchid,a*.85f);
            if (!flower) { Butterfly(here,.65f,false,a); continue; }
            Disc(here,1.16f,Fade(Yellow,a*.77f),2);
            for(int k=0;k<5;k++)
            {
                float turn=k*1.256637f+time*.8f;
                Spark(here+Circle(turn)*.82f,.135f,Fade(Milk,a));
            }
            Icon(here,.88f,FestivalArt.Blossom,a);
        }
    }
}
