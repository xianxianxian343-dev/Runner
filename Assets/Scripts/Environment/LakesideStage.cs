using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 风车城的观景台。镜头俯仰很小，靠贴近镜头的枝叶和城墙之间的视差表现空间。
/// 相机和角色共用一个透视画面，不占用额外的全屏渲染目标。
/// </summary>
public sealed class LakesideStage : MonoBehaviour
{
    [Serializable]
    public struct MovingPiece
    {
        public Transform node;
        public Transform reflection;
        public Vector3 origin;
        public Quaternion orientation;
        public Vector3 axis;
        public float speed;

        public void Spin(float angle)
        {
            // 使用导出时的参考姿态，避免长时间在上一帧的旋转上累积误差。
            var facing = Quaternion.AngleAxis(angle,axis) * orientation;
            node.localRotation = facing;
            if (reflection) reflection.localRotation = facing;
        }
    }

    public Material atmosphere;
    public Material lake;
    public MeshRenderer sunlight;
    public Material footing;
    public Material wisp;
    public WardrobeGlow Glow { get; private set; }

    private readonly Dictionary<Material,Material> portraits = new Dictionary<Material,Material>();
    private readonly HashSet<SkinnedMeshRenderer> prepared = new HashSet<SkinnedMeshRenderer>();
    public MovingPiece[] rotors;
    public MovingPiece[] swallows;
    public MovingPiece[] clouds;
    public MovingPiece[] boats;

    private float elapsed;
    private float turn;
    private float drift;

    public void Prepare(Camera camera)
    {
        camera.nearClipPlane = .045f;
        camera.farClipPlane = 660;
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.GetUniversalAdditionalCameraData().requiresColorTexture = true;
        RenderSettings.skybox = atmosphere;
        RenderSettings.fog = false;
        Pan(camera,0);
    }

    public void Focus(TravelerModel traveler,int outfit)
    {
        Glow ??= new WardrobeGlow(this);
        Glow.Bind(traveler,outfit);
        drift = outfit == 0 ? -.26f : .23f;
        sunlight.enabled = true;
        var model = traveler.body;
        if (!prepared.Add(model)) return;
        // 只有衣装展示页将角色排在水面之后绘制，避免水波采到近景的指尖或披风颜色。
        // 保持原本的深度写入、着色与描边，不改预制体和局内共用材质。
        var surfaces = model.sharedMaterials;
        for (int i=0; i<surfaces.Length; ++i)
        {
            var paint = surfaces[i];
            if (!portraits.TryGetValue(paint,out var ink))
            {
                ink = new Material(paint) { renderQueue=2930 };
                portraits.Add(paint,ink);
            }
            surfaces[i] = ink;
        }
        model.sharedMaterials = surfaces;
    }

    private void OnDestroy()
    {
        Glow?.Release();
        foreach (var surface in portraits.Values) Destroy(surface);
    }

    public void Pan(Camera camera, float dt)
    {
        elapsed += dt;
        float t = elapsed;
        turn = Mathf.Lerp(turn,drift,1-Mathf.Exp(-2.8f*dt));
        // 宽屏或窄屏只改观景方向，保留建筑的原始尺寸。
        float aspect = Mathf.Clamp(camera.aspect,1.20f,2.50f);
        float yaw = Mathf.Rad2Deg*(Mathf.Atan(.252f*aspect)-Mathf.Atan(.252f*16f/9f));
        yaw -= 2.95f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.27f,1.78f,aspect)));
        Vector3 eye = new Vector3(.24f*Mathf.Sin(t*.36f)+turn,12.2f+.051f*Mathf.Sin(t*.72f),
                                  .17f*Mathf.Sin(t*.39f)+.4f*Mathf.Exp(-1.8f*t));
        camera.transform.SetPositionAndRotation(eye,
            Quaternion.Euler(.10f*Mathf.Sin(t*.37f),yaw - 1.42f - .35f*eye.x,0));
        foreach (var rotor in rotors) rotor.Spin(t*rotor.speed);
        for (int i=0; i<boats.Length; ++i)
        {
            var boat = boats[i];
            float a = t*boat.speed+i*2.7f;
            // 原点在水线。倒影的父节点已反转 Y，只需共享同一段波浪位移。
            var wave = new Vector3(.73f*Mathf.Sin(a*.21f),.086f*Mathf.Sin(a),.22f*Mathf.Cos(.41f*a));
            boat.node.localPosition = boat.reflection.localPosition = boat.origin + wave;
            boat.Spin(3.72f*Mathf.Sin(a+.81f));
        }
        for (int i=0; i<clouds.Length; ++i)
        {
            var item = clouds[i];
            item.node.localPosition = item.origin + new Vector3(
                -15*Mathf.Sin(t*item.speed),.91f*Mathf.Sin(t*.17f+.25f*i),0);
        }
        for (int i=0; i<swallows.Length; ++i)
        {
            var bird = swallows[i];
            // 只在视锥外回绕，鸟群前后错开，转弯时身体随高度轻轻倾斜。
            float a = t*.74f+i*.7f;
            float x = Mathf.Repeat(bird.origin.x + 33 - t*bird.speed,110)-33;
            bird.node.localPosition = new Vector3(x,bird.origin.y+1.13f*Mathf.Sin(a),bird.origin.z-2.7f*Mathf.Sin(a*.58f));
            bird.Spin(-14*Mathf.Cos(a));
        }
    }
}
