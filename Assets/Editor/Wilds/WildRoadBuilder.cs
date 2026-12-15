using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Mondstadt.Wilds
{
    /// <summary>在临时预览场景装配路段。保留原有资源 GUID，不修改打开的场景和运行中的对象池。</summary>
    public static class WildRoadBuilder
    {
        public const string Folder = "Assets/Art/Wilds";
        public const string Destination = "Assets/Prefabs/TrackSegments";
        public static readonly string[] Names =
        {
            "Track_06_WhisperGate", "Track_07_StarfallFord", "Track_08_FireflyBirch", "Track_09_Windrise",
            "Track_10_GaleApproach", "Track_11_EchoGallery", "Track_12_CelestialRift", "Track_13_StormCrown"
        };

        [MenuItem("工具/风起蒙德/重建野外八段跑道")]
        public static void Rebuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("请在编辑模式编译完成后生成跑道");
            new WildPaint().Export(Folder);
            var land = CreateMaterial("Windland","Patina");
            var bloom = CreateMaterial("Windbloom","Windbloom");
            var glow = CreateMaterial("Airglow",null);
            var temp = EditorSceneManager.NewPreviewScene();
            try
            {
                // 蓝图已存在时保留关卡作者修改过的种子，仅在首次生成时补齐缺项。
                int[] seeds = {392101,735704,432991,587306,327913,536982,197305,147925};
                for (int i=0; i<Names.Length; i++)
                {
                    string name = Names[i];
                    string source = Folder+"/"+name+".windscape";
                    if (!File.Exists(source))
                        File.WriteAllText(source, "{\n  \"segment\": "+(6+i)+",\n  \"seed\": "+seeds[i]+"\n}\n");
                    AssetDatabase.ImportAsset(source,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
                    var meshes = AssetDatabase.LoadAllAssetsAtPath(source).OfType<Mesh>()
                        .ToDictionary(m => AssetDatabase.IsMainAsset(m) ? "Road" : m.name);
                    CreatePrefab(name,temp,meshes,land,bloom,glow);
                }
                Debug.Log("风起蒙德 · 野外八段预制体与地貌材质已重建");
            }
            finally { EditorSceneManager.ClosePreviewScene(temp); }
        }

        static Material CreateMaterial(string name,string map)
        {
            var shader = Shader.Find("Mondstadt/Wilds/"+name);
            if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidDataException("着色器异常 "+name);
            string path = Folder+"/"+name+".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader){name = name};
                AssetDatabase.CreateAsset(material,path);
            }
            material.shader = shader;
            if (!string.IsNullOrEmpty(map))
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/"+map+".png");
                if (!texture) throw new FileNotFoundException(map);
                material.SetTexture("_MainTex",texture);
            }
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        static void CreatePrefab(string name, Scene temp, Dictionary<string,Mesh> meshes,
                                 Material solid, Material cutout, Material additive)
        {
            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root,temp);
            Transform Child(Transform parent,string label)
            {
                var item = new GameObject(label);
                SceneManager.MoveGameObjectToScene(item,temp);
                item.transform.SetParent(parent,false);
                return item.transform;
            }

            void Draw(Transform holder, string key, Material material, bool shadow)
            {
                if (!meshes.TryGetValue(key,out var mesh)) throw new InvalidDataException(name+" 缺少 "+key+"，已导入 "+string.Join(", ",meshes.Keys));
                holder.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = holder.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            }

            try
            {
                Transform floor = Child(root.transform,"Base");
                var env = Child(root.transform,"Environment");
                Child(root.transform,"Obstacles");
                Child(root.transform,"Coins");
                Child(root.transform,"EndPoint").localPosition = Vector3.forward*40;
                // 只有路面进入 Ground，石块和草叶不会抢占玩家脚下的探测结果。
                floor.gameObject.layer = LayerMask.NameToLayer("Ground");
                var box = floor.gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(8,.75f,40);
                box.center = new Vector3(0,-.375f,20);
                Draw(floor,"Road",solid,false);
                Draw(Child(env,"Terrain"),"Land",solid,true);
                Draw(Child(env,"Foliage"),"Bloom",cutout,false);
                Draw(Child(env,"Light"),"Aurora",additive,false);
                string path = Destination+"/"+name+".prefab";
                PrefabUtility.SaveAsPrefabAsset(root,path,out bool saved);
                if (!saved) throw new IOException("无法保存 "+path);
                long triangles = meshes.Values.Sum(m => (long)m.GetIndexCount(0)/3);
                Debug.Log($"野外跑道 · {name}，{meshes.Count} 个网格，{triangles} 个三角面");
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
