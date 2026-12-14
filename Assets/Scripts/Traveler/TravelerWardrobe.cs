using System;
using UnityEngine;

/// <summary>预览与跑道共用衣装选择。同一套衣装最多生成一次，切换只替换可见的子节点。</summary>
[DisallowMultipleComponent]
public sealed class TravelerWardrobe : MonoBehaviour
{
    public const string Preference = "Traveler.Outfit.v1";
    [Tooltip("第一个预制体与场景里默认的荧对应")]
    public TravelerModel[] outfits;

    public TravelerModel Current { get; private set; }
    public int Index { get; private set; }
    public event Action Changed;

    private TravelerModel[] instances;
    private PlayerControlScript runner;

    private void Awake()
    {
        runner = GetComponent<PlayerControlScript>();
        instances = new TravelerModel[outfits.Length];
        if (runner) instances[0] = runner.traveler;
        int saved = PlayerPrefs.GetInt(Preference, 0);
        Equip(saved >= 0 && saved < outfits.Length ? saved : 0);
    }

    public void Cycle(int direction)
    {
        Equip((Index + direction % outfits.Length + outfits.Length) % outfits.Length);
        PlayerPrefs.SetInt(Preference, Index);
        PlayerPrefs.Save();
    }

    private void Equip(int index)
    {
        if (!instances[index]) instances[index] = Instantiate(outfits[index], transform, false);
        var next = instances[index];
        // 只在两副骨架间传递动作和相位。髋骨高度、骨名和绑定位姿由各自的动画决定。
        if (Current && Current != next)
        {
            next.transform.localRotation = Current.transform.localRotation;
            next.gameObject.SetActive(true);
            next.Sample(Current.Motion, Current.Phase, 0, 0);
        }
        else if (!Current) next.Sample(runner ? TravelerMotion.Run : TravelerMotion.Idle, 0, 0);
        for (int i = 0; i < instances.Length; ++i)
            if (instances[i]) instances[i].gameObject.SetActive(i == index);
        Current = next;
        Index = index;
        if (runner) runner.traveler = Current;
        Changed?.Invoke();
    }

    private void Update()
    {
        if (runner && GameManager.Instance && !GameManager.Instance.isGameOver &&
            Input.GetKeyDown(KeyCode.Tab)) Cycle(1);
    }
}
