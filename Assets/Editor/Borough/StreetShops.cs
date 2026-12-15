using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        void Eaves(Vector3 p,string house)
        {
            bool inn=house=="Mondstadt_Tavern", blue=house=="Mondstadt_House_Teal";
            Vector3 front=left*Sign(p.x);
            Vector3 P(float x,float h,float z) => p+front*x+up*h+forward*z;
            float width=inn?3.73f:blue?1.96f:2.36f;
            float depth=inn?2.77f:blue?2.78f:2.24f;
            int blossom=inn?3:blue?15:12;
            PoolShade(V(p.x,Walk,p.z),4.38f,width*1.55f,.56f);
            float sill=blue?3.00f:inn?2.92f:4.22f;
            // 屋檐、阳台与窗下三处高差分开安排，保留正门和拱窗轮廓。
            for(int s=-1;s<=1;s+=2)
            {
                var a=P(depth,sill,s*width*.96f);
                var b=P(depth,sill,s*width*(inn?.46f:.12f));
                Bar(a-front*.41f,a,.135f,.16f,0x765045);
                Garlands(a,b,.19f,.77f,blossom);
                if(s==1 || inn)
                {
                    float height=blue?5.38f:5.61f;
                    var corner=P(depth-.11f,height,width*s*.97f);
                    Trailer(corner,1.23f,1.97f,blossom,PI*.5f);
                    Garlands(corner,corner-front*2.84f,.32f,.91f,blossom);
                }
                for(int i=0;i<4;i++)
                {
                    var q=P(depth+R(.014f,.21f),.016f,s*width+R(-.52f,.43f));
                    Bunch(q,R(.43f,.9f),Pick(5,6,7),0xffffff,2);
                }
            }
            if (inn || (!blue && segment==1))
                TavernSign(P(depth-.36f,4.14f,-width*.81f),front,inn);
        }

        // 圆形铜框的木招牌。两枚吊扣挂于铸铁挑臂，下方的杯盏和花瓣靠实体剪影辨认。
        void TavernSign(Vector3 p,Vector3 front,bool cup)
        {
            var end=p+front*1.98f;
            Bar(p-front*.37f,end,.083f,.092f,Pewter,Finish.Cloth);
            Bar(p-up*.71f-front*.26f,p+front*.91f,.069f,.068f,Pewter,Finish.Cloth);
            Kite(end,front*.155f,up*.183f,back*.12f,Brass);
            for(int i=-1;i<=1;i+=2)
            {
                var pin=p+front*(1.23f+i*.274f);
                Bar(pin,pin-up*.49f,.038f,.038f,Pewter,Finish.Cloth);
            }
            var q=p+front*1.23f-up*.88f;
            Lathe(q+forward*.067f,q+back*.067f,.572f,.572f,cup?0x884546:0x325e69,Finish.Cloth,20);
            Arch(q,right,up,.505f,.59f,0,Tau,.162f,Brass,Finish.Brass,20);
            Arch(q,right,up,.447f,.465f,0,Tau,.149f,0xf3d496,Finish.Brass,20);
            q+=back*.085f;
            const int cream=0xffe1a7;
            if(segment==4)
            {
                // 庄园换上带叶的葡萄纹章。
                for(int i=0;i<3;i++)
                for(int j=0;j<=i;j++)
                {
                    var u=q+V((j-.5f*i)*.157f,.137f*i-.25f,0);
                    Lathe(u,u+back*.027f,.071f,.062f,cream,Finish.Brass,8);
                }
                Kite(q+V(.087f,.224f,0),V(.117f,.07f,0),V(-.018f,.063f,0),back*.036f,cream);
                Bar(q+up*.126f,q+V(-.11f,.301f,0),.027f,.021f,cream,Finish.Brass);
            }
            else if(cup)
            {
                Arch(q+V(-.04f,.04f,0),right,up,.01f,.235f,PI,Tau,.018f,cream,Finish.Brass,11);
                Arch(q+V(.18f,-.029f,0),right,up,.076f,.112f,-PI*.61f,PI*.63f,.017f,cream,Finish.Brass,10);
                Box(q+V(-.047f,-.24f,0),.459f,.047f,.022f,cream,Finish.Brass);
                for(int i=-1;i<=1;i+=2)
                {
                    var f=q+V(.066f*i-.04f,.109f,0);
                    Sweep(new[] {f,f+V(-.035f,.064f,0),f+V(.02f,.134f,0),f+V(-.014f,.219f,0)},
                          new[] {.014f,.023f,.021f,.005f},cream,Finish.Brass,4);
                }
            }
            else
            {
                for(int i=0;i<6;i++)
                {
                    var d=XY(Tau*i/6);
                    Kite(q+d*.21f,d*.147f,Cross(d,back)*.081f,back*.05f,cream);
                }
            }
        }

        void Merchant(Vector3 p,Vector3 front,Vector3 across)
        {
            PoolShade(p,1.54f,2.42f,.66f);
            var lip=p+front*.925f+up*2.09f;
            Garlands(lip-across*1.29f,lip+across*1.29f,.089f,.39f,15);
            for(int i=-1;i<=1;i+=2)
            {
                var pick=p+front*.99f+across*i*.805f;
                FruitBox(pick,i==1?0xe05f37:0xf3ae41);
            }
        }

        void FruitBox(Vector3 p,int fruit)
        {
            PoolShade(p,.8f,.86f,.52f);
            Box(p+up*.172f,.57f,.31f,.68f,0x7d4938,Finish.Timber);
            for (int s=-1;s<=1;s+=2)
            {
                Box(p+V(.302f*s,.311f,0),.058f,.129f,.716f,0xb88152,Finish.Timber);
                Box(p+V(0,.31f,.354f*s),.63f,.129f,.054f,0xcf9857,Finish.Timber);
            }
            for (int row=-1;row<=1;row++)
            for (int col=-1;col<=1;col++)
            {
                var a=p+V(.18f*row,.384f+R(0,.039f),.212f*col);
                Boulder(a,V(.095f,.094f,.101f),Shade(fruit,R(.9f,1.1f)),Finish.Cloth,5,.035f);
                if(Chance(.44f)) Bunch(a+up*.062f,.118f,1,0x79a748,1);
            }
        }

        void MillGallery(Vector3 p)
        {
            PoolShade(p,4.68f,4.38f,.68f);
            // 外廊顶面低于风车现有叶片的最低点，随风转动时也不穿过栏杆。
            for (int i=0;i<14;i++)
            {
                Vector3 a=XZ(Tau*i/14), b=XZ(Tau*(i+1)/14);
                var start=p+up*3.79f;
                var post=start+a*2.54f;
                Bar(start+a*1.72f,post,.124f,.159f,0x704538);
                Bar(start+a*1.92f-up*.74f,post,.104f,.104f,0x734634);
                Bar(post,start+b*2.54f,.176f,.171f,0x8b5942);
                Bar(post,post+up*.78f,.082f,.082f,0x704337);
                Bar(post+up*.78f,start+b*2.54f+up*.78f,.076f,.076f,0xb07950);
                solid.Quad(start+a*1.73f,start+b*1.73f,start+b*2.55f,post,0x89624d,Finish.Timber,up);
                if (a.x>-.43f) Garlands(post+.048f*a,start+b*2.57f,.08f,1.03f,3);
            }
            for(int i=0;i<15;i++)
            {
                var q=p+XZ(R(-.45f,1.9f))*R(2.21f,2.52f);
                int cell=Pick(4,6,8);
                Bunch(q,R(.55f,.97f),cell,cell==4?0x86ba48:0xffffff,3);
            }
            // 湖畔栏杆收住广场边缘，留出中央看水的空隙。
            for (int side=-1;side<=1;side+=2)
            {
                Box(V(19.1f*side,.58f,20),.51f,.66f,40,0xbabac2);
                Box(V(19.1f*side,.92f,20),.63f,.11f,40,0xe5d7bb);
                for(int j=0;j<10;j++)
                {
                    var q=V(19.1f*side,.92f,2+4*j);
                    Box(q,.78f,.56f,.78f,0xbdc0c7);
                    Box(q+up*.31f,.92f,.123f,.92f,0xf2dcbe);
                    Bunch(q-up*.64f+left*side*.54f,.93f,7);
                }
            }
        }

        void Fountain(Vector3 p)
        {
            PoolShade(p,4.07f,4.04f,.64f);
            // 原喷泉已有四束水柱，在中层池沿补一圈分段落水和飞沫。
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
            for(int i=0;i<3;i++) Swallow(p+V(-2.71f,5.51f+.69f*i,-1.9f+1.62f*i),.91f,2.69f*i);
        }

        void Vineyard(int s)
        {
            // 矮篱一带的蒲公英、紫穗与葡萄错开。路旁木棚沿行进方向开口，便于看见庄园和葡萄田。
            for (int j=0;j<10;j++)
            {
                int herb=Pick(6,7,8,9);
                float z=.75f+j*3.85f;
                for(int k=0;k<16;k++)
                {
                    var q=V(s*R(7.55f,8.36f),.222f,z+R(.01f,3.83f));
                    bool grass=Chance(.54f);
                    Bunch(q,R(.31f,.79f),grass?4:herb,grass?0x91be50:0xffffff,2);
                }
                Garlands(V(s*7.82f,1.054f,z),V(s*7.82f,1.054f,z+3.85f),R(.039f,.23f),.58f,12);
                if(j%3!=0) Butterfly(V(s*7.35f,1.22f,z+R(.8f,3.2f)),.139f);
            }
            float[] arches=s<0 ? new[] {10.44f,24.57f,34.3f} : new[] {6.2f,31.65f};
            foreach(float z in arches)
            {
                var p=V(s*6.61f,Walk,z);
                Vector3 P(float x,float y,float d) => p+V(x*s,y,d);
                for(int d=-1;d<=1;d+=2)
                {
                    for(int t=-1;t<=1;t+=2)
                    {
                        var q=P(.922f*t,0,1.84f*d);
                        PoolShade(q,.61f,.65f,.6f);
                        Box(q+up*1.59f,.137f,3.18f,.14f,0x7e4938,Finish.Timber);
                        Box(q+up*.214f,.293f,.43f,.29f,0xaba191);
                        Box(q+up*.466f,.26f,.086f,.23f,Brass,Finish.Brass);
                        Bar(q+up*2.47f,q+up*3.16f-forward*d*.76f,.106f,.092f,0x925435);
                        Bar(q+up*2.58f,q+up*3.12f+left*s*t*.51f,.085f,.082f,0x925435);
                        Bunch(q+forward*(d*.16f),.71f,Pick(5,7));
                    }
                    Box(P(.922f*d,3.21f,0),.186f,.207f,4.22f,0x7f4736,Finish.Timber);
                }
                for(int i=-3;i<=3;i++)
                {
                    var q=P(0,3.36f,i*.629f);
                    Box(q,2.62f,.154f,.148f,0x995b38,Finish.Timber);
                    Boulder(q,V(1.25f,.224f,.374f),Pick(0x648d3c,0x78a341),Finish.Leaf,6);
                    for(int j=0;j<3;j++)
                        Bunch(q+right*R(-.98f,.98f),.56f,1,0x84b941,2);
                    Grape(q+left*(s*R(.71f,1.13f))-up*.21f);
                }
                Garlands(P(-1.13f,3.38f,-1.92f),P(-1.13f,3.38f,1.92f),.174f,.67f,12);
                Garlands(P(-1.23f,3.41f,-1.99f),P(1.23f,3.41f,-1.99f),.214f,.66f,12);
            }
            // 远处的坡顶用几层果树带压住草地边界，仅在庄园出现。
            for(int j=0;j<9;j++)
            {
                var q=V(s*R(20.2f,23.4f),R(-1.33f,-.91f),4.61f+3.84f*j);
                Boulder(q,V(R(4.8f,5.7f),R(3.15f,4.47f),4.41f),0x739f54,Finish.Cliff,8);
                if(j%2==0)
                {
                    Crown(q+up*3.14f,V(2.82f,R(1.49f,2.06f),2.47f),Pick(0x619d57,0x508e54),1,18);
                    Crown(q+up*3.36f+right*(s*1.36f),V(2.48f,1.73f,2.41f),0x5da052,1,16);
                }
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
