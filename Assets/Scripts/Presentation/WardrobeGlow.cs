using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 展示动作里的掌心星和脚下风痕。只在主页实例化，共用四边形与两种材质，
/// 输入点在骨骼坐标上，拖动或切换视距时跟随人物同步转动。
/// </summary>
public sealed class WardrobeGlow
{
    private static readonly int Strength = Shader.PropertyToID("_Strength");
    private static readonly int Pattern = Shader.PropertyToID("_Pattern");
    private static readonly int Pulse = Shader.PropertyToID("_Pulse");
    private static readonly int Tone = Shader.PropertyToID("_Tone");
    private static readonly int Spark = Shader.PropertyToID("_PalmLight");
    private static readonly int Hue = Shader.PropertyToID("_PalmColor");

    private static readonly int Heel = Shader.PropertyToID("_PalmHeel");
    private static readonly int Axis = Shader.PropertyToID("_PalmAxis");
    private static readonly int Across = Shader.PropertyToID("_PalmSpan");
    private Transform indexRoot, middleRoot, littleRoot;

    private readonly MaterialPropertyBlock style = new MaterialPropertyBlock();
    private readonly MeshRenderer shadow, left, right, aura, jewel;
    private readonly Mesh crystal;
    private Transform hand, leftFoot, leftToe, rightFoot, rightToe;
    private SkinnedMeshRenderer body;
    private bool gold;
    private Color tone;

    public WardrobeGlow(LakesideStage stage)
    {
        var quad = stage.sunlight.GetComponent<MeshFilter>().sharedMesh;
        var root = new GameObject("流风星迹").transform;
        root.SetParent(stage.transform,false);
        shadow = Part(root,"草间风纹",quad,stage.footing);
        left = Part(root,"左足影",quad,stage.footing);
        right = Part(root,"右足影",quad,stage.footing);
        aura = Part(root,"掌心风弧",quad,stage.wisp);
        crystal = Crystal();
        jewel = Part(root,"星核",crystal,stage.wisp);
        jewel.sortingOrder=1;
    }

    public void Release() => Object.Destroy(crystal);

    private static MeshRenderer Part(Transform root,string name,Mesh mesh,Material mat)
    {
        var target = new GameObject(name);
        target.transform.SetParent(root,false);
        target.AddComponent<MeshFilter>().sharedMesh = mesh;
        var item = target.AddComponent<MeshRenderer>();
        item.sharedMaterial = mat;
        item.enabled = false;
        item.lightProbeUsage = LightProbeUsage.Off;
        item.reflectionProbeUsage = ReflectionProbeUsage.Off;
        item.shadowCastingMode = ShadowCastingMode.Off;
        item.receiveShadows = false;
        item.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        return item;
    }

    private static Mesh Crystal()
    {
        // 两面各八个独立切面，中心有厚度。朝向转动时可以看到另一侧的浅金色棱面。
        var p = new Vector3[48];
        var tint = new Color32[48];
        var uv = new Vector2[48];
        var faces = new int[48];
        Vector3 Edge(int n)
        {
            float angle = n * Mathf.PI*.25f;
            float reach = (n&1)==0 ? 1 : .315f;
            return new Vector3(.79f*reach*Mathf.Sin(angle),1.14f*reach*Mathf.Cos(angle),0);
        }
        for(int j=0; j<16; ++j)
        {
            int k=j*3;
            p[k] = new Vector3(0,0,j<8 ? -.31f : .31f);
            p[k+1] = Edge(j<8 ? j : j+1);
            p[k+2] = Edge(j<8 ? j+1 : j);
            byte light = (byte)((j&1)==0 ? 38 : (j&2)==0 ? 147 : 251);
            tint[k]=new Color32(255,255,255,255);
            tint[k+1]=tint[k+2]=new Color32(light,light,light,255);
        }
        for(int j=0;j<p.Length;++j)
        {
            uv[j]=Vector2.left;
            faces[j]=j;
        }
        return new Mesh {name="风棱星",vertices=p,colors32=tint,uv=uv,triangles=faces};
    }

    public void Bind(TravelerModel traveler, int index)
    {
        var target = traveler.body;
        if (body == target) return;
        body = target;
        gold = index == 1;
        tone = gold ? new Color(1f,.66f,.079f) : new Color(.012f,.85f,.76f);
        var bones = body.bones;
        Transform Bone(string first,string second) => System.Array.Find(bones,b => b && b.name == (gold?second:first));
        hand = Bone("RightHand","Bip001 L Hand");
        if (gold)
        {
            indexRoot=Bone(null,"Bip001 L Finger1");
            middleRoot=Bone(null,"Bip001 L Finger2");
            littleRoot=Bone(null,"Bip001 L Finger4");
        }
        leftFoot = Bone("LeftFoot","Bip001 L Foot");
        leftToe = Bone("LeftToes","Bip001 L Toe0");
        rightFoot = Bone("RightFoot","Bip001 R Foot");
        rightToe = Bone("RightToes","Bip001 R Toe0");
    }

