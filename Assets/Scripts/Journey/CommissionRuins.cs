using UnityEngine;

/// <summary>废墟中的棱晶、落星台和风门按与玩家的距离显形，保留角色脚下的换道指示。</summary>
public sealed partial class CommissionLights
{
    private static readonly Color Iris=new Color32(102,96,218,255);
    private static readonly Color Mist=new Color32(168,217,255,255);
    private static readonly Color Slate=new Color32(57,68,116,255);

    // 逐面绘制锥体，近侧切面拥有不同明度。旋转时的高光由晶面朝向决定。
    private void Prism(Vector3 p,Vector3 axis,float width,float roll,float alpha)
    {
        Vector3 v=axis.normalized, h=new Vector3(v.y,-v.x,0);
        Vector3 a=p-axis,b=p+axis;
        Vector3 Point(float t) => p+width*(Mathf.Cos(t)*h+Mathf.Sin(t)*Vector3.forward);
        for (int k=0;k<7;k++)
        {
            float t=roll+k*Mathf.PI*2/7;
            Vector3 m=Point(t), n=Point(t+Mathf.PI*2/7);
            if (m.z+n.z>p.z*2) continue;
            float light=Mathf.Cos(t+.44f)*.45f+.5f;
            Color face=Color.Lerp(Iris,Mist,light);
            Quad(a,m,n,a,Fade(Color.Lerp(Slate,Iris,light),alpha));
            Quad(m,b,b,n,Fade(face,alpha));
            Quad(Vector3.Lerp(m,b,.11f),m,n,Vector3.Lerp(n,b,.11f),Fade(Sky,alpha));
            Quad(Vector3.Lerp(m,n,.94f),n,b,b,Fade(Milk,alpha*.76f));
        }
    }

