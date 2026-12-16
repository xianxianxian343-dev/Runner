using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.AssetImporters;
using Object = UnityEngine.Object;

namespace Mondstadt.Wilds
{
    /// <summary>
    /// 从原始城市预制体派生运行时版本。仅合并静止表面，其他节点、碰撞、风车转轴和三条车道照旧。
    /// .avenue 只记录原件 GUID，原建筑或布局修改后由 AssetDatabase 自动重编。
    /// </summary>
    // 将导入队列排到预制体之后，避免在空 Library 的第一轮读到空对象。
    [ScriptedImporter(2,"avenue",1000)]
    public sealed class StreetBatchImporter : ScriptedImporter
    {
        const string ShaderPath = "Assets/Art/Presentation/WindCity.shader";
        public const string Folder = "Assets/Art/Streets";

        sealed class Sheet
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector3> normals = new List<Vector3>();
            readonly List<Vector2> colours = new List<Vector2>();
            readonly List<int> indices = new List<int>();
            public ShadowCastingMode shadows;
            public int layer;

            public void Add(MeshRenderer part,Transform root,List<string> palette)
            {
                layer = part.gameObject.layer;
                shadows = part.shadowCastingMode;
                var matrix = root.worldToLocalMatrix*part.localToWorldMatrix;
                var normalMatrix = matrix.inverse.transpose;
                var source = part.GetComponent<MeshFilter>().sharedMesh;
                var points = source.vertices;
                var axes = source.normals;
                var remap = new int[points.Length];
                if (axes.Length!=points.Length) throw new InvalidDataException(part.name+" 缺少法线");
                var materials = part.sharedMaterials;
                if (materials.Length!=source.subMeshCount)
                    throw new InvalidDataException(part.name+" 材质槽与网格分组不一致");

                for (int slot=0;slot<source.subMeshCount;slot++)
                {
                    var label = materials[slot].name;
                    int key = palette.IndexOf(label);
                    if (key<0) { key = palette.Count; palette.Add(label); }
                    int first = vertices.Count;
                    int[] triangles = source.GetTriangles(slot);
                    if (matrix.determinant<0) Array.Reverse(triangles);
                    foreach (int vertex in triangles)
                    {
                        // remap 存储下标加一。只在当前子网格内复用顶点，保留硬边和不同颜色的交界。
                        if (remap[vertex]<=first)
                        {
                            vertices.Add(matrix.MultiplyPoint3x4(points[vertex]));
                            normals.Add(normalMatrix.MultiplyVector(axes[vertex]).normalized);
                            colours.Add(new Vector2(key+.5f,.5f));
                            remap[vertex] = vertices.Count;
                        }
                        indices.Add(remap[vertex]-1);
                    }
                }
            }

            public Mesh Complete(string label,int count)
            {
                var mesh = new Mesh { name=label };
                if (vertices.Count>=65535) mesh.indexFormat=IndexFormat.UInt32;
                for (int i=0; i<colours.Count; ++i)
                    colours[i] = new Vector2(colours[i].x/count,.5f);
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0,colours);
                mesh.SetTriangles(indices,0,true);
                mesh.Optimize();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        private static string OriginalPath(string assetPath)
        {
            var source = AssetDatabase.GUIDToAssetPath(File.ReadAllText(assetPath).Trim());
            if (string.IsNullOrEmpty(source) || !source.EndsWith(".prefab",StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("找不到旧城源预制体 "+assetPath);
            return source;
        }

        // 冷启动时先构建旧城预制体及其 FBX 依赖，再读取网格。着色器也要先导入，
        // 否则合并材质首次构造时可能取到空引用。路径始终从原始 GUID 解析。
        private static string[] GatherDependenciesFromSourceFile(string assetPath)
        {
            return new[] { OriginalPath(assetPath), ShaderPath };
        }

        public override void OnImportAsset(AssetImportContext context)
        {
            var source = OriginalPath(context.assetPath);
            context.DependsOnArtifact(source);
            context.DependsOnArtifact(ShaderPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(source);
            if (!prefab) throw new FileNotFoundException("原始跑道未就绪，无法合并街景",source);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (!shader) throw new FileNotFoundException("缺少旧城着色器",ShaderPath);
            var root = Object.Instantiate(prefab);
            root.name = prefab.name;
            // 避免把临时对象的复制名或隐藏标志写入运行时资产。
            root.hideFlags = HideFlags.None;
            bool stored = false;
            try
            {
                var sheets = new SortedDictionary<int,Sheet>();
                var colors = new List<string>();
                foreach (var part in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!part.enabled || !part.gameObject.activeSelf || part.GetComponentInParent<WindmillSails>(true))
                        continue;
                    var mesh = part.GetComponent<MeshFilter>();
                    if (!mesh || !mesh.sharedMesh) continue;
                    // 前后半段与左右街面分别合并。跑过店铺后仍可让视锥剔除背后建筑。
                    var p = root.transform.InverseTransformPoint(part.bounds.center);
                    int side = Mathf.Abs(p.x)<3 ? 0 : p.x<0 ? 1 : 2;
                    int key = part.gameObject.layer*1000+(int)part.shadowCastingMode*100+side*10+(p.z<20 ? 1:2);
                    if (!sheets.TryGetValue(key,out var group)) sheets[key] = group = new Sheet();
                    group.Add(part,root.transform,colors);
                    // 只摘除副本上的绘制组件，原件、物理组件、脚本引用与节点名称完全保留。
                    Object.DestroyImmediate(part);
                    Object.DestroyImmediate(mesh);
                }

                var batch = root.AddComponent<StreetBatch>();
                batch.sources = colors.ToArray();
                var renders = new List<MeshRenderer>();
                var basePaint = new Material(shader) {name="石材底色"};
                context.AddObjectToAsset("BasePaint",basePaint);
                foreach (var pair in sheets)
                {
                    string label = "Block_"+pair.Key;
                    var mesh = pair.Value.Complete(label,colors.Count);
                    context.AddObjectToAsset(label,mesh);
                    var node = new GameObject(label) { layer=pair.Value.layer };
                    node.transform.SetParent(root.transform,false);
                    node.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = node.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = basePaint;
                    renderer.shadowCastingMode = pair.Value.shadows;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                    renders.Add(renderer);
                }
                batch.bodies = renders.ToArray();
                context.AddObjectToAsset("Root",root);
                context.SetMainObject(root);
                stored = true;
            }
            finally { if (!stored && root) Object.DestroyImmediate(root); }
        }
    }
}
