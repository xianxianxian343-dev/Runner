using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        void Woodlands()
        {
            Meadow(-1);
            Meadow(1);
            switch (segment)
            {
                case 6: WhisperGate(); break;
                case 7: StarfallFord(); break;
                case 8: FireflyBirch(); break;
                case 9: Windrise(); break;
            }
        }

        // 林间道的黄铜六角风灯与越野木牌。吊环和顶部的帽檐都是真正的立体截面。
        void Lantern(Vector3 p,float size,int light=0xffdb78)
        {
            Vector3 a=p+up*.33f*size;
            Vector3 b=p+up*.82f*size;
            Lathe(p,a,.041f*size,.32f*size,0x534350,Finish.Timber,6);
            Lathe(a,b,.258f*size,.313f*size,light,Finish.Light,6);
            for(int i=0;i<6;i++)
            {
                Vector3 d=XZ(Tau*i/6);
                Bar(a+.265f*size*d,b+.316f*size*d,.034f*size,.034f*size,0x765038);
            }
            Lathe(b,p+up*1.12f*size,.413f*size,.07f*size,0x554053,Finish.Timber,6);
            Lathe(b,p+up*.862f*size,.418f*size,.406f*size,0xe7b957,Finish.Brass,6);
            Lathe(a-up*.05f*size,a,.32f*size,.33f*size,0xe7b957,Finish.Brass,6);
            Lathe(p+up*1.12f*size,p+up*1.35f*size,.076f*size,.076f*size,0x6f5139,Finish.Brass,6);
            Gleam(p+up*.58f*size+back*.35f*size,right*.78f*size,up*.86f*size,light,.42f,.37f);
        }

        void Waypoint(int s,float z, bool sign, int light=0xffdb78)
        {
            Vector3 p=Ground(s*4.99f,z,-.13f);
            solid.GroundShade(p,.93f,.84f,.48f);
            Vector3 arm=left*s;
            Box(p+up*1.51f,.218f,3.34f,.232f,0x704535,Finish.Timber);
            Box(p+up*.26f,.46f,.58f,.46f,0x90816e);
            Box(p+up*.62f,.32f,.11f,.32f,0xe9b457,Finish.Brass);
            Box(p+up*2.85f+arm*.38f,1.61f,.17f,.19f,0x794831,Finish.Timber);
            Bar(p+up*2.21f,p+up*2.84f+arm*.69f,.13f,.145f,0x9e6536);
            Lathe(p+up*3.14f,p+up*3.42f,.233f,0,0x4f6c62,Finish.Brass,4,PI*.25f);
            Lantern(p+arm*.963f+up*1.716f,.79f,light);
            if (!sign) return;
            Vector3 q=p+up*1.62f+back*.17f;
            Block(q,arm*1.12f,up*.396f,forward*.096f,0xa16839,Finish.Timber);
            solid.Triangle(q+arm*.54f+up*.198f,q+arm*.93f,q+arm*.54f-up*.198f,0xbb7b44,Finish.Timber,back);
            for(int i=-1;i<=1;i++)
            {
                Vector3 o=q+back*.061f+arm*i*.279f;
                Bar(o-arm*.08f+up*.136f,o+arm*.08f,.051f,.031f,0xffe7bc,Finish.Brass);
                Bar(o-arm*.08f-up*.136f,o+arm*.08f,.051f,.031f,0xffe7bc,Finish.Brass);
            }
            Trailer(p+up*3.03f+back*.16f,.71f,.79f,12);
        }

        void WhisperGate()
        {
            Oak(Ground(-6.61f,6.7f),8.6f,.86f);
            Oak(Ground(7.86f,10.46f),9.63f,1.01f);
            Oak(Ground(-6.17f,18.71f),10.19f,.93f);
            Oak(Ground(6.42f,22.45f),10.87f,1.18f);
            Oak(Ground(-8.82f,29.82f),8.93f,.74f,true);
            Oak(Ground(7.31f,34.32f),7.36f,.73f);
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<4;j++)
                    Oak(Ground(s*R(9.8f,13.6f),R(6,34)),R(5.73f,9.48f),R(.4f,.71f),j%2==0);
                for(int j=0;j<6;j++)
                {
                    float x=s*R(4.21f,5.13f),z=R(1.4f,38.6f);
                    for (int k=0;k<3;k++)
                        Mushroom(Ground(x+s*k*.26f,z+.31f*k),R(.19f,.51f));
                }
                Waypoint(s,s==1 ? 5.38f : 12.43f,true);
                Waypoint(s,s==1 ? 29.54f : 35.33f,false);
            }
            // 两株老树在高处交搭，留出滑翔镜头的净空。低垂的花藤与风灯仅靠近两侧。
            var branch = new[]
            {
                V(-6.2f,4.53f,18.78f), V(-4.86f,6.61f,19.25f), V(-3.94f,8.12f,19.93f),
                V(-1.22f,8.54f,20.46f), V(1.63f,8.75f,20.96f), V(4.31f,7.73f,21.46f),
                V(5.41f,6.41f,22.28f), V(6.31f,4.86f,22.47f)
            };
            Sweep(branch,new[]{.61f,.493f,.28f,.157f,.216f,.362f,.531f,.67f},0x805039);
            for(int i=1; i<7; i++)
                Crown(branch[i]+up*1.03f,V(1.92f,1.02f,1.84f),LeafColor());
            foreach(int i in new[]{1,6})
            {
                Vector3 hook=branch[i]+back*.33f;
                Trailer(hook,1.84f,2.39f,3);
                Lathe(hook,hook+down*1.47f,.027f,.027f,0x593d35,Finish.Timber,5);
                Lantern(hook+down*2.44f,.78f);
            }
            Swallow(V(7.73f,3.27f,28.87f),.89f,.74f);
        }

        void StarfallFord()
        {
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<8;i++)
                {
                    float z=2.5f+5*i;
                    float h=i==0 || i==7 ? 2.62f : 1.17f;
                    Vector3 p=V(3.82f*s,0,z);
                    Box(p+up*(h*.5f-.51f),.257f,h+1.16f,.27f,0x805035,Finish.Timber);
                    Box(p+up*h,.349f,.114f,.364f,0xffc458,Finish.Brass);
                    Lathe(p+up*h,p+up*(h+.33f),.237f,0,0x385563,Finish.Brass,4,PI*.25f);
                    for(int j=0;j<2;j++) Box(p+up*(.21f+j*.72f),.315f,.083f,.331f,0x473b3a,Finish.Timber);
                    if(i==0 || i==7)
                    {
                        Lantern(p+right*s*.52f+up*1.29f,.82f);
                        Box(p+right*s*.27f+up*2.42f,.986f,.139f,.15f,0x825738,Finish.Timber);
                    }
                    if(i==7) continue;
                    for (int j=0; j<2;j++)
                    {
                        var path=new Vector3[9];
                        var radii=new float[path.Length];
                        for(int k=0;k<path.Length;k++)
                        {
                            float t=k/8f;
                            path[k]=p+forward*5*t+up*(.522f+j*.47f-.16f*4*t*(1-t));
                            radii[k]=.051f;
                        }
                        Sweep(path,radii,j==1 ? 0xb68048 : 0x915631,Finish.Timber,6,.025f);
                    }
                }
                for(int j=0;j<4;j++) Oak(Ground(s*R(13.1f,16.5f),R(6,34)),R(5.5f,8.2f),.65f,j%2==0);
            }
            Falls(V(-9.51f,Pond,24.48f),6.6f,4.9f,.82f);
            Falls(V(9.88f,Pond,14.81f),4.17f,3.55f,-.65f);
            for(int s=-1; s<=1; s+=2)
            {
                // 通过河岸高度查找浅水带，重新调整岸线后不必手工移栽芦苇。
                for(int j=0;j<2;j++)
                    for(int i=0;i<31;i++)
                    {
                        float x=s*R(4.87f,11.63f);
                        float z=0;
                        while(z<9 && Bank(x,j==0?z:40-z)>Pond+.06f) z+=.13f;
                        if(j==1) z=40-z;
                        Vector3 q=V(x,Pond-.12f,z);
                        if(i%3==2) Boulder(q,V(.56f,R(.23f,.67f),.71f),0x819988,Finish.Cliff,6);
                        else Bunch(q,R(.81f,1.72f),i%2==0 ? 10:5);
                    }
                for(int i=0;i<24;i++)
                {
                    float x=R(6.21f,10.89f);
                    float z=R(5.65f,34.24f);
                    WaterGarden(s*x,z,R(.22f,.51f),i%4==1);
                }
                for(int i=0;i<8;i++)
                {
                    float x=R(6.63f,11.91f);
                    float z=R(5.67f,34.25f);
                    Butterfly(V(s*x,Pond+R(.51f,1.31f),z),.221f);
                }
            }
            Swallow(V(6.69f,1.48f,21.23f),.86f,1.71f);
            Swallow(V(7.25f,1.91f,21.72f),.77f,1.37f);
            Swallow(V(-7.33f,1.28f,12.02f),.83f,3.04f);
        }

        void FireflyBirch()
        {
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<12;i++)
                {
                    float z=i<6 ? 4.53f+i*5.86f+R(-.73f,.73f) : R(5,35);
                    float x=s*(i<6 ? R(5.52f,7.34f) : R(8.16f,11.37f));
                    Oak(Ground(x,z),R(7.94f,11.26f),R(.25f,.43f),true);
                }
                Waypoint(s,s==1? 7.4f : 19.5f,false,0x8dfff5);
                Waypoint(s,s==1? 23.91f : 34.15f,false,0x8dfff5);
                for(int i=0;i<5;i++)
                {
                    Vector3 p=Ground(s*R(4.66f,6.14f),3.4f+i*7.66f+R(-1.1f,1.1f));
                    CrystalField(p,R(.8f,2.11f));
                    for(int j=0; j<7; j++)
                    {
                        Vector3 q=p+V(s*R(-.3f,1.13f),R(.54f,2.16f),R(-1.19f,1.19f));
                        Gleam(q,right*.121f,up*.123f,0xbbffcf,.94f,R(.11f,7.11f),Finish.Float);
                    }
                }
            }
        }

        void Windrise()
        {
            Vector3 tree=Ground(-8.68f,27.62f);
            Oak(tree,11.76f,1.68f,false,true);
            Vector3 pivot=V(-6.53f,5.49f,24.33f);
            Vector3 tip=pivot+V(1.13f,.52f,0);
            Sweep(new[]{tree+up*3.31f,tree+V(.65f,4.63f,-1.54f),pivot+left*.91f,pivot,tip},
                new[]{.746f,.573f,.42f,.296f,.167f},0x735038);
            Crown(tip+up*.46f,V(1.49f,.81f,1.43f),0x8ab33f,0,26);
            Trailer(tip+up*.22f,.93f,1.53f,3);
            Swing(pivot,pivot.y-Bank(pivot.x,pivot.z)-.94f);
            Mill(Ground(10.28f,30.92f),.91f);
            Cottage(Ground(-12.47f,17.37f),1.04f,0xb74638);
            Cottage(Ground(12.84f,16.83f),.96f,0xb85439);
            Cottage(Ground(16.83f,24.13f),.81f,0x567285);
            OrchardFence(-5.04f,3.67f,7);
            OrchardFence(5.06f,5.96f,7);
            for(int i=0;i<4;i++)
                Swallow(V(-7.43f,2.17f+i*.38f,11.28f+i*2.46f),R(.79f,1.05f),i*.46f);
            for(int s=-1;s<=1;s+=2)
            {
                Waypoint(s,s==1?3.14f:31.37f,true);
                for(int i=0;i<241;i++)
                {
                    float x=s*R(5.07f,10.21f),z=R(3.13f,19.52f);
                    Bunch(Ground(x,z,-.053f),R(.96f,1.35f),11);
                }
            }
        }

        // 分两层水帘。岸石和苔藓形成轮廓，纵向 UV 驱动流线，底部白沫向水面扩散。
        void Falls(Vector3 p,float h,float w,float yaw)
        {
            Vector3 axis=XZ(yaw), n=Cross(up,axis);
            for(int i=-3;i<=3;i++)
            {
                float width=w*R(.24f,.37f);
                float offset=i*w*.27f;
                float rising=Abs(i)<2 ? h*.53f : h*R(.51f,.77f);
                Vector3 q=p+axis*offset-n*(Abs(i)<2 ? 2.28f:.29f);
                Boulder(q+up*rising*.66f,V(width,rising*1.26f,width*1.2f),0x7c8e90);
                Hedge(q+up*rising*1.79f,width);
                Trailer(q+up*rising*1.88f+n*width*.87f,width*1.86f,width*1.61f,2,yaw);
            }
            int cols=24;
            for (int j=0;j<=6;j++)
                for(int i=0;i<=cols;i++)
                {
                    float t=i/(float)cols, y=j/6f;
                    float ripple=Sin(i*1.784f);
                    float depth=.15f*ripple+.37f*(1-y)-y*y*y*.63f;
                    Vector3 q=p+axis*(w*(t-.5f)*(1+.17f*(1-y)))+up*h*(y-.01f)+n*depth;
                    float foam=Pow(1-y,4)+Pow(y,8)*.77f+Pow(2*Abs(t-.5f),7)*.59f;
                    int hue=Mix(0x2e9fc1,0x74e2e2,.47f+.39f*ripple);
                    int id=solid.DotAt(q,n,hue,Finish.Cascade,new Vector4(t*w,y*h,foam,0));
                    if(j*i>0) solid.Patch(id-cols-2,id-1,id,id-cols-1);
                }
            for(int i=0;i<23;i++)
            {
                Vector3 q=p+axis*R(-w*.61f,w*.61f)+n*R(-.23f,.91f);
                float r=R(.14f,.56f);
                Boulder(q,V(r,r*.44f,r),0xdefafb,Finish.Light,5);
                Gleam(q+up*.23f,axis*r*2,up*r*1.8f,0xa6edff,.21f,R(1,6));
            }
            for (int i=0;i<5;i++)
            {
                Vector3 q=p+axis*R(-w*.42f,w*.42f)+up*.013f;
                Arch(q,axis,n,.91f,1.015f,.24f,2.83f,.014f,0xafeeef,Finish.Light,15);
            }
        }

        void CrystalField(Vector3 p,float h)
        {
            for (int i=0;i<6;i++)
            {
                int c=i%3==0 ? 0x689eca : 0x68ddda;
                float k=i==0 ? h : h*R(.28f,.74f);
                Vector3 d=XZ(i*Tau/5);
                Vector3 a=i==0 ? p : p+d*R(.19f,.52f);
                Vector3 b=a+up*k+d*k*(i==0 ? .16f : .46f);
                Vector3 q=Vector3.Lerp(a,b,.76f);
                Lathe(a,q,k*.12f,k*.16f,c,Finish.Crystal,5);
                Lathe(q,b,k*.16f,0,Shade(c,1.21f),Finish.Crystal,5);
            }
            Gleam(p+up*h*.58f+back*.42f,right*h*.73f,up*h*.83f,0x53eefe,.29f,1.63f);
        }

        void Mill(Vector3 p,float size)
        {
            int wood=0x704039, ivory=0xffe4b6, red=0xc65038;
            solid.GroundShade(p,size*3.77f,size*3.77f,.65f);
            Lathe(p-up*2.31f*size,p+up*.24f*size,2.951f*size,2.663f*size,0x988b81,Finish.Stone,16);
            Box(p+V(0,1.31f,-2.51f)*size,1.453f*size,2.57f*size,.24f*size,wood,Finish.Timber);
            Box(p+V(0,1.25f,-2.67f)*size,1.237f*size,2.24f*size,.183f*size,0x985e3e,Finish.Timber);
            for(int j=-3;j<=3;j++)
                Box(p+V(j*.17f,1.23f,-2.77f)*size,.021f*size,2.12f*size,.028f*size,wood,Finish.Timber);
            Lathe(p+V(-.38f,1.18f,-2.78f)*size,p+V(-.38f,1.18f,-2.92f)*size,.096f*size,.082f*size,0xeccc74,Finish.Brass);
            for(int j=0;j<4;j++) Box(p+V(0,.163f+j*.16f,-3.73f+j*.26f)*size,
                (2.37f-.13f*j)*size,.189f*size,.356f*size,0xb6a99e);
            Vector3 tip=p+up*7.3f*size;
            Lathe(p-up*.66f,tip,2.53f*size,1.71f*size,ivory,Finish.Stone,16);
            for(int i=0; i<4; i++)
            {
                float h=i==0?.45f:i==1?3.2f:i==2?5.13f:7.16f;
                float r=2.56f-h*.103f;
                Vector3 b=p+up*h*size;
                Lathe(b,b+up*.132f*size,r*size,r*size,wood,Finish.Timber,16);
            }
            for(int i=0;i<12;i++)
            {
                Vector3 d=XZ(Tau*i/12);
                Vector3 x=Cross(up,d);
                Bar(p+d*2.46f*size,tip+d*1.76f*size,.136f*size,.14f*size,wood);
                Vector3 q=p+(up*4.17f+d*2.11f)*size;
                Block(q,x*.663f*size,up*1.12f*size,d*.17f*size,wood,Finish.Timber);
                Block(q+d*.099f*size,x*.524f*size,up*.937f*size,d*.073f*size,0xffc768,Finish.Light);
                Block(q+d*.151f*size,x*.052f*size,up*.937f*size,d*.038f*size,wood,Finish.Timber);
                Block(q+d*.151f*size,x*.543f*size,up*.052f*size,d*.038f*size,wood,Finish.Timber);
            }
            Lathe(tip,tip+up*.24f*size,2.42f*size,2.26f*size,wood,Finish.Timber,16);
            Lathe(tip+up*.23f*size,tip+up*3.61f*size,2.42f*size,.071f*size,red,Finish.Roof,16);
            Lathe(tip+up*3.51f*size,tip+up*4.29f*size,.174f*size,0,0xffc65f,Finish.Brass);
            Vector3 hub=p+V(0,6.53f,-2.66f)*size;
            Lathe(hub+forward*1.28f,hub+back*.13f,.37f*size,.37f*size,wood,Finish.Timber);
            Lathe(hub+back*.12f,hub+back*.31f,.311f*size,.176f*size,0xffc365,Finish.Brass);
            Vector4 spin=new Vector4(hub.x,hub.y,.46f,.34f);
            for(int j=0;j<4;j++)
            {
                Vector3 d=XY(Tau*j/4), x=Cross(forward,d);
                Block(hub+d*2.61f*size,x*.135f*size,d*5.41f*size,forward*.111f*size,wood,Finish.Rotor,spin);
                Block(hub+(d*3.21f+x*.614f)*size,x*1.069f*size,d*3.83f*size,forward*.047f*size,0xffefce,Finish.Rotor,spin);
                Block(hub+(d*3.21f+x*1.151f)*size,x*.066f*size,d*3.97f*size,forward*.111f*size,wood,Finish.Rotor,spin);
                for(int k=0;k<=5;k++)
                    Block(hub+(d*(1.31f+.76f*k)+x*.58f)*size,x*1.31f*size,d*.063f*size,forward*.091f*size,0xb67746,Finish.Rotor,spin);
            }
            for(int j=0;j<8;j++)
                Trailer(p+V(R(-1.74f,1.74f),3.16f,-2.26f)*size,size,1.36f*size,3);
        }
    }
}
