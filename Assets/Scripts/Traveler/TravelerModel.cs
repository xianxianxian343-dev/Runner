using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>同一组动作名称分别绑定到两副不同的 Generic 骨架。枚举次序也是预制体的剪辑顺序。</summary>
public enum TravelerMotion { Idle, Run, Left, Right, Jump, Dive, Roll, Land, Stumble, Glide, Showcase }

[DisallowMultipleComponent, RequireComponent(typeof(Animator))]
public sealed class TravelerModel : MonoBehaviour
{
    [Header("荧 · 外观与动画")]
    public string displayName;
    public SkinnedMeshRenderer body;
    public AnimationClip[] clips;

    // 动画只负责骨骼。以物理状态的实际进度采样，连续换道/落地不会积压 Trigger。
    private PlayableGraph graph;
    private AnimationMixerPlayable mixer;
    private AnimationClipPlayable[] playables;
    private int smile, blink, blinkLeft, blinkRight;
    private int current = -1;
    private float blend;
    private float[] previousWeights;

    public float Phase { get; private set; }
    public TravelerMotion Motion => (TravelerMotion)current;

    public static bool Loops(TravelerMotion motion) =>
        motion == TravelerMotion.Run || motion == TravelerMotion.Idle ||
        motion == TravelerMotion.Glide || motion == TravelerMotion.Showcase;

    private void Initialize()
    {
        var animator = GetComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        graph = PlayableGraph.Create(gameObject.name);
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        mixer = AnimationMixerPlayable.Create(graph, clips.Length);
        previousWeights = new float[clips.Length];
        playables = new AnimationClipPlayable[clips.Length];
        for (int i = 0; i < clips.Length; i++)
        {
            var playable = AnimationClipPlayable.Create(graph, clips[i]);
            playable.SetApplyFootIK(false);
            playable.SetSpeed(0);
            graph.Connect(playable, 0, mixer, i);
            playables[i] = playable;
        }
        AnimationPlayableOutput.Create(graph, "荧", animator).SetSourcePlayable(mixer);
        graph.Play();
        current = -1;
        var mesh = body.sharedMesh;
        smile = mesh.GetBlendShapeIndex("Smile");
        blink = mesh.GetBlendShapeIndex("Blink");
        blinkLeft = mesh.GetBlendShapeIndex("BlinkL");
        blinkRight = mesh.GetBlendShapeIndex("BlinkR");
    }

    /// <param name="phase">动作的归一化进度。持续动作自动循环，单次动作停在末帧。</param>
    public void Sample(TravelerMotion motion, float phase, float deltaTime, float transition = .075f)
    {
        if (!graph.IsValid()) Initialize();
        int next = (int)motion;
        if (current != next)
        {
            // 从当前混合姿势继续过渡，支持在一次淡入结束前打断。
            for (int i = 0; i < clips.Length; ++i)
                previousWeights[i] = mixer.GetInputWeight(i);
            blend = current < 0 ? 1f : 0f;
            current = next;
        }
        if (Loops(motion))
            phase = Mathf.Repeat(phase, 1f);
        Phase = Mathf.Clamp01(phase);
        playables[current].SetTime(Phase * clips[current].length);
        blend = transition <= 0 ? 1 : Mathf.Min(1, blend + deltaTime / transition);
        float weight = Mathf.SmoothStep(0, 1, blend);
        for (int i = 0; i < clips.Length; ++i)
            mixer.SetInputWeight(i, Mathf.Lerp(previousWeights[i], i == current ? 1 : 0, weight));
        graph.Evaluate(0);

        // 两个模型一个为整体眨眼，一个为左右眼独立通道。
        float close = motion == TravelerMotion.Idle
            ? Mathf.SmoothStep(1, 0, Mathf.Abs(phase - .74f) / .034f) * 98f : 0;
        bool posing = motion == TravelerMotion.Showcase;
        if (posing)
        {
            // 两次眨眼间隔错开。眼睑和笑意在不同时刻改变，避免始终保持同一个表情。
            close = 99 * Mathf.Max(Mathf.SmoothStep(1, 0, Mathf.Abs(phase-.32f)/.015f),
                                  Mathf.SmoothStep(1, 0, Mathf.Abs(phase-.79f)/.019f));
        }
        SetFace(blink, close);
        SetFace(blinkLeft, close);
        SetFace(blinkRight, close);
        float expression = blink < 0 ? 62 : 43;
        SetFace(smile, posing ? expression + 11*Mathf.Cos(phase*Mathf.PI*2 - .9f) :
                motion == TravelerMotion.Idle ? 34 : 0);
    }

    private void SetFace(int index, float weight)
    {
        if (index >= 0) body.SetBlendShapeWeight(index, weight);
    }

    private void OnDisable()
    {
        if (graph.IsValid()) graph.Destroy();
    }
}
