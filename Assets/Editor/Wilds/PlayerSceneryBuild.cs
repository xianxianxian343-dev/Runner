using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mondstadt.Wilds
{
    /// <summary>只向构建中的原装跑道写入纯渲染网格清单。源场景、导入资源和编辑器预览保持可读。</summary>
    public sealed class PlayerSceneryBuild : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || !BuildPipeline.isBuildingPlayer || scene.path != "Assets/Scenes/Game1.unity") return;
            var managers = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TrackManager>(true)).ToArray();
            if (managers.Length != 1) return;
            var manager = managers[0];
            int city = BoroughBuilder.Names.Length, total = city + WildRoadBuilder.Names.Length;
            if (manager.trackPrefabs?.Length != total || manager.streetDecorations?.Length != city ||
                manager.forestStart != city || manager.ruinsStart != 9) return;

            var meshes = new List<Mesh>(2*total);
            var owners = new HashSet<string>();
            var sources = new HashSet<string>();
            for (int i=0; i<total; ++i)
            {
                bool town = i < city;
                string road = town ? "Track_"+BoroughBuilder.Names[i] : WildRoadBuilder.Names[i-city];
                var track = manager.trackPrefabs[i];
                // 前五段实例来自 .avenue 铺装副本，后八段才直接使用原始预制体。
                string routePath = town ? StreetBatchImporter.Folder+"/"+road+".avenue" :
                                          WildRoadBuilder.Destination+"/"+road+".prefab";
                if (!track || AssetDatabase.GetAssetPath(track) != routePath) return;
                string part = town ? "Trim_"+BoroughBuilder.Names[i] : road;
                var owner = town ? manager.streetDecorations[i] : track;
                string path = (town ? BoroughBuilder.Destination : WildRoadBuilder.Destination)+"/"+part+".prefab";
                if (!owner || AssetDatabase.GetAssetPath(owner) != path ||
                    owner.GetComponentInChildren<MeshCollider>(true) || owner.GetComponentInChildren<MonoBehaviour>(true)) return;

                string source = town ? BoroughBuilder.Folder+"/"+part+".borough" : WildRoadBuilder.Folder+"/"+part+".windscape";
                // 城区 Land 是导入器的主资源，Unity 可能把它改名为 Trim_XX。野外主资源则是路面，不能释放。
                var land = Read(owner,town ? "Land" : "Environment/Terrain",source);
                var bloom = Read(owner,town ? "Bloom" : "Environment/Foliage",source);
                if (!land || !(town ? AssetDatabase.IsMainAsset(land) : land.name == "Land") ||
                    !bloom || bloom.name != "Bloom") return;
                owners.Add(path);
                sources.Add(source);
                meshes.Add(land);
                meshes.Add(bloom);
            }

            // UploadMeshData(true) 影响同一资源的所有使用者。场景直接使用景观、其他关卡
            // 或资源复用预制体及其网格时，一律保留 CPU 副本，不尝试猜测其他使用者的需求。
            if (AssetDatabase.GetDependencies(scene.path,false).Any(sources.Contains)) return;
            var others = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") &&
                p != scene.path && !owners.Contains(p) && !sources.Contains(p) && !AssetDatabase.IsValidFolder(p)).ToArray();
            if (AssetDatabase.GetDependencies(others,false).Any(p => owners.Contains(p) || sources.Contains(p))) return;
            manager.SetPlayerSceneryForBuild(meshes.ToArray());
            Debug.Log($"风起蒙德景观 · {meshes.Count} 份静态网格将只保留渲染数据，碰撞与动态路面不变");
        }

        static Mesh Read(GameObject owner, string child, string source)
        {
            var part = owner.transform.Find(child);
            if (!part || !part.GetComponent<MeshRenderer>() || !part.TryGetComponent(out MeshFilter filter)) return null;
            var mesh = filter.sharedMesh;
            return mesh && AssetDatabase.GetAssetPath(mesh)==source ? mesh : null;
        }
    }
}
