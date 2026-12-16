using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;

namespace Mondstadt.Wilds
{
    /// <summary>
    /// 木窗的格栅、两根横梁的搭接处以及叠层的石阶常有同向共面的小块面片。
    /// 在导入期按造型的绘制顺序裁出后加的饰条，避免远景像素在两种颜色之间闪烁。
    /// 只处理静态实体；反向面、风动面、透明接触影与切割植被保留各自的语义。
    /// </summary>
    internal sealed class BoroughFaces
    {
        const float Epsilon=.00006f;
        readonly Vector3[] points, normals;
        readonly Color32[] pigments;
        readonly int[] source;
        readonly int[] map;
        readonly List<Vector4> uv=new List<Vector4>();
        readonly List<Vector3> finalPoints=new List<Vector3>();
        readonly List<Vector3> finalNormals=new List<Vector3>();
        readonly List<Color32> finalColors=new List<Color32>();
        readonly List<Vector4> finalUV=new List<Vector4>();
        readonly List<int> indices=new List<int>();

        struct Face
        {
            internal Vector3 a,b,c,min,max,normal;
            internal Face(Vector3 a,Vector3 b,Vector3 c,Vector3 n)
            {
                this.a=a;this.b=b;this.c=c;normal=n;
                min=Vector3.Min(a,Vector3.Min(b,c));
                max=Vector3.Max(a,Vector3.Max(b,c));
            }

            internal Vector3 At(int i)=>i==0?a:i==1?b:c;

            internal bool CanCover(Face f)
            {
                if(max.x<f.min.x || min.x>f.max.x || max.y<f.min.y || min.y>f.max.y ||
                   max.z<f.min.z || min.z>f.max.z)return false;
                return Abs(Dot(f.a-a,normal))<.00021f && Abs(Dot(f.b-a,normal))<.00021f &&
                       Abs(Dot(f.c-a,normal))<.00021f;
            }

            internal bool Separate(Vector3 u,Vector3 v)
            {
                var side=Cross(normal,v-u).normalized;
                return Dot(a-u,side)<=Epsilon && Dot(b-u,side)<=Epsilon && Dot(c-u,side)<=Epsilon;
            }

            internal bool Intersects(Face f)
            {
                return CanCover(f) && !Separate(f.a,f.b) && !Separate(f.b,f.c) && !Separate(f.c,f.a)
                     && !f.Separate(a,b) && !f.Separate(b,c) && !f.Separate(c,a);
            }
        }

        internal static void Trim(Mesh target) => new BoroughFaces(target).Commit(target);

        BoroughFaces(Mesh target)
        {
            points=target.vertices;
            normals=target.normals;
            pigments=target.colors32;
            source=target.triangles;
            map=new int[points.Length];
            target.GetUVs(0,uv);
        }

