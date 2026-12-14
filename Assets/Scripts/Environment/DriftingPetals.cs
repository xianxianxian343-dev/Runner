using UnityEngine;
using UnityEngine.Rendering;

/// <summary>花瓣只创建一张静态网格。细小旋转、风向和与镜头的相对位移在顶点着色器中完成。</summary>
[RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
public sealed class DriftingPetals : MonoBehaviour
{
    [Range(0,300)] public int count = 106;
    private Mesh petals;

    private void Awake()
    {
        var random = new System.Random(617);
        float Unit() => (float)random.NextDouble();
        var points = new Vector3[count*4];
        var uv = new Vector2[count*4];
        var ids = new int[count*6];
        var colors = new Color[count*4];
        for(int i=0; i<count; ++i)
        {
            int first = i*4, offset = i*6;
            var seed = new Vector3(Unit(),Unit(),Unit());
            var style = new Color(Unit(),Unit(),Unit(),Unit());
            for (int k=0; k<4; ++k)
            {
                points[first+k] = seed;
                colors[first+k] = style;
                uv[first+k] = new Vector2(k==1 || k==2 ? 1 : -1,k>=2 ? 1 : -1);
            }
            ids[offset] = ids[offset+3] = first;
            ids[offset+1] = first+1;
            ids[offset+2] = ids[offset+4] = first+2;
            ids[offset+5] = first+3;
        }
        petals = new Mesh { name = "City breeze", vertices=points, triangles=ids, uv=uv, colors=colors };
        petals.bounds = new Bounds(Vector3.zero,Vector3.one*90);
        petals.UploadMeshData(true);
        GetComponent<MeshFilter>().sharedMesh = petals;
        var body = GetComponent<MeshRenderer>();
        body.shadowCastingMode = ShadowCastingMode.Off;
        body.receiveShadows = false;
    }

    private void OnDestroy()
    {
        if (petals) Destroy(petals);
    }
}
