using System;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Mondstadt.Wilds
{
    /// <summary>旧城区的附加景观独立生成。蓝图依赖原始街区，调整路灯、花槽或店铺位置后会自动重算对位。</summary>
    // 将导入队列排到预制体之后，避免在空 Library 的第一轮读到空对象。
    [ScriptedImporter(2,"borough",1000)]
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
        // 首次打开工程时可能还没有可读的路灯、花槽与店铺节点。
        private static string[] GatherDependenciesFromSourceFile(string assetPath)
        {
            return new[] { RoadPath(ReadPlan(assetPath)) };
        }

        public override void OnImportAsset(AssetImportContext context)
        {
            var plan = ReadPlan(context.assetPath);
            // 只读取原始预制体上的模型位置，街区装饰不会反向写入预制体或产生循环引用。
            string path = RoadPath(plan);
            context.DependsOnArtifact(path);
            foreach (string script in new[] {"WildShapes","WildFlora","WildDetails"})
                context.DependsOnSourceAsset("Assets/Editor/Wilds/"+script+".cs");
            foreach (string script in new[] {"BoroughBuilder","StreetGarden","StreetShops","StreetStone"})
                context.DependsOnSourceAsset("Assets/Editor/Borough/"+script+".cs");
            GameObject road = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!road) throw new FileNotFoundException("未找到对应的原始跑道",path);

            foreach (var mesh in new Region(plan.segment,plan.seed).BuildTown(road.transform))
            {
                if (!mesh) continue;
                context.AddObjectToAsset(mesh.name,mesh);
                if (mesh.name == "Land") context.SetMainObject(mesh);
            }
        }
    }
}
