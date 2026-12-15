using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    internal sealed partial class Region
    {
        const float Pond = -1.34f;
        bool Forest => segment <= 9;
        bool Ford => segment == 7;
        bool Gorge => segment == 12;

        public IEnumerable<Mesh> Build()
        {
            Surface();
            solid.BeginHill();
            Foothills(-1);
            Foothills(1);
            solid.EndHill();
            if (Forest) Woodlands();
            else WindRuins();
            yield return road.Bake();
            yield return solid.Bake();
            yield return plants.Bake();
            yield return air.Bake();
        }

        static float Rise(float a,float b,float t)
            => SmoothStep(0,1,InverseLerp(a,b,t));

        // 所有路段在 z=0/40 精确回到同一断面。路面宽 8 米，两侧路肩与城内人行道同高。
        float Bank(float x,float z)
        {
            float edge = Mathf.Min(z,40-z);
            float t = Rise(.15f,6.3f,edge);
            float u = Abs(x);
            float verge = .223f-2.98f*Rise(19.5f,26,u);
            float noise = Sin(x*.72f+z*.53f+segment)+.45f*Sin(z*.92f-x*.84f);
            float lean = Rise(4,7,u);
            float hill = Rise(6.2f,19,u);
            float sky = Rise(18,44,u);
            float floor = .19f+lean*(.19f*noise+.16f);
            float swell = Sin(z*.23f+segment*2.7f+x*.21f)*.49f+.51f;
            float height = (Forest ? 1.68f : 1.16f)+swell*(segment == 9 ? 2 : 3.73f);
            floor += hill*(height+.52f*noise)+sky*(3.5f+7*swell+noise);
            if (Ford) floor -= 3.85f*(1-Rise(10.7f,15.5f,u));
            if (Gorge) floor -= 14f*(1-Rise(11.4f,23,u));
            if (Ford || Gorge)
            {
                // 让水线和峡谷沿岸形成不规则转折，并在桥头保留一段台地。
                float wave=.82f*Sin(x*.89f+z*.24f)+.63f*Sin(x*1.47f+.98f);
                t=Rise(.18f,7.42f+wave*1.56f,edge);
            }
            if (segment == 9) floor *= 1-.53f*Rise(6,13,u);
            float y=Mathf.Lerp(verge,floor,t);
            if(Forest && !Ford && u<4.35f)
            {
                float root=3.32f+.11f*Sin(z*.77f)+.09f*Sin(z*1.77f);
                float bend=Rise(.17f,1.49f,edge);
                float curve=Mathf.Lerp(Rise(3.81f,4,u),Rise(root,4.28f,u),bend);
                y=Mathf.Lerp(-.026f,y,curve);
            }
            return y;
        }

        Vector3 Ground(float x,float z,float y = 0)
            => V(x,(Abs(x)<4 ? Mathf.Max(0, Bank(x,z)) : Bank(x,z))+y,z);

        int GrassHue(float x,float z)
        {
            float light = .5f+.21f*Sin(x*1.55f-z*.49f)+.18f*Cos(z*1.53f+x*.29f)+.1f*Sin(x+z);
            switch(segment)
            {
                case 6: return Mix(0x659a43,0xc2d93c,light);
                case 7: return Mix(0x3b9867,0xb2d64d,light);
                case 8: return Mix(0x38846a,0x83c657,light);
                case 9: return Mix(0x83bd4b,0xe1dc4a,light);
                case 10: return Mix(0x769360,0xd5c26e,light);
                case 11: return Mix(0x407e64,0x9db56d,light);
                case 12: return Mix(0x4c8988,0x7cbb95,light);
                default: return Mix(0x628955,0xb9ca75,light);
            }
        }

        void Surface()
        {
            Finish finish = Forest ? (Ford ? Finish.Planks : Finish.Path) : Finish.Marble;
            int tone = segment == 6 ? 0xdab887 : segment == 7 ? 0xcd9862 : segment == 8 ? 0xbba589 :
                       segment == 9 ? 0xe1bf87 : segment == 10 ? 0xbab4a0 : segment == 11 ? 0xb2b6af :
                       segment == 12 ? 0x9caeba : 0xbdbdb4;
            for(int i=0; i<40; i+=2)
            {
                road.Quad(V(-4,0,i),V(-4,0,i+2),V(4,0,i+2),V(4,0,i),tone,finish,up);
                if (Ford || Gorge)
                {
                    float y = Ford ? Pond : -9;
                    int water = Ford ? 0x29b9be : 0x50869d;
                    solid.Quad(V(-21,y,i),V(-21,y,i+2),V(21,y,i+2),V(21,y,i),water,Finish.Pool,up);
                }
            }
            // 路面和立面分开建模；立面在桥头或飞行视角下遮住底部开口。
            Box(V(0,-.334f,20),7.998f,.66f,40,Ford ? 0x593e35 : 0x656777,Ford ? Finish.Timber : Finish.Stone);
            for (int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<40;i+=2)
                {
                    if (Ford)
                    {
                        Box(V(3.89f*s,-.021f,i+1),.25f,.35f,1.995f,0x96613a,Finish.Timber);
                        Box(V(3.89f*s,.157f,i+1),.13f,.029f,1.992f,0xffce87,Finish.Brass);
                    }
                    else if (!Forest)
                    {
                        Box(V(3.81f*s,-.12f,i+1),.43f,.52f,1.993f,Shade(0x9a988e,R(.93f,1.08f)));
                        Box(V(3.79f*s,.166f,i+1),.49f,.071f,1.981f,0xb7b6ac);
                        if ((i%6)==2)
                            Box(V(3.80f*s,.205f,i+1),.095f,.021f,1.52f,0x70d6ce,Finish.Light);
                    }
                    else
                    {
                        // 从草坡过渡到土路的边缘保留零散石片，让草尖自然越过轮廓。
                        float r = R(.21f,.44f);
                        Boulder(V(s*R(3.82f,4.29f),.099f,i+R(.67f,1.33f)),V(r,r*.61f,r*1.31f),
                            Pick(0xb0ad92,0x908d74,0x8e8c7e),Finish.Cliff,5);
                    }
                }
                // 起终点小块收边石统一结束木桥、草径和古道的不同铺装。
                foreach(float z in new[]{.125f,39.875f})
                    Box(V(4.22f*s,.025f,z),.46f,.444f,.245f,0xa5a193);
            }
        }

        void Foothills(int s)
        {
            float[] xs = {3.11f,3.32f,3.54f,3.77f,4,4.24f,4.48f,4.75f,5.06f,5.33f,5.62f,5.97f,6.37f,
                6.79f,7.3f,7.91f,8.61f,9.4f,10.28f,11.24f,12.1f,13,14.5f,16,17.75f,19.5f,22,26,31,37,45,56};
            int start = Forest && !Ford ? 0 : 4;
            int cols = xs.Length;
            for (int j = 0; j<=100; j++)
                for (int i=start; i<cols;i++)
                {
                    float x=xs[i]*s, z=j*.4f;
                    float y=Bank(x,z);
                    const float r=.22f;
                    var n = V(Bank(x-r,z)-Bank(x+r,z),r*2,Bank(x,z-r)-Bank(x,z+r)).normalized;
                    // 两端回到相同的嫩草色。深林、麦田和峡谷之间的色温在数米内渐变。
                    int c=Mix(0x87ad55,GrassHue(x,z),Rise(.11f,3.67f,Mathf.Min(z,40-z)));
                    if (Gorge && y<-.1f) c=Mix(0x536979,0x8c9e97,R(.12f,.63f));
                    if (Ford && y<0) c=Mix(0xc6ad76,0x448a80,R(.1f,.9f));
                    if (i>24) c=Mix(c,0x549da0,Rise(24,31,i)*.63f);
                    int idx=solid.DotAt(V(x,y,z),n,c,Finish.Grass);
                    if (j>0 && i>start) solid.Patch(idx-cols+start-1,idx-1,idx,idx-cols+start,s<0);
                }

            // 远山不跨越跑道边界，避免相邻预制体的山坡互相穿插。
            for(int j=0;j<13;j++)
            {
                float x=s*R(17,33), z=R(6.4f,33.6f);
                float height=R(2.7f,9f);
                if (segment==9) height *= .57f;
                int rock = Forest ? Pick(0x698483,0x749695,0x709890) : Pick(0x85939b,0x728795,0x92a5a4);
                Boulder(Ground(x,z,-1.15f),V(R(2.5f,5.5f),height,R(3,5.4f)),rock,Finish.Cliff,7,.16f);
            }
        }
    }
}
