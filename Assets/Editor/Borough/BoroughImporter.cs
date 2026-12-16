using System;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Mondstadt.Wilds
{
    /// <summary>每段独立烘焙到三份网格，源预制体只提供跑道坐标约定。</summary>
    // 将导入队列排到预制体之后，避免在空 Library 的第一轮读到空对象。
    [ScriptedImporter(4,"borough",1000)]
    public sealed class BoroughImporter : ScriptedImporter
    {
        [Serializable]
        sealed class Blueprint
        {
            public int segment = 1;
            public int seed = 1;
        }

        private static Blueprint ReadPlan(string assetPath)
        {
            var plan = JsonUtility.FromJson<Blueprint>(File.ReadAllText(assetPath));
            if (plan == null || plan.segment < 1 || plan.segment > BoroughBuilder.Names.Length)
                throw new InvalidDataException("城区装饰路段编号应在 1 至 5 之间");

            return plan;
        }

        private static string RoadPath(Blueprint plan) =>
            WildRoadBuilder.Destination+"/Track_"+BoroughBuilder.Names[plan.segment-1]+".prefab";

        // Unity 排导入顺序时就要知道原始预制体。只在 OnImportAsset 里登记依赖，
        // 首次打开工程时可能还没有可读的起终点。
        private static string[] GatherDependenciesFromSourceFile(string assetPath)
        {
            return new[] { RoadPath(ReadPlan(assetPath)) };
        }

        public override void OnImportAsset(AssetImportContext context)
        {
            var plan = ReadPlan(context.assetPath);
            // 只读源预制体，不反向写入任何部件或产生循环引用。
            string path = RoadPath(plan);
            context.DependsOnArtifact(path);
            foreach (string script in new[] {"WildShapes","WildFlora","WildDetails"})
                context.DependsOnSourceAsset("Assets/Editor/Wilds/"+script+".cs");
            foreach (string script in new[] {"BoroughBuilder","BoroughImporter","BoroughFaces","BoroughLight","StreetGarden","StreetShops",
                                            "StreetStone","MarketRoad","PlazaRoad","BridgeRoad","VintageRoad","CitadelRoad"})
                context.DependsOnSourceAsset("Assets/Editor/Borough/"+script+".cs");
            GameObject road = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!road) throw new FileNotFoundException("未找到对应的原始跑道",path);

            foreach (var mesh in new Region(plan.segment,plan.seed).BuildTown(road.transform))
            {
                CheckClearance(mesh,plan.segment);
                context.AddObjectToAsset(mesh.name,mesh);
                if (mesh.name == "Land") context.SetMainObject(mesh);
            }
        }

        // 仅在导入阶段验证静态净空和运动包络。相机跨段与展翼时仍可顺畅通过，
        // 旋翼不能只按初始角度判断，旗尖和鸟群也必须把最大位移计入边界。
        static void CheckClearance(Mesh mesh,int segment)
        {
            if(!mesh || mesh.vertexCount==0) throw new InvalidDataException("城区 "+segment+" 缺少景观网格");
            if(mesh.name=="Shade")return;
            var p=mesh.vertices;
            var color=mesh.colors32;
            var data=new System.Collections.Generic.List<Vector4>(p.Length);
            mesh.GetUVs(0,data);
            bool bloom=mesh.name=="Bloom";
            for(int i=0;i<p.Length;i++)
            {
                var v=p[i];var d=data[i];
                var finish=(Finish)color[i].a;
                float margin=Mathf.Abs(v.x),bottom=v.y,start=v.z,end=v.z;
                if(bloom)
                {
                    float bend=Mathf.Abs(d.z);
                    margin-=finish==Finish.Current?.27f+.74f*bend:1.4f*bend;
                    bottom-=finish==Finish.Current?.13f+.79f*bend:.21f*bend;
                    float dz=finish==Finish.Current?.14f:.49f*bend;
                    start-=dz; end+=dz;
                }
                else switch(finish)
                {
                    case Finish.Rotor:
                        float radius=Vector2.Distance(new Vector2(v.x,v.y),new Vector2(d.x,d.y));
                        margin=Mathf.Abs(d.x)-radius;
                        bottom=d.y-radius;
                        break;
                    case Finish.Swallow:
                        float span=Vector2.Distance(new Vector2(v.x,v.z),new Vector2(d.x,d.y));
                        margin=Mathf.Abs(d.x)-1.72f-span;
                        bottom-=.365f+.198f*Mathf.Abs(d.w);
                        start=d.y-3.36f-span; end=d.y+3.36f+span;
                        break;
                    case Finish.Float:
                        margin-=Mathf.Abs(d.z);
                        bottom-=Mathf.Abs(d.y);
                        break;
                    case Finish.Leaf:
                        margin-=.155f;
                        break;
                    case Finish.Ribbon:
                        margin-=Mathf.Abs(d.z);
                        start-=Mathf.Abs(d.z); end+=Mathf.Abs(d.z);
                        break;
                }
                if (start<-.001f || end>40.001f || (margin<3.54f && bottom<7.25f))
                    throw new InvalidDataException($"城区 {segment} 的 {mesh.name} · {finish} 超出 40 米范围或遮挡飞行通道。顶点 {i} 坐标 {v}");
            }
        }
    }
}
