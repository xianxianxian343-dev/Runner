using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        // 混合沿用野外跑道的风动植被与本区独立的石材、砖木、接触影三层。
        // 所有城建只在导入阶段执行。低处留出三车道，跨街构件额外留出展翼空间。
        readonly Stroke contact = new Stroke("Shade");
        const int Pewter = 0x31405b, Brass = 0xd6a257, Maple=0x995738, OakBrown=0x684035;
        const int Limestone=0xb4b3b6, Capstone=0xecd9bc, Plaster=0xffebc1;
        const float Walk=.223f;
        static Vector3 Side(int s,float x,float z,float y=0)=>V(x*s,Walk+y,z);

        internal System.Collections.Generic.IEnumerable<Mesh> BuildTown(Transform street)
        {
            if(!street || !street.Find("EndPoint") ||
               (street.Find("EndPoint").localPosition-forward*40).sqrMagnitude>1e-6f)
                throw new System.IO.InvalidDataException("城镇端点必须是正前方 40 米");
            for(int s=-1;s<=1;s+=2)
            {
                Gutter(s);
                TownBank(s);
            }
            switch(segment)
            {
                case 1: MarketLane();break;
                case 2: WindPlaza();break;
                case 3: CiderBridge();break;
                case 4: HarvestManor();break;
                case 5: CityRamparts();break;
            }
            var land=solid.Bake();
            BoroughFaces.Trim(land);
            new BoroughLight().Bake(land);
            yield return land;
            yield return plants.Bake();
            yield return contact.Bake();
        }

        // 两端与野外草坡共享同一横截面。湖岸在桥头内收，留桥面和小码头。
        float TownHeight(float x,float z)
        {
            x=Abs(x);
            float edge=Mathf.Min(z,40-z);
            float cap=Walk-2.98f*Rise(19.5f,26,x);
            float wave=.6f+.36f*Sin(z*.41f+x*.71f)+.13f*Sin(x*1.17f-z*1.07f);
            if(segment==3)
                return Mathf.Lerp(cap,-3.71f-.92f*wave,Rise(.07f,3.11f+wave,edge));
            float height=Walk+Rise(17.1f,29,x)*(2.86f+wave*4.79f)+Rise(29,41,x)*4;
            if(segment==4)
            {
                height=Mathf.Lerp(Walk,height,.262f+.64f*Rise(15,31,z));
                height+=Rise(8,17.9f,x)*(1.16f+wave*.47f);
            }
            return Mathf.Lerp(cap,height,Rise(.07f,5.23f,edge));
        }

        void TownBank(int s)
        {
            float[] band={6.30f,7.2f,8,9,10,12,14,15,17.1f,18,19.5f,21,22,24,26,29,33,38,41,48};
            // 铺装与草皮在接缝处共用坐标，材质索引分开，避免三角形内插串色。
            bool paving=segment!=3 && segment!=4;
            if(paving) Strip(0,8,true);
            Strip(paving ? 8:0,band.Length-1,false);
            void Strip(int start,int end,bool plaza)
            {
                int stride=end-start+1;
                for(int j=0;j<=72;j++)
                for(int i=start;i<=end;i++)
                {
                    float x=band[i]*s,z=j*(40/72f);
                    if(j==72)z=40;
                    int swatch=plaza?0xc7b6a5:segment==4?0x9bbd48:0x72ac5e;
                    float y=TownHeight(x,z);
                    if(y<-.41f)swatch=0x7a9a92;
                    Vector3 n=V(TownHeight(x-.13f,z)-TownHeight(x+.13f,z),.26f,TownHeight(x,z-.13f)-TownHeight(x,z+.13f)).normalized;
                    int index=solid.DotAt(V(x,y,z),n,Mix(swatch,0x568b8c,.61f*Rise(19,43,Abs(x))),plaza ? Finish.Stone : Finish.Grass);
                    if(i>start && j>0)solid.Patch(index-stride-1,index-1,index,index-stride,s<0);
                }
            }
            if(segment==3)return;
            // 中景的果园、苍松与山脊自成一层，建筑开口处也能看到真实视差。
            for(int j=0;j<35;j++)
            {
                float x=s*R(18.75f,39),z=R(4.16f,35.86f);
                var p=V(x,TownHeight(x,z)-.27f,z);
                float scale=R(1,2.77f);
                if(j%4==1)
                    Pine(p,R(3.52f,7.65f));
                else
                {
                    int tint=Abs(x)<23.1f?Pick(0x5c9743,0x4e9569,0x7bb14d):Pick(0x438275,0x548b7b,0x70a057);
                    Crown(p+up*(scale*.63f),V(1,R(.63f,1.24f),.98f)*scale,tint,1,9);
                }
            }
        }

        // 接触影只投到本路段的地表，边缘与跨段相机擦过时都不能悬空。
        void PoolShade(Vector3 p,float w,float d,float opacity,float yaw=0)
        {
            float limit=Mathf.Min(p.z,40-p.z)-.013f;
            if(limit<=.02f)return;
            var x=XZ(yaw)*w;
            var z=XZ(yaw+PI*.5f)*d;
            var fraction=Mathf.Min(1,limit/(Abs(x.z)+Abs(z.z)+.0001f));
            x.z*=fraction;z.z*=fraction;
            Dapple(p+up*.006f,x,z,opacity,false);
        }

        void Dapple(Vector3 p,Vector3 x,Vector3 z,float opacity,bool strip)
        {
            int Point(float a,float b)
            {
                var v=p+x*a+z*b;
                if(v.y>.119f)v.x=Sign(p.x)*Mathf.Max(4.5f,Abs(v.x));
                return contact.DotAt(v,up,0xffffff,Finish.Stone,new Vector4(a,strip?0:b,opacity,strip?1:0));
            }
            int i=Point(-1,-1);
            contact.Patch(i,Point(-1,1),Point(1,1),Point(1,-1));
        }

        void Gutter(int side)
        {
            Dapple(V(side*4,.011f,20),right*.47f,forward*20,.57f,true);
            Dapple(Side(side,4.76f,20,.009f),right*.245f,forward*20,.31f,true);
            int grates=segment==3 || segment==4 ? 2 : 3;
            for (int i=0;i<grates;i++)
            {
                float z=(i+.5f)*40/grates+Sin(i*3.1f+segment)*1.56f;
                var p=V(side*3.765f,.006f,z);
                Box(p,.389f,.013f,.89f,0x96755e,Finish.Timber);
                Box(p+up*.009f,.334f,.009f,.82f,0x655d56,Finish.Cloth);
                for (int j=-3;j<=3;j++)
                    Box(p+up*.017f+forward*(j*.11f),.35f,.012f,.045f,0xab977a,Finish.Brass);
            }
        }

        void CopperLamp(int s,float z,float x=4.94f,bool basket=true)
        {
            var p=Side(s,x,z);var n=left*s;
            PoolShade(p,.65f,.67f,.71f);
            void Ring(float a,float b,float r,float w,int hue,Finish mat)
                =>Lathe(p+up*a,p+up*b,r,w,hue,mat,8,PI/8);
            Ring(0,.15f,.323f,.29f,Limestone,Finish.Stone);
            Ring(.154f,.29f,.257f,.174f,Capstone,Finish.Stone);
            Ring(.29f,.41f,.151f,.144f,Pewter,Finish.Cloth);
            Ring(.41f,.46f,.16f,.16f,Brass,Finish.Brass);
            Ring(.46f,.81f,.142f,.094f,Pewter,Finish.Cloth);
            Ring(.81f,3.38f,.087f,.061f,Pewter,Finish.Cloth);
            Ring(2.52f,2.57f,.115f,.116f,Brass,Finish.Brass);
            Ring(3.32f,3.47f,.089f,.116f,Brass,Finish.Brass);
            Ring(3.47f,3.73f,.115f,0,Pewter,Finish.Cloth);
            Vector3 F(float a,float b)=>p+n*a+up*b;
            Sweep(new[]{F(0,3.24f),F(.19f,3.31f),F(.53f,3.51f),F(.846f,3.56f),F(1.132f,3.436f),
                        F(1.187f,3.32f),F(1.111f,3.25f),F(1.019f,3.291f)},
                new[]{.066f,.064f,.06f,.053f,.041f,.04f,.036f,.027f},Pewter,Finish.Cloth,6,.0f);
            Bar(F(0,2.75f),F(.61f,3.488f),.051f,.046f,Pewter,Finish.Cloth);
            Arch(F(.224f,3.166f),n,up,.105f,.14f,0,Tau,.048f,Brass,Finish.Brass,9);
            Lantern(F(.78f,3.54f),.795f);
            if(!basket)return;
            var a=p+up*2.36f;
            var hook=a+back*.496f;
            Bar(a,hook,.052f,.047f,Pewter);
            Bar(a-up*.36f,hook+forward*.096f,.037f,.044f,Pewter);
            var pot=hook-up*.547f;
            for(int i=0;i<3;i++)Lathe(hook,pot+XZ(i*Tau/3)*.218f,.013f,.009f,Brass,Finish.Brass,4);
            Lathe(pot-up*.248f,pot,.118f,.213f,0xb15b39,Finish.Timber);
            Lathe(pot-up*.044f,pot+up*.011f,.236f,.243f,Brass,Finish.Brass);
            Bunch(pot,.49f,Pick(6,7,8),0xffffff,3);
            Trailer(pot+back*.192f,.52f,.51f,12);
        }

        void Lantern(Vector3 top,float h)
        {
            Vector3 Q(float y)=>top+down*(y*h);
            Lathe(top,Q(.193f),.023f,.029f,Pewter,Finish.Cloth,5);
            Lathe(Q(.183f),Q(.38f),.041f*h,.244f*h,Pewter,Finish.Cloth,6);
            Lathe(Q(.38f),Q(.401f),.246f*h,.245f*h,Brass,Finish.Brass,6);
            Lathe(Q(.399f),Q(.815f),.195f*h,.136f*h,0xffdc88,Finish.Light,6);
            for(int i=0;i<6;i++)Lathe(Q(.399f)+XZ(i*Tau/6)*.19f*h,Q(.819f)+XZ(i*Tau/6)*.132f*h,
                                          .017f,.015f,Pewter,Finish.Cloth,4);
            Lathe(Q(.821f),Q(.94f),.177f*h,.057f*h,Pewter,Finish.Cloth,6);
            Lathe(Q(.94f),Q(1),.064f*h,0,Brass,Finish.Brass,6);
        }

        void Trough(int s,float x,float z,float length,int flower,bool stone=true)
        {
            var p=Side(s,x,z);
            PoolShade(p,.89f,length*.77f,.65f);
            var baseColor=stone?0xaaa698:0x845036;
            var lip=stone?Capstone:0xb17048;
            var k=stone?Finish.Stone:Finish.Timber;
            Box(p+up*.067f,.634f,.129f,length-.27f,baseColor,k);
            Box(p+up*.282f,.716f,.309f,length-.12f,Shade(baseColor,1.105f),k);
            Box(p+up*.45f,.832f,.108f,length,lip,k);
            Box(p+up*.50f,.618f,.061f,length-.16f,0x533c37,Finish.Bark);
            for(int i=0;i<length*5;i++)
            {
                var q=p+forward*(R(-.41f,.41f)*length)+up*.504f+right*R(-.242f,.242f);
                Bunch(q,R(.29f,.59f),i%3==0?5:flower,0xffffff,2);
                if(i%3==1)Bunch(q,R(.4f,.55f),1,0x7dac34);
            }
            if(length>1.9f)Butterfly(p+up*1.18f,.117f);
        }

        // 连接两端的藤条沿抛物线垂下。叶片朝立面与镜头之间展开，掠过店面时也能读到叶形。
        void Garlands(Vector3 a,Vector3 b,float dip,float drop,int flower)
        {
            Vector3 direction=(b-a).normalized;
            int count=CeilToInt(Distance(a,b)/.46f);
            Vector3 P(float t) => Vector3.Lerp(a,b,t)-up*(4*dip*t*(1-t));
            var path=new Vector3[count+1];
            var r=new float[count+1];
            float yaw=Atan2(direction.z,direction.x);
            for(int i=0;i<=count;i++)
            {
                var p=P((float)i/count);
                path[i]=p;
                r[i]=.028f;
                if(i==0) continue;
                var q=P((i-.5f)/count);
                float w=R(.72f,.97f);
                Trailer(q+up*.045f,w,drop*R(.56f,1.29f),Chance(.36f)?12:flower,yaw+R(-.24f,.24f));
                Card(q-up*.12f,XZ(yaw+R(-.49f,.49f))*w,up*R(.29f,.49f),1,
                    Pick(0x6ca64a,0x669445,0x8ebe54),(up+back*.42f).normalized,.036f,Finish.Leaf);
            }
            Sweep(path,r,0x556333,Finish.Bark,4);
        }
    }
}
