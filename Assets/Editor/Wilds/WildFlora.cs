using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        // 图集内缩半个像素，避免线性采样漏出邻格。下缘锚定草根，上缘锚定藤条。
        void Card(Vector3 p, Vector3 x, Vector3 y, int cell, int color, Vector3 normal, float wind,
                  Finish kind=Finish.Grass, bool hanging=false)
        {
            float u0=(cell%4+.003f)*.25f, v0=(cell/4+.003f)*.25f;
            float u1=u0+.2485f, v1=v0+.2485f;
            if (Chance(.5f)) (u0,u1)=(u1,u0);
            x *= .5f;
            float low=hanging ? wind : 0, high=hanging ? 0 : wind;
            int i=plants.DotAt(p-x,normal,color,kind,new Vector4(u0,v0,low,0));
            plants.DotAt(p-x+y,normal,color,kind,new Vector4(u0,v1,high,0));
            plants.DotAt(p+x+y,normal,color,kind,new Vector4(u1,v1,high,0));
            plants.DotAt(p+x,normal,color,kind,new Vector4(u1,v0,low,0));
            plants.Patch(i,i+1,i+2,i+3);
        }

        void Bunch(Vector3 p,float h,int cell,int tint=0xffffff,int count=2)
        {
            float a=R(-.6f,.6f);
            for(int i=0;i<count;i++)
            {
                var x = XZ(a+i*PI/count)*h*R(.85f,1.22f);
                Vector3 v=up*h+XZ(R(0,Tau))*.07f*h;
                Card(p,x,v,cell,tint,(up+back*.4f).normalized,h*.077f,cell==9 ? Finish.Light : Finish.Grass);
            }
        }

        void Trailer(Vector3 p,float w,float h,int cell=12,float yaw=0)
        {
            var v = up*h;
            var x = XZ(yaw)*w;
            Card(p-v,x,v,cell,0xffffff,(up+back*.55f).normalized,.14f,Finish.Leaf,true);
        }

        // 沿冠缘散布不共面的枝叶，实体叶团负责遮光，稀疏的小叶剪影负责打散边界。
        void Crown(Vector3 p, Vector3 radii, int hue, int cell = 0, int sprays = 20)
        {
            bool crossing = Abs(p.x)-radii.x*1.13f<3.54f;
            if (crossing) p.y = Mathf.Max(p.y,7.31f+radii.y*1.32f);
            Boulder(p,radii,hue,Finish.Leaf,7,.119f);
            for(int i=0; i<sprays; i++)
            {
                float t=R(0,Tau), y=R(-.91f,.78f);
                Vector3 n=XZ(t)*Sqrt(1-y*y)+up*y;
                Vector3 q=p+Scale(radii,n)*R(.79f,1.03f);
                float w=radii.x*R(.48f,.91f);
                Vector3 x=XZ(R(-1.05f,1.05f))*w;
                Vector3 v=up*radii.y*R(.84f,1.49f)+XZ(t)*w*.25f;
                if (crossing || Abs(q.x)-w*.61f<3.58f) q.y=Mathf.Max(q.y,7.29f+v.y*.51f);
                int tone=Mix(hue,0xe1ff66,Mathf.Max(0,y*.42f));
                Card(q-.5f*v,x,v,cell,Shade(tone,R(.89f,1.16f)),n,.098f,Finish.Leaf);
            }
        }

        int LeafColor()
        {
            if(segment==8) return Pick(0x459c63,0x55ad6e,0x449779,0x44886e);
            if(segment==9) return Pick(0x71b640,0x68ac42,0x9fbd47,0x87bd4b);
            if(segment==10) return Pick(0x93ac68,0xc3b161,0xa8ab5a);
            if(segment>=11) return Pick(0x57946b,0x65976f,0x7cb98d);
            return Pick(0x69b044,0x88bf41,0x64b050,0x75b749,0x3a9b61);
        }

        void Oak(Vector3 p,float h,float girth, bool birch=false,bool landmark=false)
        {
            solid.GroundShade(p,girth*2.71f,girth*2.45f,.69f);
            float bend=R(-.71f,.71f)*girth;
            Vector3 tilt=V(bend,0,R(-.44f,.44f)*girth);
            Vector3 trunk=p+tilt+up*(h*.57f);
            int bark=birch ? 0xecdfc1 : Pick(0x86563c,0x795238,0x70503b,0x825839);
            var core=new[]
            {
                p-girth*up*.6f,
                p+up*girth*.73f,
                p-tilt*.57f+up*h*.27f,
                p+tilt*.51f+up*h*.43f,
                trunk,
                p+up*h*.84f+tilt*.92f
            };
            Sweep(core,new[]{girth*1.52f,girth,girth*.74f,girth*.69f,girth*.54f,girth*.27f},bark,Finish.Bark,landmark ? 13 : 9,.12f);
            if (!birch)
            {
                for(int j=0;j<6; j++)
                {
                    Vector3 dir=XZ((j+R(-.21f,.21f))*Tau/6);
                    float length=girth*R(2,4.1f);
                    if(p.x*dir.x<0) length=Mathf.Min(length,(Abs(p.x)-3.88f)/Abs(dir.x));
                    Vector3 q=p+dir*length;
                    q.y=Bank(q.x,q.z)-.073f;
                    Sweep(new[]{p+up*girth*.8f,p+dir*length*.44f+up*girth*.19f,
                        Vector3.Lerp(p,q,.78f)+up*girth*.11f,q},
                        new[]{girth*.62f,girth*.48f,girth*.26f,girth*.034f},bark,Finish.Bark,5,.09f);
                }
            }
            int hue=LeafColor();
            int n=landmark?8:birch?4:5;
            float phase=R(0,Tau);
            for(int j=0;j<n;j++)
            {
                Vector3 dir=XZ(phase+(j+R(-.17f,.17f))*Tau/n);
                Vector3 start=Vector3.Lerp(core[3],core[4],R(0,.99f));
                Vector3 tip=p+dir*(h*R(.21f,.39f)*(birch?.57f:1))+up*h*R(.67f,.91f);
                float spread=h*(birch ? R(.124f,.194f) : R(.205f,.283f));
                if(Abs(tip.x)-spread*1.13f<3.54f) tip.y=Mathf.Max(tip.y,7.36f+spread*.92f);
                Vector3 elbow=Vector3.Lerp(start,tip,.46f)+up*R(-.35f,.23f);
                if (Abs(elbow.x)<4.12f) elbow.y=Mathf.Max(elbow.y,7.97f);
                Vector3 wrist=Vector3.Lerp(elbow,tip,.57f)+Cross(dir,up)*girth*R(-1,1);
                if (Abs(wrist.x)<4.12f) wrist.y=Mathf.Max(wrist.y,7.79f);
                Sweep(new[]{start,elbow,wrist,tip},new[]{.48f*girth,.31f*girth,.19f*girth,.063f*girth},bark,Finish.Bark,6,.06f);
                int cell=birch?13:Chance(.57f)?0:1;
                Crown(tip,V(spread,spread*R(.52f,.73f),spread*.93f),Shade(hue,R(.91f,1.11f)),cell,landmark?31:17);
                if (j%2==0 && Abs(tip.x)>5.38f && (!birch || segment==8))
                {
                    Vector3 hook=tip-up*(spread*.36f)-forward*(spread*.53f);
                    Trailer(hook,spread*.79f,spread*R(.77f,1.37f),segment==8 || landmark?3:2,R(-.7f,.7f));
                }
            }
            Crown(p+tilt+up*h*.94f,V(h*.33f,h*.194f,h*.31f)*(birch?.71f:1),Shade(hue,1.08f),1,landmark?36:20);
        }

        // 枝梢长短交替，锯齿状外轮廓在较远的山坡上也能保持辨识度。
        void Pine(Vector3 p,float h)
        {
            int c=Pick(0x3d7971,0x357365,0x49906d,0x43856f,0x3f8e7c);
            Lathe(p-up*.22f,p+up*h*.71f,h*.042f,h*.022f,0x64483c,Finish.Bark,6,0,false);
            for (int j=0;j<4;j++)
            {
                float y=.19f+.167f*j;
                float r=h*(.21f-j*.033f);
                Vector3 a=p+up*(h*y), top=a+up*(.355f*h);
                var ring=new Vector3[14];
                for (int i=0; i<14;i++)
                {
                    float t=Tau*i/14+j*.42f;
                    float reach=i%2==0 ? 1.16f : .74f;
                    float shade=i%2==0 ? -.43f : .046f;
                    ring[i]=a+XZ(t)*(reach+.07f*Cos(t*4))*r+up*r*(shade+.12f*Sin(t*3));
                }
                for(int i=0;i<14;i++)
                {
                    Vector3 q=ring[i], b=ring[(i+1)%14];
                    int tone=Shade(c,.82f+.083f*j+.06f*Sin(i*4.52f));
                    solid.Triangle(q,top,b,tone,Finish.Leaf,q+b-a*2+up*r*.75f);
                    solid.Triangle(q,b,a+up*.12f*r,Shade(tone,.77f),Finish.Leaf,down);
                }
            }
        }

        void Hedge(Vector3 p,float radius)
        {
            solid.GroundShade(p,radius*1.56f,radius*1.46f,.53f);
            var size = V(1,.73f,.92f)*radius;
            Crown(p+up*radius*.29f,size,LeafColor(),1,13);
            if(radius<1.25f && Chance(.73f))
            {
                int cell=Pick(6,7,8);
                for(int i=0;i<4;i++)
                {
                    Vector3 q=p+XZ(R(0,Tau))*.49f*radius+up*radius*.81f;
                    Bunch(q,.51f*radius,cell,0xffffff,1);
                }
            }
        }

        void Mushroom(Vector3 p,float r)
        {
            int red=Pick(0xe85838,0xff7c3d,0xeb6852);
            solid.GroundShade(p,r*.78f,r*.78f,.36f);
            Vector3 top=p+V(.12f,1,0)*r;
            Lathe(p,top,r*.28f,r*.14f,0xffeac0,Finish.Stone,7);
            Lathe(top-up*r*.24f,top,r*.27f,r*.79f,0xffcf95,Finish.Stone,8);
            Lathe(top,top+up*r*.34f,r*.79f,r*.48f,red,Finish.Cloth,8);
            Lathe(top+up*r*.34f,top+up*r*.44f,r*.48f,.068f*r,Shade(red,1.13f),Finish.Cloth,8);
            for(int i=0;i<5;i++)
            {
                Vector3 q=top+XZ(i*Tau/5)*r*.52f+up*r*.287f;
                Boulder(q,V(.117f,.072f,.113f)*r,0xfff3c6,Finish.Cloth,4,.043f);
            }
        }

        void Butterfly(Vector3 p,float size)
        {
            float phase=R(.13f,6.28f);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 d=V(s,.35f,0).normalized;
                Vector3 tip=V(s,.42f,.093f)*size;
                Vector3 stem=V(0,.31f,.81f)*size;
                float u=.625f, v=.751f, w=u+s*.124f;
                int i=plants.DotAt(p-stem,d,0xffffff,Finish.Current,new Vector4(u,v,0,phase));
                plants.DotAt(p+stem,d,0xffffff,Finish.Current,new Vector4(u,v+.247f,0,phase));
                plants.DotAt(p+stem+tip,d,0xffffff,Finish.Current,new Vector4(w,v+.247f,size,phase));
                plants.DotAt(p-stem+tip,d,0xffffff,Finish.Current,new Vector4(w,v,size,phase));
                plants.Patch(i,i+1,i+2,i+3);
            }
        }

        void Meadow(int s)
        {
            bool wheat=segment==9;
            bool cool=segment==8;
            int bunches=Forest ? 244 : 151;
            for (int i=0;i<bunches;i++)
            {
                float z=R(.53f,39.47f);
                float x=s*(Forest ? R(3.66f,5.92f) : R(4.09f,6.06f));
                float g=R(.31f,.75f);
                if(Ford || Gorge)
                {
                    if(z>3.8f && z<36.2f) continue;
                    x=s*R(4.2f,6.27f);
                }
                if(Abs(x)<4) g*=.61f;
                if ((Gorge || Ford) && Bank(x,z)<-.06f) continue;
                Vector3 p=Ground(x,z,-.043f);
                int tone=Shade(GrassHue(x,z),R(1,1.23f));
                Bunch(p,g,4,tone);
                if(i%7==0 && Abs(x)>4)
                {
                    int cell = cool?Pick(7,7,9,6):wheat?Pick(6,8,8,9):Pick(5,5,6,7,8,9);
                    Bunch(p,g*R(1.08f,1.72f),cell);
                }
            }
            for(int i=0;i<39;i++)
            {
                float z=R(1.9f,38.1f);
                float x=s*(Ford?R(11.8f,15):Gorge?R(15,21):R(4.67f,11.8f));
                float r=Mathf.Min((Abs(x)-3.86f)*.52f,R(.42f,1.71f));
                Vector3 p=Ground(x,z,-.07f);
                if (p.y<-.27f) continue;
                if (i%3==0) Hedge(p,r);
                else if (i%3==1) Boulder(p,V(1,R(.59f,1.15f),.82f)*r,Pick(0x99a192,0x878e86,0x8b8f88,0xa7a79b));
                else
                {
                    int cell=Pick(6,7,8,9);
                    for(int j=0; j<7; j++)
                    {
                        Vector3 q=p+XZ(j*Tau/7)*r*.49f;
                        Bunch(Ground(q.x,q.z,-.053f),R(.58f,1.17f),cell);
                    }
                }
            }
            for (int i=0; i<(Forest ? 35 : 17); i++)
            {
                float x=s*R(Ford ? 12.8f : 10.4f,26.5f), z=R(2.7f,37.3f);
                if (Gorge) x=s*R(19,26);
                Pine(Ground(x,z),wheat ? R(1.5f,4.8f):R(3.3f,9.25f));
            }
            // 悬空的小精灵和蝴蝶避开星币路线，光晕使用场景深度测试。
            for (int i=0; i<(cool?37:14); i++)
            {
                float x=s*R(3.75f,8.3f), z=R(1,39), size=R(.061f,.143f);
                Vector3 p=V(x,R(.69f,4.71f),z);
                Gleam(p,right*size,up*size,cool ? 0x81fffb : 0xffef84,.69f,R(.5f,6.5f),Finish.Float);
            }
            if(Forest)
                for(int i=0;i<7;i++) Butterfly(V(s*R(3.92f,6.33f),R(1,2.65f),R(1,39)),R(.117f,.237f));
        }
    }
}
