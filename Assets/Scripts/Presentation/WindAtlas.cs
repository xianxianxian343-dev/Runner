// 此文件由 Tools/Interface/windprint.cjs 生成，图案与九宫边界请在原稿中修改。
using UnityEngine;
using UnityEngine.UI;

public enum WindPrint
{
    Wordmark,
    Crest,
    City,
    Depart,
    Action,
    Confirm,
    Paper,
    Insert,
    Key,
    InsetField,
    Ribbon,
    Silk,
    RibbonGlow,
    Shade,
    Stream,
    Floret,
    Jewel,
    Halo,
    Sunbeam,
    Fleur,
    Rule,
    Fold,
    Chart,
    Back,
    Close,
    Pause,
    Gear,
    Guide,
    Profile,
    Quit,
    Mouse,
    Wheel,
    Crown,
    Compass,
    Player,
    Music,
    Lock,
    Shield,
    Twins,
    Feather,
    Glide,
    Coin,
    Gem
}

public static class WindAtlas
{
    private readonly struct Sheet
    {
        public readonly Rect uv;
        public readonly Vector4 border;
        public Sheet(int x,int y,int w,int h,int l=0,int b=0,int r=0,int t=0)
        {
            // SVG 从左上角计数，Unity 从左下角计数。
            uv = new Rect(x*2,(1024-y-h)*2,w*2,h*2);
            border = new Vector4(l,b,r,t)*2;
        }
    }

    private static readonly Sheet[] Data =
    {
        new Sheet(4,4,674,190), // Wordmark
        new Sheet(232,400,208,100), // Crest
        new Sheet(4,676,336,34), // City
        new Sheet(232,202,350,104,122,0,122,0), // Depart
        new Sheet(448,492,240,80,47,0,47,0), // Action
        new Sheet(696,492,240,80,47,0,47,0), // Confirm
        new Sheet(4,202,220,220,87,87,87,87), // Paper
        new Sheet(648,316,168,168,70,70,70,70), // Insert
        new Sheet(460,862,58,52,13,13,13,13), // Key
        new Sheet(4,430,112,68,16,16,16,16), // InsetField
        new Sheet(272,508,86,148), // Ribbon
        new Sheet(232,314,408,78,80,0,80,0), // Silk
        new Sheet(4,600,260,68,50,0,50,0), // RibbonGlow
        new Sheet(448,400,160,72,54,0,54,0), // Shade
        new Sheet(4,508,228,84,28,0,116,0), // Stream
        new Sheet(4,860,94,94), // Floret
        new Sheet(4,756,96,96), // Jewel
        new Sheet(824,316,148,148), // Halo
        new Sheet(590,202,84,84), // Sunbeam
        new Sheet(998,4,20,26), // Fleur
        new Sheet(4,718,312,30), // Rule
        new Sheet(4,962,160,30), // Fold
        new Sheet(686,4,304,304), // Chart
        new Sheet(124,430,64,64), // Back
        new Sheet(366,508,64,64), // Close
        new Sheet(944,472,64,64), // Pause
        new Sheet(944,544,64,64), // Gear
        new Sheet(106,860,64,64), // Guide
        new Sheet(172,932,64,64), // Profile
        new Sheet(108,756,64,64), // Quit
        new Sheet(178,828,64,64), // Mouse
        new Sheet(180,756,64,64), // Wheel
        new Sheet(244,900,64,64), // Crown
        new Sheet(250,828,64,64), // Compass
        new Sheet(252,756,64,64), // Player
        new Sheet(316,900,64,64), // Music
        new Sheet(322,828,64,64), // Lock
        new Sheet(324,718,64,64), // Shield
        new Sheet(366,616,64,64), // Twins
        new Sheet(388,900,64,64), // Feather
        new Sheet(394,790,64,64), // Glide
        new Sheet(396,688,64,64), // Coin
        new Sheet(438,616,64,64), // Gem
    };
    private static readonly Sprite[] Frames = new Sprite[Data.Length];
    private static Texture2D texture;

    // 仅为当前页面使用的图形建立精灵，主页、指南和跑酷共用同一张纹理。
    public static void Apply(Image image, WindPrint id)
    {
        int i=(int)id;
        Sheet frame=Data[i];
        if (!Frames[i])
        {
            if (!texture) texture=Resources.Load<Texture2D>("WindFolios");
            Frames[i]=Sprite.Create(texture,frame.uv,Vector2.one*.5f,100,0,SpriteMeshType.FullRect,frame.border,false);
            Frames[i].name=id.ToString();
        }
        image.sprite=Frames[i];
        image.type=frame.border==Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
        image.pixelsPerUnitMultiplier=2;
    }
}
