using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        // 街区四 · 晨曦酒庄。长藤架、果园、压榨机与酒桶车沿山坡顺序展开，
        // 右侧主宅的银青钟楼从过桥时就能看见；砖红路边与葡萄紫形成对照。
        void HarvestManor()
        {
            Manor();
            Pergola(1,6.422f,7.25f,9.02f);
            Pergola(-1,6.443f,30.54f,9.21f);
            Chestnut(-1,6.713f,3.76f,5.62f,true,0xbd913d);
            Chestnut(-1,6.093f,16.84f,5.18f,true,0x91a238);
            Chestnut(1,5.941f,34.68f,8.74f,true,0xad9c32);
            CopperLamp(-1,6.57f,5.12f,false);
            CopperLamp(1,13.32f,5.28f);
            CopperLamp(-1,20.35f,5.13f);
            CopperLamp(1,29.79f,5.06f,false);
            CopperLamp(-1,36.985f,5.41f);
            WinePress(-1,6.67f,10.748f);
            Delivery(1,5.531f,17.29f);
            Delivery(-1,6.22f,23.228f);
            Cask(Side(-1,5.60f,13.384f),.481f,1.24f);
            Cask(Side(-1,6.511f,14.11f),.544f,1.377f);
            Cask(Side(1,5.421f,25.82f),.561f,1.273f);
            Cask(Side(1,5.967f,26.88f),.518f,1.446f);
            Cask(Side(1,5.211f,27.789f),.416f,1.108f);
            Trough(1,5.023f,1.29f,1.654f,7,false);
            Trough(1,5.13f,20.368f,1.359f,6);
            Trough(1,5.13f,24.37f,1.419f,8);
            Trough(1,5.171f,37.886f,2.031f,9,false);
            GardenSeat(-1,5.07f,18.927f);
            // 高低层藤架按真实坡高落脚；从展翼视角能读出层层深入的栽种方向。
            for(int j=0;j<4;j++)
            {
                VineyardRow(-1,9.141f+2.281f*j,2.741f,37.14f,14);
                VineyardRow(1,9.67f+2.319f*j,2.189f,10.13f,4);
                VineyardRow(1,9.61f+2.421f*j,31.16f,38.13f,3);
            }
            for(int s=-1;s<=1;s+=2)
                for(int j=0;j<10;j++)
                {
                    float z=2.21f+j*3.857f;
                    float x=R(17.718f,19.478f);
                    if(j%3==0) Chestnut(s,x,z,4.781f,false,Pick(0x929530,0xc89b3f,0xc16729));
                    else Pine(V(x*s,TownHeight(x,z),z),R(4.03f,7.879f));
                }
            Cottage(Side(-1,21.843f,13.61f,3.12f),1.353f,0x9e3d3a);
            Cottage(Side(-1,22.18f,24.08f,3.614f),1.663f,0xae4844);
            Swallow(V(-3.88f,7.924f,21.37f),.93f,.37f);
            Swallow(V(-2.431f,8.412f,22.816f),.87f,1.348f);
        }

        void Pergola(int s,float x,float z,float length)
        {
            var p=Side(s,x,z);
            var n=left*s;
            var top=p+up*2.644f;
            for(int a=-1;a<=1;a+=2)
            {
                var foot=p+n*(a*.963f);
                var beam=top+n*(a*.963f);
                Box(beam,.173f,.185f,length+.43f,OakBrown,Finish.Timber);
                for(int i=0;i<=3;i++)
                {
                    var q=foot+forward*(length*(i/3f-.5f));
                    PoolShade(q,.814f,.874f,.69f);
                    Box(q+up*.241f,.458f,.499f,.45f,0xb4937f);
                    Box(q+up*.52f,.513f,.126f,.514f,Capstone);
                    Box(q+up*1.577f,.186f,2.019f,.187f,0x814833,Finish.Timber);
                    Box(q+up*2.49f,.311f,.156f,.316f,Brass,Finish.Brass);
                    Bar(q+up*1.99f,q+up*2.574f-n*(a*.58f),.089f,.083f,Maple);
                    if(i==3)continue;
                    var start=q+up*2.673f+n*(a*.097f);
                    var end=start+forward*(length/3f);
                    Garlands(start,end,.247f,.667f,3);
                    if(a<0)continue;
                    for(int j=0;j<3;j++)
                    {
                        var t=(j+.498f)/3;
                        Grape(Vector3.Lerp(start,end,t)-up*R(.391f,.561f)+n*.024f);
                    }
                    if(i==1)
                    {
                        Lantern((start+end)*.5f-n*1.043f,.836f);
                        GardenSeat(s,x+.218f,z);
                    }
                    else Trough(s,x-.269f,q.z+length/6,1.862f,i==0?8:6,false);
                }
            }
            for(int i=0;i<=12;i++)
            {
                var q=top+forward*(length*(i/12f-.5f))+up*.108f;
                Box(q,2.829f,.172f,.136f,0xb16c43,Finish.Timber);
                for(int j=0;j<3;j++)
                {
                    var knot=q+n*(.873f*(j-1))+up*.126f;
                    Crown(knot,V(.715f,.298f,.614f),Pick(0x739c34,0x95ac39,0x5c8e3b),1,8);
                }
            }
        }

        void VineyardRow(int s,float x,float start,float end,int bays)
        {
            Vector3 Post(int i)
            {
                float z=Mathf.Lerp(start,end,i/(float)bays);
                return V(x*s,TownHeight(x,z)-.145f,z);
            }
            for(int i=0;i<=bays;i++)
            {
                var a=Post(i);
                Bar(a,a+up*1.992f,.136f,.127f,OakBrown);
                if(i==bays)continue;
                var b=Post(i+1);
                var inset=(b-a).normalized*.053f;
                Bar(a+inset+up*.971f,b-inset+up*.971f,.074f,.071f,Maple);
                Bar(a+inset+up*1.786f,b-inset+up*1.786f,.064f,.086f,OakBrown);
                var p=(a+b)*.5f;
                Crown(p+up*1.529f,V(.644f,.733f,1.323f),Pick(0x63832e,0x819d32,0x9eb534),1,9);
                for(int j=0;j<4;j++)
                {
                    var q=Vector3.Lerp(a,b,(j+.5f)/4)+left*(s*.614f);
                    Bunch(q+up*.123f,R(.417f,.734f),j==0?5:4,0xe6eba5);
                    Trailer(q+up*1.516f,.964f,R(.647f,1.039f),3,PI*.5f+.166f*Sin((i*4+j)*2.031f));
                }
                if(x<10 && i%2==0) Grape(p+left*(s*.572f)+up*.937f);
            }
        }

        void Cask(Vector3 p,float radius,float h,bool grounded=true)
        {
            if(grounded)PoolShade(p,radius*1.732f,radius*1.906f,.71f);
            void Band(float y,float z,float bottom,float top,int hue,Finish k)
                =>Lathe(p+up*(y*h),p+up*(z*h),radius*bottom,radius*top,hue,k,12);
            int shade=Pick(0x99542e,0xb26d41,0xa85e31);
            Band(0,.438f,.817f,.98f,shade,Finish.Timber);
            Band(.438f,.621f,.98f,.98f,shade,Finish.Timber);
            Band(.622f,.973f,.981f,.819f,shade,Finish.Timber);
            Band(.027f,.086f,.873f,.889f,Pewter,Finish.Cloth);
            Band(.261f,.32f,.964f,.976f,Pewter,Finish.Cloth);
            Band(.676f,.742f,.989f,.95f,Pewter,Finish.Cloth);
            Band(.912f,.985f,.89f,.872f,Pewter,Finish.Cloth);
            Band(.985f,.998f,.744f,.717f,0xbb8353,Finish.Timber);
        }

        void Delivery(int s,float x,float z)
        {
            var p=Side(s,x,z);
            PoolShade(p,1.831f,2.104f,.71f);
            Box(p+up*.668f,1.343f,.146f,2.094f,0x8b5233,Finish.Timber);
            var pivot=p+up*.639f;
            Bar(pivot+right*.975f,pivot-right*.975f,.133f,.132f,Pewter,Finish.Cloth);
            for(int a=-1;a<=1;a+=2)
            {
                var end=right*a;
                var wheel=pivot+end*.827f;
                Arch(wheel,forward,up,.487f,.586f,0,Tau,.134f,OakBrown,Finish.Timber,12);
                Arch(wheel,forward,up,.586f,.644f,0,Tau,.139f,Pewter,Finish.Cloth,12);
                for(int i=0;i<5;i++)
                {
                    var d=up*Cos(i*PI/5)+forward*Sin(i*PI/5);
                    Bar(wheel-d*.517f,wheel+d*.517f,.063f,.061f,Maple);
                }
                Lathe(wheel-end*.178f,wheel+end*.197f,.147f,.142f,Brass,Finish.Brass);
                Box(p+end*.637f+up*.91f,.081f,.349f,2.148f,Maple,Finish.Timber);
                Box(p+forward*(a*1.013f)+up*.941f,1.209f,.388f,.089f,0xbf7943,Finish.Timber);
                var q=p+end*.441f+forward*.967f;
                Bar(q+up*.643f,q+up*.88f+forward*1.197f,.073f,.089f,OakBrown);
                Bar(q,q+up*.676f,.094f,.091f,OakBrown);
                Cask(p+forward*(a*.459f)+up*.736f,.427f,a>0?1.23f:1.094f,false);
            }
        }

        void WinePress(int s,float x,float z)
        {
            var p=Side(s,x,z);
            var n=left*s;
            PoolShade(p,1.831f,2.319f,.683f);
            Box(p+up*.094f,1.945f,.249f,2.624f,0xbca594);
            Box(p+up*.321f,1.822f,.261f,2.431f,OakBrown,Finish.Timber);
            Cask(p+up*.453f,.931f,.951f,false);
            Box(p+up*2.461f,.381f,.327f,2.658f,Maple,Finish.Timber);
            for(int k=-1;k<=1;k+=2)
            {
                var q=p+forward*(k*1.088f);
                Box(q+up*1.394f,.326f,2.376f,.277f,Maple,Finish.Timber);
                for(int i=0;i<2;i++) Box(q+up*(.528f+1.649f*i),.366f,.097f,.318f,Pewter,Finish.Cloth);
            }
            Lathe(p+up*1.347f,p+up*1.536f,.74f,.734f,0xbc7442,Finish.Timber,12);
            Lathe(p+up*1.524f,p+up*2.963f,.113f,.119f,Pewter,Finish.Cloth,8);
            for(int j=0;j<8;j++)
            {
                var q=p+up*(1.58f+j*.093f);
                Lathe(q,q+up*.052f,.167f,.156f,0x8d6345,Finish.Timber,8);
            }
            Arch(p+up*2.856f,right,forward,.659f,.751f,0,Tau,.14f,OakBrown,Finish.Timber,12);
            for(int j=0;j<3;j++)
            {
                var axis=XZ(j*PI/3);
                Bar(p+up*2.847f-axis*.67f,p+up*2.847f+axis*.67f,.087f,.091f,Brass,Finish.Brass);
            }
            Box(p+n*.96f+up*.891f,.526f,.119f,.168f,Brass,Finish.Brass);
            Cask(p+n*1.36f,.277f,.608f);
            for(int i=0;i<4;i++)Grape(p+V(-s*.144f,2.205f,-.872f+i*.257f));
        }


        // 庄园主屋的折线屋顶、成排暖窗、木廊和钟楼在低角度下仍有清楚的前后关系。
        void Manor()
        {
            const int wine=0x953849, beam=0x653e36,ash=0xd3b49e;
            var p=Side(1,8.327f,22.38f);
            PoolShade(p+right*1.231f,3.154f,10.217f,.71f);
            var center=p+right*3.582f;
            void Floor(float y,float x,float h,float z,int color,Finish m=Finish.Stone)
                =>Box(center+up*y,x,h,z,color,m);
            Floor(.78f,7.244f,1.67f,14.96f,0xaa9689);
            Floor(2.239f,7.164f,3.08f,14.831f,ash);
            Floor(.799f,7.436f,.247f,15.13f,Capstone);
            Floor(3.694f,7.426f,.302f,15.116f,beam,Finish.Timber);
            Floor(5.222f,7.345f,2.936f,15.09f,0xffe0b1,Finish.Cloth);
            Floor(6.549f,7.736f,.247f,15.59f,beam,Finish.Timber);
            Floor(6.823f,8.082f,.264f,15.71f,wine,Finish.Roof);
            Floor(9.218f,4.474f,.216f,12.281f,0xb3464d,Finish.Roof);
            void HipRoof(float y0,float y1,float x0,float x1,float z0,float z1,int color)
            {
                for(int a=-1;a<=1;a+=2)
                {
                    Vector3 Q(int i,int j,bool top)=>
                        center+V(i*(top?x1:x0),top?y1:y0,j*(top?z1:z0));
                    solid.Quad(Q(a,-1,false),Q(a,1,false),Q(a,1,true),Q(a,-1,true),color,Finish.Roof,right*a);
                    solid.Quad(Q(-1,a,false),Q(1,a,false),Q(1,a,true),Q(-1,a,true),color,Finish.Roof,forward*a);
                    for(int j=-1;j<=1;j+=2) Bar(Q(a,j,false),Q(a,j,true),.168f,.137f,0xad5245);
                }
            }
            HipRoof(6.89f,9.255f,3.974f,2.089f,7.872f,5.933f,wine);
            HipRoof(9.226f,10.489f,2.241f,.063f,6.027f,3.624f,0xa3373c);
            Floor(10.534f,.262f,.193f,7.718f,beam,Finish.Timber);
            for(int j=-2;j<=2;j++)
            {
                var a=p+forward*(j*2.739f);
                if(j==0) Entry(a+up*.906f,left,0x774439,beam);
                else Pane(a+up*1.317f,left,1.372f,1.839f,true,true,beam,6);
                Pane(a+up*4.476f+left*.098f,left,1.396f,1.611f,j%2==0,true,beam,7);
                if(j%2==0)
                {
                    var d=a+up*7.149f+right*.438f;
                    Box(d+right*.261f+up*.501f,1.657f,1.163f,1.633f,0xf8dab7,Finish.Cloth);
                    Pane(d+left*.583f,left,.98f,.967f,true,false,beam,0);
                    solid.Triangle(d+V(-.561f,1.072f,-.819f),d+V(-.561f,1.971f,0),d+V(-.561f,1.072f,.819f),
                        0xffde9a,Finish.Cloth,left);
                    for(int k=-1;k<=1;k+=2)
                    {
                        var slope=forward*k-up;
                        Block(d+V(.311f,1.554f,k*.524f),slope*1.146f,(up+forward*k)*.093f,
                            right*2.018f,0x6b3644,Finish.Roof);
                    }
                }
            }
            for(int j=0;j<6;j++)
            {
                var a=p+forward*((j-2.5f)*2.739f)+left*.146f;
                Box(a+up*5.18f,.191f,2.779f,.158f,beam,Finish.Timber);
                var column=a+left*1.183f;
                Box(column+up*.581f,.512f,1.15f,.514f,0xb6a396);
                Box(column+up*1.17f,.603f,.184f,.619f,Capstone);
                Box(column+up*2.411f,.257f,2.314f,.238f,beam,Finish.Timber);
                Box(column+up*3.517f,.514f,.103f,.499f,Brass,Finish.Brass);
                if(j==5)continue;
                for(int k=-1;k<=1;k+=2)
                {
                    var q=column+forward*((k+1)*1.37f);
                    Bar(q+up*2.922f,q+up*3.644f-forward*(k*.691f),.148f,.139f,Maple);
                }
                Garlands(column+left*.148f+up*3.87f,column+left*.148f+up*3.87f+forward*2.739f,.321f,.709f,3);
                if(j==2) continue;
                Lantern(column+up*3.619f+forward*1.353f,.791f);
            }
            Box(p+up*.329f+left*.849f,1.64f,.674f,14.19f,0xad988e);
            Box(p+up*.784f+left*.879f,1.827f,.232f,14.27f,Capstone);
            Box(p+up*3.712f+left*1.268f,.432f,.253f,14.53f,beam,Finish.Timber);
            Block(p+up*4.031f+left*.981f,V(1.939f,.444f,0),V(-.049f,.19f,0),forward*14.978f,
                wine,Finish.Roof);
            for(int i=0;i<5;i++)
                Box(p+left*(2.941f-i*.307f)+up*(.087f+i*.179f),.328f,.182f,2.07f,Capstone);
            var flank=center+right*2.039f+back*7.537f;
            Pane(flank+up*4.393f,back,1.137f,1.592f,false,true,beam,7);
            Pane(flank+up*1.394f+forward*.112f,back,1.269f,1.812f,true,true,beam,0);
            for(int j=-1;j<=1;j+=2)
            {
                var corner=flank+right*(j*1.264f)+back*.079f;
                Bar(corner+up*3.734f,corner+up*6.555f,.161f,.146f,beam);
                Bar(corner+up*5.45f,corner+up*6.456f-right*(j*.813f),.13f,.127f,beam);
            }
            // 玻璃钟室用立体铜针，只在面向湖面的两个完整外墙上安装钟盘。
            var tower=p+right*2.191f+back*7.116f;
            void Line(float a,float b,float r,float w,int tint,Finish k=Finish.Stone)
                =>Lathe(tower+up*a,tower+up*b,r,w,tint,k,8,PI/8);
            Line(.031f,3.537f,2.186f,2.109f,ash);
            Line(3.544f,3.902f,2.213f,2.397f,beam,Finish.Timber);
            Line(3.891f,8.123f,2.204f,2.204f,Plaster,Finish.Cloth);
            Line(8.094f,8.513f,2.367f,2.545f,beam,Finish.Timber);
            Line(8.509f,8.683f,2.563f,2.564f,Brass,Finish.Brass);
            Line(8.682f,9.494f,2.715f,1.438f,0x235465,Finish.Roof);
            Line(9.475f,10.918f,1.476f,.702f,0x386b74,Finish.Roof);
            Line(10.91f,12.812f,.707f,.07f,0x22536b,Finish.Roof);
            Line(12.709f,13.919f,.083f,.072f,Brass,Finish.Brass);
            Pennon(tower+up*13.82f,back,1.832f,0xaf484a);
            for(int i=0;i<8;i++)
            {
                var axis=XZ(Tau*(i+.5f)/8);
                Bar(tower+axis*2.188f+up*3.831f,tower+axis*2.188f+up*8.243f,.116f,.128f,beam);
                var n=XZ(Tau*i/8);
                if(n.x>.11f || n.z>.12f)continue;
                var q=tower+n*2.046f;
                Pane(q+up*1.421f,n,.997f,1.368f,true,true,beam,6);
                Pane(q+up*4.21f,n,.884f,1.482f,true,true,beam,0);
                if(i==4)continue;
                var clock=q+up*6.963f+n*.056f;
                var u=Cross(n,up);
                Lathe(clock-n*.143f,clock+n*.104f,.792f,.792f,0xffdea1,Finish.Light,16);
                Arch(clock,u,up,.728f,.871f,0,Tau,.316f,Brass,Finish.Brass,16);
                var pivot=clock+n*.148f;
                for(int k=0;k<12;k++)
                {
                    var arm=u*Cos(k*Tau/12)+up*Sin(k*Tau/12);
                    Bar(pivot+arm*.555f,pivot+arm*.701f,.042f,.052f,beam);
                }
                Bar(pivot,pivot+up*.523f+u*.149f,.057f,.056f,beam);
                Bar(pivot,pivot+u*.384f-up*.101f,.066f,.071f,beam);
            }
        }

        void Grape(Vector3 p)
        {
            Lathe(p+up*.16f,p-up*.28f,.021f,.014f,0x596735,Finish.Bark,5);
            for(int i=0;i<3;i++)
            {
                int grapes=i==0?4:i==1?3:1;
                for(int j=0;j<grapes;j++)
                {
                    var q=p-up*(i*.109f)+XZ(Tau*j/grapes+.5f*i)*(grapes-1)*.037f;
                    int hue=Pick(0x8457ad,0x674392,0xa567bd);
                    Lathe(q+up*.096f,q,0,.09f,hue,Finish.Cloth,5,0,false);
                    Lathe(q,q-up*.079f,.09f,0,Shade(hue,.83f),Finish.Cloth,5,0,false);
                }
            }
        }
    }
}