    private void Shard(Vector3 p,float alpha)
    {
        Floor(p,Iris,alpha);
        p.y=1.14f+.078f*Mathf.Sin(time*3+p.z);
        Disc(p,1.64f,Fade(Orchid,.62f*alpha),2);
        Disc(p,1.23f,Fade(Iris,.65f*alpha),3,time*.43f);
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 wing=p+new Vector3(.54f*side,-.18f,.09f);
            Prism(wing,new Vector3(side*.275f,.61f,0),.24f,side*time*.87f,alpha);
            Spark(wing+new Vector3(side*.28f,.79f,0),.137f,Fade(Sky,alpha));
        }
        Prism(p,Vector3.up*.96f,.49f,time*1.6f,alpha);
        // 正面的白色碎纹提示破风冲撞，和紫色蝴蝶、路障的文字标志分开。
        Vector3 cut=p-Vector3.forward*.5f;
        Vector3 u=Vector3.right,h=Vector3.up;
        Quad(cut-h*.43f,cut+u*.09f,cut+u*.03f,cut-u*.065f,Fade(Milk,alpha));
        Quad(cut-u*.21f-h*.032f,cut+h*.44f+u*.18f,cut+u*.07f,cut-u*.08f,Fade(Milk,alpha));
        Spark(cut,.24f,Fade(Milk,alpha));
    }

    private void Splinters()
    {
        // 朝两侧弹开的碎片先抛起再下落，避开屏幕正中角色与下一颗水晶。
        float t=(time-burstTime)/.58f;
        if (t<0 || t>=1) return;
        for (int i=0;i<13;i++)
        {
            float side=i%2==0 ? 1 : -1;
            var p=origin+new Vector3(side*(.31f+t*(1.7f+i%4*.45f)),
                (.21f*(i%5)-.52f)+t*(3+i%3)-4.46f*t*t,t*(3.3f+.28f*i));
            Prism(p,Circle(i*1.93f+t*8)*.24f,.095f,t*11,1-t*t);
        }
    }

    private void Seal(Vector3 p,float a,float distance)
    {
        // 让玩家集中看跑道。接近落点时，两边的箭头一起变金，表示可按速降。
        bool ready=distance<=CommissionRoute.DiveLead;
        Color mark=ready ? Yellow : Mist;
        p.y=.064f;
        var z=Vector3.forward;
        var x=Vector3.right;
        var y=Vector3.up;
        Panel(p,x*1.44f,z*4.3f,Fade(Iris,.6f*a),2,Full);
        Panel(p,x*1.21f,z*3.78f,Fade(ready ? Yellow : Iris,a),3,Full);
        for (int k=0;k<8;k++)
        {
            float r=time*.86f+Mathf.PI*k/4f;
            var ray=.82f*x*Mathf.Cos(r)+z*2.05f*Mathf.Sin(r);
            var normal=-x*.106f*Mathf.Sin(r)+.29f*z*Mathf.Cos(r);
            Quad(p,p+ray*.53f-normal,p+ray,p+ray*.53f+normal,Fade(k%2==0 ? Milk : Sky,a));
            var rim=p+ray*1.22f;
            Spark(rim+y*(.31f+.18f*Mathf.Sin(time*4+k)),.086f,Fade(Yellow,a));
        }
        // 两重下落箭头与地表八芒星指向同一个速降区间。
        Vector3 tip=p+y*(.62f+.31f*Mathf.Cos(time*6.34f));
        // 三车道视角下正中的星币会遮住小箭头，在阵边补一对可同时看到的下落指示。
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 edge=tip+x*.86f*s;
            Vector3 high=edge+y*.26f;
            float size=ready ? .29f : .18f;
            Quad(edge,high+x*size,high+y*.15f,high-x*size,Fade(mark,a));
            if (ready) Spark(high+y*.32f,.19f,Fade(Milk,a));
            else Prism(high+y*.27f,y*.198f,.088f,time*2.45f,a);
        }
        Disc(tip,.89f,Fade(Orchid,.46f*a),2);
        for (int j=0;j<2;j++)
        for (int side=-1;side<=1;side+=2)
        {
            var corner=tip+y*j*.38f;
            var end=corner+x*side*.46f+y*.36f;
            Quad(corner,end,end+y*.2f,corner+y*.2f,Fade(ready ? Yellow : j==0 ? Milk : Sky,a));
        }
        Prism(tip+y*1.32f,y*.33f,.22f,time*2,a);
    }

    private void Gateway(CommissionRoute route,int index,Vector3 p,float distance,float a)
    {
        // 落位方向提前画在地面，门体在到达前 12 米就固定下来，避免贴脸变道。
        Floor(p,Sea,a);
        float drift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(12,27,distance));
        int target=route.Lane(index);
        int from=target!=0 ? -target : (index==1 ? route.Side : -route.Side);
        Vector3 ground=new Vector3(p.x,.075f,p.z);
        for(int k=0;k<3;k++)
        {
            Vector3 tip=ground-Vector3.forward*(2.22f+1.06f*k);
            for (int s=-1;s<=1;s+=2)
            {
                Vector3 outwards=tip+Vector3.right*s*.39f-Vector3.forward*.38f;
                var foot=Vector3.back*.25f;
                Quad(tip,outwards,outwards+foot,tip+foot,Fade((k&1)==0 ? Sky : Milk,a));
            }
        }
        p.x+=from*2*drift;
        p.y=0;
        float lift=.075f*Mathf.Sin(time*2.63f+index);
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 offset=Vector3.right*side;
            Vector3 b=p+offset*.97f;
            for (int j=0;j<4;j++)
            {
                var mid=b+Vector3.up*(.32f+.585f*j+lift);
                var width=offset*(j==0 || j==3 ? .245f : .187f);
                var up=Vector3.up*.26f;
                var z=Vector3.forward*.28f;
                var foot=mid-up;
                var sky=mid+up;
                Quad(foot-width+z,sky-width+z,sky-width,foot-width,Fade(Deep,a));
                Quad(sky-width,sky-width+z,sky+width+z,sky+width,Fade(Mist,a));
                Quad(foot+width,sky+width,sky+width+z,foot+width+z,Fade(Slate,a));
                Quad(mid-width-up,mid+width-up,mid+width+up,mid-width+up,Fade(Slate,a));
                Quad(mid+width*.76f-up,mid+width*.76f+up,mid+width+up,mid+width-up,Fade(Deep,a));
                Quad(mid-width-up,mid-width+up,mid-width*.61f+up,mid-width*.61f-up,Fade(Sky,a));
                Quad(mid-width-up,mid+width-up,mid+width-up*.76f,mid-width-up*.76f,Fade(Yellow,a));
                Spark(mid,.12f,Fade(j%2==0 ? Milk : Sea,a));
            }
            Vector3 post=b+Vector3.up*(2.37f+lift);
            Vector3 cap=p+Vector3.up*2.77f;
            Quad(post+offset*.19f,post-offset*.2f,cap,cap+Vector3.up*.28f,Fade(Deep,a));
            Quad(post+offset*.21f,post+offset*.16f-Vector3.up*.085f,cap+Vector3.up*.2f,cap+Vector3.up*.28f,Fade(Yellow,a));
            for(int k=0;k<5;k++)
            {
                float t=Mathf.Repeat(time*.75f+k*.2f,1);
                Spark(b+Vector3.up*2.42f*t-offset*(.33f+.19f*t),.078f,Fade(Milk,a*Mathf.Sin(t*Mathf.PI)));
            }
        }
        var crest=p+Vector3.up*2.86f;
        Disc(crest,.45f,Fade(Sea,a),3,.7854f);
        Spark(crest,.23f,Fade(Milk,a));
        Panel(p+Vector3.up*1.27f,Vector3.right*.85f,Vector3.up*1.37f,Fade(Sea,.42f*a),2,Full);
    }
}
