using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>暂停和结算共用的小型肖像摄影棚。仅面板开启时有额外的渲染开销。</summary>
public sealed class WindPortrait : MonoBehaviour
{
    // 仅肖像副本使用这一层，UI 相机不会采入赛道上随主镜头移动的粒子。
    private const int PortraitLayer = 30;
    private Camera lens;
    private RenderTexture image;
    private TravelerModel actor;
    private TravelerModel source;

    public void Dress(TravelerModel outfit)
    {
        if (!lens) BuildCamera();
        if (source == outfit) return;
        source = outfit;
        if (actor)
        {
            actor.gameObject.SetActive(false);
            Destroy(actor.gameObject);
        }
        actor = Instantiate(outfit,lens.transform,false);
        actor.transform.localPosition = new Vector3(.019f,-1.186f,3.4f);
        actor.transform.localRotation = Quaternion.Euler(0,159,0);
        foreach (var renderer in actor.GetComponentsInChildren<Renderer>(true))
        {
            renderer.gameObject.layer = PortraitLayer;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        actor.Sample(TravelerMotion.Idle,0,0,0);
    }

    private void BuildCamera()
    {
        // 远离主镜头的跑道，不改变场景相机、灯光、图层和角色碰撞。
        lens = new GameObject("Portrait Camera",typeof(Camera)).GetComponent<Camera>();
        lens.transform.position = new Vector3(-1000,0,0);
        lens.clearFlags = CameraClearFlags.SolidColor;
        lens.backgroundColor = Color.clear;
        lens.orthographic = true;
        lens.orthographicSize = .535f;
        lens.cullingMask = 1 << PortraitLayer;
        lens.nearClipPlane = .2f;
        lens.farClipPlane = 6;
        lens.allowHDR = false;
        lens.depth = -10;
        int h = Mathf.Clamp(Screen.height, 768, 1440) & ~7;
        image = new RenderTexture(3*h/4,h,24,RenderTextureFormat.ARGB32)
        {
            antiAliasing = 4, name = "Traveler Portrait"
        };
        lens.targetTexture = image;
        GetComponent<RawImage>().texture = image;
    }

    private void OnEnable()
    {
        if (lens) lens.gameObject.SetActive(true);
    }

    private void LateUpdate()
    {
        if (actor) actor.Sample(TravelerMotion.Idle,Time.unscaledTime / 3.2f,Time.unscaledDeltaTime);
    }

    private void OnDisable()
    {
        if (lens) lens.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (lens)
        {
            lens.targetTexture = null;
            Destroy(lens.gameObject);
        }
        if (image)
        {
            image.Release();
            Destroy(image);
        }
    }
}

