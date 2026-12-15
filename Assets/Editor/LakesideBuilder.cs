using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>重建湖岸预制体。原始 FBX 的顶点色和自定义 UV 是唯一的绘制数据。</summary>
public static class LakesideBuilder
{
    const string Root = "Assets/Art/Lakeside/";
    public const string PrefabPath = Root+"Overlook.prefab";

    static Material Coating(string label,string shader, bool mirror = false)
    {
        var program = AssetDatabase.LoadAssetAtPath<Shader>(Root+shader+".shader");
        if (!program) throw new InvalidDataException(label+" 缺失");
        if (ShaderUtil.ShaderHasError(program))
        {
            foreach (var issue in ShaderUtil.GetShaderMessages(program))
                Debug.LogError($"{shader} 行 {issue.line}: {issue.message}");
            throw new InvalidDataException(label+" 编译失败");
        }
        string path = Root+label+".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(program);
            AssetDatabase.CreateAsset(mat,path);
        }
        mat.shader = program;
        if (mat.HasProperty("_Reflected")) mat.SetFloat("_Reflected",mirror ? 1 : 0);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssetIfDirty(mat);
        return mat;
    }

    [MenuItem("工具/风起蒙德/重建湖畔观景台")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("请在编辑模式编译完成后重建");
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Dawn.fbx");
        if (!source) throw new FileNotFoundException("找不到湖岸模型 Dawn.fbx");
        var land = Coating("Town","Lakeside");
        var lake = Coating("Cider","Whitewater");
        var sun = Coating("Halo","Sunlight");
        var sky = Coating("ClearSkies","Morning");
        var reflection = Coating("Reflection","Lakeside",true);
        Scene preview = EditorSceneManager.NewPreviewScene();
        var root = new GameObject("Overlook");
        SceneManager.MoveGameObjectToScene(root,preview);
        try
        {
            var scene = root.AddComponent<LakesideStage>();
            scene.atmosphere = sky;
            scene.footing = Coating("GroundLight","Footing");
            scene.wisp = Coating("WindStar","Wisp");
            scene.lake = lake;
            // Unity 的内置四边形仅负责全屏取样，不持有任何背景图。
            var pane = NewObject("柔光",root.transform);
            pane.localPosition = new Vector3(0,12.2f,5);
            pane.gameObject.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            scene.sunlight = pane.gameObject.AddComponent<MeshRenderer>();
            scene.sunlight.sharedMaterial = sun;
            scene.sunlight.enabled = false;
            scene.sunlight.shadowCastingMode = ShadowCastingMode.Off;
            scene.sunlight.receiveShadows = false;
            var turbines = new List<LakesideStage.MovingPiece>();
            var birds = new List<LakesideStage.MovingPiece>();
            var boats = new List<LakesideStage.MovingPiece>();
            var clouds = new List<LakesideStage.MovingPiece>();

            // 两个父级共用城镇网格。镜像只做一次垂直反转，共享枢轴与旋转。
            var town = NewObject("晨曦",root.transform);
            town.localRotation = Quaternion.Euler(0,180,0);
            var below = NewObject("水中倒影",root.transform);
            below.localRotation = town.localRotation;
            below.localScale = new Vector3(1,-1,1);
            foreach(var mesh in source.GetComponentsInChildren<MeshFilter>().OrderBy(f=>f.name))
            {
                string name = mesh.name;
                var instance = Draw(mesh,town,name=="Lake" ? lake : land);
                Transform mirror = null;
                // 观景台在水面的这一侧；飞燕和云顶过高，无需复制到水下。
                if (!(name=="Lake" || name.StartsWith("Field_") || name.StartsWith("Buds_") ||
                      name.StartsWith("Cumulus_") || name.StartsWith("Swift_")))
                    mirror = Draw(mesh,below,reflection);
                var part = new LakesideStage.MovingPiece
                {
                    node=instance, reflection=mirror, origin=instance.localPosition,
                    orientation=instance.localRotation
                };
                if (name.StartsWith("Sails_"))
                {
                    bool large = name=="Sails_Dawn";
                    bool orchard = name=="Sails_Orchard";
                    float a = (large ? 22 : orchard ? 43 : -27)*Mathf.Deg2Rad;
                    part.axis = new Vector3(-Mathf.Sin(a),0,Mathf.Cos(a));
                    part.speed = large ? 12 : orchard ? 18 : 15;
                    turbines.Add(part);
                }
                if (name.StartsWith("Skiff_"))
                {
                    part.axis = Vector3.forward;
                    part.speed = boats.Count==0 ? 1.23f : 1.05f;
                    boats.Add(part);
                }
                if (name.StartsWith("Swift_"))
                {
                    part.axis = Vector3.forward;
                    part.speed = birds.Count<3 ? 3.44f : 2.66f;
                    birds.Add(part);
                }
                if (name.StartsWith("Cumulus_"))
                {
                    part.speed = .034f-.006f*clouds.Count;
                    clouds.Add(part);
                }
            }
            scene.swallows = birds.ToArray();
            scene.clouds = clouds.ToArray();
            scene.boats = boats.ToArray();
            scene.rotors = turbines.ToArray();
            if (birds.Count!=5 || boats.Count!=2 || clouds.Count!=3 || turbines.Count!=3 || !town.Find("Lake"))
                throw new InvalidDataException("检查 FBX 中的风车、湖面、船只、燕群和积云名称");
            PrefabUtility.SaveAsPrefabAsset(root,PrefabPath,out bool ok);
            if (!ok) throw new IOException(PrefabPath);
            Debug.Log($"风起蒙德 · 观景台已重建，{town.childCount} 个模型，{below.childCount} 个镜像");
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    static Transform NewObject(string name,Transform parent)
    {
        var obj = new GameObject(name);
        SceneManager.MoveGameObjectToScene(obj,parent.gameObject.scene);
        obj.transform.SetParent(parent,false);
        return obj.transform;
    }

    static Transform Draw(MeshFilter source,Transform parent,Material paint)
    {
        Transform node = NewObject(source.name,parent);
        node.localPosition = source.transform.localPosition;
        node.localRotation = source.transform.localRotation;
        node.localScale = source.transform.localScale;
        var mesh = source.sharedMesh;
        if (!mesh || !mesh.HasVertexAttribute(VertexAttribute.Color) || !mesh.HasVertexAttribute(VertexAttribute.TexCoord0))
            throw new InvalidDataException(source.name+" 需要顶点色和风动 UV");
        node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=node.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=paint;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        return node;
    }
}
