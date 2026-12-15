using System;
using UnityEngine;

/// <summary>仅主页可以选衣装。载入跑道时从存档读取一次，包括暂停与结算在内的整局都使用同一角色。</summary>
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

    public bool Locked { get; private set; }

    // 出发按钮响应时即锁定，避免异步载入期间的第二次点击改写选择。
    public void LockSelection() => Locked = true;

    private void Awake()
    {
        runner = GetComponent<PlayerControlScript>();
        instances = new TravelerModel[outfits.Length];
        if (runner)
        {
            instances[0] = runner.traveler;
            LockSelection();
        }
        int saved = PlayerPrefs.GetInt(Preference, 0);
        Equip(saved >= 0 && saved < outfits.Length ? saved : 0);
    }

    public void Cycle(int direction)
    {
        if (Locked) return;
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
}
