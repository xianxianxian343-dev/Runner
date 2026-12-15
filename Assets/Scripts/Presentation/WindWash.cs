using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 在画面边缘做柔和的单向暗角。只需一列顶点，避免把一整张背景图铺到相机上。
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class WindWash : MaskableGraphic
{
    public enum From { Left, Bottom, Right, Top }
    public From edge;
    public float hold;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = GetPixelAdjustedRect();
        bool upright = edge == From.Top || edge == From.Bottom;
        bool reverse = edge == From.Top || edge == From.Right;
        for (int i = 0; i <= 20; i++)
        {
            float u = i / 20f;
            float sample = reverse ? 1f-u : u;
            float f = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(hold,1,sample));
            Color shade = color;
            shade.a *= f;
            Vector2 a = upright ? new Vector2(r.xMin,r.yMin+u*r.height) : new Vector2(r.xMin+u*r.width,r.yMin);
            Vector2 span = upright ? Vector2.right*r.width : Vector2.up*r.height;
            mesh.AddVert(a,shade,Vector2.zero);
            mesh.AddVert(a+span,shade,Vector2.zero);
            if (i == 0) continue;
            int v = 2*i;
            mesh.AddTriangle(v-2,v-1,v+1);
            mesh.AddTriangle(v-2,v+1,v);
        }
    }
}

