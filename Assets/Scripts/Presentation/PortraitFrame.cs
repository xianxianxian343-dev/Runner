using UnityEngine;
using UnityEngine.UI;

/// <summary>让两侧的发带与下摆在相框内逐渐收淡，避免半透明名牌下露出矩形裁切口。</summary>
public sealed class PortraitFrame : RawImage
{
    // 仍是一张 UI 贴图。网格边缘直接插值顶点透明度，不增加模板遮罩、额外材质或贴图。
    private static readonly float[] U = { 0, .021f, .044f, .956f, .979f, 1 };
    private static readonly float[] V = { .074f, .106f, .133f, 1 };
    private static readonly float[] Across = { 0, .55f, 1, 1, .55f, 0 };
    private static readonly float[] Height = { 0, .58f, 1, 1 };

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var rect = GetPixelAdjustedRect();
        var uv = uvRect;
        for (int y=0; y<V.Length; ++y)
            for (int x=0; x<U.Length; ++x)
            {
                var point = new Vector2(U[x],V[y]);
                Color tint = color;
                tint.a *= Across[x]*Height[y];
                int i = vh.currentVertCount;
                vh.AddVert(Rect.NormalizedToPoint(rect,point),tint,Rect.NormalizedToPoint(uv,point));
                if (x==0 || y==0) continue;
                vh.AddTriangle(i-U.Length-1,i-1,i);
                vh.AddTriangle(i,i-U.Length,i-U.Length-1);
            }
    }
}
