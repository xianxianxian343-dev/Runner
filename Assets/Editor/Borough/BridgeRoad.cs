using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        // 街区三 · 湖桥。连续低栏让出湖岸与帆船的视线，高处只在中段放一对引航标。
        // 水面与城市天际线使用同一投影，桥腹、泊位、岛礁都建在水面实际高度。
        const float LakeY=-2.6f;

        void CiderBridge()
        {
            for(int s=-1;s<=1;s+=2)
            {
                StoneLace(s);
                CopperLamp(s,3.18f,5.1f,false);
                CopperLamp(s,36.82f,5.1f,false);
                Trough(s,5.02f,5.57f,2.32f,9);
                Trough(s,5.02f,34.42f,2.32f,6);
                Trough(s,5.08f,18.14f,1.846f,8,false);
                Mooring(s,s==1?26.32f:11.31f);
                for(int k=0;k<2;k++)
                {
                    float z=k==0?1.56f:38.43f;
                    for(int i=0;i<33;i++)
                    {
                        float x=R(7,21.79f);
                        var p=V(x*s,TownHeight(x,z)-.387f,z+R(-.564f,.569f));
                        Boulder(p,V(R(.51f,1.589f),R(.456f,1.339f),.815f),0x849c85,Finish.Cliff);
                        Bunch(p+up*.697f,R(.52f,1.09f),i%3==0?7:5);
                    }
                }
            }
            JettyBoat(-10.74f,10.33f,-.219f);
            JettyBoat(11.86f,25.68f,.47f);
            JettyBoat(18.17f,13.02f,-.65f);
            JettyBoat(-25.76f,24.32f,-.531f);
            Beacon(Side(-1,14.34f,30.84f,LakeY-Walk));
            for(int i=0;i<5;i++)
                Swallow(V(R(-6.1f,8.19f),R(7.926f,8.871f),R(9.33f,30.64f)),R(.83f,1.19f),i*1.322f);
        }

        void StoneLace(int s)
        {
            var p=Side(s,6.06f,20);
            var n=left*s;
            Box(p-up*.122f,.479f,.228f,40,Capstone);
            Box(p-up*.347f,.405f,.248f,40,0x968e8d);
            for(int k=0;k<8;k++)
            {
                var q=Side(s,6.087f,2.5f+5*k);
                // 拱券在水下收脚，拱冠上托石带。
                Arch(q-up*2.79f,forward,up,1.83f,2.379f,0,PI,.393f,0xbdb2a4,Finish.Stone,12);
                for(int a=-1;a<=1;a+=2)
                    Box(q+forward*(a*2.24f)-up*1.59f,.424f,2.42f,.431f,Limestone);
                for(int j=0;j<6;j++)
                {
                    var b=q+forward*((j-2.5f)*.721f)+n*.196f;
                    Lathe(b+up*.17f,b+up*.343f,.146f,.111f,Capstone,Finish.Stone,6);
                    Lathe(b+up*.343f,b+up*.579f,.108f,.063f,0xbfb4ad,Finish.Stone,6);
                    Lathe(b+up*.579f,b+up*.713f,.068f,.133f,Capstone,Finish.Stone,6);
                }
                Box(q+n*.196f+up*.119f,.381f,.221f,4.73f,Limestone);
                Box(q+n*.196f+up*.782f,.416f,.169f,4.77f,Capstone);
                Box(q+n*.196f+up*.874f,.447f,.076f,4.81f,0xb58c5d,Finish.Timber);
                if(k==3 || k==4) continue;
                Garlands(q+n*.366f+up*.839f+back*1.985f,q+n*.366f+up*.839f+forward*1.985f,.207f,.519f,3);
            }
            for(int k=1;k<8;k++)
            {
                var q=Side(s,5.87f,5*k);
                PoolShade(q,.581f,.712f,.619f);
                Box(q+up*.546f,.599f,1.135f,.615f,0xc0b2a5);
                Box(q+up*1.141f,.711f,.147f,.723f,Capstone);
                Lathe(q+up*1.212f,q+up*1.458f,.258f,.031f,Brass,Finish.Brass);
                Kite(q+n*.324f+up*.649f,forward*.191f,up*.317f,n*.113f,0xc99c53);
            }
            for(int a=-1;a<=1;a+=2)
                Box(Side(s,5.87f,20+a*19.855f,.528f),.541f,1.065f,.283f,Capstone);
            var mast=Side(s,5.78f,20);
            Lathe(mast+up*1.209f,mast+up*4.951f,.116f,.064f,0x61514a,Finish.Timber);
            Lathe(mast+up*4.942f,mast+up*5.333f,.139f,0,Brass,Finish.Brass);
            Pennon(mast+up*4.91f,-n,2.682f,s>0?0xcf6542:0x349ea2);
            Rosette(mast+up*2.645f+back*.105f,right,back,.593f);
            Bar(mast+up*3.927f,mast+up*3.927f-n*1.66f,.057f,.078f,Brass,Finish.Brass);
            Lantern(mast+up*3.926f-n*1.48f,.866f);
        }

        void Mooring(int s,float z)
        {
            var p=V(s*7.495f,LakeY+.496f,z);
            for(int k=0;k<17;k++)
                Box(p+forward*((k-8)*.419f),2.527f,.117f,.397f,Shade(Maple,R(.87f,1.106f)),Finish.Timber);
            for(int k=-1;k<=1;k++)
            {
                var q=p+forward*(k*3.168f)+right*(1.043f*s);
                Lathe(q-up*2.64f,q+up*.846f,.119f,.106f,OakBrown,Finish.Timber);
                for(int i=0;i<3;i++)
                    Lathe(q+up*(.41f+i*.07f),q+up*(.467f+i*.07f),.153f,.148f,0xe0be79,Finish.Timber);
            }
            for(int i=0;i<7;i++)
            {
                var q=p+forward*(i*.32f-1.014f)+up*(.084f+.298f*i);
                Box(q,1.519f,.252f,.348f,0x81523c,Finish.Timber);
            }
        }

        void JettyBoat(float x,float z,float turn)
        {
            var basePoint=V(x,LakeY,z);
            var side=XZ(turn);
            var longAxis=XZ(turn+PI*.5f);
            var deck=basePoint+up*.938f;
            LakeSail(deck,side,longAxis);
            // 收绳箱、舷灯和前后支索。甲板外的碎白波纹轮廓留出波谷，
            // 同一条船从岸边和滑翔时分别能看见桅杆投影与船边的尾水。
            var box=deck-longAxis*1.451f+up*.277f;
            Block(box,longAxis*1.118f,up*.44f,side*1.512f,Maple,Finish.Timber);
            Block(box+up*.241f,longAxis*1.227f,up*.105f,side*1.558f,Capstone,Finish.Timber);
            for(int a=-1;a<=1;a+=2)
            {
                var end=deck+longAxis*(a*2.81f)+up*.217f;
                Lathe(deck+up*4.954f,end,.019f,.023f,0x805238,Finish.Timber,5);
                var hook=deck+up*.991f+longAxis*(a*2.698f);
                Lathe(end,hook,.079f,.052f,OakBrown,Finish.Timber,6);
                Bar(hook,hook+side*.361f,.047f,.043f,OakBrown);
                Lantern(hook+side*.329f,.488f);
                for(int j=0;j<3;j++)
                {
                    float h=j*.013f+.031f;
                    Vector3 Edge(float t,float offset)
                    {
                        float wake=.47f+.613f*Sin(t*PI)+.307f*j+.12f*Sin(t*6.46f);
                        return basePoint+longAxis*((t-.5f)*(6.141f+j*.467f))+
                               side*(a*(wake+offset))+up*h;
                    }
                    for(int i=0;i<16;i++)
                    {
                        float t=i/16f;
                        if(i%5==j+1)continue;
                        float width=.151f-.032f*j;
                        solid.Quad(Edge(t,0),Edge(t,.49f*width),Edge(t+.058f,width),Edge(t+.058f,0),
                            j==0?0xb4efed:0x79dbda,Finish.Pool,up);
                    }
                }
            }
            // 肋骨截面从船尾到船头逐渐收窄，甲板端部抬起，舷边保留两条金漆饰线。
            Vector3 Hull(int i,int s,float y)
            {
                float t=i/8f;
                float halfWidth=(.212f+.813f*Sin((.128f+t*.861f)*PI))*(.557f+y*.41f);
                return basePoint+longAxis*((t-.5f)*5.98f)+side*(s*halfWidth)+up*(y-.348f+Pow(2*t-1,2)*.216f);
            }
            for(int i=0;i<8;i++)
            {
                solid.Quad(Hull(i,-1,1.318f),Hull(i,1,1.318f),Hull(i+1,1,1.318f),Hull(i+1,-1,1.318f),
                    0xb17946,Finish.Timber,up);
                for(int s=-1;s<=1;s+=2)
                {
                    void Ring(float a,float b,int c)
                    {
                        solid.Quad(Hull(i,s,a),Hull(i,s,b),Hull(i+1,s,b),Hull(i+1,s,a),c,Finish.Timber,side*s);
                    }
                    Ring(0,.785f,0x613833);
                    Ring(.785f,1.012f,0xca934f);
                    Ring(1.012f,1.318f,x<0?0x266674:0x89452c);
                    Bar(Hull(i,s,1.319f),Hull(i+1,s,1.319f),.094f,.138f,OakBrown);
                }
            }
            for(int k=0;k<=8;k+=8)
                solid.Quad(Hull(k,-1,0),Hull(k,1,0),Hull(k,1,1.318f),Hull(k,-1,1.318f),
                    OakBrown,Finish.Timber,k==0?-longAxis:longAxis);
        }

        // 双环礁托起通红灯帽。透过近景帆桁仍能看见岛上塔灯。
        void Beacon(Vector3 p)
        {
            for(int i=0;i<17;i++)
                Arch(p+up*.047f,right,forward,4.616f,4.728f,i*Tau/17,i*Tau/17+.268f,.019f,
                    0xc0f5eb,Finish.Pool,4);
            for(int j=0;j<27;j++)
            {
                float t=j*Tau/27;
                var q=p+XZ(t)*R(1.22f,3.71f)-up*.339f;
                var r=V(R(1.11f,1.92f),R(.81f,1.489f),R(.92f,1.635f));
                Boulder(q,r,0x758d93,Finish.Cliff);
                Bunch(q+up*(r.y*.821f),R(.627f,1.178f),j%3==0?5:6);
            }
            void Tube(float a,float b,float r,float w,int hue,Finish k=Finish.Stone)
                =>Lathe(p+up*a,p+up*b,r,w,hue,k,12,PI/12);
            Tube(-.54f,1.38f,3.22f,2.61f,0x8f948a);
            Tube(1.383f,1.694f,2.75f,2.654f,0x82ad57,Finish.Grass);
            Tube(1.691f,2.04f,2.271f,2.126f,0xb0b0ad);
            Tube(2.03f,5.24f,1.913f,1.43f,0xf3dfbf);
            Tube(5.238f,5.764f,1.536f,1.838f,0xb44937,Finish.Timber);
            Tube(5.76f,5.911f,1.862f,1.868f,Capstone);
            Tube(5.91f,7.427f,1.173f,1.173f,0xffd77e,Finish.Light);
            Tube(7.421f,7.598f,1.627f,1.652f,OakBrown,Finish.Timber);
            Tube(7.598f,9.834f,1.684f,.062f,0xce483a,Finish.Roof);
            Tube(9.78f,10.915f,.065f,.041f,Brass,Finish.Brass);
            Pennon(p+up*10.88f,right,2.149f,0x1f907f);
            for(int i=0;i<12;i++)
            {
                var d=XZ((i+.5f)*Tau/12);
                Bar(p+d*1.204f+up*5.91f,p+d*1.204f+up*7.481f,.138f,.118f,Pewter,Finish.Cloth);
                if(i%3==1)
                {
                    Block(p+d*1.571f+up*3.68f,Cross(d,up)*.919f,up*1.673f,d*.36f,0xf6e8be);
                    Pane(p+d*1.744f+up*3.07f,d,.689f,1.274f,false,true,Maple,0);
                }
            }
        }

        void LakeSail(Vector3 p,Vector3 x,Vector3 z)
        {
            // 帆面沿桅杆分片，弧度与缝边在网格中生成，旗尾的风动权重单独烘焙。
            Lathe(p+up*.026f,p+up*5.52f,.073f,.038f,0x79513d,Finish.Timber);
            var boom=p+up*1.28f;
            var axis=(z*.26f+x*1.26f).normalized;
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
    }
}