        // 用表面法线和到原点的有符号距离做粗分桶。只有确实同面且内部相交才裁剪。
        // 后建的装饰保留完整轮廓。没有被改动的顶点仍按原始索引共享。
        void Commit(Mesh target)
        {
            var planes=new Dictionary<(int,int,int,int),List<Face>>();
            for(int i=source.Length-3;i>=0;i-=3)
            {
                int a=source[i],b=source[i+1],c=source[i+2];
                var mat=(Finish)pigments[a].a;
                List<List<Vector3>> visible=null;
                if(mat==Finish.Stone || mat==Finish.Timber || mat==Finish.Roof || mat==Finish.Brass ||
                   mat==Finish.Cloth || mat==Finish.Light || mat==Finish.Bark)
                {
                    var n=normals[a];
                    var f=new Face(points[a],points[b],points[c],n);
                    var key=(RoundToInt(n.x*2048),RoundToInt(n.y*2048),RoundToInt(n.z*2048),
                             RoundToInt(Dot(points[a],n)*192));
                    if(!planes.TryGetValue(key,out var pile))planes.Add(key,pile=new List<Face>());
                    foreach(var cover in pile)
                    {
                        if(!cover.Intersects(f))continue;
                        if(visible==null)visible=new List<List<Vector3>> { new List<Vector3> {f.a,f.b,f.c} };
                        var next=new List<List<Vector3>>();
                        foreach(var polygon in visible) Carve(polygon,cover,next);
                        visible=next;
                        if(visible.Count==0)break;
                    }
                    pile.Add(f);
                }
                if(visible==null)
                {
                    indices.Add(Copy(a));indices.Add(Copy(b));indices.Add(Copy(c));
                }
                else foreach(var poly in visible)
                {
                    // 被三条边顺次裁开的每一片都是凸多边形，可直接以扇形三角化。
                    for(int j=2;j<poly.Count;j++)
                    {
                        Vector3 p=poly[0],q=poly[j-1],r=poly[j];
                        // 世界空间到第五段时坐标接近 200 米。舍去裁切边角上厚度
                        // 不足 0.2 毫米的薄片，避免单精度坐标变化后退化为同一条边。
                        float area=Dot(Cross(q-p,r-p),normals[a]);
                        float span=Mathf.Max((q-p).sqrMagnitude,Mathf.Max((r-p).sqrMagnitude,(r-q).sqrMagnitude));
                        if(area<1e-6f || area*area<span*4e-8f) continue;
                        indices.Add(Insert(p,a,b,c));indices.Add(Insert(q,a,b,c));indices.Add(Insert(r,a,b,c));
                    }
                }
            }
            target.Clear();
            target.indexFormat=finalPoints.Count>ushort.MaxValue?IndexFormat.UInt32:IndexFormat.UInt16;
            target.SetVertices(finalPoints);target.SetNormals(finalNormals);
            target.SetColors(finalColors);target.SetUVs(0,finalUV);
            target.SetTriangles(indices,0);
            var bounds=target.bounds;bounds.Expand(1.5f);target.bounds=bounds;
        }

        static void Carve(List<Vector3> inside,Face clip,List<List<Vector3>> kept)
        {
            for(int j=0;j<inside.Count;j++)
                if(clip.Separate(inside[j],inside[(j+1)%inside.Count]))
                {
                    kept.Add(inside);
                    return;
                }
            // 对裁剪三角形的每一条边，外侧部分直接收下，内侧部分继续与下一条边比较。
            for(int i=0;i<3;i++)
            {
                var a=clip.At(i);
                var side=Cross(clip.normal,clip.At((i+1)%3)-a).normalized;
                float D(Vector3 v)
                {
                    float t=Dot(v-a,side);
                    return Abs(t)<.000001f ? 0:t;
                }
                var next=new List<Vector3>(6);
                var outside=new List<Vector3>(6);
                var p=inside[inside.Count-1];
                float d=D(p);
                foreach(var q in inside)
                {
                    float e=D(q);
                    if((d<0 && e>0) || (d>0 && e<0))
                    {
                        var cut=Vector3.LerpUnclamped(p,q,d/(d-e));
                        next.Add(cut);outside.Add(cut);
                    }
                    if(e>=0)next.Add(q);
                    if(e<=0)outside.Add(q);
                    p=q;d=e;
                }
                if(outside.Count>=3)kept.Add(outside);
                if(next.Count<3)break;
                inside=next;
            }
        }

        int Copy(int i)
        {
            if(map[i]!=0) return map[i]-1;
            finalPoints.Add(points[i]);finalNormals.Add(normals[i]);
            finalColors.Add(pigments[i]);finalUV.Add(uv[i]);
            map[i]=finalPoints.Count;
            return finalPoints.Count-1;
        }

        int Insert(Vector3 p,int a,int b,int c)
        {
            if((p-points[a]).sqrMagnitude<1e-14f)return Copy(a);
            if((p-points[b]).sqrMagnitude<1e-14f)return Copy(b);
            if((p-points[c]).sqrMagnitude<1e-14f)return Copy(c);
            var n=normals[a];var u=points[b]-points[a];var v=points[c]-points[a];
            var q=p-points[a];
            float area=Dot(Cross(u,v),n);
            float y=Dot(Cross(q,v),n)/area,z=Dot(Cross(u,q),n)/area,x=1-y-z;
            finalPoints.Add(p);
            finalNormals.Add(n);
            var ink=(Color32)((Color)pigments[a]*x+(Color)pigments[b]*y+(Color)pigments[c]*z);
            ink.a=pigments[a].a;
            finalColors.Add(ink);
            finalUV.Add(uv[a]*x+uv[b]*y+uv[c]*z);
            return finalPoints.Count-1;
        }
    }
}