    public void Align(Camera lens,Transform pivot,float zoom,float turn,float sinceReveal)
    {
        if (!body) return;
        float far = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.59f,.97f,zoom));
        bool show = far>.001f && leftFoot && rightFoot && leftToe && rightToe;
        shadow.enabled = left.enabled = right.enabled = show;
        if (show)
        {
            Vector3 a = Vector3.Lerp(leftFoot.position,leftToe.position,.6f)-pivot.up*.045f;
            Vector3 b = Vector3.Lerp(rightFoot.position,rightToe.position,.6f)-pivot.up*.045f;
            // 沿地面放置三个独立阴影。透视镜头下靠前那只鞋的落点会低于另一只。
            var facing = pivot.rotation * Quaternion.Euler(90,0,0);
            Foot(shadow,(a+b)*.5f,facing,new Vector3(1.23f,1.21f,1),.55f*far,far);
            Foot(left,a,facing,new Vector3(.272f,.40f,1),.72f*far,0);
            Foot(right,b,facing,new Vector3(.272f,.40f,1),.72f*far,0);
        }

        float t = Time.unscaledTime;
        float amount = Mathf.SmoothStep(0,1,sinceReveal/.46f) *
                       (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(13,57,turn))) * (1-.82f*far);
        aura.enabled = jewel.enabled = hand && amount>.002f;
        Vector3 position = Vector3.zero;
        if (aura.enabled)
        {
            // 由手腕校准位置，纵向留出五指的活动范围。微小的上下漂移与手臂蓄力错开。
            var plane = lens.transform;
            float size = gold ? .22f : .154f;
            // 邀请动作的手掌朝前、指尖向下，星核随掌面向前飘，离开袖口并给屈指留出空间。
            var anchor = gold && middleRoot ? Vector3.Lerp(hand.position,middleRoot.position,.52f) : hand.position;
            var delta = gold ? new Vector3(-.013f,.019f,-.076f) : new Vector3(.025f,.116f,-.087f);
            position = anchor+plane.TransformDirection(delta+Vector3.up*(.007f*Mathf.Sin(t*2.07f)));
            aura.transform.SetPositionAndRotation(position,plane.rotation);
            aura.transform.localScale = Vector3.one * (size*(.88f+.12f*amount));
            jewel.transform.SetPositionAndRotation(position-plane.forward*.001f,plane.rotation*
                Quaternion.Euler(11*Mathf.Sin(t),26*Mathf.Sin(t*1.7f),12*Mathf.Sin(t*.95f)));
            jewel.transform.localScale = Vector3.one*(size*.103f*(.86f+.10f*Mathf.Sin(t*3.25f)));
            style.Clear();
            style.SetColor(Tone,tone);
            style.SetFloat(Pulse,amount);
            aura.SetPropertyBlock(style);
            jewel.SetPropertyBlock(style);
        }
        style.Clear();
        style.SetVector(Spark,new Vector4(position.x,position.y,position.z,hand ? amount : 0));
        style.SetColor(Hue,tone);
        // 复地重天掌心正对镜头。以腕骨与指根建立掌面局部坐标，转动时掌缘暖色跟着手走。
        if (gold && hand && indexRoot && middleRoot && littleRoot)
        {
            var axis=middleRoot.position-hand.position;
            var span=indexRoot.position-littleRoot.position;
            span=Vector3.ProjectOnPlane(span,axis.normalized);
            var wrist=hand.position;
            style.SetVector(Heel,new Vector4(wrist.x,wrist.y,wrist.z,amount));
            style.SetVector(Axis,axis/Mathf.Max(axis.sqrMagnitude,.0001f));
            style.SetVector(Across,span/Mathf.Max(span.sqrMagnitude,.0001f));
        }
        body.SetPropertyBlock(style);
    }

    private void Foot(Renderer shape,Vector3 center,Quaternion rotation,Vector3 size,float alpha,float ring)
    {
        shape.transform.SetPositionAndRotation(center,rotation);
        shape.transform.localScale = size;
        style.Clear();
        style.SetFloat(Strength,alpha);
        style.SetFloat(Pattern,ring);
        shape.SetPropertyBlock(style);
    }
}
