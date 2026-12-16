using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        // 街区一 · 花市。左右立面不做镜像，拐角留给摊贩和围坐的露台，
        // 开局最先出现的暖色雨篷、蓝绿玻璃与一条高悬的小旗串负责引导视线。
        void MarketLane()
        {
            Lodge(-1,8.4f,4.25f,6.18f,0xb74331,0,2,.077f);
            Lodge(-1,9.73f,13.15f,7.41f,0xc45535,1,1,.125f);
            Lodge(-1,8.59f,24.13f,7.67f,0x31646a,2,2,.128f);
            Lodge(-1,9.46f,34.13f,7.78f,0xa24336,0,1,.11f);
            Lodge(1,8.44f,4.39f,6.64f,0x427479,2,1,.102f);
            Lodge(1,9.93f,14.46f,7.68f,0xce5631,0,2,.173f);
            Lodge(1,12.21f,24.76f,6.34f,0xbd553b,3,1,.077f);
            Lodge(1,8.19f,34.14f,7.7f,0xbd4d32,1,2,.114f);

            Terrace(-1,5.72f,2.6f);
            CopperLamp(-1,6.63f);
            Trough(-1,5.12f,9.01f,2.15f,6);
            MarketStall(-1,6.11f,13.69f,0x3d9791,true);
            Chestnut(-1,6.14f,18.54f,5.45f);
            GardenSeat(-1,5.43f,21.37f);
            CopperLamp(-1,24.07f,5.07f,false);
            Trough(-1,5.18f,26.55f,2.97f,9);
            Chestnut(-1,6.55f,29.89f,5.46f);
            Terrace(-1,5.98f,33.01f);
            CopperLamp(-1,36.12f);
            Trough(-1,5.29f,38.58f,1.83f,8,false);

            Trough(1,5.21f,2.03f,2.88f,7);
            GardenSeat(1,5.69f,4.95f);
            Chestnut(1,5.924f,8.83f,8.99f);
            CopperLamp(1,11.32f);
            Terrace(1,6.11f,14.02f);
            Trough(1,5.14f,16.96f,1.87f,9);
            CopperLamp(1,19.15f,5.11f,false);
            MarketStall(1,6.33f,23.67f,0xd15839,false);
            Chestnut(1,5.978f,27.96f,8.83f);
            CopperLamp(1,31.78f);
            Trough(1,5.36f,34.44f,2.82f,7,false);
            GardenSeat(1,5.49f,37.64f);

            // 一处跨街庆典花束。中间的彩旗底端比展翼动画最高点再留净空。
            Vector3 a=Side(-1,8.57f,23.58f,8.288f);
            Vector3 b=Side(1,9.42f,17.92f,8.578f);
            Flags(a,b,.59f,19);
            for(int s=-1;s<=1;s+=2)
                for(int j=0;j<3;j++)
                    Cottage(Side(s,18.07f,6.41f+12.7f*j,1.82f),1.45f,Pick(0x924332,0x3d606f,0xba5c3e));
            Swallow(V(-2.1f,7.92f,14.14f),.82f,.84f);
            Swallow(V(-1.91f,8.26f,14.88f),.93f,1.77f);
        }

        void Flags(Vector3 from,Vector3 to,float dip,int count)
        {
            Vector3 Q(float t)=>Vector3.Lerp(from,to,t)-up*(dip*4*t*(1-t));
            var n=Cross(up,to-from).normalized;
            int[] colors={0x288888,0xf5c66a,0xcf5f4b,0x378c86,0xf1e8b2};
            for(int j=0;j<count;j++)
            {
                float f=j/(float)count;
                Lathe(Q(f),Q(f+1f/count),.024f,.024f,OakBrown,Finish.Cloth,5,0,false);
                var a=Q(f+.119f/count);var b=Q(f+.884f/count);
                var c=Q(f+.5f/count)-up*(.517f+.138f*Sin(.63f*j));
                int id=solid.DotAt(a,n,colors[j%5],Finish.Ribbon,new Vector4(0,0,0,j*.4f));
                solid.DotAt(b,n,colors[j%5],Finish.Ribbon,new Vector4(0,0,0,j*.4f));
                solid.DotAt(c,n,colors[j%5],Finish.Ribbon,new Vector4(0,0,.147f,j*.4f));
                solid.Tri(id,id+1,id+2);
                solid.Tri(id,id+1,id+2,true);
            }
        }

        // 花摊和果摊共用斜顶棚架，柜台下方有可从斜侧看到的货架和菱形包角。
        void MarketStall(int s,float x,float z,int cloth,bool flowers)
        {
            var p=Side(s,x,z);
            var n=left*s;
            PoolShade(p,2.09f,2.76f,.74f);
            Box(p+up*.44f,1.122f,.81f,3.61f,Maple,Finish.Timber);
            Box(p+up*.842f,1.248f,.13f,3.785f,0xc27c49,Finish.Timber);
            Box(p+up*.109f,1.187f,.154f,3.734f,OakBrown,Finish.Timber);
            var top=p+up*2.86f-n*1.21f;
            Canopy(top,n,4.207f,2.19f,cloth);
            for(int b=-1;b<=1;b+=2)
            {
                var post=top+forward*(b*1.81f);
                Bar(post,post-up*2.86f,.117f,.116f,OakBrown);
                Bar(post-up*.036f,post+n*2.189f-up*.455f,.066f,.098f,OakBrown);
                Bar(post-up*.968f,post+n*1.406f-up*.322f,.067f,.078f,OakBrown);
                Lantern(post+n*1.792f-up*.402f,.59f);
                var q=p+forward*(1.69f*b)+n*.586f;
                Bar(q+up*.165f,q+up*.782f,.092f,.118f,OakBrown);
            }
            for(int j=-2;j<=2;j++)
            {
                var q=p+forward*(j*.747f)+up*.901f;
                Kite(q+n*.594f-up*.433f,forward*.198f,up*.251f,n*.04f,0xf0b85d);
                if(!flowers)
                {
                    FruitBox(q,j<0?0xde4d26:j==0?0xa5b321:0xf99e1e);
                    continue;
                }
                Lathe(q,q+up*.291f,.183f,.271f,0xb55e37,Finish.Timber);
                Lathe(q+up*.27f,q+up*.34f,.292f,.292f,0xf3aa64,Finish.Timber);
                for(int k=0;k<7;k++)
                    Bunch(q+up*.335f+XZ(k*2.75f)*.217f,R(.402f,.845f),k==1?5:j%2==0?6:8);
                Trailer(q+n*.265f+up*.304f,.403f,.452f,12,PI*.5f);
            }
            Trough(s,x,z-2.69f,1.024f,7,false);
            if(!flowers) FruitBox(p+forward*2.394f,0xcc4325);
        }

        // 小圆桌保留热茶与杯垫的暖色点光，座凳沿街道纵向放置。
        void Terrace(int s,float x,float z)
        {
            var p=Side(s,x,z);
            PoolShade(p,1.181f,1.957f,.63f);
            Lathe(p,p+up*.157f,.36f,.116f,Pewter,Finish.Cloth);
            Lathe(p+up*.148f,p+up*.691f,.091f,.072f,Pewter,Finish.Cloth);
            Lathe(p+up*.679f,p+up*.791f,.598f,.595f,0x945632,Finish.Timber,12);
            Lathe(p+up*.744f,p+up*.767f,.606f,.608f,Brass,Finish.Brass,12);
            for(int k=-1;k<=1;k+=2)
            {
                var seat=p+forward*(k*.938f);
                Lathe(seat+up*.405f,seat+up*.507f,.323f,.327f,Maple,Finish.Timber);
                for(int j=0;j<3;j++)
                {
                    var axis=XZ(j*Tau/3);
                    Bar(seat+axis*.282f,seat+axis*.176f+up*.412f,.081f,.081f,OakBrown);
                }
                var cup=p+up*.792f+forward*(k*.37f);
                Lathe(cup,cup+up*.019f,.147f,.155f,0xffefcd,Finish.Cloth);
                Lathe(cup+up*.019f,cup+up*.171f,.075f,.112f,0xf5ddbc,Finish.Cloth);
                Lathe(cup+up*.171f,cup+up*.185f,.09f,.093f,0x986235,Finish.Timber);
            }
            Lathe(p+up*.796f,p+up*1.016f,.127f,.058f,0x218492,Finish.Cloth);
            Bunch(p+up*.949f,.416f,8,0xffffff,3);
        }

        void FruitBox(Vector3 p,int fruit)
        {
            if(p.y<=Walk+.008f)PoolShade(p,.8f,.86f,.52f);
            Box(p+up*.172f,.57f,.31f,.68f,0x7d4938,Finish.Timber);
            for (int s=-1;s<=1;s+=2)
            {
                Box(p+V(.302f*s,.311f,0),.058f,.129f,.716f,0xb88152,Finish.Timber);
                Box(p+V(0,.31f,.354f*s),.63f,.129f,.054f,0xcf9857,Finish.Timber);
            }
            for (int row=-1;row<=1;row++)
            for (int col=-1;col<=1;col++)
            {
                var a=p+V(.18f*row,.384f+R(0,.039f),.212f*col);
                Boulder(a,V(.095f,.094f,.101f),Shade(fruit,R(.9f,1.1f)),Finish.Cloth,5,.035f);
                if(Chance(.44f)) Bunch(a+up*.062f,.118f,1,0x79a748,1);
            }
        }
    }
}
