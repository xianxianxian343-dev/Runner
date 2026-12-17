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
    private RawImage card;
    private WindLeaf page;
    private Renderer[] parts;

    public void Dress(TravelerModel outfit)
    {
        if (!lens) BuildCamera();
        if (source == outfit)
        {
            // 再次暂停沿用动画图和骨骼，只恢复肖像摄影棚的输出。
            Show(true);
            return;
        }
        source = outfit;
        if (actor)
        {
            actor.gameObject.SetActive(false);
            Destroy(actor.gameObject);
        }
        actor = Instantiate(outfit,lens.transform,false);
        actor.transform.localPosition = new Vector3(.029f,-1.214f,3.4f);
        actor.transform.localRotation = Quaternion.Euler(0,159,0);
        parts = actor.GetComponentsInChildren<Renderer>(true);
        foreach (var renderer in parts)
        {
            renderer.gameObject.layer = PortraitLayer;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        actor.Sample(TravelerMotion.Idle,0,0,0);
        Show(true);
    }

    private void BuildCamera()
    {
        // 远离主镜头的跑道，不改变场景相机、灯光、图层和角色碰撞。
        lens = new GameObject("Portrait Camera",typeof(Camera)).GetComponent<Camera>();
        lens.transform.position = new Vector3(-1000,0,0);
        lens.clearFlags = CameraClearFlags.SolidColor;
        lens.backgroundColor = Color.clear;
        lens.orthographic = true;
        // 在相框内多拍摄两侧的飘带区域，同时保持人物在名牌上方的原有高度。
        lens.orthographicSize = .563f;
        lens.cullingMask = 1 << PortraitLayer;
        lens.nearClipPlane = .2f;
        lens.farClipPlane = 6;
        lens.allowHDR = false;
        lens.depth = -10;
        card = GetComponent<RawImage>();
        page = GetComponentInParent<WindLeaf>();
    }

    private void FitTarget()
    {
        // 肖像框为 3:4。留 1/8 超采样给头发的细线，避免按整屏高度分配彩色与深度缓冲。
        float pixels = card.rectTransform.rect.height * card.canvas.scaleFactor * (page ? page.PageScale : 1);
        int h = Mathf.Clamp(Mathf.CeilToInt(pixels*1.125f/8)*8,384,1440);
        if (image && image.height == h && image.IsCreated()) return;
        if (!image)
        {
            image = new RenderTexture(3*h/4,h,24,RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4, name = "Traveler Portrait"
            };
        }
        else if (image.height != h)
        {
            lens.targetTexture = null;
            image.Release();
            image.width = 3*h/4;
            image.height = h;
        }
        image.Create();
        lens.targetTexture = image;
        card.texture = image;
    }

    private void Show(bool visible)
    {
        // 隐藏后不采样动画、不绘制模型，也不把离屏贴图占用的显存带回跑道。
        if (visible) FitTarget();
        lens.enabled = visible;
        if (parts != null)
            foreach (var r in parts)
                if (r) r.forceRenderingOff = !visible;
        if (visible) return;
        lens.targetTexture = null;
        if (card) card.texture = null;
        if (image && image.IsCreated()) image.Release();
    }

    private void LateUpdate()
    {
        if (!actor || !lens || !lens.enabled) return;
        FitTarget();
        actor.Sample(TravelerMotion.Idle,Time.unscaledTime / 3.2f,Time.unscaledDeltaTime);
    }

    private void OnDisable()
    {
        if (lens) Show(false);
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
            if (image.IsCreated()) image.Release();
            Destroy(image);
        }
    }
}
