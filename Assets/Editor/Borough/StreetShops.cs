using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        // 每栋长屋都用临街坐标系建造。挑檐、楼板、窗套和门前空间分别有进深，
        // 跑过街角或展开风翼时能看见侧墙、勒脚、屋脊和老虎窗，而非一堵平面。
        void Lodge(int s,float x,float z,float width,int roof,int type,
                   int levels=1,float turn=.09f,float lift=0,float depth=5.3f)
        {
            var n=left*(s*Cos(turn))+back*Sin(turn);
            var u=Cross(n,up);
            var p=Side(s,x,z,lift);
            var core=p-n*(depth*.5f);
            int beam=Pick(0x704334,0x71413b,0x654334,0x694039);
            int plaster=Pick(0xffeec8,0xf9dfa9,0xffdfb8,0xfbe8c0);
            int frame=Pick(0x387076,0x447461,0x95534b,0x388486);
            int flower=Pick(6,7,8,9);
            float floor=3.18f,height=3.18f+levels*2.64f;
            Vector3 P(float a,float y,float d=0)=>p+u*a+up*y+n*d;
            void Band(float y,float h,float extension,int c,Finish mat=Finish.Timber)
                =>Block(core+up*y,u*(width+extension),up*h,n*(depth+extension),c,mat);
            if(lift<=.001f)
            {
                PoolShade(p-n*.72f,2.04f,width*.81f,.72f);
                PoolShade(core,3.65f,width*.82f,.63f);
            }
            // 主体与侧山墙。深色楼板夹在石质商铺与外挑的灰泥楼层之间。
            Band(.30f-lift*.5f,.82f+lift,.11f,0xac9989,Finish.Stone);
            Band(1.84f,2.43f,0,type<2?0xd2b094:0xd9c7ae,Finish.Stone);
            Band(.63f,.142f,.203f,Capstone,Finish.Stone);
            Band(floor-.19f,.33f,.202f,beam);
            for(int i=0;i<levels;i++)
            {
                float y=floor+2.64f*i;
                Band(y+1.305f,2.66f,.37f,i>0?Shade(plaster,.963f):plaster,Finish.Cloth);
                Band(y,.194f,.62f,beam);
                Band(y+.20f,.067f,.498f,Shade(Maple,.958f));
                Band(y+2.47f,.112f,.473f,beam);
            }
            Band(height,.219f,.645f,beam);
            for(int a=-1;a<=1;a+=2)
            {
                var g=core+u*(a*(width*.5f+.188f))+up*height;
                float e=depth*.5f+.202f;
                float h=depth*.50f+.57f;
                var zAxis=u*a;
                solid.Triangle(g-n*e,g+up*h,g+n*e,plaster,Finish.Cloth,zAxis);
                for(int b=-1;b<=1;b+=2)
                {
                    var corner=n*(e-.065f)*b;
                    Bar(g+corner,g+up*h,.16f,.15f,beam);
                    Bar(g+corner,g+corner-up*(height-floor+.12f),.171f,.179f,beam);
                    var foot=g-zAxis*.166f+corner-n*(.14f*b)-up*height;
                    Bar(foot,foot+up*floor,.209f,.196f,beam);
                }
                // 三角山墙偏向来路的一端做玻璃窗和交叉撑。
                if(a!=s) continue;
                var face=g+zAxis*.06f;
                for(int b=-1;b<=1;b+=2)
                {
                    var axis=n*b;
                    Bar(face+axis*.728f,face+axis*.728f+up*h*.70f,.104f,.106f,beam);
                    Bar(face+axis*.704f,face+axis*1.85f+up*.971f,.088f,.078f,beam);
                    for(int i=0;i<levels;i++)
                    {
                        var origin=g+axis*(depth*.215f)-up*(i*2.64f+2.06f);
                        Pane(origin,zAxis,1.015f,1.37f,Chance(.43f),i==0,beam,b>0?flower:0);
                    }
                    Pane(g-up*(height-.86f)+axis*1.097f-zAxis*.184f,zAxis,1.17f,1.62f,true,false,beam,0);
                }
                Bar(g+zAxis*.041f,g+zAxis*.041f-up*(height-floor),.15f,.139f,beam);
                Pane(g+up*.28f,zAxis,.84f,1.28f,true,true,beam,0);
                Kite(g+up*(h*.668f)+zAxis*.059f,n*.216f,up*.314f,zAxis*.155f,Brass);
            }
            // 弧顶玻璃入口下沉一层，挑出的楼檐由斜撑承托。
            int bays=width>6.5f?3:2;
            float pitch=(width-.42f)/bays;
            int door=bays==3&&type>=2?1:(type%2==0?bays-1:0);
            for(int i=0;i<=bays;i++)
            {
                float d=(i-bays*.5f)*pitch;
                var q=P(d,0,.096f);
                Bar(q,q+up*3.05f,.129f,.161f,beam);
                Bar(q+up*2.43f,q+up*3.064f+n*.344f,.097f,.115f,beam);
                Block(q+up*.351f,u*.332f,up*.698f,n*.287f,0xb6a49a);
                Block(q+up*.704f,u*.403f,up*.107f,n*.373f,Capstone);
                if(i>0 && i<bays)
                    Bar(P(d,floor,.218f),P(d,height,.218f),.137f,.136f,beam);
                if(i==bays) break;
                float pos=d+.5f*pitch;
                if(i==door) Entry(P(pos,.004f,.056f),n,frame,beam);
                else Pane(P(pos,.905f,.063f),n,Min(pitch-.44f,1.71f),1.60f,true,false,beam,flower);
                for(int j=0;j<levels;j++)
                {
                    float sill=floor+2.64f*j+.647f;
                    var window=P(pos,sill,.212f);
                    bool arch=(type+i+j)%2==0;
                    Pane(window,n,1.025f,1.358f,Chance(.32f),arch,beam,i==door?flower:0);
                    for(int b=-1;b<=1;b+=2)
                    {
                        // 半木构小斜撑与染色栅板采用两种不同的重复节奏。
                        var edge=window+u*(b*(pitch*.5f-.044f));
                        Bar(edge-up*.53f,window+n*.019f,.102f,.103f,beam);
                        if(arch && pitch>1.97f)
                        {
                            var shutter=window+u*(b*.741f)+up*.547f;
                            Block(shutter,u*.296f,up*1.183f,n*.088f,frame,Finish.Timber);
                            for(int k=-1;k<=1;k+=2)
                                Block(shutter+up*(k*.399f)+n*.057f,u*.309f,up*.068f,n*.061f,
                                    Shade(frame,.77f),Finish.Timber);
                        }
                    }
                }
            }
            if(type<=1)
            {
                int tint=type==0?0xbc4942:0x228f8b;
                float offset=door==0?pitch*.5f:-pitch*.5f;
                Canopy(P(offset,2.842f,.189f),n,pitch*(bays-1)-.069f,1.32f,tint);
                TavernSign(P((door==0?-1:1)*(width*.5f-.32f),3.18f,.144f),n,type==0);
            }
            else if(type==2) Garlands(P(-width*.47f,floor,.414f),P(width*.47f,floor,.414f),.45f,.655f,3);
            Pitched(core+up*height,u,n,width,depth,roof,beam);
            var smoke=core+u*(width*.276f)+up*(height+2.218f)-n*.87f;
            Block(smoke,u*.61f,up*2.65f,n*.546f,0xb4a499);
            Block(smoke+up*1.32f,u*.827f,up*.19f,n*.741f,beam,Finish.Timber);
            Block(smoke+up*1.46f,u*.736f,up*.122f,n*.686f,Capstone);
            var dome=P(-width*.186f,height+.168f,-.276f);
            Block(dome+up*.45f-n*.668f,u*1.586f,up*1.17f,n*1.358f,plaster,Finish.Cloth);
            solid.Triangle(dome-u*.8f+up,dome+up*1.856f,dome+u*.8f+up,plaster,Finish.Cloth,n);
            for(int a=-1;a<=1;a+=2)
            {
                var top=dome+up*1.92f+n*.123f;
                var end=dome+up*.851f+n*.123f+u*(a*1.038f);
                Bar(top,end,.136f,.14f,beam);
                Block((top+end)*.5f-n*.886f,end-top,(up+u*a).normalized*.102f,n*1.68f,
                    Shade(roof,.89f),Finish.Roof);
            }
            Pane(dome+up*.157f,n,.821f,.92f,Chance(.48f),false,beam,0);
        }

        void Pitched(Vector3 p,Vector3 u,Vector3 n,float width,float depth,int roof,int beam)
        {
            float dx=width+.98f,dz=depth*.5f+.674f;
            var summit=p+up*(depth*.50f+.76f);
            for(int side=-1;side<=1;side+=2)
            {
                var edge=p+n*(side*dz)-up*.119f;
                var slope=edge-summit;
                var normal=(up*dz+n*(-slope.y*side)).normalized;
                Block((summit+edge)*.5f,slope,normal*.163f,u*dx,roof,Finish.Roof);
                Block(edge-up*.072f,u*(dx+.064f),up*.187f,n*.158f,beam,Finish.Timber);
                for(int a=-1;a<=1;a+=2)
                {
                    var cornice=u*(a*(dx*.5f+.064f));
                    Bar(summit+cornice,edge+cornice,.157f,.163f,beam);
                }
            }
            Block(summit+up*.102f,u*(dx+.33f),up*.147f,n*.244f,Shade(roof,.874f),Finish.Timber);
        }

        // 分层玻璃、铅框和花台。窗格在近处仍看得到玻璃色阶和窗框厚度。
        void Pane(Vector3 p,Vector3 n,float w,float h,bool warm,bool arch,int frame,int flowers)
        {
            var u=Cross(n,up);
            int light=warm?0xffd98a:0x6ca3b6;
            int dark=warm?0xdf8a50:0x365570;
            float body=h-(arch?w*.42f:0);
            var m=warm?Finish.Light:Finish.Cloth;
            var center=p+up*(body*.50f);
            Block(center,u*(w+.154f),up*(body+.074f),n*.185f,frame,Finish.Timber);
            if(arch)
            {
                var a=p+up*body+n*.023f;
                Arch(a,u,up,w*.468f,w*.5f+.079f,0,PI,.166f,frame,Finish.Timber,7);
                for(int i=0;i<7;i++)
                {
                    float t=PI*i/7;
                    Vector3 Q(float angle)=>a+n*.061f+(u*Cos(angle)+up*Sin(angle))*(w*.47f);
                    solid.Triangle(a+n*.061f,Q(t),Q(t+PI/7),light,m,n);
                }
            }
            var q=p+n*.101f;
            Vector3 X(float a,float y)=>q+u*(a*w)+up*(y*body);
            int id=solid.DotAt(X(-.462f,.033f),n,dark,m);
            solid.DotAt(X(.462f,.033f),n,Mix(dark,light,.32f),m);
            solid.DotAt(X(.462f,.99f),n,light,m);
            solid.DotAt(X(-.462f,.99f),n,light,m);
            solid.Patch(id,id+1,id+2,id+3,true);
            int lead=warm?0x98694c:0x805a47;
            Block(center+n*.13f+up*(arch?w*.176f:0),u*.052f,up*(h-.042f),n*.057f,lead,Finish.Timber);
            Block(X(0,arch?.94f:.61f)+n*.028f,u*w,up*.052f,n*.059f,lead,Finish.Timber);
            Block(p+n*.128f-up*.037f,u*(w+.322f),up*.109f,n*.319f,Shade(frame,1.18f),Finish.Timber);
            if(flowers==0)return;
            var box=p+n*.236f-up*.169f;
            Block(box,u*(w+.028f),up*.235f,n*.33f,0xa85d39,Finish.Timber);
            Block(box+n*.168f,u*(w+.044f),up*.054f,n*.073f,0xda9955,Finish.Timber);
            for(int j=0;j<6;j++)
            {
                var f=p+n*.362f+up*.018f+u*((j/5f-.5f)*w*.90f);
                Bunch(f,R(.29f,.395f),j%2==0?flowers:5,0xffffff,2);
                if(j==1 || j==4) Trailer(f+n*.09f,.42f,.47f,12,Atan2(u.z,u.x));
            }
        }

        void Entry(Vector3 p,Vector3 n,int paint,int beam)
        {
            var u=Cross(n,up);
            var middle=p+up*1.204f;
            Block(middle,u*1.589f,up*2.453f,n*.231f,beam,Finish.Timber);
            Block(middle+n*.123f,u*1.331f,up*2.32f,n*.097f,paint,Finish.Timber);
            for(int a=-1;a<=1;a+=2)
            {
                var q=middle+u*(a*.309f)+n*.187f;
                Block(q-up*.522f,u*.508f,up*.825f,n*.072f,Shade(paint,.781f),Finish.Timber);
                Block(q-up*.52f+n*.045f,u*.419f,up*.731f,n*.044f,Shade(paint,1.19f),Finish.Timber);
                Kite(q+up*.234f,u*.251f,up*.276f,n*.055f,0xf3bb63);
            }
            Pane(middle+up*.594f+n*.104f,n,.921f,.433f,true,false,beam,0);
            var latch=middle+n*.25f+u*.43f-up*.15f;
            Lathe(latch,latch+n*.084f,.047f,.073f,Brass,Finish.Brass);
            Block(p+up*.046f+n*.348f,u*1.878f,up*.10f,n*.606f,Capstone);
            Block(p+up*.131f+n*.226f,u*1.629f,up*.083f,n*.419f,0xc8b39d);
        }

        // 可变条纹帆布沿三段弧线下垂，边缘剪出圆弧的独立垂片。
        void Canopy(Vector3 p,Vector3 n,float width,float reach,int tint)
        {
            var u=Cross(n,up);
            int stripes=2*CeilToInt(width/.927f)+1;
            float span=width/stripes;
            Vector3 Q(float left,float t)=>p+u*left+n*(reach*t)-up*(t*(.54f-.16f*t));
            for(int i=0;i<stripes;i++)
            {
                int swatch=i%2==0?tint:0xffebbc;
                float a=i*span-width*.5f;
                Vector3 U(float f)=>Q(a+f*span,1);
                for(int j=0;j<3;j++)
                {
                    float f=j/3f,g=(j+1)/3f;
                    var v0=Q(a,f);
                    var v1=Q(a,g);
                    solid.Quad(v0,v1,v1+u*span,v0+u*span,swatch,Finish.Cloth,up);
                    solid.Quad(v0,v1,v1+u*span,v0+u*span,Shade(swatch,.71f),Finish.Cloth,down);
                }
                for(int j=0;j<4;j++)
                {
                    float t=j*.25f;
                    Vector3 End(float f)=>U(f)-up*(.142f+.116f*Sin(PI*f));
                    solid.Quad(U(t),U(t+.25f),End(t+.25f),End(t),swatch,Finish.Cloth,n);
                }
            }
            var root=Q(width*.491f,1)-n*.041f-up*.062f;
            Bar(root-u*(width*.982f),root,.071f,.079f,OakBrown);
            for(int s=-1;s<=1;s+=2)
            {
                var a=Q(s*width*.451f,0);
                Bar(a-up*1.26f,Q(s*width*.451f,1)-up*.088f,.05f,.049f,Pewter,Finish.Cloth);
            }
        }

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
    }
}
