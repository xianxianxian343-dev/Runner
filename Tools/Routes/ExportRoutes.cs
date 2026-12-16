#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mondstadt.Tools
{
    /// <summary>
    /// 独立工作副本导出工具。仅在临时 Unity 工程的 Editor 目录使用。
    /// 从 Game1 读取实装路段和调色板，不调用运行时初始化，不修改场景或导入设置。
    /// </summary>
    public static class ExportRoutes
    {
        const string SourceScene = "Assets/Scenes/Game1.unity";
        const string Art = "Assets/Art/Wilds/";
        const uint Signature = 0x31455452; // RTE1，所有数值均按小端顺序写入

        [Serializable]
        sealed class Catalog
        {
            public int version = 1;
            public bool paintedSky;
            public string unity = Application.unityVersion;
            public string scene = SourceScene;
            public float verticalFov = 52;
            public Vector3 daylight;
            public WindCity.Surface[] palette;
            public List<Route> routes = new List<Route>();
        }

        [Serializable]
        sealed class Route
        {
            public int index;
            public string name, district, source, trim;
            public float meters;
            public List<Body> bodies = new List<Body>();
        }

        [Serializable]
        sealed class Body
        {
            public string file, node, source, group, surface;
            public int points, faces;
            public float rotationSpeed;
            public Vector3 pivot, axis;
        }

        public static void Run()
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("请用独立 Unity 批处理进程导出跑道");
            string[] args = Environment.GetCommandLineArgs();
            int arg = Array.IndexOf(args,"-routeOut");
            if (arg<0 || arg+1>=args.Length || string.IsNullOrWhiteSpace(args[arg+1]) || !Path.IsPathRooted(args[arg+1]))
                throw new ArgumentException("-routeOut 需要一个独立空目录的绝对路径");
            string folder = Path.GetFullPath(args[arg+1]);
            string[] guarded = {"Assets","Packages","ProjectSettings","Library"};
            if (folder.Split(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)
                      .Any(s=>guarded.Contains(s,StringComparer.OrdinalIgnoreCase)))
                throw new InvalidOperationException("请将输出目录放到 Unity 资源及缓存目录之外");
            if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any())
                throw new IOException("为保护原件，请指定新的空目录 "+folder);
            Directory.CreateDirectory(folder);
            bool includeCity = !args.Contains("-routeNoCity");

            // 批处理进程不必切换游戏状态，更不应写回 Game1。
            var scene = SceneManager.GetSceneByPath(SourceScene);
            bool wasOpen = scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(SourceScene,OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var manager = roots.SelectMany(r=>r.GetComponentsInChildren<TrackManager>(true)).Single();
                var city = manager.GetComponent<WindCity>();
                if (!city || city.palette==null || city.palette.Length==0)
                    throw new InvalidDataException("Game1 未配置城市调色板");
                if (manager.trackPrefabs.Length!=13 || manager.streetDecorations.Length!=5)
                    throw new InvalidDataException("预期 Game1 引用 13 个路段及 5 套街景");
                var sun = roots.SelectMany(r=>r.GetComponentsInChildren<Light>(true))
                    .Where(l=>l.type==LightType.Directional && l.enabled).OrderByDescending(l=>l.intensity).FirstOrDefault();
                var cam = roots.SelectMany(r=>r.GetComponentsInChildren<Camera>(true))
                    .FirstOrDefault(c=>c.CompareTag("MainCamera"));
                var catalog = new Catalog
                {
                    daylight = Swap(sun ? -sun.transform.forward : new Vector3(-.41f,.8f,-.44f).normalized),
                    verticalFov = cam && !cam.orthographic ? cam.fieldOfView : 52f,
                    palette = city.palette
                };
                var slots = new Dictionary<string,int>(StringComparer.Ordinal);
                for(int i=0;i<catalog.palette.Length;i++)
                {
                    string key = catalog.palette[i].source;
                    if (!string.IsNullOrEmpty(key) && !slots.ContainsKey(key)) slots.Add(key,i);
                }

                foreach(string png in new[] {"Windbloom.png","Patina.png"})
                    File.Copy(Art+png,Path.Combine(folder,png),false);
                // 一起封装本项目自绘的山景。旧版导出目录没有此字段，仍可使用纯色天光。
                const string sky = "Assets/Art/Borough/BlueRange.png";
                catalog.paintedSky = File.Exists(sky);
                if (catalog.paintedSky) File.Copy(sky,Path.Combine(folder,"BlueRange.png"),false);

                for (int i=0;i<manager.trackPrefabs.Length;i++)
                {
                    var source = manager.trackPrefabs[i];
                    if (!source) throw new InvalidDataException("路段丢失 "+(i+1));
                    var end = source.transform.Find("EndPoint");
                    if (!end || (end.localPosition-Vector3.forward*40).sqrMagnitude>.000001f)
                        throw new InvalidDataException("EndPoint 不在 40 米处 "+source.name);
                    bool urban = i<manager.forestStart;
                    var route = new Route
                    {
                        index=i+1, name=source.name, source=AssetDatabase.GetAssetPath(source),
                        district=urban?"City":i<manager.ruinsStart?"Forest":"Ruins", meters=end.localPosition.z
                    };
                    if (!urban || includeCity)
                        Collect(folder,route,source,urban?"city":"wild",slots);
                    if (i<manager.streetDecorations.Length)
                    {
                        var trim = manager.streetDecorations[i];
                        if (!trim) throw new InvalidDataException("街景丢失 "+source.name);
                        route.trim = AssetDatabase.GetAssetPath(trim);
                        Collect(folder,route,trim,"trim",slots);
                    }
                    catalog.routes.Add(route);
                    Debug.Log($"ROUTES {route.index:D2} {route.name} meshes={route.bodies.Count} vertices={route.bodies.Sum(b=>b.points)} triangles={route.bodies.Sum(b=>b.faces)}");
                }
                // 以清单的存在作为整批写入成功的标志，中途出错的目录无法导入 Blender。
                using (var stream = new FileStream(Path.Combine(folder,"routes.json"),FileMode.CreateNew,FileAccess.Write))
                using (var json = new StreamWriter(stream,new UTF8Encoding(false)))
                    json.WriteLine(JsonUtility.ToJson(catalog,true));
                Debug.Log("ROUTES OK "+folder);
            }
            finally
            {
                if (!wasOpen) EditorSceneManager.CloseScene(scene,true);
            }
        }

        static void Collect(string folder,Route route,GameObject prefab,string group,Dictionary<string,int> slots)
        {
            int start = route.bodies.Count;
            var batch = prefab.GetComponent<StreetBatch>();
            if (group=="city" && !batch)
                throw new InvalidDataException("城区应使用已合批的 .avenue 资产 "+prefab.name);
            int[] palette = batch ? batch.sources.Select(name=>Lookup(slots,name)).ToArray() : null;
            var root = prefab.transform;
            foreach (var holder in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer = holder.GetComponent<MeshRenderer>();
                var mesh = holder.sharedMesh;
                if (!renderer || !renderer.enabled || !mesh || !Enabled(holder.transform,root)) continue;
                bool painted = batch && Array.IndexOf(batch.bodies,renderer)>=0;
                var item = new Body
                {
                    file=$"s{route.index:D2}_{route.bodies.Count:D2}.rmesh",
                    node=holder.name, source=AssetDatabase.GetAssetPath(mesh), group=group,
                    surface=group=="city"?"Street":renderer.sharedMaterial.name
                };
                var rotor = holder.GetComponentInParent<WindmillSails>(true);
                if (rotor)
                {
                    item.pivot=Swap(root.InverseTransformPoint(rotor.transform.position));
                    // 轴顺序交换后，原来的正转变为绕映射后轴线的负转。
                    item.axis=Swap(root.InverseTransformDirection(rotor.transform.forward)).normalized;
                    item.rotationSpeed=-rotor.degreesPerSecond;
                }
                var rootFromMesh = root.worldToLocalMatrix*holder.transform.localToWorldMatrix;
                // 合批以外的风车叶片保留单独的材质槽与转轴。
                var faceSlots = batch && !painted ? renderer.sharedMaterials.Select(m=>Lookup(slots,m.name)).ToArray() : null;
                WriteMesh(Path.Combine(folder,item.file),item,mesh,rootFromMesh,painted?palette:null,faceSlots);
                route.bodies.Add(item);
            }
            if (route.bodies.Count==start) throw new InvalidDataException("路段没有可绘制网格 "+prefab.name);
        }

        static bool Enabled(Transform node,Transform root)
        {
            for (var t=node;t && t!=root;t=t.parent)
                if (!t.gameObject.activeSelf) return false;
            return true;
        }

        static int Lookup(Dictionary<string,int> palette,string label)
        {
            if (palette.TryGetValue(label,out int index)) return index;
            throw new InvalidDataException("WindCity 缺少颜色 "+label);
        }

        // Unity 的局部 +Z 是行进方向，Blender 中对应 +Y。单位始终为米。
        static Vector3 Swap(Vector3 v) => new Vector3(v.x,v.z,v.y);

        static void WritePoint(BinaryWriter output,Vector3 v)
        {
            output.Write(v.x);
            output.Write(v.z);
            output.Write(v.y);
        }

        static void WriteMesh(string path,Body item,Mesh mesh,Matrix4x4 rootFromMesh,int[] palette,int[] faceSlots)
        {
            // .avenue 在导入时已释放运行时 CPU 副本。编辑器快照可读取它，完全无需开启 Read/Write。
            using (var snapshot = MeshUtility.AcquireReadOnlyMeshData(mesh))
            using (var output = new BinaryWriter(new FileStream(path,FileMode.CreateNew,FileAccess.Write)))
            {
                var data=snapshot[0];
                int count=item.points=data.vertexCount;
                if (count==0 || !data.HasVertexAttribute(VertexAttribute.Normal))
                    throw new InvalidDataException("网格顶点或法线缺失 "+mesh.name);
                bool colored=data.HasVertexAttribute(VertexAttribute.Color);
                bool mapped=data.HasVertexAttribute(VertexAttribute.TexCoord0);
                if (item.group!="city" && (!colored || !mapped || data.GetVertexAttributeDimension(VertexAttribute.TexCoord0)!=4))
                    throw new InvalidDataException("地貌网格缺少顶点色或四维 UV "+mesh.name);
                if (palette!=null && (!mapped || palette.Length==0))
                    throw new InvalidDataException("街区缺少调色板索引 "+mesh.name);
                for (int slot=0;slot<data.subMeshCount;slot++)
                {
                    var sub=data.GetSubMesh(slot);
                    if (sub.topology!=MeshTopology.Triangles || sub.indexCount%3!=0)
                        throw new InvalidDataException("仅支持三角面 "+mesh.name);
                    item.faces+=sub.indexCount/3;
                }
                if (item.faces==0) throw new InvalidDataException("网格没有三角面 "+mesh.name);
                output.Write(Signature);
                output.Write(count);
                output.Write(item.faces);
                var normalFromMesh=rootFromMesh.inverse.transpose;
                bool reverse=rootFromMesh.determinant>0; // Y/Z 交换会改变手性
                using (var vectors=new NativeArray<Vector3>(count,Allocator.TempJob))
                {
                    data.GetVertices(vectors);
                    for (int v=0;v<count;v++) WritePoint(output,rootFromMesh.MultiplyPoint3x4(vectors[v]));
                    data.GetNormals(vectors);
                    for (int v=0;v<count;v++) WritePoint(output,normalFromMesh.MultiplyVector(vectors[v]).normalized);
                }
                using (var colors=new NativeArray<Color32>(count,Allocator.TempJob))
                using (var uv=new NativeArray<Vector4>(count,Allocator.TempJob))
                {
                    if (colored) data.GetColors(colors);
                    if (mapped) data.GetUVs(0,uv);
                    // 先按独立数组写顶点数据，使 Blender 可连续读入，避免逐三角形创建 Python 对象。
                    for (int v=0;v<count;v++)
                    {
                        Color32 c=colored ? colors[v] : new Color32(255,255,255,255);
                        output.Write(c.r); output.Write(c.g); output.Write(c.b); output.Write(c.a);
                    }
                    for (int v=0;v<count;v++)
                    {
                        Vector4 t=uv[v];
                        output.Write(t.x); output.Write(t.y); output.Write(t.z); output.Write(t.w);
                    }
                    for (int slot=0;slot<data.subMeshCount;slot++)
                    {
                        int n=data.GetSubMesh(slot).indexCount;
                        if (n==0) continue;
                        using (var indices=new NativeArray<int>(n,Allocator.TempJob))
                        {
                            data.GetIndices(indices,slot,true);
                            for (int t=0;t<n;t+=3)
                            {
                                int a=indices[t], b=indices[t+1], c=indices[t+2];
                                // 最后一个整数是表面编号。老城保留原材质的精确颜色，其余取顶点色 A 中的 Finish。
                                int kind=palette!=null ? palette[Mathf.FloorToInt(uv[a].x*palette.Length)]
                                    : faceSlots!=null ? faceSlots[slot] : colors[a].a;
                                output.Write(a);
                                output.Write(reverse?c:b);
                                output.Write(reverse?b:c);
                                output.Write(kind);
                            }
                        }
                    }
                }
            }
        }
    }
}
#endif
