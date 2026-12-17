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

    // 两对翅的轮廓、鳞斑与脉络共享同一个扇动平面。后翅稍慢半拍，末梢拉成长尾。
    private void Butterfly(Vector3 p,float size,bool glowing,float alpha)
    {
        Color trim=glowing ? Deep : new Color32(75,42,134,255);
        Color rim=glowing ? Sea : Orchid;
        Color core=glowing ? Sky : Lavender;
        Disc(p,size*1.49f,Fade(rim,(glowing ? .74f : .43f)*alpha),2);
        float tempo=time*10.5f+p.z*.72f+p.x*.68f;
        Vector3 v=Vector3.up*size;
        Vector3 front=Vector3.back*(.035f*size);
        Color ink=Fade(trim,alpha);
        for (int s=-1;s<=1;s+=2)
        {
            Vector3 Wing(float phase)
            {
                float fold=.36f+.71f*Mathf.Sin(tempo+phase);
                return new Vector3(s*Mathf.Cos(fold),0,Mathf.Sin(fold))*size;
            }
            Vector3 lower=Wing(-.56f);
            // 后翅呈燕尾形。暗轮廓先落笔，内层留出折面与一枚浅色斑。
            Quad(p,p+lower*.79f-v*.05f,p+lower*.54f-v*.49f,p+lower*.21f-v*.56f,ink);
            Quad(p+lower*.14f-v*.36f,p+lower*.34f-v*.29f,p+lower*.52f-v*.75f,p+lower*.45f-v*.70f,ink);
            Quad(p,p+lower*.695f-v*.067f,p+lower*.42f-v*.43f,p+lower*.21f-v*.47f,Fade(rim,alpha));
            Quad(p,p+lower*.48f-v*.13f,p+lower*.235f-v*.36f,p+lower*.148f-v*.27f,Fade(core,alpha));
            var spot=p+lower*.48f-v*.31f;
            Quad(spot-lower*.062f,spot+v*.061f,spot+lower*.06f,spot-v*.067f,Fade(Milk,alpha));
            Vector3 h=Wing(0);
            // 前翅向外上方张开，缘色、叶脉和两块鳞粉高光随着扇动一起收窄。
            Quad(p,p+h*.22f+v*.515f,p+h*.74f+v*.83f,p+h*.98f+v*.87f,ink);
            Quad(p,p+h*.98f+v*.87f,p+h*.89f+v*.27f,p+h*.58f-v*.085f,ink);
            Quad(p,p+h*.244f+v*.46f,p+h*.783f+v*.746f,p+h*.563f+v*.30f,Fade(core,alpha));
            Quad(p,p+h*.70f+v*.47f,p+h*.79f+v*.252f,p+h*.548f-v*.013f,Fade(rim,alpha));
            Quad(p+h*.15f+v*.08f,p+h*.41f+v*.305f,p+h*.71f+v*.237f,p+h*.48f+v*.159f,Fade(core,alpha*.82f));
            for (int k=0;k<2;k++)
            {
                var dot=p+h*(.835f-.035f*k)+v*(.645f-.156f*k);
                Quad(dot-h*.038f,dot+v*.075f,dot+h*.038f,dot-v*.065f,Fade(Milk,alpha));
            }
            // 触须与躯干用深色勾边，紫蝶不再带有可收集物专用的金色星芯。
            var antenna=p+v*.407f+h*.212f+front;
            Quad(p+v*.16f+front,antenna,antenna+h*.026f,p+v*.16f+h*.04f+front,ink);
            if (glowing) Spark(p+h*.92f+v*.79f,.065f,Fade(Milk,alpha));
        }
        var w=Vector3.right*(size*.082f);
        Quad(p-v*.43f+front,p+w+front,p+v*.249f+front,p-w+front,ink);
        Quad(p+v*.072f+front,p+w+v*.155f+front,p+v*.254f+front,p-w+v*.155f+front,ink);
        Quad(p-v*.17f+front,p+w*.34f+front,p+v*.11f+front,p-w*.34f+front,Fade(core,alpha));
        if (glowing) Spark(p+front,size*.26f,Fade(Milk,alpha));
    }

    private void FlowerBed(CommissionRun run,int index,Vector3 p,float a)
    {
        for (int lane=-1;lane<=1;lane++)
        {
            var here=p;
            here.x=lane*run.Width;
            here.y+=.106f*Mathf.Sin(time*3+p.z+lane);
            bool flower=lane==run.Route.Lane(index);
            // 双箭头与金色刻度专属正确路线，紫蝶只在地面投下小片影子。
            if (!flower)
            {
                var shadow=here;
                shadow.y=.049f;
                Panel(shadow,Vector3.right*.71f,Vector3.forward*1.19f,Fade(Orchid,.64f*a),2,Full);
                Butterfly(here,.65f,false,a);
                continue;
            }
            Floor(here,Yellow,a*.85f);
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
