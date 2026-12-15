using System.Collections.Generic;
using UnityEngine;

/// <summary>街景合批网格用 UV.x 标记调色板格子。表面颜色仍从场景里的 WindCity 读取。</summary>
[DisallowMultipleComponent]
public sealed class StreetBatch : MonoBehaviour
{
    public string[] sources;
    public MeshRenderer[] bodies;

    private Texture2D palette;
    private Material ink;

    public void Paint(Dictionary<string,Material> swatches,Shader shader)
    {
        if (ink) return;
        palette = new Texture2D(sources.Length,1,TextureFormat.RGBAHalf,false,true)
        {
            name = name+" Palette", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        for (int i=0; i<sources.Length; ++i)
        {
            // 显式转换到着色空间，Alpha 单独保留表面类别（瓦片、木料、草地等）。
            var tint = Color.white;
            float kind = 0;
            if (swatches.TryGetValue(sources[i],out var source))
            {
                tint = source.GetColor("_BaseColor");
                if (QualitySettings.activeColorSpace == ColorSpace.Linear) tint = tint.linear;
                kind = source.GetFloat("_Kind");
            }
            else Debug.LogWarning("街景调色板缺少 "+sources[i],this);
            tint.a = kind;
            palette.SetPixel(i,0,tint);
        }
        palette.Apply(false,true);
        ink = new Material(shader) { name = name+" 街景" };
        ink.SetTexture("_Pigments",palette);
        ink.SetFloat("_Kind",-1);
        var sky = RenderSettings.skybox;
        if (sky && sky.HasProperty("_MainTex")) ink.SetTexture("_MainTex",sky.GetTexture("_MainTex"));
        foreach (var renderer in bodies) renderer.sharedMaterial = ink;
    }

    private void OnDestroy()
    {
        if (ink) Destroy(ink);
        if (palette) Destroy(palette);
    }
}
