using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>按原工程材质名统一城内配色。只在第一次创建路段和道具时绑定，不修改原始 FBX。</summary>
[DisallowMultipleComponent]
public sealed class WindCity : MonoBehaviour
{
    // 顺序与 WindCity.shader 中的表面类型一致。
    public enum Finish { Paint, Paving, Masonry, Timber, Leaves, Water, Cloth, Gold, Roof, Window, Grass, Walkway }

    [Serializable]
    public struct Surface
    {
        public string source;
        public Color pigment;
        public Finish finish;
    }

    public Shader landscape;
    public Surface[] palette;
    private readonly Dictionary<string,Material> swatches = new Dictionary<string,Material>();
    private readonly List<MeshRenderer> renderers = new List<MeshRenderer>(256);
    private readonly List<Material> slots = new List<Material>(24);

    private void Awake()
    {
        if (!landscape || palette == null) return;
        var sky = RenderSettings.skybox;
        Texture ridge = sky && sky.HasProperty("_MainTex") ? sky.GetTexture("_MainTex") : null;
        Shader.SetGlobalTexture("_WindHorizon",ridge);
        foreach (var surface in palette)
        {
            if (string.IsNullOrEmpty(surface.source) || swatches.ContainsKey(surface.source)) continue;
            var mat = new Material(landscape) {name = surface.source, enableInstancing = true};
            mat.SetColor("_BaseColor",surface.pigment);
            mat.SetFloat("_Kind",(int)surface.finish);
            // 湖岸网格与天空盒共用远景原画，保证桥面和远水的反射连续。
            if (ridge) mat.SetTexture("_MainTex",ridge);
            swatches.Add(surface.source,mat);
        }
    }

    public void Dress(GameObject root)
    {
        if (root.TryGetComponent<StreetBatch>(out var batch)) batch.Paint(swatches,landscape);
        root.GetComponentsInChildren(true,renderers);
        foreach (var body in renderers)
        {
            body.GetSharedMaterials(slots);
            bool changed = false;
            for (int i = 0; i < slots.Count; i++)
            {
                var original = slots[i];
                if (original && swatches.TryGetValue(original.name,out var next))
                {
                    slots[i] = next;
                    changed = true;
                }
            }
            if (changed) body.SetSharedMaterials(slots);
        }
    }

    private void OnDestroy()
    {
        foreach (var material in swatches.Values) Destroy(material);
        swatches.Clear();
        Shader.SetGlobalTexture("_WindHorizon",null);
    }
}
