using UnityEngine;
using UnityEngine.UI;

/// <summary>图册使用同一张透明大图绘制商店徽章、沿途路标和委托印章。单图留白供三线性过滤。</summary>
public static class FestivalIcons
{
    private static readonly Sprite[] cache = new Sprite[(int)FestivalArt.Laureate+1];
    private static Texture2D atlas;
    public static Texture2D Texture => atlas ? atlas : atlas = Resources.Load<Texture2D>("Festival");

    public static Rect UV(FestivalArt symbol)
    {
        int k = (int)symbol;
        const float cell = 100f/512, margin = 6f/512;
        return new Rect(margin+(k%5)*cell, 1-margin-(k/5+1)*cell, cell,cell);
    }

    public static Sprite Get(FestivalArt symbol)
    {
        int k = (int)symbol;
        if (cache[k]) return cache[k];
        var source = Texture;
        var uv = UV(symbol);
        // 用相对坐标适应不同画质下的纹理分辨率。
        Rect pixels = new Rect(uv.position*source.width, uv.size*source.width);
        var sprite = Sprite.Create(source,pixels,new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect);
        sprite.name = symbol.ToString();
        cache[k] = sprite;
        return sprite;
    }

    public static Image Draw(Transform parent,FestivalArt symbol,float x,float y,float size)
    {
        var image = WindUI.Box(parent,symbol.ToString(),x,y,size,size).gameObject.AddComponent<Image>();
        image.sprite = Get(symbol);
        image.raycastTarget = false;
        return image;
    }
}
