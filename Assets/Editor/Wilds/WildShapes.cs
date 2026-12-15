using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Mondstadt.Wilds
{
    // 编号写在顶点色 A，必须与 WildsSurface.hlsl 一致。RGB 以画师常用的 sRGB 色板录入。
    internal enum Finish : byte
    {
        Stone, Cliff, Grass, Bark, Leaf, Timber, Brass, Light, Cloth, Roof, Crystal,
        Path, Planks, Marble, Pool, Cascade, Float, Rotor, Ribbon, Current, Swallow, Swing, Astrolabe
    }

    /// <summary>
    /// 一座跑道按渲染方式合批。所有造型只在编辑器导入时计算，运行时直接复用网格。
    /// UV.xy 为图集坐标或沿造型的局部参数，UV.zw 驱动随风摇曳、浮动与水流。
    /// </summary>
    internal sealed class Stroke
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<Vector4> uv = new List<Vector4>();
        readonly List<int> indices = new List<int>();
        internal readonly string name;

        public Stroke(string name) => this.name = name;

        public Mesh Bake()
        {
            if (indices.Count == 0) return null;
            var mesh = new Mesh { name = name };
            if (points.Count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetNormals(normals);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateBounds();
            // 顶点风动可能略超越静态外包盒，避免镜头边缘突然裁掉整片叶子。
            var box = mesh.bounds;
            box.Expand(name == "Road" ? 0 : 1.5f);
            mesh.bounds = box;
            return mesh;
        }

        // 大树、基座、岩块在地面网格上压出冷色接触影，免去透明贴花和额外绘制。
        public void GroundShade(Vector3 p,float rx,float rz,float darkness)
        {
            if (firstHill<0) return;
            for(int i=firstHill; i<lastHill; i++)
            {
                Vector3 d = points[i]-p;
                if (Abs(d.x)>rx || Abs(d.z)>rz || Abs(d.y)>.92f*rx) continue;
                float fall = Clamp01(1-d.x*d.x/(rx*rx)-d.z*d.z/(rz*rz));
                var t = uv[i];
                t.z = Mathf.Max(t.z,darkness*fall*fall);
                uv[i] = t;
            }
        }
        int firstHill = -1;
        int lastHill;
        public void BeginHill() => firstHill = points.Count;
        public void EndHill() => lastHill = points.Count;

        public int DotAt(Vector3 p, Vector3 n, int hue, Finish k, Vector4 data = default)
        {
            int id = points.Count;
            points.Add(p);
            normals.Add(n);
            colors.Add(new Color32((byte)(hue >> 16),(byte)(hue >> 8),(byte)hue,(byte)k));
            uv.Add(data);
            return id;
        }

        public void Tri(int a, int b, int c, bool flip = false)
        {
            indices.Add(a);
            indices.Add(flip ? c : b);
            indices.Add(flip ? b : c);
        }

        public void Patch(int a, int b, int c, int d, bool flip = false)
        {
            Tri(a,b,c,flip);
            Tri(a,c,d,flip);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, int hue, Finish k, Vector3 outDir = default, Vector4 data = default)
        {
            Vector3 cross = Cross(b-a,c-a);
            if (cross.sqrMagnitude < 1e-13f) return;
            bool reverse = Dot(cross,outDir) < 0;
            Vector3 n = (reverse ? -cross : cross).normalized;
            int i = DotAt(a,n,hue,k,data);
            DotAt(b,n,hue,k,data);
            DotAt(c,n,hue,k,data);
            Tri(i,i+1,i+2,reverse);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int hue, Finish k, Vector3 outDir = default, Vector4 data = default)
        {
            Vector3 cross = Cross(c-a,d-b);
            if (cross.sqrMagnitude < 1e-13f) return;
            bool reverse = Dot(cross,outDir) < 0;
            Vector3 n = (reverse ? -cross : cross).normalized;
            int i = DotAt(a,n,hue,k,data);
            DotAt(b,n,hue,k,data);
            DotAt(c,n,hue,k,data);
            DotAt(d,n,hue,k,data);
            Patch(i,i+1,i+2,i+3,reverse);
        }
    }

    internal sealed partial class Region
    {
        // 四个通道分别用于路面、实体、镂空植被和透光特效；跑道根节点不参与缩放。
        readonly Stroke road = new Stroke("Road");
        readonly Stroke solid = new Stroke("Land");
        readonly Stroke plants = new Stroke("Bloom");
        readonly Stroke air = new Stroke("Aurora");
        readonly System.Random random;
        readonly int segment;
        const float Tau = 2*PI;

        public Region(int segment, int seed)
        {
            random = new System.Random(seed);
            this.segment = segment;
        }

        float U => (float)random.NextDouble();
        float R(float lo,float hi) => Mathf.LerpUnclamped(lo,hi,U);
        int Pick(params int[] choices) => choices[random.Next(choices.Length)];
        bool Chance(float p) => U < p;
        static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);
        static Vector3 XZ(float a) => V(Cos(a),0,Sin(a));
        static Vector3 XY(float a) => V(Cos(a),Sin(a),0);

        static int Ink(float r, float g, float b)
        {
            return Clamp(RoundToInt(r),0,255) << 16 | Clamp(RoundToInt(g),0,255) << 8 | Clamp(RoundToInt(b),0,255);
        }

        internal static int Shade(int c, float scale)
            => Ink((c>>16)*scale,((c>>8)&255)*scale,(c&255)*scale);

        internal static int Mix(int a, int b, float t)
            => Ink(Mathf.Lerp(a>>16,b>>16,t),Mathf.Lerp((a>>8)&255,(b>>8)&255,t),Mathf.Lerp(a&255,b&255,t));

        // X/Y/Z 是完整边向量，便于直接以沿直线的柱、梁、窗框作图。
        void Block(Vector3 p, Vector3 x, Vector3 y, Vector3 z, int c, Finish k = Finish.Stone, Vector4 data = default)
        {
            x *= .5f; y *= .5f; z *= .5f;
            solid.Quad(p-x-y-z,p-x+y-z,p+x+y-z,p+x-y-z,c,k,-z,data);
            solid.Quad(p-x-y+z,p-x+y+z,p+x+y+z,p+x-y+z,c,k,z,data);
            solid.Quad(p-x-y-z,p-x+y-z,p-x+y+z,p-x-y+z,Shade(c,.96f),k,-x,data);
            solid.Quad(p+x-y-z,p+x+y-z,p+x+y+z,p+x-y+z,Shade(c,.96f),k,x,data);
            solid.Quad(p-x-y-z,p+x-y-z,p+x-y+z,p-x-y+z,Shade(c,.87f),k,-y,data);
            solid.Quad(p-x+y-z,p+x+y-z,p+x+y+z,p-x+y+z,Shade(c,1.05f),k,y,data);
        }

        void Box(Vector3 p, float w, float h, float d, int c, Finish k = Finish.Stone, float yaw = 0)
            => Block(p,XZ(yaw)*w,up*h,XZ(yaw+PI*.5f)*d,c,k);

        void Bar(Vector3 a, Vector3 b, float width, float depth, int c, Finish k = Finish.Timber)
        {
            Vector3 axis = (b-a).normalized;
            Vector3 x = Cross(axis,Abs(axis.z) < .9f ? forward : up).normalized;
            Block((a+b)*.5f,x*width,b-a,Cross(x,axis)*depth,c,k);
        }

        // 锥台既能当石柱和轮轴，也可拼短节枝干、尖塔、绳索。a、b 始终对应两端底心。
        void Lathe(Vector3 a, Vector3 b, float r0, float r1, int c, Finish k = Finish.Stone,
                   int sides = 8, float angle = 0, bool caps = true, Vector4 data = default)
        {
            Vector3 dir = (b-a).normalized;
            Vector3 x = Cross(dir,Abs(dir.z) < .91f ? forward : up).normalized;
            Vector3 z = Cross(x,dir);
            for (int i = 0; i < sides; ++i)
            {
                float t = angle+Tau*i/sides;
                Vector3 q = Cos(t)*x+Sin(t)*z, r = Cos(t+Tau/sides)*x+Sin(t+Tau/sides)*z;
                if (r1 <= 0) solid.Triangle(a+q*r0,b,a+r*r0,c,k,q+r,data);
                else if (r0 <= 0) solid.Triangle(b+q*r1,a,b+r*r1,c,k,q+r,data);
                else solid.Quad(a+q*r0,b+q*r1,b+r*r1,a+r*r0,c,k,q+r,data);
                if (!caps) continue;
                if (r0 > 0) solid.Triangle(a,a+q*r0,a+r*r0,Shade(c,.9f),k,-dir,data);
                if (r1 > 0) solid.Triangle(b,b+q*r1,b+r*r1,Shade(c,1.06f),k,dir,data);
            }
        }

        // 平移局部截面坐标系。树干弯曲时不翻转截面，连续拼出树瘤、树枝与弧形灯绳。
        void Sweep(Vector3[] path, float[] radius, int c, Finish k = Finish.Bark, int sides = 7, float ridge = .06f)
        {
            if (path.Length != radius.Length) throw new ArgumentException("每个截面需给出半径");
            var a = new Vector3[sides];
            var b = new Vector3[sides];
            Vector3 x = right;
            for (int i = 0; i < path.Length; i++)
            {
                Vector3 p = path[i];
                Vector3 axis = (path[Math.Min(path.Length-1,i+1)]-path[Math.Max(0,i-1)]).normalized;
                x -= axis*Dot(x,axis);
                if (x.sqrMagnitude < .001f) x = Cross(axis,up);
                x.Normalize();
                Vector3 z = Cross(x,axis);
                for (int s = 0; s < sides; s++)
                {
                    float t = Tau*s/sides;
                    b[s] = p+radius[i]*(x*Cos(t)+z*Sin(t))*(1+ridge*Sin(s*5.3f+i*.27f));
                }
                for (int s = 0; s < sides; s++)
                {
                    int j = (s+1)%sides;
                    if (i == 0) solid.Triangle(p,b[s],b[j],c,k,-axis);
                    else
                    {
                        Vector3 outDir = b[s]+b[j]-p*2;
                        solid.Quad(a[s],a[j],b[j],b[s],Shade(c,1+.91f*ridge*Sin(s*2)),k,outDir);
                    }
                    if (i == path.Length-1) solid.Triangle(p,b[s],b[j],c,k,axis);
                }
                var t0 = a; a = b; b = t0;
            }
        }

        // 叠石和树冠用同一套扁球截面。树冠顶点法线向外圆润，岩石保留硬折面。
        void Boulder(Vector3 p, Vector3 size, int c, Finish k = Finish.Cliff, int sides = 7, float variation = .13f)
        {
            float angle = R(0,Tau);
            bool leaf = k == Finish.Leaf;
            if (!leaf && p.y<3.6f && size.x>.45f && size.x<4)
                solid.GroundShade(p,size.x*1.44f,size.z*1.43f,.43f);
            Vector3 previous = p-up*size.y;
            int[] a = new int[sides], b = new int[sides];
            var row = new Vector3[sides];
            var last = new Vector3[sides];
            for (int j = 0; j < 3; j++)
            {
                float y = j == 0 ? -.63f : j == 1 ? .10f : .72f;
                float w = j == 0 ? .76f : j == 1 ? 1f : .66f;
                int tone = leaf ? Mix(Shade(c,.62f),Shade(c,1.16f),y*.55f+.55f) : Shade(c,.91f+.11f*j);
                for (int i = 0; i < sides; i++)
                {
                    float t = angle+Tau*(i+j*.27f)/sides;
                    Vector3 normal = XZ(t)*w+up*(y+R(-variation,variation));
                    row[i] = p+Scale(size,normal)*(1+R(-variation,variation));
                    if (leaf) b[i] = solid.DotAt(row[i],normal.normalized,Shade(tone,R(.94f,1.07f)),k);
                }
                for (int i = 0; i < sides; i++)
                {
                    int n = (i+1)%sides;
                    if (j == 0) solid.Triangle(previous,row[i],row[n],Shade(tone,.8f),k,-up);
                    else if (leaf) solid.Patch(a[i],b[i],b[n],a[n]);
                    else
                    {
                        Vector3 outDir = (row[i]+row[n]+last[i]+last[n])*.25f-p;
                        solid.Triangle(last[i],row[i],row[n],Shade(tone,R(.95f,1.04f)),k,outDir);
                        solid.Triangle(last[i],row[n],last[n],Shade(tone,R(.96f,1.06f)),k,outDir);
                    }
                    if (j == 2) solid.Triangle(p+up*size.y,row[i],row[n],Shade(tone,1.04f),k,up);
                }
                var t0 = a; a = b; b = t0;
                var t1 = last; last = row; row = t1;
            }
        }

        // 扇段支持任意姿态。x、y 为圆所在平面的单位轴，厚度沿平面法线。
        void Arch(Vector3 p, Vector3 x, Vector3 y, float ri, float ro, float from, float to, float depth,
                  int c, Finish k = Finish.Stone, int steps = 12, Vector4 data = default)
        {
            Vector3 n = Cross(x,y).normalized;
            Vector3 z = n*(depth*.5f);
            for (int i = 0; i < steps; i++)
            {
                float a = Mathf.LerpUnclamped(from,to,i/(float)steps);
                float b = Mathf.LerpUnclamped(from,to,(i+1)/(float)steps);
                Vector3 u = Cos(a)*x+Sin(a)*y, v = Cos(b)*x+Sin(b)*y;
                Vector3 i0 = p+u*ri, i1 = p+v*ri, o0 = p+u*ro, o1 = p+v*ro;
                solid.Quad(i0-z,i1-z,o1-z,o0-z,c,k,-n,data);
                solid.Quad(i0+z,i1+z,o1+z,o0+z,c,k,n,data);
                solid.Quad(o0-z,o0+z,o1+z,o1-z,Shade(c,1.045f),k,u+v,data);
                solid.Quad(i0-z,i0+z,i1+z,i1-z,Shade(c,.81f),k,-u-v,data);
                if (i == 0) solid.Quad(i0-z,o0-z,o0+z,i0+z,c,k,u-v,data);
                if (i == steps-1) solid.Quad(i1-z,o1-z,o1+z,i1+z,c,k,v-u,data);
            }
        }

        void Kite(Vector3 p, Vector3 x, Vector3 y, Vector3 tip, int hue, Finish k = Finish.Brass, Vector4 data = default)
        {
            solid.Triangle(p-x,p+y,p+tip,Shade(hue,1.1f),k,tip,data);
            solid.Triangle(p+y,p+x,p+tip,hue,k,tip,data);
            solid.Triangle(p+x,p-y,p+tip,Shade(hue,.77f),k,tip,data);
            solid.Triangle(p-y,p-x,p+tip,Shade(hue,.86f),k,tip,data);
        }

        // 局部发光采用一组可深度遮挡的透光面，与收集物分色，既能点亮晶石又不阻挡玩家。
        void Gleam(Vector3 p, Vector3 x, Vector3 y, int c, float alpha, float pulse = 0, Finish style = Finish.Light)
        {
            int i = air.DotAt(p-x-y,back,c,style,new Vector4(-1,-1,alpha,pulse));
            air.DotAt(p-x+y,back,c,style,new Vector4(-1,1,alpha,pulse));
            air.DotAt(p+x+y,back,c,style,new Vector4(1,1,alpha,pulse));
            air.DotAt(p+x-y,back,c,style,new Vector4(1,-1,alpha,pulse));
            air.Patch(i,i+1,i+2,i+3);
        }
    }
}
