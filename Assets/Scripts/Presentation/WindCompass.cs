using UnityEngine;

/// <summary>星图只在加载与暂停弹页显示期间缓慢转动，不依赖游戏时间。</summary>
public sealed class WindCompass : MonoBehaviour
{
    public float speed = 7.5f;

    private void LateUpdate()
    {
        transform.localRotation = Quaternion.Euler(0,0,Mathf.Repeat(Time.unscaledTime*speed,360));
    }
}

