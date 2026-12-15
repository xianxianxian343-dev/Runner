using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        // 屋顶是实厚坡面，山墙嵌木梁。门窗、花箱、烟囱都随整体比例缩放。
        void Cottage(Vector3 p,float size,int roof)
        {
            const int timber=0x643e37, plaster=0xf6dfb7, sandstone=0xa9a398;
            Vector3 Q(float x,float y,float z) => p+V(x,y,z)*size;
            void Board(Vector3 a,Vector3 b,float t) => Bar(a,b,t*size,t*size,timber);
            solid.GroundShade(p,size*3.94f,size*3.37f,.71f);
            Box(Q(0,-.42f,0),4.96f*size,1.91f*size,4.54f*size,sandstone);
            Box(Q(0,1.78f,0),4.81f*size,2.65f*size,4.32f*size,plaster);
            for(int s=-1;s<=1;s+=2)
            {
                float z=2.16f*s;
                solid.Triangle(Q(-2.4f,3.1f,z),Q(0,5.48f,z),Q(2.4f,3.1f,z),plaster,Finish.Stone,s*forward);
                Board(Q(0,2.86f,z*1.014f),Q(0,5.42f,z*1.014f),.155f);
                for(int a=-1;a<=1;a+=2)
                {
                    Board(Q(2.36f*a,.42f,z),Q(2.36f*a,3.19f,z),.207f);
                    Board(Q(2.15f*a,2.86f,z*1.014f),Q(.32f*a,4.94f,z*1.014f),.142f);
                }
                Vector3 spine = V(2.976f*s,-2.87f,0)*size;
                Vector3 normal = V(.94f*s,1,0).normalized;
                Block(Q(0,5.57f,0)+spine*.5f,spine,normal*.173f*size,forward*5.34f*size,roof,Finish.Roof);
                for(int j=1;j<7;j++)
                    Block(Q(0,5.57f,0)+spine*(j/7f)+normal*.074f*size,spine*.052f,normal*.094f*size,
                        forward*5.45f*size,Shade(roof,.93f),Finish.Roof);
                Board(Q(0,5.55f,2.69f*s),Q(2.98f,2.68f,2.69f*s),.16f);
                Board(Q(0,5.55f,2.69f*s),Q(-2.98f,2.68f,2.69f*s),.16f);
            }
            for(int j=0;j<2;j++)
                Box(Q(0,.54f+j*2.31f,0),4.98f*size,.167f*size,4.53f*size,timber,Finish.Timber);
            Board(Q(0,5.61f,-2.79f),Q(0,5.61f,2.79f),.245f);
            Box(Q(1.22f,4.47f,.61f),.677f*size,2.23f*size,.623f*size,sandstone);
            Box(Q(1.22f,5.63f,.61f),.826f*size,.191f*size,.79f*size,Shade(roof,.78f),Finish.Roof);
            Box(Q(0,1.21f,-2.22f),1.15f*size,2.31f*size,.22f*size,timber,Finish.Timber);
            Box(Q(0,1.13f,-2.36f),.973f*size,2.22f*size,.13f*size,0x956040,Finish.Timber);
            for(int j=-2;j<=2;j++)
                Box(Q(j*.18f,1.11f,-2.438f),.021f*size,2.1f*size,.031f*size,timber,Finish.Timber);
            Lathe(Q(.31f,1.14f,-2.42f),Q(.31f,1.14f,-2.55f),.081f*size,.071f*size,0xf7ac51,Finish.Brass);
            for(int j=0;j<3;j++)
                Box(Q(0,.13f+j*.14f,-2.98f+j*.27f),1.47f*size,.167f*size,.371f*size,sandstone);
            void Window(Vector3 center,Vector3 n)
            {
                Vector3 x=Cross(n,up);
                void Frame(float width,float height,float depth,float y,float offset,int c,Finish mat)
                    => Block(center+up*y*size+n*offset*size,x*width*size,up*height*size,n*depth*size,c,mat);
                Frame(1.13f,1.32f,.19f,0,0,timber,Finish.Timber);
                Frame(.918f,1.115f,.063f,0,.126f,0xffc46d,Finish.Light);
                Frame(.073f,1.179f,.067f,0,.177f,timber,Finish.Timber);
                Frame(.972f,.073f,.067f,.117f,.177f,timber,Finish.Timber);
                Frame(1.231f,.328f,.34f,-.723f,.259f,0x754130,Finish.Timber);
                for(int i=-1;i<=1;i++)
                    Bunch(center+(x*i*.31f-up*.62f+n*.276f)*size,.57f*size,i==0 ? 6:8);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Window(Q(s*1.47f,1.77f,-2.17f),back);
                Window(Q(s*2.42f,1.77f,-.98f),s*right);
                Window(Q(s*2.42f,1.77f,.89f),s*right);
            }
        }

        void OrchardFence(float x,float z,int posts)
        {
            const float length = 2.36f;
            for(int i=0;i<posts;i++)
            {
                Vector3 p=Ground(x,z+i*length);
                Box(p+up*.47f,.145f,1.23f,.154f,0x8e5639,Finish.Timber);
                Box(p+up*1.02f,.18f,.072f,.182f,0xc28e4b,Finish.Brass);
                Lathe(p+up*1.08f,p+up*1.22f,.125f,0,0xbe8d54,Finish.Timber,4,PI*.25f);
                if (i==0) continue;
                Vector3 q=Ground(x,z+(i-1)*length);
                Board(.36f,.91f);
                Board(.91f,.36f);
                void Board(float a,float b)
                {
                    var offset=(a>b ? 1:-1)*right*.058f;
                    Bar(p+up*a+offset,q+up*b+offset,.081f,.137f,0xb97845);
                }
            }
        }

        void Swing(Vector3 pivot,float length)
        {
            // UV 记录上方横枝的轴心；绳索和木板共享角度，保持绳长不变。
            Vector4 motion=new Vector4(pivot.y,pivot.z,.71f,0);
            Vector3 seat=pivot+down*length;
            Block(seat,right*1.65f,up*.129f,forward*.49f,0xa16a3b,Finish.Swing,motion);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 hook=pivot+right*s*.733f;
                Lathe(hook,hook+down*(length+.14f),.038f,.038f,0xe7b568,Finish.Swing,6,0,true,motion);
                Lathe(hook-down*(length-.13f),hook-down*(length-.052f),.073f,.073f,0x7d4b2b,Finish.Swing,6,0,true,motion);
            }
        }

        void WaterGarden(float x,float z,float r,bool bloom)
        {
            Vector3 p=V(x,Pond+.031f,z);
            int hue=Pick(0x46886f,0x52ae75,0x68b96d,0x78cb82);
            Arch(p,right,forward,.002f,r,.15f,5.91f,.033f,hue,Finish.Leaf,10);
            if(!bloom) return;
            p+=up*.059f;
            for(int i=0;i<8;i++)
            {
                Vector3 d=XZ(i*Tau/8);
                Vector3 a=Cross(up,d)*r*.19f;
                Vector3 b=p+(d*.41f+up*.36f)*r;
                int c=i%2==0 ? 0xffc8d9 : 0xffedf4;
                solid.Quad(p,p+d*r*.25f+a,b,p+d*r*.25f-a,c,Finish.Cloth,up);
            }
            Lathe(p,p+up*.217f*r,.07f*r,.176f*r,0xffc459,Finish.Light);
        }

        // 两片翼各分成上臂、羽梢，顶点权重控制展翅。身体、白颊、尾叉共享轨迹。
        void Swallow(Vector3 p,float scale,float phase)
        {
            const int feather=0x344469;
            Vector4 data=new Vector4(p.x,p.z,phase,0);
            Vector3 Q(float x,float y,float z) => p+V(x,y,z)*scale;
            Lathe(Q(0,0,-.19f),Q(0,0,.11f),.032f*scale,.091f*scale,feather,Finish.Swallow,6,0,true,data);
            Lathe(Q(0,0,.11f),Q(0,.029f,.22f),.091f*scale,.038f*scale,0xffedd0,Finish.Swallow,6,0,true,data);
            Lathe(Q(0,.029f,.22f),Q(0,.036f,.29f),.036f*scale,0,0xffb84e,Finish.Swallow,5,0,true,data);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 a=Q(.023f*s,.023f,.09f), b=Q(.018f*s,.017f,-.114f);
                Vector3 c=Q(.273f*s,.048f,-.115f), d=Q(.251f*s,.066f,.132f), e=Q(.543f*s,.109f,-.163f);
                var elbow=data;
                var wrist=data;
                elbow.w=.52f*scale; wrist.w=scale;
                int id=solid.DotAt(a,up,feather,Finish.Swallow,data);
                solid.DotAt(b,up,0x637c91,Finish.Swallow,data);
                solid.DotAt(c,up,0x476084,Finish.Swallow,elbow);
                solid.DotAt(d,up,feather,Finish.Swallow,elbow);
                solid.DotAt(e,up,0x213759,Finish.Swallow,wrist);
                solid.Patch(id,id+1,id+2,id+3);
                solid.Patch(id,id+1,id+2,id+3,true);
                solid.Tri(id+2,id+3,id+4);
                solid.Tri(id+2,id+3,id+4,true);
                solid.Triangle(b,Q(-.039f*s,.002f,-.13f),Q(.124f*s,.036f,-.318f),feather,Finish.Swallow,up,data);
            }
        }
    }
}
