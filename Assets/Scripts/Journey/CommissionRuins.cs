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
        // 星币和起跳后的角色都经过中轴。让左右两组羽纹同时指向落点，留出中间一米。
        float fall=.5f+.5f*Mathf.Cos(time*5.7f);
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 tip=p+x*(.974f*side)+y*(.39f+.195f*fall);
            Disc(tip+y*.49f,.82f,Fade(Orchid,.59f*a),2);
            for(int j=0;j<2;j++)
            {
                Vector3 point=tip+y*(.43f*j);
                float width=j==0 ? .44f : .377f;
                // 深色切边在天空和金光前依然清晰，接近判定窗口时两组标志一起转为金色。
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 wing=x*(s*width);
                    Vector3 end=point+wing+y*.276f;
                    Quad(point-y*.081f,end+x*(s*.036f)-y*.055f,
                         end+x*(s*.036f)+y*.207f,point+y*.266f,Fade(ready ? Umber : Slate,a));
                    Quad(point,end,end+y*.155f,point+y*.208f,Fade(ready ? mark : j==0 ? Milk : mark,a));
                    Quad(point,point+wing*.72f+y*.1987f,point+wing*.44f+y*.179f,
                         point+y*.093f,Fade(ready ? Milk : Sky,a));
                }
            }
            var star=tip+y*1.157f;
            if (ready) Spark(star,.222f,Fade(Milk,a));
            else Prism(star,y*.21f,.125f,time*2.45f,a);
        }
    }

    // 风门与遗迹石柱使用同一组砂岩、阴影和铜绿。路标材质为双面透明，
    // 不写入深度，所以先画投影和侧面，再按由后向前的顺序覆盖正面与纹饰。
    private static readonly Color Sandstone=new Color32(225,211,172,255);
    private static readonly Color Sunstone=new Color32(253,232,184,255);
    private static readonly Color StoneGrey=new Color32(169,164,153,255);
    private static readonly Color StoneShade=new Color32(91,106,127,255);
    private static readonly Color Crevice=new Color32(49,64,86,255);
    private static readonly Color Bronze=new Color32(196,140,68,255);
    private static readonly Color Umber=new Color32(102,65,48,255);
    private static readonly Color Patina=new Color32(28,116,123,255);

    // 每一层底座都向后延伸。上下两端半径分别决定台阶、束腰和外翻柱头。
    private void GateCourse(Vector3 p,float y0,float y1,float r0,float r1,float depth,Color stone,float a)
    {
        Vector3 h=Vector3.up, w=Vector3.right, z=Vector3.forward*depth;
        Vector3 b=p+h*y0, t=p+h*y1;
        Vector3 lb=b-w*r0-z, rb=b+w*r0-z, lt=t-w*r1-z, rt=t+w*r1-z;
        Quad(lb,lt,lt+2*z,lb+2*z,Fade(StoneShade,a));
        Quad(rb,rb+2*z,rt+2*z,rt,Fade(Crevice,a));
        Quad(lt,rt,rt+2*z,lt+2*z,Fade(StoneGrey,a));
        Quad(lb,rb,rt,lt,Fade(stone,a));
        // 柱面转角留一道窄倒角，近景仍能辨认体积。
        Quad(rb-w*.048f,rb,rt,rt-w*.048f,Fade(StoneShade,.72f*a));
    }

    private void GatePost(Vector3 b,int side,float a)
    {
        GateCourse(b,0,.145f,.276f,.276f,.311f,StoneShade,a);
        GateCourse(b,.145f,.318f,.277f,.201f,.26f,Sandstone,a);
        GateCourse(b,.318f,.391f,.213f,.213f,.223f,Bronze,a);
        GateCourse(b,.391f,1.799f,.192f,.173f,.184f,side<0 ? Sandstone : Sunstone,a);
        GateCourse(b,1.799f,1.883f,.191f,.208f,.223f,Bronze,a);
        GateCourse(b,1.883f,2.029f,.208f,.275f,.252f,Sandstone,a);
        GateCourse(b,2.029f,2.107f,.275f,.275f,.273f,StoneShade,a);

        Vector3 x=Vector3.right,y=Vector3.up;
        Vector3 mid=b+Vector3.back*.19f+y*1.095f;
        // 凹槽与两端的三角石刻共用一条竖线，中部嵌入切面风晶。
        for(int k=-1;k<=1;k+=2)
        {
            Vector3 ledge=mid+x*(k*.115f);
            Quad(ledge-y*.574f,ledge+x*.027f-y*.528f,ledge+x*.027f+y*.564f,
                 ledge+y*.607f,Fade(StoneShade,.84f*a));
            Vector3 tip=mid+y*(k*.586f);
            Quad(mid+x*.054f,tip,mid-x*.054f,mid,Fade(Bronze,a));
        }
        GateJewel(mid,.147f,a);
    }

    private void GateJewel(Vector3 p,float r,float a)
    {
        // 菱形铜托与四个斜切晶面，呼应废墟两旁的青色石环。
        Vector3 x=Vector3.right*r,y=Vector3.up*(r*1.37f);
        Quad(p-y*1.24f,p+x*1.26f,p+y*1.24f,p-x*1.26f,Fade(Crevice,a));
        Quad(p-y*1.14f,p+x*1.15f,p+y*1.14f,p-x*1.15f,Fade(Yellow,a));
        Quad(p-y,p+x,p+y,p-x,Fade(Deep,a));
        Quad(p-y*.89f,p-x*.87f,p,p,Fade(Patina,a));
        Quad(p-x*.87f,p+y*.89f,p,p,Fade(Sky,a));
        Quad(p+y*.89f,p+x*.87f,p,p,Fade(Sea,a));
    }

    private void GateVault(Vector3 p,float a)
    {
        // 八块楔石构成半圆券。先画内壁和上缘，石缝露出阴影，再镶一圈贯通的青金纹。
        Vector3 c=p+Vector3.up*2.107f-Vector3.forward*.222f;
        Vector3 depth=Vector3.forward*.444f;
        for(int side=-1;side<=1;side+=2)
        {
            var left=Vector3.right*side;
            for(int j=1;j<=4;j++)
            {
                float angle=j*Mathf.PI*.125f;
                var right=new Vector3(side*Mathf.Cos(angle),Mathf.Sin(angle),0);
                Vector3 inside=c+left*.928f, outside=c+left*1.348f;
                Vector3 nextIn=c+right*.928f, nextOut=c+right*1.348f;
                Quad(inside,inside+depth,nextIn+depth,nextIn,Fade(Crevice,a));
                Quad(outside,nextOut,nextOut+depth,outside+depth,Fade(StoneShade,a));
                Quad(inside,nextIn,nextOut,outside,Fade(StoneShade,a));
                Vector3 l=Vector3.Lerp(left,right,.026f),r=Vector3.Lerp(left,right,.974f);
                Quad(c+l*1.016f,c+r*1.016f,c+r*1.325f,c+l*1.325f,
                     Fade((j&1)==0 ? Sandstone : Sunstone,a));
                Quad(inside,nextIn,c+right*1.013f,c+left*1.013f,Fade(Patina,a));
                Quad(c+left*.989f,c+right*.989f,c+right*1.037f,c+left*1.037f,Fade(Yellow,a));
                left=right;
            }
        }
        Vector3 crest=c+Vector3.up*1.139f;
        GateJewel(crest,.234f,a);
        Disc(crest,.452f,Fade(Sea,a*.49f),2);
        Spark(crest,.125f,Fade(Milk,a));
    }

    private void Gateway(CommissionRoute route,int index,Vector3 p,float distance,float a)
    {
        // 落位方向提前画在地面。门体在到达前 12 米就固定下来，避免贴脸变道。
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
        // 两层软接触阴影随着石座移动，接地面始终为零。中轴只保留地上的引导标。
        Vector3 x=Vector3.right,z=Vector3.forward;
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 pad=p+x*(1.138f*side)+Vector3.up*.025f;
            Panel(pad+x*.104f,x*.787f,z*.773f,Fade(Crevice,.58f*a),2,Full);
            Panel(pad,x*.501f,z*.607f,Fade(Crevice,.87f*a),2,Full);
            var cast=x*.91f+z*.66f;
            Quad(pad-x*.248f,pad+x*.25f-z*.202f,pad+cast+x*.194f,pad+cast-x*.194f,
                 Fade(StoneShade,a*.36f));
        }
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 offset=x*side;
            Vector3 b=p+offset*1.138f;
            GatePost(b,side,a);
            // 柱内几缕微光沿刻槽升起，避开角色正前方的视线。
            for(int k=0;k<3;k++)
            {
                float t=Mathf.Repeat(time*.62f+k/3f,1);
                Spark(b+Vector3.up*2.16f*t-offset*(.31f+.086f*t),.072f,Fade(Sky,a*Mathf.Sin(t*Mathf.PI)));
            }
        }
        GateVault(p,a);
    }
}
