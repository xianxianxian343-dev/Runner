using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        const int Limestone=0xb9c1cd, Capstone=0xe4dcc7;

        // 六瓣花窗只占拱柱本身，闸门净空和风之翼飞行走廊仍保持原宽。
        void FlowerGate(float z)
        {
            for(int s=-1;s<=1;s+=2)
            {
                var foot=V(s*5.27f,Walk,z);
                var front=V(s*5.27f,2.78f,z-1.21f);
                PoolShade(foot,1.92f,2.18f,.74f);
                Box(foot+up*.432f,1.82f,.186f,2.47f,0xa7aaba);
                Box(foot+up*.536f,1.84f,.047f,2.52f,Capstone);
                for(int i=-1;i<=1;i+=2)
                {
                    var pillar=front+right*(.696f*i);
                    Box(pillar-up*.295f,.115f,3.312f,.178f,Limestone);
                    Box(pillar+up*1.38f,.193f,.17f,.19f,Capstone);
                    Box(pillar-up*1.93f,.204f,.16f,.198f,Capstone);
                }
                Rosette(front,right,back,.61f);
                Kite(front-up*.94f,right*.12f,up*.28f,back*.102f,Brass);
                Kite(front+up*.94f,right*.12f,up*.28f,back*.102f,Brass);
                var start=V(s*6.18f,8.28f,z-1.26f);
                Garlands(start,start+left*(2.46f*s),.29f,1.01f,3);
                Trailer(start+back*.02f,1.11f,3.03f,12);
                Garlands(start,start+forward*2.22f,.17f,1.55f,12);
                var q=foot+back*1.36f;
                for(int i=0;i<7;i++)
                    Bunch(q+right*R(-.57f,.59f),R(.39f,.77f),Pick(5,6,7));
            }
        }

        void Rosette(Vector3 p,Vector3 axis,Vector3 face,float r)
        {
            Lathe(p-face*.1f,p+face*.042f,r,r,0x2e6879,Finish.Cloth,20);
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

        void Parapet(int s)
        {
            Dapple(V(7.18f*s,Walk,20),right*.61f,forward*20,.42f,true);
            for(int i=0;i<3;i++)
            {
                float z=10+i*10;
                var q=V(7.18f*s,1.31f,z);
                Box(q-up*.416f,.74f,1.33f,.93f,0xb2bbcb);
                Box(q+up*.23f,.854f,.161f,1.09f,Capstone);
                Box(q+up*.326f,.71f,.072f,.86f,0x867574);
                Lathe(q+up*.37f,q+up*.52f,.305f,.247f,0xc8c5b3);
                Lathe(q+up*.52f,q+up*.62f,.257f,.18f,Brass,Finish.Brass);
                Lathe(q+up*.62f,q+up*1.13f,.194f,.0f,0x4eaaab,Finish.Brass,6);
                var near=q+left*(.36f*s);
                for(int d=-1;d<=1;d+=2)
                {
                    var a=near+forward*d*.47f;
                    var b=near+forward*d*3.39f;
                    Box((a+b)*.5f+up*.047f,.33f,.16f,2.94f,0xb09578,Finish.Timber);
                    Garlands(a+up*.102f,b+up*.102f,.089f,.78f,15);
                    for(int j=0;j<8;j++)
                        Bunch(Vector3.Lerp(a,b,R(.04f,.95f))+up*.115f,R(.28f,.546f),Pick(6,7,8));
                }
            }
            for(int i=0;i<4;i++)
                Swallow(V(s*R(9.62f,13.11f),R(2.62f,5.74f),R(9.2f,31f)),R(.83f,1.23f),R(0,Tau));

            // 桥头外墙原先只有一层灰石，抬高两侧山墙轮廓并留下看湖的缺口。
            var p=V(s*9.98f,4.82f,1.62f);
            for (int j=-1;j<=1;j++)
            {
                var q=p+right*(j*2.47f);
                Garlands(q-right*1.16f,q+right*1.16f,.31f,R(.89f,1.82f),12);
                if(j==0) Rosette(q-up*2.08f,right,back,.826f);
            }
        }

        void LakeSail(Vector3 p,Vector3 x,Vector3 z)
        {
            // 帆面沿桅杆分片，弧度与缝边在网格中生成，旗尾的风动权重单独烘焙。
            Lathe(p+up*.34f,p+up*5.52f,.073f,.038f,0x79513d,Finish.Timber);
            var boom=p+up*1.28f;
            var axis=(z+x*.68f).normalized;
            var n=Cross(axis,up);
            Bar(boom-axis*1.74f,boom+axis*1.71f,.074f,.074f,0x9a613b);
            for(int side=-1;side<=1;side+=2)
            {
                var a=boom+axis*(side*.12f);
                var b=boom+axis*(side*1.61f);
                var c=a+up*(side<0?3.68f:2.83f);
                int tint=side<0 ? 0xffedc7 : p.x>0?0xe67549:0x36aaad;
                Vector3 Q(float t) => Vector3.Lerp(a,b,t)+n*(Sin(PI*t)*.28f);
                for(int i=0;i<6;i++)
                {
                    var u=Q(i/6f); var v=Q((i+1)/6f);
                    int color=i%2==0?tint:Shade(tint,.946f);
                    solid.Triangle(u,v,c,color,Finish.Cloth,n);
                    solid.Triangle(u,v,c,color,Finish.Cloth,-n);
                }
                Lathe(c,b,.019f,.018f,0x905c44,Finish.Timber,4);
            }
            Pennon(p+up*5.42f,axis,.77f,p.x>0?0xf08759:0x3eb7b1);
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
                Point(i==7?.84f:i/7f,false);
                if(i==0) continue;
                solid.Patch(id-2,id-1,id+1,id);
                solid.Patch(id-2,id-1,id+1,id,true);
            }
        }

        void WestWall(int s)
        {
            var inward=left*s;
            Dapple(V(s*7.89f,Walk,20),right*1.56f,forward*20,.61f,true);
            for(int j=0;j<5;j++)
            {
                var q=V(s*7.73f,4.64f,4+8*j);
                for(int i=-1;i<=1;i+=2)
                {
                    var a=q+forward*(i*3.73f);
                    Garlands(a,a-forward*i*1.54f,.203f,R(1.06f,2.52f),12);
                    if(Chance(.48f)) Trailer(a,.86f,3.47f,12,PI*.5f);
                }
                if(j==2) continue;
                // 新花窗居于原有两幅旗帜之间。下方让出长凳与横幅底座的位置。
                var basePoint=q-up*1.66f;
                Arch(basePoint,forward,up,.706f,.885f,0,PI,.231f,Limestone,Finish.Stone,10);
                Arch(basePoint+inward*.119f,forward,up,.682f,.725f,0,PI,.037f,0xf1d193,Finish.Brass,10);
                Lathe(basePoint-inward*.116f,basePoint+inward*.04f,.717f,.717f,0x344a69,Finish.Cloth,20);
                Box(basePoint-up*.671f,.084f,1.353f,1.399f,0x364b67,Finish.Cloth);
                for(int i=-2;i<=2;i++)
                {
                    var a=basePoint+forward*(.37f*i)+inward*.092f;
                    if(Abs(i)==2) Box(a-up*.72f,.173f,1.44f,.171f,Limestone);
                    else
                    {
                        Box(a-up*.672f,.043f,1.166f,.289f,0xedb763,Finish.Light);
                        Box(a-up*.599f+inward*.037f,.052f,.042f,.34f,Pewter,Finish.Cloth);
                    }
                }
                Box(basePoint-up*1.439f,.39f,.226f,1.79f,Capstone);
                Rosette(basePoint+up*.011f+inward*.103f,forward,inward,.482f);
                var shelf=basePoint-up*1.377f+inward*.243f;
                Garlands(shelf+forward*.819f,shelf-forward*.819f,.131f,.803f,15);
                for(int i=0;i<6;i++)
                    Bunch(shelf+forward*R(-.74f,.74f),R(.29f,.49f),Pick(6,7,8));
            }
            for (int i=1;i<=4;i++)
            {
                var a=V(7.73f*s,Walk,i*8);
                Box(a+up*2.36f,.71f,4.71f,.77f,Limestone);
                Box(a+up*.34f,.93f,.68f,1.12f,0x979fab);
                Box(a+up*.71f,.964f,.092f,1.29f,Capstone);
                Box(a+up*4.58f,.96f,.19f,1.15f,Capstone);
                Box(a+up*4.39f,.84f,.19f,.89f,0x9a9fab);
                Kite(a+inward*.37f+up*3.37f,forward*.224f,up*.592f,inward*.12f,0x58a5a4);
                Kite(a+inward*.38f+up*2.42f,forward*.101f,up*.19f,inward*.069f,Brass);
            }
            for(int j=0;j<70;j++)
            {
                float z=R(.46f,39.58f);
                var q=V(s*7.619f,.212f,z);
                Bunch(q,R(.24f,.69f),Pick(5,6,7,8));
            }
            // 门楼藏在两侧墙后，屋顶形成剪影，远处便能识别城防路段。
            WatchTower(V(s*11.59f,0,20+(s>0?.52f:-.58f)),s);
        }

        void WatchTower(Vector3 p,int s)
        {
            void Rise(float a,float b,float r,float w,int hue,Finish kind=Finish.Stone)
            {
                Lathe(p+up*a,p+up*b,r,w,hue,kind,10,PI*.1f);
            }
            Rise(.21f,6.32f,2.192f,1.98f,Limestone);
            Rise(6.31f,6.64f,2.01f,2.29f,0xaca9ad);
            Rise(6.64f,6.85f,2.36f,2.36f,Capstone);
            Rise(6.85f,9.34f,2.023f,2.023f,0xf1e1c9,Finish.Cloth);
            Rise(6.848f,7.021f,2.12f,2.11f,0x754936,Finish.Timber);
            Rise(9.115f,9.304f,2.082f,2.115f,0x734334,Finish.Timber);
            Rise(9.31f,9.58f,2.46f,2.49f,0x794735,Finish.Timber);
            Rise(9.58f,10.11f,2.51f,1.77f,0xb94b32,Finish.Roof);
            Rise(10.11f,13.96f,1.78f,.073f,0xd96043,Finish.Roof);
            Rise(10.09f,10.159f,1.835f,1.792f,0xca6141,Finish.Timber);
            Rise(9.55f,9.63f,2.52f,2.49f,0xdeb369,Finish.Brass);
            for(int i=0;i<10;i++)
            {
                var n=XZ(Tau*i/10);
                var q=p+n*1.952f+up*8.06f;
                var rib=XZ((i+.5f)*Tau/10);
                Bar(p+rib*2.03f+up*6.94f,p+rib*2.03f+up*9.31f,.148f,.145f,0x754738);
                Lathe(p+rib*1.773f+up*10.107f,p+rib*.163f+up*13.734f,.041f,.028f,0xad543e,Finish.Timber,4);
                if(n.x*s>.27f || n.z>.83f)continue;
                var u=Cross(n,up);
                var center=q+n*.024f;
                Block(center,u*.68f,up*1.24f,n*.081f,Pewter,Finish.Cloth);
                Block(center+n*.046f,u*.5f,up*1.115f,n*.068f,0xffca72,Finish.Light);
                Block(center+n*.106f,u*.063f,up*1.24f,n*.064f,0x9c6543,Finish.Timber);
                Block(center+n*.106f,u*.68f,up*.08f,n*.064f,0x9c6543,Finish.Timber);
                Block(center+n*.072f-up*.636f,u*.89f,up*.11f,n*.207f,0x6f4535,Finish.Timber);
                var arch=center+up*.58f;
                Arch(arch,u,up,.246f,.348f,0,PI,.133f,0x804635,Finish.Timber,7);
                Lathe(arch,arch+n*.054f,.249f,.247f,0xffca72,Finish.Light,12);
            }
            Rise(13.84f,15.47f,.046f,.039f,Brass,Finish.Brass);
            Rise(13.43f,13.89f,.29f,.18f,Brass,Finish.Brass);
            Pennon(p+up*15.37f,V(.91f,0,.414f),2.13f,0x32b898);
        }
    }
}
