using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Mondstadt.Wilds
{
    /// <summary>每段保留三个共享材质的批次。预制体只需作为原跑道的子节点留在本地原点。</summary>
    public static class BoroughBuilder
    {
        public const string Folder = "Assets/Art/Borough";
        public const string Destination = "Assets/Prefabs/StreetDecorations";
        public static readonly string[] Names =
        {
            "01_CommercialStreet","02_WindmillPlaza","03_CiderLakeBridge","04_DawnWinery","05_CityWallDefense"
        };

        [MenuItem("工具/风起蒙德/重建五段城镇装饰")]
        public static void Rebuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("请在编辑模式编译完成后生成城镇装饰");
            if (!AssetDatabase.IsValidFolder(Destination))
                AssetDatabase.CreateFolder("Assets/Prefabs","StreetDecorations");

            var solid = AssetDatabase.LoadAssetAtPath<Material>(WildRoadBuilder.Folder+"/Windland.mat");
            var foliage = AssetDatabase.LoadAssetAtPath<Material>(WildRoadBuilder.Folder+"/Windbloom.mat");
            if (!solid || !foliage) throw new FileNotFoundException("请先重建野外跑道所用的地表与植被材质");
            Shader shader = Shader.Find("Mondstadt/BoroughShade");
            if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidDataException("接触影着色器未就绪");
            string path = Folder+"/BoroughShade.mat";
            var shade = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!shade)
            {
                shade = new Material(shader) {name="BoroughShade"};
                AssetDatabase.CreateAsset(shade,path);
            }
            else if (shade.shader != shader)
            {
                shade.shader = shader;
                EditorUtility.SetDirty(shade);
                AssetDatabase.SaveAssetIfDirty(shade);
            }

            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                int[] seeds = {28873,52743,91721,42647,66911};
                for (int i=0; i<Names.Length; i++)
                {
                    string name = "Trim_"+Names[i], source = Folder+"/"+name+".borough";
                    if (!File.Exists(source))
                        File.WriteAllText(source, "{\n  \"segment\": "+(i+1)+",\n  \"seed\": "+seeds[i]+"\n}\n");
                    AssetDatabase.ImportAsset(source,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
                    Build(preview,name,source,solid,foliage,shade);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        static void Build(Scene preview,string name,string source,Material solid,Material foliage,Material shade)
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath(source).OfType<Mesh>()
                .ToDictionary(m=>AssetDatabase.IsMainAsset(m) ? "Land" : m.name);
            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root,preview);

            void Part(string key,Material material,bool shadows)
            {
                if (!meshes.TryGetValue(key,out Mesh mesh)) throw new InvalidDataException(source+" 缺少网格 "+key);
                var child = new GameObject(key);
                SceneManager.MoveGameObjectToScene(child,preview);
                child.transform.SetParent(root.transform,false);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                var view = child.AddComponent<MeshRenderer>();
                view.sharedMaterial = material;
                view.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                view.lightProbeUsage = LightProbeUsage.Off;
                view.reflectionProbeUsage = ReflectionProbeUsage.Off;
                view.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            }

            try
            {
                Part("Land",solid,true);
                Part("Bloom",foliage,false);
                Part("Shade",shade,false);
                string path = Destination+"/"+name+".prefab";
                PrefabUtility.SaveAsPrefabAsset(root,path,out bool ok);
                if (!ok) throw new IOException("无法写入 "+path);
                Debug.Log($"城镇装饰 · {name}，{meshes.Count} 个网格，{meshes.Values.Sum(m=>(long)m.GetIndexCount(0)/3)} 个三角面");
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
