using UnityEngine;
using UnityEngine.UI;

/// <summary>用 UGUI 的白纹理绘制边框、星芒和按钮图标，不依赖特定字体的符号覆盖范围。</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class WindMark : MaskableGraphic
{
    public enum Shape { Panel, Border, Star, Diamond, Arrow, Wing, Gear, User, Leave, Close, Pause, Play, Coin, Shield, Twin, Crown, Trail }
    public Shape shape;
    public float radius = -1;
    public float stroke = 2;
    public float fill = 1;
    private VertexHelper mesh;
    private Rect rect;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        mesh = vh;
        rect = GetPixelAdjustedRect();
        Vector2 c = rect.center;
        float unit = Mathf.Min(rect.width, rect.height) * .5f;
        if (unit <= 0) return;
        if (shape == Shape.Panel || shape == Shape.Border)
        {
            Rounded(unit);
            return;
        }
        Vector2 P(float x, float y) => c + new Vector2(x, y) * unit;
        float bold = .16f * unit;
        switch (shape)
        {
            case Shape.Star:
                for (int i = 0; i < 4; ++i)
                {
                    float a = i * Mathf.PI * .5f;
                    Quad(c, c + Dir(a) * unit, c + Dir(a + .785398f) * (.33f * unit), c + Dir(a + 1.570796f) * unit);
                }
                break;
            case Shape.Diamond:
                Quad(P(-1, 0), P(0, 1), P(1, 0), P(0, -1));
                break;
            case Shape.Arrow:
                Line(P(-.37f, .82f), P(.47f, -.075f), bold * 1.45f);
                Line(P(-.37f, -.82f), P(.47f, .075f), bold * 1.45f);
                break;
            case Shape.Wing:
                // 三片由长至短的羽叶。
                Quad(P(-.93f, .97f), P(.05f, .60f), P(.76f, -.32f), P(-.69f,.40f));
                Quad(P(-.84f,.29f), P(-.21f,.06f), P(.49f,-.51f), P(-.53f,-.17f));
                Quad(P(-.59f,-.29f), P(-.12f,-.45f), P(.20f,-.76f), P(-.34f,-.64f));
                Line(P(.04f, .44f), P(.94f, -.78f), bold * .55f);
                break;
            case Shape.Gear:
                Ring(c, .78f * unit, .37f * unit);
                for (int i = 0; i < 8; ++i)
                {
                    var dir = Dir(i * .785398f);
                    Line(c + dir * (.62f * unit), c + dir * (.98f * unit), bold * 2f);
                }
                break;
            case Shape.User:
                Ring(P(0,.39f), .45f * unit, 0);
                Ring(P(0,-.79f), .73f * unit, 0, 0, Mathf.PI);
                break;
            case Shape.Leave:
                Ring(c,.86f * unit,.65f * unit,2.09f,5.24f);
                Line(P(0,.06f),P(0,1),bold * 1.37f);
                break;
            case Shape.Close:
                Line(P(-.68f,-.68f),P(.68f,.68f),bold * 1.3f);
                Line(P(-.68f,.68f),P(.68f,-.68f),bold * 1.3f);
                break;
            case Shape.Pause:
                for(int i = -1; i <= 1; i += 2)
                    Line(P(i*.4f,.74f),P(i*.4f,-.74f),bold * 2.8f);
                break;
            case Shape.Play:
                Triangle(P(-.55f,.85f),P(.88f,0),P(-.55f,-.85f));
                break;
            case Shape.Coin:
                Ring(c,.96f*unit,.76f*unit);
                Quad(P(-.42f,0),P(0,.57f),P(.42f,0),P(0,-.57f));
                break;
            case Shape.Shield:
                Vector2[] path = { P(0, .89f), P(.76f, .57f), P(.63f, -.36f), P(0, -.90f), P(-.63f,-.36f), P(-.76f,.57f) };
                for (int i = 0; i < path.Length; ++i)
                    Line(path[i], path[(i+1)%path.Length], bold);
                Quad(P(-.28f,.05f),P(0,.50f),P(.28f,.05f),P(0,-.46f));
                break;
            case Shape.Twin:
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector2 o = new Vector2(i*.47f,i*.16f)*unit;
                    Quad(o+P(-.43f,0),o+P(0,.73f),o+P(.43f,0),o+P(0,-.73f));
                }
                break;
            case Shape.Crown:
                Quad(P(-1,.56f),P(0,-.06f),P(1,.56f),P(0,-.62f));
                Quad(P(-.80f,-.36f),P(0,.91f),P(.80f,-.36f),P(0,-.55f));
                Line(P(-.73f,-.71f),P(.73f,-.71f),bold);
                break;
            case Shape.Trail:
                Ring(c,unit,unit-stroke,1.5708f,Mathf.PI * 2 * Mathf.Clamp01(fill));
                break;
        }
    }

    private static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

    private void Rounded(float limit)
    {
        float r = radius < 0 ? limit : Mathf.Min(limit, radius);
        Vector2 size = rect.size * .5f;
        int count = r < 1 ? 1 : 12;
        Vector2 prev = Vector2.zero, inner = Vector2.zero;
        for(int i = 0; i <= 4 * (count + 1); i++)
        {
            int quadrant = i / (count + 1) % 4;
            Vector2 sign = new Vector2(quadrant == 0 || quadrant == 3 ? 1 : -1, quadrant < 2 ? 1 : -1);
            Vector2 dir = Dir((quadrant + i % (count + 1) / (float)count) * (Mathf.PI * .5f));
            Vector2 edge = rect.center + Vector2.Scale(size - Vector2.one*r,sign) + dir*r;
            Vector2 inset = edge - (r < stroke ? sign : dir) * stroke;
            if (i > 0)
            {
                if (shape == Shape.Panel) Triangle(rect.center,prev,edge);
                else Quad(prev,edge,inset,inner);
            }
            prev = edge;
            inner = inset;
        }
    }

    private void Line(Vector2 a, Vector2 b, float width)
    {
        var off = Vector2.Perpendicular(b-a).normalized * (.5f * width);
        Quad(a-off,a+off,b+off,b-off);
    }

    private void Ring(Vector2 center, float outer, float inner, float start=0, float arc=6.2831853f)
    {
        var last = Dir(start);
        const int count = 48;
        for(int i=1; i<=count; ++i)
        {
            var d = Dir(start + arc * i / count);
            if (inner <= 0) Triangle(center, center + last*outer,center + d*outer);
            else Quad(center + last*outer, center + d*outer, center + d*inner, center + last*inner);
            last = d;
        }
    }

    private void Triangle(Vector2 a, Vector2 b, Vector2 c)
    {
        int j = mesh.currentVertCount;
        mesh.AddVert(a,color,Vector2.zero);
        mesh.AddVert(b,color,Vector2.zero);
        mesh.AddVert(c,color,Vector2.zero);
        mesh.AddTriangle(j,j+1,j+2);
    }

    private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        int j = mesh.currentVertCount;
        Triangle(a,b,c);
        mesh.AddVert(d,color,Vector2.zero);
        mesh.AddTriangle(j,j+2,j+3);
    }
}
