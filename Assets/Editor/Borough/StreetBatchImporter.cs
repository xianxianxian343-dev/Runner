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
    /// 城内五段从原件继承三车道碰撞、起终点和生成点。铺装及路沿在导入时重制。
    /// 街区建筑由同编号 .borough 生成；自定义静物可挂在原件根节点的街景组之外。
    /// .avenue 只记录原件 GUID，修改原件后由 AssetDatabase 自动重编。
    /// </summary>
    // 将导入队列排到预制体之后，避免在空 Library 的第一轮读到空对象。
    [ScriptedImporter(4,"avenue",1000)]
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

            // 一条石径由两条车道边线、嵌边和路肩围合。真实面高与原始碰撞体顶面一致。
            // lookup.y 写入路段编号；lookup.x 仍为 WindCity 运行时色板和 Blender 导出器共用。
            public void Pave(List<string> palette,int street)
            {
                layer = LayerMask.NameToLayer("Ground");
                shadows = ShadowCastingMode.Off;
                void Strip(float x0,float y0,float x1,float y1,string pigment)
                {
                    int key = palette.IndexOf(pigment);
                    if (key < 0) { key = palette.Count; palette.Add(pigment); }
                    var a = new Vector3(x0,y0,0);
                    var b = new Vector3(x1,y1,0);
                    if (x0>x1 || (x0==x1 && x0*(y1-y0)<0)) (a,b) = (b,a);
                    Vector3 n = Vector3.Cross(Vector3.forward,b-a).normalized;
                    int i=vertices.Count;
                    vertices.Add(a); vertices.Add(a+40*Vector3.forward);
                    vertices.Add(b+40*Vector3.forward); vertices.Add(b);
                    for (int j=0;j<4;j++)
                    {
                        normals.Add(n);
                        colours.Add(new Vector2(key+.5f,street));
                    }
                    indices.Add(i); indices.Add(i+1); indices.Add(i+2);
                    indices.Add(i); indices.Add(i+2); indices.Add(i+3);
                }

                Strip(-4,0,4,0,street==2 ? "Mat_Road_Stone_Light" : street==5 ? "Mat_Road_Stone_Dark" : "Mat_Road_Stone");
                for(int side=-1;side<=1;side+=2)
                {
                    const string stone="Mat_Foundation_Stone";
                    float x=side*4;
                    Strip(x,-.04f,x,.19f,stone);
                    Strip(x,.19f,x+.046f*side,.246f,"Mat_Plaza_Stone_Light");
                    Strip(x+.046f*side,.246f,x+.46f*side,.246f,"Mat_Curb_Stone");
                    Strip(x+.46f*side,.246f,x+.50f*side,.223f,"Mat_Stone_Dark");
                    Strip(x+.50f*side,.223f,side*6.3f,.223f,street==4?"Mat_Road_Stone_Dark":"Mat_Plaza_Stone");
                    // 湖面高度与 CiderLake 的世界空间投影一致，桥体另由拱座托住。
                    if(street==3) Strip(side*6.3f,-2.6f,side*48,-2.6f,"Mat_Lake_Water");
                }
            }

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
                    colours[i] = new Vector2(colours[i].x/count,colours[i].y);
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

        // 只剥离派生副本中的老街美术。保留作者的原始预制体及其物理设置，
        // 并继续支持在根节点额外挂入自己的物件。所有清理仅在导入器内存中执行。
        static void PrepareStreet(GameObject root)
        {
            var ground = LayerMask.NameToLayer("Ground");
            // 原商业街的树与酒庄的一批草捆直接挂在根节点，后者自身还带碰撞。
            // 保留用户扩展组，只在副本移除已被新造型取代的原街陈设。
            var legacy=new HashSet<string>(StringComparer.Ordinal)
            {
                "Prop_Tree_Cypress","Prop_Tree_Broadleaf","Prop_MarketStall","Prop_OverheadBunting",
                "Prop_Bush_Flower","Prop_CafeSet","Prop_CityWall_Segment","Obstacle_Cart",
                "Obstacle_HayBale","Obstacle_CrateStack","Mondstadt_Tavern"
            };
            foreach (var child in root.transform.Cast<Transform>().ToArray())
            {
                string name=child.name;
                int suffix=name.LastIndexOf(" (",StringComparison.Ordinal);
                if(suffix>0 && name.EndsWith(")",StringComparison.Ordinal) &&
                    int.TryParse(name.Substring(suffix+2,name.Length-suffix-3),out _))
                    name=name.Substring(0,suffix);
                if(legacy.Contains(name)) Object.DestroyImmediate(child.gameObject);
            }
            foreach (string label in new[] {"Base","Environment","Details_Batch8"})
            {
                var parent=root.transform.Find(label);
                if (!parent) continue;
                for(int i=parent.childCount-1; i>=0; --i)
                {
                    var node=parent.GetChild(i);
                    if (node.GetComponentsInChildren<BoxCollider>(true).Any(b=>b.gameObject.layer==ground && !b.isTrigger))
                    {
                        foreach (var render in node.GetComponentsInChildren<MeshRenderer>(true))
                            Object.DestroyImmediate(render);
                        foreach (var holder in node.GetComponentsInChildren<MeshFilter>(true))
                            Object.DestroyImmediate(holder);
                    }
                    else Object.DestroyImmediate(node.gameObject);
                }
            }
        }

        public override void OnImportAsset(AssetImportContext context)
        {
            var source = OriginalPath(context.assetPath);
            context.DependsOnSourceAsset("Assets/Editor/Borough/BoroughBuilder.cs");
            context.DependsOnSourceAsset("Assets/Editor/Borough/StreetBatchImporter.cs");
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
                int street = Array.FindIndex(BoroughBuilder.Names,n=>prefab.name=="Track_"+n)+1;
                if (street>0)
                {
                    PrepareStreet(root);
                    var deck=new Sheet();
                    deck.Pave(colors,street);
                    sheets.Add(-1,deck);
                }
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
                    // 只摘除副本上的绘制组件，原始预制体与其引用保持不变。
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
                    string label = pair.Key<0 ? "Promenade" : "Block_"+pair.Key;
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
