using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        // 街道树池压在人行道外缘。生长方向朝建筑退线，树梢能伸过路缘，
        // 但树干与近处花枝始终在三车道之外。
        void Chestnut(int s,float x,float z,float h,bool planted=true,int hue=0)
        {
            var p=Side(s,x,z);
            if(planted)
            {
                PoolShade(p,1.61f,1.71f,.71f);
                Lathe(p,p+up*.24f,.739f,.865f,0xbfb5a7);
                Lathe(p+up*.24f,p+up*.35f,.926f,.918f,Capstone);
                Lathe(p+up*.35f,p+up*.362f,.804f,.803f,0x574036,Finish.Bark);
                for(int j=0;j<14;j++)
                {
                    var plant=p+XZ(Tau*j/14)*R(.41f,.704f)+up*.346f;
                    Bunch(plant,R(.41f,.68f),j%2==0?5:Pick(6,7,8));
                }
            }
            else p=V(p.x,TownHeight(p.x,z),p.z);
            if(hue==0) hue=Pick(0x669e42,0x78a635,0x689e43,0x599350);
            if(h>7)
            {
                AvenueTree(p,left*s,hue);
                return;
            }
            var trunk=p+up*h*.46f;
            var peak=p+up*h*.79f+right*(s*.26f);
            peak.x=s*Max(3.78f+.422f*h,Abs(peak.x));
            Sweep(new[]{p-up*.11f,p+up*h*.27f+right*(s*.105f),trunk,peak},
                new[]{h*.067f,h*.043f,h*.039f,.081f},0x74523a,Finish.Bark,8);
            for(int i=0;i<4;i++)
            {
                float t=i*PI*.5f+.19f;
                var branch=XZ(t)*h*.16f;
                var b=trunk+branch+up*h*R(.112f,.285f);
                // 叶片最远点也留在车道外，避免野外树冠的净空保护把单片叶子抬到空中。
                b.x=s*Max(3.78f+.399f*h,Abs(b.x));
                Sweep(new[]{trunk,trunk+branch*.57f+up*h*.059f,b},
                    new[]{.127f,.088f,.05f},0x81563a,Finish.Bark,6);
                Crown(b+up*.343f,V(.24f,.194f,.217f)*h,Shade(hue,R(.884f,1.12f)),0,18);
            }
            Crown(peak,V(.254f,.259f,.281f)*h,Mix(hue,0xc5db35,.36f),1,24);
        }

        // 高树的侧枝越过路沿后才向横向舒展。利用真实投影在石面形成树荫，
        // 以免将树影画在路面后，光照或风向变化时与树木分离。
        void AvenueTree(Vector3 p,Vector3 n,int hue)
        {
            var trunk=p+up*4.083f+n*.231f;
            var fork=p+up*6.373f+n*.448f;
            Sweep(new[]{p,trunk,fork,fork+up*2.34f+n*.136f},
                  new[]{.372f,.257f,.224f,.12f},0x775033,Finish.Bark,8);
            var end=fork+up*2.246f+n*2.773f+forward*.484f;
            Sweep(new[]{trunk,fork+n*.435f,fork+n*1.569f+up*1.427f,end},
                  new[]{.167f,.172f,.148f,.081f},0x855330,Finish.Bark,7);
            Crown(end+up*.729f,V(1.993f,1.348f,1.938f),hue,0,52);
            for(int k=-1;k<=1;k+=2)
            {
                var branch=fork+up*2.19f+forward*(k*1.882f)+n*1.223f;
                Sweep(new[]{fork,fork+up*.985f+forward*(1.145f*k),branch},
                    new[]{.164f,.118f,.074f},0x7e4d36,Finish.Bark,7);
                Crown(branch+up*.819f,V(1.626f,1.604f,1.86f),Shade(hue,1.12f),1,37);
            }
            Crown(fork+up*2.683f,V(1.841f,2.557f,1.867f),Shade(hue,1.047f),1,38);
            Crown(fork+up*4.089f+n*1.159f,V(1.946f,1.626f,2.229f),
                Mix(hue,0xd4db23,.38f),1,43);
        }

        void GardenSeat(int s,float x,float z)
        {
            var p=Side(s,x,z);
            var n=left*s;
            PoolShade(p,.94f,1.74f,.66f);
            for(int a=-1;a<=1;a+=2)
            {
                var q=p+forward*(a*.781f);
                Block(q+up*.411f,forward*.086f,up*.102f,n*.634f,Pewter,Finish.Cloth);
                Bar(q+n*.338f,q+n*.229f+up*.397f,.071f,.076f,Pewter,Finish.Cloth);
                Bar(q-n*.306f,q-n*.217f+up*.428f,.071f,.076f,Pewter,Finish.Cloth);
                Bar(q-n*.217f+up*.395f,q-n*.397f+up*.973f,.057f,.075f,Pewter,Finish.Cloth);
                Arch(q+up*.487f,n,up,.159f,.194f,0,PI,.064f,Pewter,Finish.Cloth,6);
            }
            for(int k=-1;k<=1;k++)Box(p+n*(k*.175f)+up*.499f,.151f,.074f,1.91f,0xaf6636,Finish.Timber);
            for(int k=0;k<2;k++)
                Block(p-n*(.211f+k*.066f)+up*(.733f+k*.176f),n*.068f,up*.151f,forward*1.98f,
                    0xb9733b,Finish.Timber);
        }

        void WaterRim(Vector3 p,float r,int tint,float h)
        {
            Lathe(p,p+up*(h*.25f),r,r*.98f,0xa29d98,Finish.Stone,16);
            Lathe(p+up*(h*.25f),p+up*h*.8f,r*.944f,r*.988f,tint,Finish.Stone,16);
            Arch(p+up*(h*.905f),right,forward,r*.897f,r*1.045f,0,Tau,.22f*h,Capstone,Finish.Stone,16);
            Lathe(p+up*(h*.803f),p+up*(h*.902f),r*.912f,r*.916f,0x48bdc5,Finish.Pool,16);
        }

        void Rosette(Vector3 p,Vector3 axis,Vector3 face,float r)
        {
            Lathe(p-face*.1f,p+face*(segment==3?.0791f:.0595f),r,r,0x2e6879,Finish.Cloth,20);
            Arch(p,axis,up,r*.92f,r*1.09f,0,Tau,.216f,Capstone,Finish.Stone,20);
            Arch(p+face*.1f,axis,up,r*.862f,r*.945f,0,Tau,.033f,Brass,Finish.Brass,20);
            p+=face*.061f;
            if(segment==3)
            {
                // 桥区纹章采用风帆与两道水纹，城墙区使用六瓣花窗。
                var q=p+face*.019f;
                solid.Triangle(q+up*(r*.61f),q-up*(r*.19f),q+axis*(r*.61f)-up*(r*.19f),
                               0xffe9b4,Finish.Brass,face);
                solid.Triangle(q+up*(r*.32f)-axis*(r*.106f),q-up*(r*.19f)-axis*(r*.106f),
                               q-axis*(r*.57f)-up*(r*.19f),0x93ddd9,Finish.Brass,face);
                for(int i=0;i<2;i++)
                {
                    var middle=q-up*(r*(.336f+.187f*i));
                    var a=axis*(r*(.586f-.15f*i));
                    Bar(middle-a,middle+a,.051f,.052f,0x94e2e3,Finish.Brass);
                }
                return;
            }
            for(int i=0;i<6;i++)
            {
                var a=axis*Cos(Tau*i/6)+up*Sin(Tau*i/6);
                var b=Cross(face,a);
                Kite(p+a*(r*.524f),a*(r*.29f),b*(r*.126f),face*.071f,
                    i%2==0?0x99ecdb:0xf9dea3,Finish.Brass);
            }
            Kite(p,axis*(r*.17f),up*(r*.22f),face*.11f,0xffe5a3);
        }

        void Pennon(Vector3 p,Vector3 axis,float size,int tint)
        {
            var phase=R(0,Tau);
            Vector3 n=Cross(axis,up).normalized;
            int Point(float t,bool top)
            {
                float width=.43f-.276f*t;
                float y=(top?0:-width)-.16f*t+.06f*Sin(t*Tau);
                var q=p+(axis*t+n*(.083f*Sin(t*6))+up*y)*size;
                return solid.DotAt(q,n,tint,Finish.Ribbon,new Vector4(0,0,size*.17f*t,phase));
            }
            for(int i=0;i<=7;i++)
            {
                int id=Point(i/7f,true);
                // 尾沿始终越过倒数第二节，避免两片三角形翻面。
                Point(i==7?.924f:i/7f,false);
                if(i==0) continue;
                solid.Patch(id-2,id-1,id+1,id);
                solid.Patch(id-2,id-1,id+1,id,true);
            }
        }
    }
}
