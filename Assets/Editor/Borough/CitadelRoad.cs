using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        // 街区五 · 西门。全城只在这里横跨一道主券。洞口中线高 9.25 米，
        // 两侧边线下也有 7.5 米净空；塔基和旗帜退进人行道，三条车道完整贯通。
        void CityRamparts()
        {
            const float gate=22.8f;
            Gatehouse(gate);
            for(int s=-1;s<=1;s+=2)
            {
                SideWall(s,gate);
                Moat(s);
                Herald(s,16.79f);
                CopperLamp(s,3.68f,5.22f);
                if(s>0) Chestnut(1,5.953f,5.335f,8.94f);
                Trough(s,5.152f,7.367f,3.049f,s<0?9:6);
                Trough(s,5.152f,11.007f,2.21f,8);
                Trough(s,5.429f,26.779f,1.824f,6,false);
                // 看台之后逐渐让石路转入树林，城墙在回望时仍有完整的背面。
                Chestnut(s,6.284f,s==1?29.93f:31.36f,5.876f);
                CopperLamp(s,s==1?33.14f:34.54f,5.184f,false);
                Trough(s,5.18f,36.948f,2.218f,7);
                for(int j=0;j<5;j++)
                {
                    float x=8.971f+(j%2)*4.324f,z=27.84f+j*2.274f;
                    var p=Side(s,x,z);
                    Pine(p,R(4.18f,7.22f));
                    PoolShade(p,1.65f,2.192f,.551f);
                    for(int i=0;i<17;i++)
                    {
                        var q=p+XZ(i*2.73f)*R(.61f,1.924f);
                        Bunch(q,R(.366f,.749f),i%2==0?5:7);
                    }
                }
                // 堡外远堡作为第二条轮廓线。
                WatchTower(Side(s,17.62f,33.63f),s);
            }
            Swallow(V(-2.19f,8.362f,11.47f),.973f,1.74f);
            Swallow(V(1.231f,7.957f,10.842f),1.08f,2.12f);
        }

        void Gatehouse(float z)
        {
            const float spring=3.64f,r=5.61f,crown=10.77f,thickness=3.31f;
            var p=V(0,spring,z);
            var face=p+back*(thickness*.5f);
            var rear=p+forward*(thickness*.5f);
            const int voussoir=0xe6cbaa;
            const int stone=0xaaa5a4;
            // 分段砌出整块拱腹和两面上墙。每个券石之间保留窄缝，背后另有深色衬底。
            Arch(p,right,up,r,r+.546f,0,PI,thickness,0xa7998f,Finish.Stone,26);
            for(int j=0;j<26;j++)
            {
                float t=j*PI/26,k=(j+1)*PI/26;
                var a=XY(t)*(r+.546f);var b=XY(k)*(r+.546f);
                var c=V(a.x,crown-spring,0);var d=V(b.x,crown-spring,0);
                solid.Quad(face+a,face+b,face+d,face+c,stone,Finish.Stone,back);
                solid.Quad(rear+a,rear+b,rear+d,rear+c,stone,Finish.Stone,forward);
                Arch(face+back*.106f,right,up,r+.063f,r+.574f,t+.0028f,k-.0028f,.266f,
                    Shade(voussoir,R(.93f,1.048f)),Finish.Stone,1);
            }
            Arch(face+back*.126f,right,up,r+.562f,r+.691f,0,PI,.362f,Capstone,Finish.Stone,26);
            Arch(face+back*.077f,right,up,r+.01f,r+.061f,0,PI,.349f,Brass,Finish.Brass,26);
            float top=crown-spring;
            Box(p+up*top,13.267f,.356f,3.827f,0xbbab98);
            Box(p+up*(top+.226f),13.611f,.147f,3.963f,Capstone);
            for(int i=-4;i<=4;i++)
            {
                var m=p+right*(i*1.481f)+up*(top+.478f)+back*1.32f;
                Box(m,1.081f,.643f,.887f,0xb1bcad);
                Box(m+up*.384f,1.133f,.132f,.976f,Capstone);
            }
            Rosette(face+up*6.591f+back*.48f,right,back,.941f);
            for(int s=-1;s<=1;s+=2)
            {
                var q=Side(s,6.106f,z);
                var n=left*s;
                PoolShade(q,1.672f,4.123f,.757f);
                Box(q+up*1.717f,1.013f,3.437f,thickness,stone);
                Box(q+right*(s*.449f)+up*5.201f,.856f,10.417f,thickness,stone);
                Box(q+up*.216f,1.369f,.464f,3.679f,0x927f75);
                Box(q+up*.568f,1.478f,.29f,3.874f,Capstone);
                Box(q+up*.842f,1.321f,.249f,3.654f,0xccbbaa);
                Box(q+up*3.29f,1.667f,.336f,3.927f,Capstone);
                Box(q+up*3.028f,1.377f,.231f,3.662f,0xc7ae93);
                Box(q+up*3.457f,1.721f,.113f,3.969f,Brass,Finish.Brass);
                Lantern(q+n*.563f+up*3.02f,.934f);
                var lintel=face+up*6.856f+back*.421f;
                Garlands(lintel+right*(s*1.269f),lintel+right*(s*5.437f),.513f,1.527f,3);
                // 塔前的长旗与门洞错开，飘动时也不会穿入拱石正面。
                var flag=Side(s,5.241f,z-3.051f,6.498f);
                Bar(flag+n*.892f,flag-n*2.784f,.082f,.102f,0x734e3d);
                Bar(flag-n*1.194f-up*.36f+forward*1.461f,flag-n*1.394f,.128f,.131f,OakBrown);
                Oriflamme(flag,s>0?0x237378:0x2b7c79);
            }
        }

        void Oriflamme(Vector3 p,int tint)
        {
            // 双燕尾垂旗的风动权重从挂杆向下平滑增长，徽记底部随面料同步摆动。
            float phase=p.x*.7f;
            int Index(float x,float h,int color,bool front)
            {
                float u=x*.664f;
                var q=p+V(u,-h,Sin(x*5.11f)*(.032f+h*.042f));
                var data=new Vector4(0,0,.043f*h,phase);
                return solid.DotAt(q,front?back:forward,color,Finish.Ribbon,data);
            }
            for(int i=0;i<8;i++)
            for(int j=0;j<8;j++)
            {
                float a=(i-4)*.25f,b=(i-3)*.25f;
                int shade=i==0 || i==7 || j==0?0xf0c66b:Shade(tint,1+.076f*Sin(i*4.18f));
                float Y(float x,int v)=>v*.431f+(v==8?Abs(x)*.749f:0);
                for(int f=0;f<=1;f++)
                {
                    bool dir=f==0;
                    int id=Index(a,Y(a,j),shade,dir);
                    Index(a,Y(a,j+1),shade,dir);
                    Index(b,Y(b,j+1),shade,dir);
                    Index(b,Y(b,j),shade,dir);
                    solid.Patch(id,id+1,id+2,id+3,dir);
                }
            }
            // 纹章铆在挂梁，悬于活动织物前，不跟随下摆扭曲。
            var seal=p+back*.269f-up*1.26f;
            Bar(seal+up*1.328f+forward*.237f,seal,.042f,.063f,Brass,Finish.Brass);
            Kite(seal,right*.206f,up*.724f,back*.135f,0xffdf97);
            for(int s=-1;s<=1;s+=2)
                Kite(seal+right*(s*.281f)-up*.273f,V(s*.254f,.422f,0),V(-s*.086f,.084f,0),back*.062f,0xffdf97);
            Kite(p+up*.231f,right*.137f,up*.292f,back*.096f,Brass);
        }


        void SideWall(int s,float z)
        {
            Vector3 Q(float x,float y,float dz=0)=>Side(s,x,z+dz,y);
            WatchTower(Q(8.018f,0),s);
            var p=Q(8.018f,0);
            PoolShade(p,2.94f,3.121f,.653f);
            // 低层用粗石垫脚，小窗开在上层，宽檐下面留一圈挑出的石托。
            Lathe(p,p+up*.529f,2.561f,2.423f,0x8d8079,Finish.Stone,10,PI*.1f);
            Lathe(p+up*.527f,p+up*.749f,2.468f,2.407f,Capstone,Finish.Stone,10,PI*.1f);
            Lathe(p+up*3.173f,p+up*3.496f,2.21f,2.209f,0xdfccad,Finish.Stone,10,PI*.1f);
            for(int i=0;i<10;i++)
            {
                var d=XZ(i*Tau/10);
                var axis=Cross(d,up);
                if(i%2==0)
                {
                    var c=p+d*2.046f+up*4.639f;
                    Block(c,axis*.35f,up*1.13f,d*.314f,0x696065);
                    Block(c+d*.121f,axis*.184f,up*.856f,d*.095f,0x333953,Finish.Cloth);
                    Block(c+d*.084f-up*.604f,axis*.54f,up*.132f,d*.343f,Capstone);
                }
                Block(p+up*6.028f+d*1.973f,axis*.395f,up*.732f,d*.424f,0xab9f90);
                if(i%2==1 && d.z<.41f)
                {
                    var f=p+up*6.686f+d*2.349f;
                    Garlands(f-axis*.779f,f+axis*.779f,.326f,1.418f,3);
                }
            }
            Box(Q(16,2.571f),15.442f,5.16f,1.887f,0xada7a2);
            Box(Q(16,.52f),15.442f,1.06f,2.152f,0x928881);
            Box(Q(16,1.091f),15.442f,.224f,2.336f,Capstone);
            Box(Q(16,5.18f),15.496f,.256f,2.231f,Capstone);
            for(int i=0;i<8;i++)
            {
                float x=10.517f+1.739f*i;
                Box(Q(x,5.673f,-.648f),1.131f,.734f,.786f,Limestone);
                Box(Q(x,6.118f,-.648f),1.226f,.142f,.938f,Capstone);
                if(i%2==0)
                {
                    Box(Q(x,2.786f,-.918f),.791f,4.816f,.953f,0xb8af9e);
                    Box(Q(x,4.708f,-.95f),1.004f,.249f,1.094f,0xe6d7bc);
                }
                else
                {
                    if(i%4==1)Rosette(Q(x,3.126f,-.96f),right,back,.738f);
                    else
                    {
                        for(int slit=-1;slit<=1;slit+=2)
                        {
                            var q=Q(x+slit*.451f,2.947f,-1.004f);
                            Box(q,.574f,1.692f,.166f,0x9a918a);
                            Box(q+back*.082f,.234f,1.355f,.126f,0x455067,Finish.Cloth);
                            Box(q+up*.932f,.766f,.182f,.409f,Capstone);
                            Box(q+down*.931f,.706f,.184f,.359f,Capstone);
                        }
                    }
                    var v=Q(x,5.206f,-1.242f);
                    Garlands(v-right*1.514f,v+right*1.514f,.491f,1.323f,3);
                }
            }
        }

        // 临水的长池和石廊不穿越人行道。几组浅色涟漪与鸢尾草区分水景和可行走路面。
        void Moat(int s)
        {
            var p=Side(s,10.231f,10.141f);
            Box(p+up*.18f,6.593f,.366f,15.146f,0x998c83);
            Box(p+up*.394f,6.677f,.079f,15.151f,0x439aa9,Finish.Pool);
            for(int j=-1;j<=1;j+=2)
            {
                Box(p+right*(j*3.46f)+up*.34f,.319f,.698f,15.707f,Limestone);
                Box(p+right*(j*3.46f)+up*.697f,.439f,.112f,15.86f,Capstone);
                Box(p+forward*(j*7.672f)+up*.349f,6.741f,.731f,.316f,Limestone);
                Box(p+forward*(j*7.67f)+up*.706f,6.745f,.142f,.403f,Capstone);
            }
            for(int i=0;i<7;i++)
            {
                var q=p+forward*((i-3)*2.175f);
                var lip=q+left*(s*3.444f);
                if(i%2==0)
                {
                    Lathe(lip+up*.642f,lip+up*1.052f,.312f,.218f,0x9e806b,Finish.Timber,8);
                    Lathe(lip+up*1.037f,lip+up*1.113f,.258f,.253f,Brass,Finish.Brass);
                    Bunch(lip+up*1.096f,.643f,7,0xffffff,3);
                    Trailer(lip+up*1.038f-left*(-s*.262f),.62f,.731f,3,PI*.5f);
                }
                var bank=q+right*(s*4.645f);
                Lathe(bank,bank+up*.254f,.557f,.631f,Capstone);
                Lathe(bank+up*.253f,bank+up*3.84f,.376f,.321f,0xd1c0aa);
                Lathe(bank+up*3.84f,bank+up*4.134f,.34f,.618f,Capstone);
                if(i<6)
                {
                    var origin=bank+up*4.137f+forward*1.0875f;
                    Arch(origin,forward,up,.809f,1.097f,0,PI,.611f,0xccb394,Finish.Stone,9);
                    Box(origin+up*1.174f,.886f,.289f,2.166f,Capstone);
                    Garlands(origin+up*1.203f+back*1.087f+left*(s*.374f),
                        origin+up*1.203f+forward*1.087f+left*(s*.374f),.283f,.853f,3);
                }
                var q0=q+up*.448f+right*R(-1.691f,1.824f);
                Arch(q0,right,forward,.491f,.51f,0,Tau,.018f,0xacdfd5,Finish.Pool,10);
                Lathe(q0,q0+up*.031f,.328f,.344f,0x74a04b,Finish.Leaf,9);
                Bunch(q0+up*.052f,.496f,i%2==0?6:9);
            }
        }

        void Herald(int s,float z)
        {
            var p=Side(s,5.847f,z);
            PoolShade(p,1.263f,1.279f,.66f);
            Box(p+up*.144f,1.35f,.291f,1.304f,0x938782);
            Box(p+up*.346f,1.229f,.144f,1.237f,Capstone);
            Box(p+up*.925f,.965f,1.063f,1.015f,0xb3a598);
            Box(p+up*1.509f,1.174f,.153f,1.188f,Capstone);
            Box(p+up*1.663f,.954f,.147f,.986f,Pewter,Finish.Cloth);
            var gem=p+up*2.511f;
            Lathe(p+up*1.76f,gem,0,.301f,0x37a89f,Finish.Crystal,6);
            Lathe(gem,p+up*3.472f,.301f,0,0x89f3da,Finish.Crystal,6);
            Rosette(p+up*.944f+back*.534f,right,back,.349f);
            for(int a=-1;a<=1;a+=2)
            {
                var q=gem+right*(a*.479f);
                for(int i=0;i<3;i++)
                {
                    var t=q+right*(a*.153f*i)+up*(.29f-.208f*i);
                    Kite(t,V(a*(.316f+.076f*i),.631f-.101f*i,0),V(a*.093f,-.137f,0),back*.136f,Brass);
                }
                Bar(p+up*1.749f,q,.119f,.106f,Brass,Finish.Brass);
            }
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
