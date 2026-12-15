using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        const int Bronze=0xc39859, Sand=0xb6b4a4, Slate=0x636d7d, Chalk=0xd6d0b6;
        const int Verdigris=0x35818b, Skyfire=0x85f3e7, Night=0x404963;

        void WindRuins()
        {
            Meadow(-1);
            Meadow(1);
            switch(segment)
            {
                case 10: GaleApproach(); break;
                case 11: EchoGallery(); break;
                case 12: CelestialRift(); break;
                case 13: StormCrown(); break;
            }
        }

        // 厚重的石柱用倒锥过渡、凹槽和两层压顶塑形，断柱只保留石座与斜裂口。
        void Stele(Vector3 p,float h,float r,bool intact,Vector3 lean=default)
        {
            if(p.y<3) solid.GroundShade(p,r*2.58f,r*2.47f,.69f);
            Vector3 axis=(up+lean).normalized;
            Vector3 tip=p+axis*h;
            int hue=Pick(0xb9b49f,0xaeb1a8,0x9ca7ae,0xb8b6a8);
            void Band(float y,float width,float lower,float upper,int color,Finish material=Finish.Stone)
            {
                Lathe(p+axis*y,p+axis*(y+width),lower*r,upper*r,color,material,8,PI/8);
            }
            Band(-r*.43f,r*.82f,1.56f,1.56f,Slate);
            Band(r*.35f,r*.213f,1.66f,1.62f,hue);
            Band(r*.56f,r*.33f,1.56f,1.13f,Chalk);
            Band(r*.89f,r*.18f,1.2f,1.17f,Bronze,Finish.Brass);
            Band(r*1.05f,h-r*1.05f,1,.81f,hue);
            Band(r*1.07f,r*.17f,1.02f,1.025f,Slate);
            if(intact)
            {
                Band(h-.76f*r,.21f*r,.925f,.91f,Slate);
                Band(h-.55f*r,.116f*r,.94f,.97f,Bronze,Finish.Brass);
                Band(h-.43f*r,.49f*r,.92f,1.33f,hue);
                Band(h+.044f*r,.17f*r,1.34f,1.43f,Chalk);
                Band(h+.207f*r,.16f*r,1.41f,1.41f,Slate);
                Band(h+.367f*r,.26f*r,1.51f,1.51f,hue);
            }
            else
            {
                Vector3 offset=XZ(R(0,Tau))*r*.44f;
                Lathe(tip-axis*r*.27f,tip+axis*r*.74f+offset,r*.76f,r*.37f,Shade(hue,.94f),Finish.Stone,6);
                Lathe(tip-axis*r*.43f,tip+axis*r*.45f-offset,r*.67f,r*.29f,Shade(hue,.88f),Finish.Stone,5);
            }
            if(h>r*3.25f && lean.sqrMagnitude<.065f)
            {
                for(int i=0;i<8;i++)
                {
                    Vector3 dir=XZ(i*Tau/8);
                    Vector3 a=p+axis*(1.49f*r)+dir*r*.913f;
                    Vector3 b=tip-axis*(.88f*r)+dir*r*.779f;
                    Vector3 rightDir=Cross(axis,dir).normalized;
                    Block((a+b)*.5f,rightDir*r*.153f,b-a,dir*.036f*r,0x738087);
                    if ((i&1)==0 && segment!=11 && r>.52f)
                    {
                        Kite(a+dir*.044f*r+axis*r*.51f,rightDir*r*.265f,axis*r*.58f,dir*r*.079f,Bronze);
                        Kite(a+dir*.127f*r+axis*r*.51f,rightDir*r*.152f,axis*r*.34f,dir*r*.031f,Skyfire,Finish.Light);
                    }
                }
            }
            if(intact && Chance(.77f))
                Trailer(tip+up*r*.57f+back*r*1.403f+right*r*.53f,r*1.62f,r*R(1.69f,3.11f),Pick(12,3,2));
        }

        void Oath(Vector3 p,float r,Vector3 normal,int jewel=Skyfire)
        {
            Vector3 x=Cross(normal,up).normalized;
            Arch(p,x,up,r*.69f,r*.81f,0,Tau,r*.12f,Bronze,Finish.Brass,24);
            Arch(p,x,up,r*.61f,r*.644f,0,Tau,r*.16f,jewel,Finish.Light,24);
            for(int i=0;i<4;i++)
            {
                Vector3 a=i%2==0 ? x : up, b=i%2==0 ? up : x;
                float sign=i<2?1:-1;
                Kite(p+a*r*.825f*sign,b*r*.123f,a*r*.281f,normal*.106f*r,Chalk);
            }
            Kite(p,x*.42f*r,up*.63f*r,normal*r*.19f,Night,Finish.Brass);
            Kite(p+normal*r*.19f,x*.29f*r,up*.476f*r,normal*r*.118f,jewel,Finish.Light);
            Gleam(p+normal*.38f*r,x*r,up*r,jewel,.29f,1.68f);
        }

        // 条幅的每个刺绣顶点使用同一位移函数，与布面一起摆动。
        void Standard(Vector3 top,float w,float h,int cloth)
        {
            Bar(top-left*w*.74f,top+left*w*.74f,.095f,.092f,Bronze,Finish.Brass);
            Vector3 At(float x,float y,float relief)
                => top+V(x*w,-y*h,-relief-.12f*y*y-.069f*Sin(x*9+1.3f)*y);
            int Pin(float x,float y,int c,float relief)
                => solid.DotAt(At(x,y,relief),back,c,Finish.Ribbon,new Vector4(x,y,y*y*.133f,top.z));
            for(int j=0;j<10;j++)
            {
                float u=j*.1f-.5f,v=u+.1f;
                for(int i=0;i<9;i++)
                {
                    float a=i*.106f, b=a+.106f;
                    float l=i==8 ? 1-Abs(u)*.24f : b;
                    float r=i==8 ? 1-Abs(v)*.24f : b;
                    int c=j==0 || j==9 || i==8 ? Bronze : Shade(cloth,1+.092f*Sin(j*1.23f));
                    int id=Pin(u,a,c,0);
                    Pin(v,a,c,0); Pin(v,r,c,0); Pin(u,l,c,0);
                    solid.Patch(id,id+1,id+2,id+3);
                }
            }
            void Embroider(Vector2 a, Vector2 b, Vector2 c)
            {
                int i=Pin(a.x,a.y,0xffedb4,.048f);
                Pin(b.x,b.y,0xffedb4,.048f);
                Pin(c.x,c.y,0xffedb4,.048f);
                solid.Tri(i,i+1,i+2);
                solid.Tri(i,i+2,i+1);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Embroider(new Vector2(0,.178f),new Vector2(s*.094f,.357f),new Vector2(0,.615f));
                Embroider(new Vector2(s*.303f,.251f),new Vector2(s*.268f,.396f),new Vector2(s*.037f,.512f));
                Embroider(new Vector2(s*.343f,.416f),new Vector2(s*.254f,.519f),new Vector2(s*.059f,.558f));
            }
        }

        void Drift(Vector3 p,float size)
        {
            Vector4 motion=new Vector4(R(0,Tau),R(.17f,.42f),R(.023f,.132f),R(.75f,1.51f));
            Vector3 axis=(up+XZ(R(0,Tau))*R(.05f,.57f)).normalized;
            int facets=random.Next(4,7);
            float foot=R(.052f,.43f);
            int stone=Pick(0x889795,0x657586,0x798e9d,0x828d95);
            Lathe(p-axis*size*R(.61f,1.27f),p+axis*size*.27f,size*foot,size*.61f,stone,Finish.Float,facets,0,true,motion);
            Lathe(p+axis*size*.27f,p+axis*size*.61f,size*.61f,size*.51f,Shade(stone,1.17f),Finish.Float,facets,0,true,motion);
            if (Chance(.38f))
                Lathe(p+axis*size*.31f,p+axis*size*.39f,size*.627f,size*.617f,0x6ce1df,Finish.Float,facets,0,false,motion);
        }

        // 每块拱石保留细缝，双层金边退到石面内侧。断裂处不补盖成完整圆。
        void Arcade(Vector3 p,Vector3 x,float inner,float width,float depth,float start,float end,int stones)
        {
            Vector3 n=Cross(x,up).normalized;
            float outer=inner+width;
            for(int j=0;j<stones;j++)
            {
                float a=Mathf.Lerp(start,end,j/(float)stones);
                float b=Mathf.Lerp(start,end,(j+1)/(float)stones);
                int hue=Mix(Sand,Chalk,R(.05f,.51f));
                bool keystone=Abs(.5f*(a+b)-PI*.5f)<.081f;
                Arch(p,x,up,inner-(keystone?.09f:0),outer+(keystone?.13f:0),a+.002f,b-.002f,
                    depth+(keystone?.16f:0),hue,Finish.Stone,2);
                if(j%3==1)
                {
                    Vector3 q=p+(x*Cos(a)+up*Sin(a))*(outer-.12f)-n*depth*.51f;
                    if(Abs(q.x)>3.84f) Trailer(q,R(.38f,1.04f),R(.56f,1.32f),Pick(2,3,12));
                }
            }
            Arch(p,x,up,inner-.074f,inner+.13f,start,end,depth+.08f,Slate,Finish.Stone,stones*2);
            Arch(p,x,up,inner+.146f,inner+.194f,start,end,depth+.12f,Bronze,Finish.Brass,stones*2);
            Arch(p,x,up,outer-.16f,outer+.033f,start,end,depth+.105f,Chalk,Finish.Stone,stones*2);
            Arch(p,x,up,outer+.029f,outer+.146f,start,end,depth+.197f,Slate,Finish.Stone,stones*2);
        }

        void Fang(Vector3 p,float r,float h,float lean)
        {
            Vector3 a=V(lean,1,.13f).normalized;
            Vector3 b=p+a*h;
            Lathe(p,b,r,r*.49f,Slate,Finish.Stone,5);
            Lathe(b,b+a*r*1.51f,r*.56f,0,Chalk,Finish.Stone,5);
            Lathe(p-a*.13f,p+a*.28f,r*1.12f,r*1.21f,Bronze,Finish.Brass,5);
            Vector3 n=back;
            Kite(p+a*h*.61f+n*r*.77f,right*r*.36f,a*h*.24f,n*r*.087f,Verdigris,Finish.Brass);
        }

        void Portico(int s,float z,int cloth)
        {
            Vector3 p=V(s*5.56f,.21f,z);
            Stele(p,4.93f,.85f,true);
            Oath(p+up*2.35f+back*.79f,.612f,back);
            Standard(p+up*5.21f+left*s*.86f+back*1.01f,1.03f,2.89f,cloth);
            Fang(p+up*5.34f,.65f,2.15f,.17f*s);
            for(int i=0;i<3;i++)
            {
                Vector3 a=p+V(s*1.5f+i*s*1.37f,0,-.3f*i);
                Box(a+up*1.17f,1.47f,3.05f,1.35f,Slate);
                Box(a+up*2.72f,1.61f,.34f,1.58f,Chalk);
                Fang(a+up*2.78f,.59f,2.95f-.67f*i,s*.27f);
                Trailer(a+up*2.93f+back*.81f,1.33f,1.98f,12);
            }
        }

        // 空中的风线是一条连续的半透明螺旋，和实体拱石共享圆心，用顶点 UV 控制亮点流向。
        void Helix(Vector3 p,float radius,float h,float turns,int hue,float thickness)
        {
            int steps=Mathf.CeilToInt(Abs(turns)*40)+1;
            float phase=R(0,Tau);
            for(int i=0;i<=steps;i++)
            {
                float t=i/(float)steps;
                float a=Tau*t*turns+phase;
                Vector3 q=p+up*t*h+XZ(a)*radius*(1+.091f*Sin(a*1.37f));
                float alpha=.38f*Rise(0,.22f,t)*(1-Rise(.81f,1,t));
                int id=air.DotAt(q-up*thickness,back,hue,Finish.Current,new Vector4(a*2,-1,alpha,phase));
                air.DotAt(q+up*thickness,back,hue,Finish.Current,new Vector4(a*2,1,alpha,phase));
                if(i>0) air.Patch(id-2,id-1,id+1,id);
            }
        }

        void RingShrine(Vector3 p,float r,int s)
        {
            // 破环与齿片共用轴心，内环反向自转。透过缺口可望见远山。
            Vector4 orbit=new Vector4(p.x,p.y,.23f*s,p.z);
            Vector4 inner=new Vector4(p.x,p.y,-.34f*s,p.z);
            for(int i=0;i<9;i++)
            {
                if(i==3 || i==6) continue;
                float a=i*Tau/9, b=a+Tau/9;
                Arch(p,right,up,r*.91f,r*1.11f,a+.016f,b-.024f,r*.205f,
                    i%3==0 ? Chalk:Sand,Finish.Astrolabe,6,orbit);
                Arch(p,right,up,r*.941f,r*.986f,a+.035f,b-.043f,r*.227f,Bronze,Finish.Astrolabe,6,orbit);
                Vector3 q=XY((a+b)*.5f), tangent=Cross(forward,q);
                Kite(p+q*r*1.11f+back*.116f*r,tangent*.081f*r,q*.153f*r,back*.03f*r,Skyfire,Finish.Astrolabe,orbit);
            }
            Arch(p,right,up,r*.827f,r*.847f,0,Tau,.13f,Skyfire,Finish.Light,48);
            for(int j=0;j<4;j++)
            {
                float a=Tau*j/4,b=a+Tau/4;
                Arch(p,right,up,r*.641f,r*.728f,a+.051f,b-.073f,r*.137f,Bronze,Finish.Astrolabe,12,inner);
                Vector3 d=XY(b);
                Block(p+d*r*.716f,Cross(forward,d)*r*.11f,d*.26f*r,forward*.17f*r,Chalk,Finish.Astrolabe,inner);
            }
            Oath(p,r*.629f,back);
            for(int j=0;j<6;j++)
            {
                Vector3 q=p+XY(j*Tau/6)*r*1.19f;
                if(Abs(q.x)>4.51f) Drift(q,r*R(.069f,.17f));
            }
        }

        void Tower(Vector3 p,float scale,bool broken)
        {
            const int n=12;
            Vector3 Q(float height) => p+up*height*scale;
            void Course(float y,float h,float r,float cap,int c,Finish k=Finish.Stone)
                => Lathe(Q(y),Q(y+h),r*scale,cap*scale,c,k,n,PI/n);
            float foot = p.y<0 ? 1.24f : 4.6f;
            Course(-foot,foot+1.20f,4.87f,4.69f,Slate);
            if(p.y>=0) solid.GroundShade(p,6.31f*scale,6.31f*scale,.68f);
            Course(1.14f,.42f,4.98f,4.86f,Chalk);
            Course(1.56f,4.52f,3.86f,3.62f,0x717986);
            Course(1.56f,.22f,4.31f,4.14f,Bronze,Finish.Brass);
            Course(3.88f,.17f,3.84f,3.81f,Verdigris,Finish.Light);
            Course(6.06f,.49f,4.34f,4.85f,Sand);
            Course(6.53f,.33f,4.92f,4.92f,Slate);
            Course(6.81f,.15f,4.86f,4.93f,Bronze,Finish.Brass);
            Course(6.96f,.42f,4.91f,4.68f,Chalk);
            for(int i=0;i<n;i++)
            {
                float t=Tau*i/n;
                Vector3 d=XZ(t), x=Cross(up,d);
                Vector3 b=Q(1.56f)+d*4.04f*scale;
                Stele(b,4.39f*scale,.41f*scale,true);
                Vector3 window=Q(3.61f)+XZ(t+PI/n)*3.69f*scale;
                Vector3 normal=XZ(t+PI/n);
                Block(window,Cross(up,normal)*.91f*scale,up*2.44f*scale,normal*.221f*scale,Night);
                Kite(window+normal*.14f*scale,x*.29f*scale,up*.98f*scale,normal*.08f*scale,Skyfire,Finish.Light);
                bool intact=i<6 || i==7 || i==10;
                float h=(intact ? R(4.11f,6.55f) : R(1.16f,3.16f))*scale;
                if(broken && i>5) h *= .49f;
                Vector3 upper=Q(7.33f)+d*3.69f*scale;
                Stele(upper,h,.462f*scale,intact,d*(intact?0:.15f));
                if(intact) Fang(upper+up*(h+.15f),.42f*scale,2.36f*scale,d.x*.22f);
                if(i%3==2)
                    Trailer(Q(7.26f)+d*4.97f*scale,2.16f*scale,3.49f*scale,i%2==0?12:3,t+PI*.5f);
            }
            for(int j=0;j<10;j++)
            {
                if(j==3 || (j>6 && broken)) continue;
                float t=Tau*j/10;
                Vector4 motion=new Vector4(j,.22f*scale,.12f*scale,.63f);
                Vector3 a=Q(R(11.33f,12.23f));
                Arch(a,right,forward,3.02f*scale,4.73f*scale,t,t+.54f,.57f*scale,Sand,Finish.Float,4,motion);
                Arch(a+up*.34f*scale,right,forward,4.26f*scale,4.69f*scale,t,t+.54f,.086f*scale,Skyfire,Finish.Float,4,motion);
            }
            Helix(Q(5.06f),5.43f*scale,11.47f*scale,2.8f,Skyfire,.17f*scale);
            Helix(Q(7.16f),4.91f*scale,10.13f*scale,2.4f,0xb2f5ff,.32f*scale);
            for(int i=0;i<12;i++)
                Drift(Q(R(8,18))+XZ(i*Tau/12)*R(4.8f,6.8f)*scale,R(.3f,1.38f)*scale);
            Gleam(Q(11),right*3.63f*scale,up*11.64f*scale,0x63fff1,.67f,.62f);
        }

        void Island(Vector3 p,float size,bool keep)
        {
            int count=9;
            for(int j=0;j<count;j++)
            {
                Vector3 d=XZ(Tau*j/count);
                Vector3 a=p+(d*.76f-up*.23f)*size;
                float h=R(1.04f,1.65f);
                Lathe(a-up*h*size+d*.26f*size,a,size*.062f,size*.51f,Pick(0x495775,Slate,0x667594),Finish.Stone,6);
                Boulder(a,V(.55f,.33f,.57f)*size,Pick(0x7793a1,0x729799,0x9caf9a),Finish.Cliff,6);
                if(j%2==0) Trailer(a+d*size*.47f+up*size*.18f,size*.65f,size*.88f,2,Tau*j/count+PI*.5f);
            }
            Lathe(p-up*size*.33f,p,size*1.1f,size*1.13f,0x6c8f69,Finish.Grass,11);
            if(keep) Tower(p,size*.273f,true);
            else
            {
                Stele(p+right*size*.39f,size*1.37f,.19f*size,true);
                Stele(p+left*(.47f*size),size*.81f,.23f*size,false,left*.13f);
                Pine(p+forward*.43f*size,size*1.81f);
            }
            for(int j=0; j<7; j++)
            {
                Vector3 q=p+XZ(Tau*j/7)*size*1.49f-up*size*R(.39f,1.97f);
                Drift(q,size*R(.11f,.33f));
            }
        }

        // 荒风关隘：橄榄色山坡、倒伏的断柱与尚未合上的第一道山门。
        void GaleApproach()
        {
            const float gate=26.7f;
            for(int s=-1;s<=1;s+=2)
            {
                Portico(s,gate,0x366e79);
                Stele(Ground(5.47f*s,5.8f),s==1?4.27f:2.78f,.76f,false,V(.28f*s,0,.18f));
                Stele(Ground(7.37f*s,15.43f),s==1?2.82f:5.37f,1.08f,false,V(.14f*s,0,.21f));
                Stele(Ground(5.68f*s,36.71f),2.96f,.61f,false,V(.31f*s,0,-.15f));
                Oak(Ground(9.07f*s,12.34f),6.97f,.55f);
                for(int j=0;j<9;j++)
                {
                    float z=R(4.65f,35.35f), x=s*R(8,15.6f);
                    Stele(Ground(x,z),R(3.5f,8.73f),R(.66f,1.14f),false,V(s*R(0,.33f),0,R(-.28f,.28f)));
                    Drift(V(s*R(5.32f,11.71f),R(3.17f,8.82f),z),R(.34f,1.37f));
                }
                for(int j=0;j<5;j++)
                {
                    Vector3 p=Ground(4.94f*s,7.43f+j*2.31f);
                    float h=R(.46f,1.14f);
                    Box(p+up*h*.42f,1.33f,h,2.22f,Shade(Sand,R(.89f,1.02f)));
                    Box(p+up*h,1.41f,.17f,2.28f,Slate);
                    if(j%2==1) Trailer(p+up*(h+.11f)+left*s*.711f,1.76f,h*.97f,12,PI*.5f);
                }
            }
            Vector3 pivot=V(0,5.63f,gate);
            Arcade(pivot,right,5.13f,.87f,1.29f,0,1.11f,8);
            Arcade(pivot,right,5.13f,.87f,1.29f,1.90f,PI,9);
            for(int i=0; i<6;i++)
                Drift(pivot+XY(R(1.16f,1.84f))*R(4.72f,6.21f),R(.32f,.71f));
            Oath(pivot+up*2.83f,1.21f,back);
            Helix(V(0,7.29f,gate),4.63f,4.86f,1.26f,Skyfire,.09f);
        }

        // 千风回廊：连拱沿行进方向布置，留出抬头可见的天空和两侧山色。
        void EchoGallery()
        {
            for(int s=-1;s<=1;s+=2)
            {
                float x=5.31f*s;
                for(int i=0;i<6;i++)
                {
                    float z=2.53f+i*6.96f;
                    Vector3 foot=V(x,.21f,z);
                    bool gap=i==(s<0 ? 2:4);
                    Stele(foot,gap?1.95f:3.27f,.72f,!gap);
                    if(!gap)
                    {
                        if (i==1 || i==4) Oath(foot+up*1.53f+back*.711f,.48f,back);
                        Fang(foot+up*3.67f,.51f,1.61f,.1f*s);
                    }
                    if (i==5) break;
                    Vector3 center=V(x,3.91f,z+3.48f);
                    bool brokenRight=i+1==(s<0 ? 2:4);
                    Arcade(center,forward,3.18f,.63f,.94f,brokenRight?1.29f:0,gap?2.19f:PI,12);
                    if (!gap && !brokenRight)
                    {
                        for(int j=0;j<3;j++)
                        {
                            Vector3 top=center+up*(6.91f-center.y)+forward*(j-1)*1.57f+left*s*.62f;
                            Trailer(top,1.88f,R(1.36f,2.82f),j%2==0?12:3,PI*.5f);
                        }
                    }
                    if(i%2==0)
                    {
                        Standard(V(s*6.81f,5.81f,z-.17f),1.67f,3.53f,0x307d82);
                        Box(V(s*6.64f,5.85f,z),3.91f,.17f,.19f,Slate);
                    }
                }
                for(int i=0;i<8;i++)
                {
                    Vector3 q=Ground(s*R(8.1f,12.7f),R(5.7f,34.3f));
                    if(i%3==2) Oak(q,6.91f,.56f);
                    else Stele(q,R(3.16f,8.74f),R(.65f,1.11f),false);
                }
                CrystalField(Ground(s*4.52f,s==1?13.11f:27.33f),1.38f);
            }
            Tower(Ground(-14.41f,29.07f),.953f,true);
        }

        void CelestialRift()
        {
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<9;j++)
                {
                    float z=2.57f+j*4.33f;
                    Vector3 a=V(3.86f*s,.13f,z);
                    Lathe(a-up*.48f,a+up*.52f,.35f,.22f,Slate,Finish.Stone,6);
                    Lathe(a+up*.45f,a+up*.59f,.27f,.31f,Chalk,Finish.Stone,6);
                    Lathe(a+up*.59f,a+up*.83f,.151f,0,Skyfire,Finish.Crystal,6);
                    Gleam(a+up*.73f,.44f*right,.48f*up,Skyfire,.46f,1);
                    if(j==8) break;
                    Box(a+up*.42f+forward*2.165f,.076f,.08f,4.33f,Bronze,Finish.Brass);
                    Box(a+up*.308f+forward*2.165f,.041f,.034f,4.33f,Skyfire,Finish.Light);
                }
                float z1=s<0 ? 14.67f:26.17f;
                for(int j=0;j<16;j++)
                {
                    Vector3 p=V(s*R(5.56f,11.76f),R(-4.79f,9.24f),R(3.47f,36.53f));
                    // 面向来路的圆环前方留空，碎石在外圈上升。
                    if(p.z<z1+1.7f && Abs(p.y-3.47f)<4.21f) p.y+=6.84f;
                    Drift(p,R(.37f,1.41f));
                }
                RingShrine(V(7.63f*s,3.47f,z1),2.98f,s);
                Helix(V(s*7.31f,-6.21f,z1),3.16f,15.77f,1.81f,Skyfire,.21f);
                Island(V(s*13.43f,-.65f,s<0?24.81f:11.21f),3.87f,true);
                Island(V(s*10.53f,2.17f,s<0?33.56f:31.71f),2.44f,false);
                // 跨谷桥台和垂藤遮住陡坡边缘。石块的顶面压住岸线，错开的台阶避免直切。
                for(int j=0;j<4;j++)
                {
                    Vector3 a=V((5.39f+j*2.63f)*s,-4.29f,37.74f+Sin(j*1.91f)*.34f);
                    Box(a,2.76f,8.15f,3.84f,Slate);
                    Box(a+up*4.23f,2.87f,.433f,3.92f,Sand);
                    Box(a+up*4.4f+back*1.82f,2.74f,.202f,.32f,Chalk);
                    Trailer(a+up*4.49f+back*1.988f,2.54f,R(1.81f,3.79f),2);
                    Vector3 crown=a+up*4.54f+back*1.19f;
                    Hedge(crown,.77f);
                    Bunch(crown+back*.34f,.76f,6);
                }
            }
        }

        void StormCrown()
        {
            Tower(Ground(-11.79f,25.87f),1.17f,false);
            Tower(Ground(14.46f,13.43f),.83f,true);
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<3;i++)
                {
                    float z=5.21f+i*9.48f;
                    Vector3 p=Ground(5.17f*s,z);
                    Stele(p,2.39f,.79f,true);
                    Fang(p+up*2.81f,.71f,1.72f,s*.27f);
                    if(i==1) Oath(p+up*1.51f+back*.76f,.51f,back);
                    if(i>0) Standard(p+V(1.56f*s,3.14f,-.16f),1.52f,2.41f,0x3b698a);
                }
                Portico(s,32.51f,0x2f6882);
            }
            Vector3 apex=V(0,5.62f,32.51f);
            Arcade(apex,right,5.17f,.93f,1.41f,0,PI,19);
            Arch(apex,right,up,4.73f,4.82f,0,PI,.18f,Skyfire,Finish.Light,36);
            RingShrine(apex+up*3.57f,1.64f,1);
            for(int s=-1;s<=1;s+=2)
                for(int j=0;j<5;j++)
                {
                    Vector3 q=apex+V(s*(1.19f+.46f*j),3.44f+.19f*j,-.56f);
                    Vector3 d=V(s,.51f+.18f*j,0).normalized;
                    Kite(q,d*(1.18f-.083f*j),Cross(d,forward)*.267f,back*.177f,Bronze);
                }
        }
    }
}
