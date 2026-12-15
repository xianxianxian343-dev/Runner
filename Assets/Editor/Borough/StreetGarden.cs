using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        // 只给旧路增加三个合批网格。所有点位均相对各自路段，切换段序或回收时阴影一起移动。
        readonly Stroke contact = new Stroke("Shade");
        const int Pewter = 0x3a4565, Brass = 0xdab273;
        const float Walk = .258f;

        internal IEnumerable<Mesh> BuildTown(Transform street)
        {
            foreach (var holder in street.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!holder.sharedMesh) continue;
                var t=holder.transform;
                var p=street.InverseTransformPoint(t.position);
                float yaw=(t.eulerAngles.y-street.eulerAngles.y)*Deg2Rad;
                var x=XZ(-yaw);
                var z=XZ(PI*.5f-yaw);
                var foot=V(p.x,Walk,p.z);
                // 根据模型名而非层级名取样，兼容店铺外独立放置的摊位、树和后加的街灯。
                switch (holder.sharedMesh.name)
                {
                    case "Prop_StreetLamp": StreetLamp(foot); break;
                    case "Prop_StandingBanner": PoolShade(foot,.82f,.72f,.64f); break;
                    case "Prop_WoodenBench":
                        PoolShade(foot,1.49f,.84f,.56f,-yaw);
                        PoolShade(foot-x*.69f,.53f,.58f,.43f);
                        PoolShade(foot+x*.69f,.53f,.58f,.43f);
                        break;
                    case "Prop_OverheadBunting":
                        PoolShade(foot+right*4.8f,.66f,.69f,.68f);
                        PoolShade(foot+left*4.8f,.66f,.69f,.68f);
                        break;
                    case "Prop_Bush_Flower": FlowerBox(foot,x,z); break;
                    case "Prop_CafeSet": PoolShade(foot,1.68f,1.48f,.55f); break;
                    case "Prop_MarketStall": Merchant(foot,z,x); break;
                    case "Prop_StoneFountain": Fountain(foot); break;
                    case "Mondstadt_Windmill": MillGallery(foot); break;
                    case "Mondstadt_StoneArch": FlowerGate(p.z); break;
                    case "Mondstadt_House_Red":
                    case "Mondstadt_House_Teal":
                    case "Mondstadt_Tavern":
                        if(segment!=5) Eaves(p,holder.sharedMesh.name);
                        break;
                    case "Prop_Tree_Broadleaf":
                    case "Prop_Tree_Cypress":
                        if (segment!=5) PoolShade(foot,1.5f,1.42f,.47f);
                        if (holder.sharedMesh.name=="Prop_Tree_Broadleaf" && Abs(p.x)<15 && segment!=5)
                            StreetFoliage(foot);
                        break;
                    case "Prop_WoodenBoat": LakeSail(p,x,z); break;
                }
            }

            for (int side=-1; side<=1; side+=2)
            {
                Gutter(side);
                if(segment==1) StreetHedge(side);
                if(segment==3) Parapet(side);
                if(segment==4) Vineyard(side);
                if(segment==5) WestWall(side);
            }
            yield return solid.Bake();
            yield return plants.Bake();
            yield return contact.Bake();
        }

        // 草叶、长椅和灯座接地处加软影。椭圆和线性边缘统一用 UV 表示，可顺应旋转过的长条花槽。
        void PoolShade(Vector3 p,float w,float d,float opacity,float yaw=0)
            => Dapple(p,XZ(yaw)*w,XZ(yaw+PI*.5f)*d,opacity,false);

        void Dapple(Vector3 p,Vector3 x,Vector3 z,float opacity,bool strip)
        {
            int Point(float a,float b)
            {
                var v=p+x*a+z*b;
                // 只在对应的高程着色，门柱的大范围环境遮蔽不能投到矮一阶的赛道上。
                if (v.y>.12f) v.x=Sign(p.x)*Mathf.Max(4.08f,Abs(v.x));
                return contact.DotAt(v,up,0xffffff,Finish.Stone,new Vector4(a,strip?0:b,opacity,strip?1:0));
            }
            int i=Point(-1,-1);
            contact.Patch(i,Point(-1,1),Point(1,1),Point(1,-1));
        }

        void Gutter(int side)
        {
            // 靠路沿内壁仅 52 cm 的柔边，保留原有的车道金线和星币轮廓。
            Dapple(V(side*4,.023f,20),right*.52f,forward*20,.51f,true);
            Dapple(V(side*4.53f,Walk,20),right*.25f,forward*20,.23f,true);
            int grates=segment==3 || segment==4 ? 2 : 3;
            for (int i=0;i<grates;i++)
            {
                float z=(i+.5f)*40/grates+Sin(i*3.1f+segment)*1.56f;
                var p=V(side*3.715f,.019f,z);
                Box(p,.389f,.013f,.89f,0x96755e,Finish.Timber);
                Box(p+up*.009f,.334f,.009f,.82f,0x655d56,Finish.Cloth);
                for (int j=-3;j<=3;j++)
                    Box(p+up*.017f+forward*(j*.11f),.35f,.012f,.045f,0xab977a,Finish.Brass);
            }
        }

        void StreetHedge(int s)
        {
            // 保留通往湖岸的视线，只对街角露出的草坪加几处矮丛和丁香。
            float[] corners=s<0 ? new[] {2.17f,13.68f,22.74f,27.33f,36.39f} : new[] {1.3f,9.52f,13.38f,21.86f,25.63f,38.31f};
            foreach(float z in corners)
            {
                var p=V(s*8.58f,.213f,z);
                PoolShade(p+up*.046f,1.56f,1.83f,.43f);
                Hedge(p,R(.71f,1.06f));
                for(int j=0;j<8;j++)
                    Bunch(p+V(-s*R(.57f,.91f),0,R(-1.09f,1.08f)),R(.31f,.69f),Pick(5,6,7));
            }
        }

        void StreetLamp(Vector3 p)
        {
            PoolShade(p,.74f,.66f,.72f);
            for (int i=0;i<2;i++)
                Lathe(p+up*(.485f+i*.112f),p+up*(.542f+i*.112f),.134f,.124f,Brass,Finish.Brass);
            if(segment==3 || p.z<5 || p.z>35) return;
            // 花篮避开朝内的灯笼，挂在逆行车方向一侧。
            var a=p+up*2.37f;
            var b=a+back*.49f;
            Bar(a,b,.059f,.059f,Pewter,Finish.Cloth);
            Bar(a-up*.33f,b+forward*.096f,.036f,.036f,Pewter,Finish.Cloth);
            var pot=b-up*.53f;
            for (int i=0;i<3;i++)
                Lathe(b,pot+XZ(i*Tau/3)*.236f,.009f,.01f,0xa67d57,Finish.Brass,4);
            Lathe(pot-up*.22f,pot,.125f,.235f,0x97563a,Finish.Timber);
            Lathe(pot-up*.049f,pot+up*.01f,.246f,.25f,Brass,Finish.Brass);
            Boulder(pot+up*.054f,V(.244f,.141f,.246f),0x649c4c,Finish.Leaf,5);
            Bunch(pot,.52f,Pick(6,7,8),0xffffff,3);
            Trailer(pot+back*.198f,.59f,.49f,12);
        }

        void FlowerBox(Vector3 p,Vector3 x,Vector3 z)
        {
            PoolShade(p,1.64f,1.03f,.73f,Atan2(x.z,x.x));
            int tint=segment==4 ? 7 : Pick(6,7,8);
            for(int i=-2;i<=2;i++)
            {
                var q=p+x*(.29f*i)+z*R(-.17f,.17f);
                Bunch(q+up*.59f,R(.45f,.71f),i==0?9:tint,0xffffff,2);
                Bunch(q+up*.32f+z*(Chance(.5f)?.36f:-.36f),.46f,5);
            }
            if (Chance(.4f)) Butterfly(p+up*1.38f,.114f);
        }

        void StreetFoliage(Vector3 p)
        {
            // 原有球冠保留受光体积，边缘点缀离散的浅色叶团。
            for (int i=0;i<24;i++)
            {
                var n=XZ(R(0,Tau));
                var v=p+n*R(1.24f,1.68f)+up*R(3.93f,5.36f);
                Card(v+up*.02f,Quaternion.Euler(0,R(-51,51),0)*n*R(1.16f,1.82f),up*R(.84f,1.51f),Pick(0,1),
                     Pick(0x6abf57,0x6fb641,0x9aca50),(.75f*up+n).normalized,.084f,Finish.Leaf);
            }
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
