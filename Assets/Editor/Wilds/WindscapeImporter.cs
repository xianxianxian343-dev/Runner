using System;
using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Mondstadt.Wilds
{
    /// <summary>每一份 .windscape 都是可审阅的构图编号与种子。网格由 Unity 资源库缓存，随游戏直接打包。</summary>
    [ScriptedImporter(1,"windscape")]
    public sealed class WindscapeImporter : ScriptedImporter
    {
        [Serializable]
        sealed class Blueprint
        {
            public int segment = 6;
            public int seed = 1;
        }

        public override void OnImportAsset(AssetImportContext context)
        {
            // 构图函数与基础形状拆在不同脚本，修改它们也应触发资源刷新。
            const string folder = "Assets/Editor/Wilds/";
            foreach (var source in new[] { "WildShapes", "WildTerrain", "WildFlora", "WildDetails", "ForestWays", "StormWays" })
                context.DependsOnSourceAsset(folder+source+".cs");

            var plan = JsonUtility.FromJson<Blueprint>(File.ReadAllText(context.assetPath));
            if (plan == null || plan.segment < 6 || plan.segment > 13)
                throw new InvalidDataException("野外跑道路段编号应在 6 至 13 之间");
            foreach (Mesh mesh in new Region(plan.segment,plan.seed).Build())
            {
                if (!mesh) continue;
                context.AddObjectToAsset(mesh.name,mesh);
                if (mesh.name == "Road") context.SetMainObject(mesh);
            }
        }
    }
}
