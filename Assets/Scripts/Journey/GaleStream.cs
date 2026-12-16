using UnityEngine;
using UnityEngine.Rendering;

/// <summary>逆风时两侧翘起的风带和飘散高光，共用一张可写网格。顶点留在角色两侧，避开前方路面。</summary>
public sealed class GaleStream
{
    private const int Lines=12, Steps=18, Count=2*Lines*(Steps+1);
    private readonly Vector3[] vertices=new Vector3[Count];
    private readonly Color32[] colors=new Color32[Count];
    private readonly Mesh mesh;
    private readonly MeshRenderer ribbon;
    private float t;

    public GaleStream(Transform actor)
    {
        var node=new GameObject("破风 · 风弦",typeof(MeshFilter),typeof(MeshRenderer));
        node.transform.SetParent(actor,false);
        mesh=new Mesh {name="冲刺风带"};
        mesh.MarkDynamic();
        var uv=new Vector2[Count];
        var faces=new int[Steps*6*Lines];
        int a=0;
        for (int r=0;r<Lines;r++)
        for (int i=0;i<=Steps;i++)
        {
            int j=2*(r*(Steps+1)+i);
            uv[j]=new Vector2(i/(float)Steps,0);
            uv[j+1]=new Vector2(i/(float)Steps,1);
            if (i==Steps) continue;
            faces[a++]=j;
            faces[a++]=j+1;
            faces[a++]=j+2;
            faces[a++]=j+2;
            faces[a++]=j+1;
            faces[a++]=j+3;
        }
        mesh.vertices=vertices;
        mesh.uv=uv;
        mesh.triangles=faces;
        mesh.bounds=new Bounds(new Vector3(0,1,-1),new Vector3(6,5,9));
        node.GetComponent<MeshFilter>().sharedMesh=mesh;
        ribbon=node.GetComponent<MeshRenderer>();
        ribbon.sharedMaterial=Resources.Load<Material>("GaleSilk");
        ribbon.shadowCastingMode=ShadowCastingMode.Off;
        ribbon.receiveShadows=false;
        ribbon.enabled=false;
    }

    public void Tick(float fade,float dt)
    {
        if (ribbon.enabled!=(fade>0)) ribbon.enabled=fade>0;
        if (!ribbon.enabled || dt<=0) return;
        t+=dt;
        for (int k=0;k<Lines;k++)
        {
            int side=(k&1)==0 ? 1 : -1;
            int line=k/2;
            bool strong=line<2;
            float phase=line*2.1f+side*.47f;
            float start=strong ? .83f : 2.18f-5.5f*Mathf.Repeat(t*1.78f+phase,1);
            float ribbonWidth=strong ? .048f : .013f;
            Color color=(line%3)==1 ? new Color(1,.82f,.26f) : new Color(.035f,1,.74f);
            for (int i=0;i<=Steps;i++)
            {
                float f=i/(float)Steps;
                float s=Mathf.Sin((float)Mathf.PI*f);
                float wave=phase+t*5+4*f;
                float x=(.42f+f*.65f+.085f*Mathf.Sin(wave)+line*.14f)*side;
                float y=.19f+.22f*line+.31f*f+.14f*Mathf.Sin(wave+1.25f);
                int v=2*(k*(Steps+1)+i);
                var offset=new Vector3(ribbonWidth*.47f*side,ribbonWidth,0)*s;
                var point=new Vector3(x,y,start-f*(strong?3.94f:1.31f));
                vertices[v]=point-offset;
                vertices[v+1]=point+offset;
                color.a=fade*s*(strong?.95f:.78f);
                colors[v]=colors[v+1]=color;
            }
        }
        mesh.vertices=vertices;
        mesh.colors32=colors;
    }

    public void Release()=>Object.Destroy(mesh);
}
