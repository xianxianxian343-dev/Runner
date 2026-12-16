using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Mondstadt.Wilds
{
    /// <summary>
    /// 建筑看起来扁平，往往是檐底、窗洞、挑廊没有接触阴影。导入时把静态表面
    /// 写入街区局部体素，再沿顶点法线的半球取样，将冷色遮蔽直接烘进顶点色。
    /// 只处理离路约 20 米内的形体，运行时不保留体素，也不做额外绘制。
    /// </summary>
    internal sealed class BoroughLight
    {
        const int Width=168, Height=61, Depth=160;
        const float Scale=4;
        readonly byte[] cells=new byte[Width*Height*Depth];

        static bool Fixed(Finish kind) =>
            kind==Finish.Stone || kind==Finish.Bark || kind==Finish.Timber || kind==Finish.Roof ||
            kind==Finish.Leaf || kind==Finish.Cloth || kind==Finish.Brass;

        static int Cell(Vector3 p)
        {
            int x=FloorToInt(p.x*Scale+Width*.5f);
            int y=FloorToInt((p.y+.4f)*Scale);
            int z=FloorToInt(p.z*Scale);
            if ((uint)x>=Width || (uint)y>=Height || (uint)z>=Depth) return -1;
            return x+Width*(y+z*Height);
        }

        void Write(Vector3 p)
        {
            int key=Cell(p);
            if (key>=0) cells[key]=1;
        }

        void Fill(Vector3 a,Vector3 b,Vector3 c)
        {
            // 在最长边上取等距切片。典型木条跨越十几格但厚度不足一格，
            // 避免为细长三角面遍历整个包围盒。
            float ab=(a-b).sqrMagnitude, bc=(b-c).sqrMagnitude, ac=(c-a).sqrMagnitude;
            if (bc<ab && bc<ac) (a,c)=(c,a);
            else if (ac<ab) (b,c)=(c,b);
            int n=Max(1,CeilToInt(Sqrt(Max(ab,Max(ac,bc)))*Scale));
            int m=Max(1,CeilToInt((b-a).magnitude*Scale));
            for(int i=0;i<n;i++)
            {
                float t=i/(float)n;
                var p=Vector3.LerpUnclamped(a,c,t);
                var q=Vector3.LerpUnclamped(b,c,t);
                int v=Max(1,CeilToInt(m*(1-t)));
                for(int k=0;k<=v;k++) Write(Vector3.LerpUnclamped(p,q,k/(float)v));
            }
            Write(c);
        }

        float Solid(Vector3 p)
        {
            int key=Cell(p);
            return key<0 ? 0 : cells[key];
        }

        float Around(Vector3 p,Vector3 tangent,Vector3 bitangent)
        {
            return .25f*(Solid(p+tangent)+Solid(p-tangent)+Solid(p+bitangent)+Solid(p-bitangent));
        }

        public void Bake(Mesh surface)
        {
            var v=surface.vertices;
            var n=surface.normals;
            var c=surface.colors32;
            var faces=surface.triangles;
            var data=new List<Vector4>(v.Length);
            surface.GetUVs(0,data);
            for(int i=0;i<faces.Length;i+=3)
            {
                int a=faces[i],b=faces[i+1],d=faces[i+2];
                if(!Fixed((Finish)c[a].a)) continue;
                if((v[a].x>21 && v[b].x>21 && v[d].x>21) ||
                   (v[a].x< -21 && v[b].x< -21 && v[d].x< -21)) continue;
                Fill(v[a],v[b],v[d]);
            }
            for(int i=0;i<v.Length;i++)
            {
                var k=(Finish)c[i].a;
                // 负 W 在城镇静态表面上选择细砖纹和瓦片，动态面保留原有参数。
                if(k==Finish.Stone || k==Finish.Roof || k==Finish.Timber)
                {
                    var d=data[i];d.w=-1;data[i]=d;
                }
                if(!Fixed(k)||Abs(v[i].x)>20.5f||v[i].y>14.35f)continue;
                var t=Vector3.Cross(n[i],Abs(n[i].y)>.89f?Vector3.forward:Vector3.up).normalized;
                var b=Vector3.Cross(n[i],t);
                float near=Around(v[i]+n[i]*.275f,t*.30f,b*.30f);
                float far=Around(v[i]+n[i]*.57f,t*.79f,b*.79f);
                float shade=near*.154f+far*.153f+Solid(v[i]+n[i]*.377f)*.087f;
                shade*=1-SmoothStep(0,1,InverseLerp(16.3f,20.5f,Abs(v[i].x)));
                if(k==Finish.Leaf)shade*=.59f;
                if (k==Finish.Brass) shade*=.45f;
                var ink=c[i];
                ink.r=(byte)RoundToInt(ink.r*(1-shade));
                ink.g=(byte)RoundToInt(ink.g*(1-shade*.841f));
                ink.b=(byte)RoundToInt(ink.b*(1-shade*.54f));
                c[i]=ink;
            }
            surface.SetUVs(0,data);
            surface.colors32=c;
        }
    }
}
