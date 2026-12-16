using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        // 街区二 · 风车广场。相向的水池、弧廊和磨坊都把圆形基座推到路沿，
        // 广场中心留空，近处看得到湖蓝水束，远处先看见旋转的麦白色风帆。
        void WindPlaza()
        {
            Chestnut(-1,6.32f,2.79f,5.49f);
            Lodge(-1,10.41f,5.45f,7.61f,0xb14834,3,1,.151f);
            CopperLamp(-1,5.87f);
            GardenSeat(-1,5.14f,8.67f);
            Trough(-1,5.21f,11.37f,2.49f,7);
            Trough(-1,6.36f,14.62f,2.83f,8,false);
            var mill=Side(-1,9.68f,27.11f);
            Roundel(mill,4.88f,0xb5a08f,0xc2ba9f);
            Sails(mill);
            CopperLamp(-1,17.35f,5.09f,false);
            // 磨坊前的晒麦架和麻布袋在步行高度丰富广场边缘的轮廓。
            var rack=Side(-1,9.361f,16.631f);
            PoolShade(rack,2.371f,2.176f,.513f);
            for(int j=-1;j<=1;j++)
            {
                var a=rack+forward*(j*.908f);
                Lathe(a,a+up*.574f,.383f,.508f,0xd8b876,Finish.Cloth,9);
                Lathe(a+up*.573f,a+up*.897f,.511f,.126f,0xf3d699,Finish.Cloth,9);
                Lathe(a+up*.875f,a+up*.948f,.181f,.146f,0xb27843,Finish.Timber,7);
                Lathe(a+up*.949f,a+up*1.06f,.107f,.204f,0xe1ba6c,Finish.Cloth,9);
                for(int i=0;i<8;i++)
                {
                    var stem=XZ(i*Tau/8)*.271f;
                    var grain=a+stem+up*R(1.488f,1.784f);
                    Lathe(a+up*.977f,grain,.019f,.014f,0xb39a49,Finish.Bark,4);
                    Lathe(grain-up*.071f,grain+up*.188f+stem*.414f,.054f,.021f,0xe7bb53,Finish.Brass,5);
                }
            }
            var wheel=rack+left*.656f+up*1.421f;
            Arch(wheel,forward,up,1.11f,1.422f,0,Tau,.377f,0xab9884,Finish.Stone,16);
            for(int j=0;j<4;j++)
            {
                var axis=up*Sin(j*PI/4)+forward*Cos(j*PI/4);
                Bar(wheel-axis*1.117f,wheel+axis*1.117f,.138f,.114f,Maple);
            }
            Lathe(wheel+left*.421f,wheel+right*.333f,.254f,.18f,Brass,Finish.Brass,8);
            Trough(-1,5.11f,24.18f,2.79f,9);
            Trough(-1,5.11f,28.13f,2.79f,8);
            GardenSeat(-1,5.34f,31.03f);
            CopperLamp(-1,33.41f);
            Chestnut(-1,6.76f,36.61f,5.72f);
            Lodge(-1,10.34f,35.16f,6.72f,0xc55c36,2,2,.09f);

            var pool=Side(1,8.32f,11.68f);
            Roundel(pool,3.58f,0x6e9399,0xd1c5a5);
            Fountain(pool);
            CascadeHall(pool);
            Trough(1,5.17f,2.15f,2.42f,8);
            Trough(1,5.18f,4.72f,1.53f,9,false);
            GardenSeat(1,5.32f,7.37f);
            CopperLamp(1,16.01f,5.16f,false);
            Trough(1,5.15f,18.64f,2.72f,6);
            Chestnut(1,5.934f,21.59f,8.924f);
            Lodge(1,9.37f,25.88f,6.82f,0x367171,0,2,.107f);
            Terrace(1,6.04f,25.81f);
            CopperLamp(1,29.58f);
            Lodge(1,9.11f,34.71f,7.32f,0xad4433,3,1,.124f);
            Trough(1,5.16f,32.51f,2.84f,6);
            Chestnut(1,5.90f,37.17f,4.94f);
            for(int j=0;j<3;j++)
            {
                Cottage(Side(1,19.23f,6.48f+j*12.59f,1.23f),1.77f,0xb85641);
                Cottage(Side(-1,19.78f,6.91f+j*12.71f,2.23f),1.63f,j==0?0xc1513b:0x397474);
            }
        }

        void Roundel(Vector3 p,float radius,int rim,int center)
        {
            p+=up*.013f;
            for(int i=0;i<36;i++)
            {
                float t=Tau*i/36;
                var a=XZ(t)*radius;
                var b=XZ(t+Tau/36)*radius;
                solid.Triangle(p,p+a*.91f,p+b*.91f,Shade(center,i%2==0?.94f:1),Finish.Stone,up);
                solid.Quad(p+a*.909f,p+b*.909f,p+b,p+a,rim,Finish.Cloth,up);
                var d=XZ(t+Tau/72);
                Kite(p+d*(radius*.956f),d*.127f,Cross(d,up)*.195f,up*.023f,0xf0d194);
            }
        }

        void Sails(Vector3 p)
        {
            const int beam=0x7e4834;
            const int stucco=0xffe1b9;
            PoolShade(p,4.85f,4.88f,.71f);
            void Stage(float a,float b,float r,float w,int hue,Finish kind=Finish.Stone)
                =>Lathe(p+up*a,p+up*b,r,w,hue,kind,12,PI/12);
            Stage(0,.24f,3.48f,3.389f,0x918988);
            Stage(.244f,.47f,3.274f,3.269f,Capstone);
            Stage(.468f,3.977f,3.104f,2.587f,0xd7c6ac);
            Stage(.768f,.966f,3.143f,3.135f,Capstone);
            Stage(3.674f,4.082f,2.781f,2.847f,0x92735a);
            Stage(4.079f,8.706f,2.39f,2.39f,stucco,Finish.Cloth);
            Stage(3.927f,4.11f,3.717f,3.712f,beam,Finish.Timber);
            Stage(4.11f,4.188f,3.739f,3.75f,0xc88d57,Finish.Timber);
            Stage(6.192f,6.402f,2.47f,2.49f,beam,Finish.Timber);
            Stage(8.414f,8.654f,2.49f,2.52f,beam,Finish.Timber);
            Stage(8.649f,8.918f,2.83f,3.056f,beam,Finish.Timber);
            Stage(8.921f,9.29f,3.12f,2.544f,0xb74831,Finish.Roof);
            Stage(9.286f,12.68f,2.58f,.18f,0xc95438,Finish.Roof);
            Stage(9.249f,9.384f,2.688f,2.554f,0xe77a47,Finish.Roof);
            Stage(12.56f,12.87f,.427f,.213f,Brass,Finish.Brass);
            Stage(12.828f,14.395f,.059f,.056f,beam,Finish.Timber);
            Stage(14.375f,14.648f,.123f,0,Brass,Finish.Brass);
            Pennon(p+up*14.32f,right,2.41f,0x21a997);
            for(int i=0;i<12;i++)
            {
                var d=XZ(Tau*i/12);
                var a=XZ(Tau*(i-.5f)/12);var b=XZ(Tau*(i+.5f)/12);
                Vector3 F(Vector3 axis,float x,float y)=>p+axis*x+up*y;
                // 束柱与牛腿在廊板底部收口，栏杆上悬下藤花。
                Bar(F(a,2.83f,2.551f),F(a,3.64f,3.985f),.183f,.171f,beam);
                Bar(F(a,3.561f,4.16f),F(a,3.563f,5.19f),.112f,.116f,beam);
                Bar(F(a,3.58f,5.078f),F(b,3.58f,5.078f),.097f,.107f,beam);
                Bar(F(a,3.58f,4.593f),F(b,3.58f,4.593f),.064f,.07f,Maple);
                Bar(F(a,2.41f,4.173f),F(a,2.41f,8.594f),.149f,.163f,beam);
                Bar(F(a,2.41f,6.31f),F(d,2.383f,8.49f),.105f,.116f,beam);
                Bar(F(b,2.41f,6.31f),F(d,2.383f,8.49f),.105f,.116f,beam);
                Lathe(F(a,2.594f,9.31f),F(a,.236f,12.68f),.058f,.032f,0xae4b34,Finish.Timber,5);
                if(d.x<-.67f || d.z>.87f)continue;
                Garlands(F(a,3.681f,4.415f),F(b,3.681f,4.415f),.21f,1.06f,3);
                Pane(F(d,2.309f,4.706f),d,.837f,1.276f,true,true,beam,6);
                if(i==0 || i==9)
                {
                    Entry(F(d,2.972f,.465f),d,0x526960,beam);
                    for(int k=0;k<3;k++)
                        Block(F(d,3.651f-.249f*k,.077f+.149f*k),Cross(d,up)*(2.02f-k*.13f),up*.158f,d*.46f,Capstone);
                }
                else Pane(F(d,2.838f,1.409f),d,.819f,1.051f,false,true,beam,0);
            }
            // 轮毂向外伸出至围栏以外 1 米。整片帆随一组 UV 参数完整绕 Z 转动；
            // 即使叶尖到达最低点，轮面与垂花、廊顶仍有足够轴向距离。
            var pivot=p+up*6.598f+back*4.834f;
            Lathe(pivot+forward*2.71f,pivot,.33f,.267f,beam,Finish.Timber,10);
            Lathe(pivot+forward*.221f,pivot+back*.259f,.474f,.474f,beam,Finish.Timber,12);
            Lathe(pivot+back*.254f,pivot+back*.35f,.337f,.275f,Brass,Finish.Brass,12);
            var rotor=new Vector4(pivot.x,pivot.y,.508f,.48f);
            for(int j=0;j<4;j++)
            {
                var d=XY(j*PI*.5f);
                var a=Cross(d,back);
                Vector3 F(float t,float lateral=0)=>pivot+d*t+a*lateral;
                void Spar(Vector3 start,Vector3 end,float width,float thick)
                {
                    var line=end-start;
                    Block((start+end)*.5f,line,Cross(line.normalized,back)*width,back*thick,
                        0x985335,Finish.Rotor,rotor);
                }
                Spar(F(.28f),F(4.59f),.132f,.146f);
                Vector3 Edge(float t,float b)=>F(.915f+t*3.483f,(.226f+.354f*t)*b);
                for(int k=-1;k<=1;k+=2)
                {
                    Spar(Edge(0,k),Edge(1,k),.083f,.086f);
                    for(int m=0;m<6;m++)
                    {
                        float t=m/6f,h=(m+1)/6f;
                        var q=Edge(t,k);var r=Edge(h,k);var v=Edge(h,0);var w=Edge(t,0);
                        int hue=m==5?0xfad493:0xffefc7;
                        solid.Quad(q,r,v,w,hue,Finish.Rotor,back,rotor);
                        solid.Quad(q,r,v,w,hue,Finish.Rotor,forward,rotor);
                    }
                }
                for(int k=0;k<=6;k++)
                    Spar(Edge(k/6f,-1.086f)+back*.04f,Edge(k/6f,1.086f)+back*.04f,.049f,.072f);
            }
        }

        // 喷泉背后的半圆回廊在接近、侧视、展翼三个角度都有真实穿透的拱洞。
        void CascadeHall(Vector3 p)
        {
            int post=0xe6d9b8;
            const float radius=5.28f;
            Vector3 Q(int i)=>p+XZ((i-3)*.395f)*radius;
            for(int i=0;i<=6;i++)
            {
                var q=Q(i);
                PoolShade(q,1.24f,1.25f,.514f);
                Lathe(q,q+up*.368f,.49f,.41f,Limestone);
                Lathe(q+up*.37f,q+up*.51f,.434f,.412f,post);
                Lathe(q+up*.51f,q+up*2.63f,.296f,.251f,0xd9caa9,Finish.Stone,10);
                Lathe(q+up*2.62f,q+up*2.84f,.266f,.382f,post);
                Lathe(q+up*2.843f,q+up*3.016f,.484f,.486f,post);
                Lathe(q+up*3.018f,q+up*3.97f,.243f,.225f,post);
                Crown(q+up*4.31f,V(.594f,.491f,.579f),0x699d4a,1,13);
                if(i==6)continue;
                var r=Q(i+1);
                var edge=(r-q).normalized;
                var center=(q+r)*.5f+up*3.04f;
                Arch(center,edge,up,.732f,1.018f,0,PI,.466f,0xbfafa0,Finish.Stone,9);
                Bar(q+up*4.063f,r+up*4.063f,.344f,.616f,post,Finish.Stone);
                Garlands(q+up*4.33f+left*.266f,r+up*4.33f+left*.266f,.203f,1.089f,3);
                Lantern(center+up*.676f,.743f);
            }
        }

        void Fountain(Vector3 p)
        {
            PoolShade(p,4.07f,4.04f,.64f);
            WaterRim(p,2.672f,0xe2c9a8,.484f);
            WaterRim(p+up*1.357f,.847f,0xbdd2c4,.317f);
            Lathe(p+up*.403f,p+up*.741f,.814f,.51f,Capstone);
            Lathe(p+up*.738f,p+up*1.271f,.525f,.278f,Limestone);
            Lathe(p+up*1.268f,p+up*1.472f,.318f,.891f,Capstone);
            Lathe(p+up*1.59f,p+up*2.441f,.304f,.237f,0xb5b9b6);
            Lathe(p+up*2.43f,p+up*2.66f,.274f,.489f,Capstone);
            for(int j=0;j<4;j++)
            {
                var n=XZ(j*PI*.5f+.41f);
                var side=Cross(n,up);
                Kite(p+up*2.935f+n*.361f,n*.18f+up*.38f,side*.168f,n*.127f,Brass);
                var path=new Vector3[13];var radius=new float[13];
                for(int k=0;k<13;k++)
                {
                    float t=k/12f;
                    path[k]=p+up*(2.606f+3.498f*t-5.738f*t*t)+n*(t*2.134f);
                    radius[k]=.084f-.053f*t;
                }
                Sweep(path,radius,0x7be4ee,Finish.Pool,6,.014f);
                Arch(p+up*.471f+n*2.047f,right,forward,.24f,.272f,0,Tau,.013f,0xcef8fa,Finish.Light,12);
            }
            // 中层八束落水按曲线弧长绘制水纹，末端补上独立的飞沫。
            for(int i=0;i<8;i++)
            {
                float angle=(i+.5f)*Tau/8;
                Vector3 n=XZ(angle), side=Cross(n,up);
                Vector3 top=p+up*1.645f;
                for(int step=0;step<=6;step++)
                {
                    float t=step/6f;
                    var q=top+n*(.779f+.526f*t)-up*(1.25f*t*t-.048f*t);
                    float w=.109f+.05f*t;
                    int id=solid.DotAt(q-side*w,n,0x96ecf5,Finish.Cascade,new Vector4(.71f*i,6*(1-t),t*t*.61f,0));
                    solid.DotAt(q+side*w,n,0x96ecf5,Finish.Cascade,new Vector4(.71f*i+1,6*(1-t),t*t*.61f,0));
                    if(step==0) continue;
                    solid.Patch(id-2,id-1,id+1,id);
                    solid.Patch(id-2,id-1,id+1,id,true);
                }
                for(int j=0;j<7;j++)
                {
                    var q=p+n*R(1.23f,1.58f)+side*R(-.18f,.18f)+up*R(.48f,.74f);
                    var motion=new Vector4(R(0,Tau),R(.079f,.19f),.045f,R(3.74f,6.4f));
                    Kite(q,right*.036f,up*.075f,back*.026f,0xe4ffff,Finish.Float,motion);
                }
            }
            for(int i=0;i<3;i++) Swallow(p+V(-2.07f,5.51f+.69f*i,-1.9f+1.62f*i),.91f,2.69f*i);
        }
    }
}
