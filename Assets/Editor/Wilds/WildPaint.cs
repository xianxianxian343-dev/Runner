using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using static Mondstadt.Wilds.Region;

namespace Mondstadt.Wilds
{
    /// <summary>
    /// 自绘植被图集。花、叶、羽芒由带方向的渐变笔触叠画，绿色叶片留给地形顶点色染色。
    /// 每格预留 3 像素空白；导入时保留透明覆盖率，远景的叶尖不会在 mip 切换时突然消失。
    /// </summary>
    internal sealed class WildPaint
    {
        const int Cell = 256, Size = Cell*4;
        readonly Color32[] pixels = new Color32[Size*Size];
        readonly System.Random random = new System.Random(831529);
        int tile;
        float R(float a,float b) => LerpUnclamped(a,b,(float)random.NextDouble());
        static Vector2 P(float x,float y) => new Vector2(x,y);
        static Vector2 N(float a) => new Vector2(Cos(a),Sin(a));

        // 一笔一片叶：形状、弯度和明暗分开控制。粗短的笔触也用于花瓣和萤火。
        void Dab(Vector2 a, Vector2 b, float width, int c, int tip, float bow = 0, bool vein = false, bool round = false)
        {
            Vector2 d = b-a;
            float len = d.magnitude;
            if (len < .01f) return;
            d /= len;
            Vector2 n = P(-d.y,d.x);
            float margin = width+Abs(bow)+1;
            int x0 = Max(3,FloorToInt(Min(a.x,b.x)-margin)), x1 = Min(Cell-4,CeilToInt(Max(a.x,b.x)+margin));
            int y0 = Max(3,FloorToInt(Min(a.y,b.y)-margin)), y1 = Min(Cell-4,CeilToInt(Max(a.y,b.y)+margin));
            int at = tile%4*Cell + tile/4*Cell*Size;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 delta = P(x+.5f,y+.5f)-a;
                    float t = Vector2.Dot(d,delta)/len;
                    if (t < 0 || t > 1) continue;
                    float fall = 4*t*(1-t);
                    float w = width*(round ? Sqrt(fall) : fall*(1.2f-.5f*t));
                    float side = Vector2.Dot(n,delta) - bow*fall;
                    if (Abs(side) > w) continue;
                    int rgb = Mix(c,tip,t);
                    if (vein) rgb = Shade(rgb,Abs(side)<.78f && t<.82f ? 1.22f : side<0 ? .86f : 1f);
                    pixels[at+y*Size+x] = new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                }
        }

        void Stem(Vector2 a,Vector2 b,float width,int c)
            => Dab(a,b,width,c,Shade(c,1.1f),0,false,true);

        void Circle(Vector2 center,float radius,int c)
            => Dab(center-Vector2.up*radius,center+Vector2.up*radius,radius,Shade(c,.86f),c,0,false,true);

        void Sprig(int count,float scale,bool round)
        {
            Vector2 root = P(128,8);
            for (int i = 0; i < count; i++)
            {
                float angle = R(0,Tau);
                Vector2 p = P(128,132)+N(angle)*Sqrt(R(0,1))*R(69,100);
                Vector2 dir = N(angle+R(-.8f,.8f));
                float length = R(21,47)*scale;
                Vector2 basePos = p-dir*length*.5f;
                float hue = R(.6f,.84f)+p.y*.00054f+i/(float)count*.10f;
                if (i < 14) Stem(root,basePos+dir*8,R(1,3),0x727778);
                Dab(basePos,basePos+dir*length,length*R(.20f,.34f),
                    Shade(0x99b6c0,hue),Shade(0xfffdda,hue),R(-5,5),true,round);
            }
        }

        const float Tau = 2*PI;

        void Drape(bool purple,bool willow,bool rose)
        {
            for (int i = 0; i < 11; i++)
            {
                float x = 18+i*22;
                float h = R(77,219);
                float curve = R(-19,19);
                Vector2 start = P(x,258);
                Dab(start,start+P(0,-h),2.1f,0x365644,0x94b957,curve);
                for (int j = 0; j < h/11; j++)
                {
                    float t = j*11/h;
                    float side = j%2 == 0 ? 1 : -1;
                    Vector2 p = start+P(curve*4*t*(1-t),-j*11);
                    bool petals = purple && i%3 != 1 && t>.32f;
                    float length = R(16,31)*(petals ? 1.1f-.53f*t : 1);
                    Vector2 d = N(-PI*.5f+side*(willow ? .3f : .73f))*length;
                    int c = petals ? Mix(0x795695,0xe1b7fb,t) : Mix(0x39694c,0x9edb65,t);
                    Dab(p,p+d,willow ? 3.5f : length*.28f,Shade(c,.8f),Shade(c,1.1f),side*2,!petals,petals);
                    if (rose && j%6==2) Blossom(p+d,R(7,15),0xf45348,5);
                }
            }
        }

        void Blossom(Vector2 p,float r,int hue,int n)
        {
            float phase = R(0,Tau);
            for (int i = 0; i < n; i++)
            {
                Vector2 d = N(phase+i*Tau/n)*r;
                d.y *= .82f;
                Dab(p-d*.14f,p+d,r*2.78f/n,Shade(hue,.75f),hue,r*.12f,false,true);
            }
            Circle(p,r*.27f,0xffbc39);
            Circle(p+P(-.11f,.08f)*r,r*.10f,0xfffd95);
        }

        void Field(int kind, int stems)
        {
            for (int i=0; i<stems; i++)
            {
                float x = R(24,232);
                float h = R(61,222)-Abs(x-128)*.41f;
                Vector2 p = P(x,1);
                Vector2 end = p+P(R(-38,38)+(x-128)*.18f,h);
                float curve = R(-9,9);
                if (kind == 0)
                {
                    float gain = R(.71f,1.04f);
                    var middle = Vector2.Lerp(p,end,.5f)+P(curve,0);
                    Dab(p-P(0,h*.42f),end,R(3,8),Shade(0x476e62,gain),Shade(0xfff9af,gain),curve);
                    Dab(middle,middle+P(R(-20,20),h*.28f),3,0xa2ba78,0xfff9c5);
                    continue;
                }
                int stem = kind==11 ? 0xc28f41 : 0x5a883b;
                Stem(p,end,kind==5 ? 2.8f : 2f,stem);
                if (kind == 5 || kind == 11)
                {
                    for (int j=1;j<=13;j++)
                    {
                        float f=j/14f;
                        Vector2 a = Vector2.Lerp(p,end, kind == 5 ? .26f+.67f*f : .64f+.34f*f);
                        float len = kind==5 ? 35-21*f : 18;
                        Vector2 b = a+P((j%2==0?1:-1)*len,kind==5 ? 23 : 18);
                        Dab(a,b,kind==5?7:4,kind==5?0x337347:0xc78531,kind==5?0xaade67:0xffdf77,2,true);
                    }
                    continue;
                }
                for (int j=0; j<5; j++)
                {
                    Vector2 a=Vector2.Lerp(p,end,R(.07f,.48f));
                    Vector2 b=a+P(R(-32,32),R(17,41));
                    Dab(a,b,8,0x3e793e,0x9fd74e,3,true);
                }
                if (kind==7)
                {
                    for (int j=0;j<7;j++)
                    {
                        Vector2 a=Vector2.Lerp(p,end,1-j*.049f);
                        Vector2 b=a+P((j%2==0?1:-1)*(5+j*1.4f),R(10,19));
                        Dab(a,b,8,Mix(0xb59bf6,0x324995,j/7f),Mix(0xf0e0ff,0x5d8fff,j/7f),3,false,true);
                    }
                }
                if (kind==6) Blossom(end,R(9,22),0xfffdea,8);
                if (kind==8) Blossom(end,R(16,31),i%3==1 ? 0xffbf45 : 0xff5d53,5);
                if (kind==9)
                {
                    float r = R(17,31);
                    for (int j=0;j<30;j++)
                    {
                        Vector2 q = end+N(R(0,Tau))*r*R(.42f,1);
                        Stem(end,q,1.15f,0xe3f9fd);
                        Circle(q,R(1.4f,3),0xf3ffff);
                    }
                    Circle(end,4,0xfff7c5);
                }
                if (kind==10)
                {
                    Vector2 q = end+P(17,36);
                    Dab(end-P(5,13),q,8,0xcf9967,0xfff7c8,5,true,true);
                    for (int j=0; j<9;j++)
                    {
                        Vector2 a=Vector2.Lerp(end,q,j/10f);
                        Stem(a,a+P(R(-7,12),R(6,15)),1.6f,0xfff5ce);
                    }
                }
            }
        }

        void Butterfly()
        {
            Vector2 p = P(128,117);
            for (int s=-1;s<=1;s+=2)
            {
                Dab(p,p+P(93*s,101),43,0x447ab0,0xddffff,-s*19,true,true);
                Dab(p,p+P(80*s,-66),30,0x296a94,0x7fead5,-s*9,true,true);
                for (int i=0;i<6;i++)
                {
                    Vector2 q = p+P(s*(45+i*9),87-i*i*2);
                    Circle(q,i%2==0 ? 4 : 2,0xbdfaf8);
                    Stem(p,q,1.2f,0x5c92c8);
                }
            }
            Stem(p-P(0,38),p+P(0,47),6,0x2e5369);
        }

        void Garden()
        {
            tile = 0; Sprig(118,1.12f,false);
            tile = 1; Sprig(153,.84f,true);
            tile = 2; Drape(false,true,false);
            tile = 3; Drape(true,false,false);
            tile = 4; Field(0,51);
            tile = 5; Field(5,8);
            tile = 6; Field(6,12);
            tile = 7; Field(7,9);
            tile = 8; Field(8,6);
            tile = 9; Field(9,4);
            tile = 10; Field(10,9);
            tile = 11; Field(11,16);
            tile = 12; Drape(false,false,false);
            tile = 13; Sprig(79,1.27f,true);
            tile = 14; Butterfly();
            tile = 15; Drape(false,false,true);
        }

        // 可无缝平铺的四通道笔触底纹：大色块、细斑、岩缝、石片明度。
        // 所有数据都与跑道种子无关，预制体共用这一张采样贴图。
        Color32[] Ground(int size)
        {
            var data = new Color32[size*size];
            var grid = new float[128,128];
            for (int y=0;y<128;y++)
                for (int x=0;x<128;x++) grid[x,y] = R(0,1);
            float Noise(float u,float v,int n)
            {
                float x=u*n, y=v*n;
                int x0=(int)x, y0=(int)y, x1=(x0+1)%n, y1=(y0+1)%n;
                float a=SmoothStep(0,1,x-x0), b=SmoothStep(0,1,y-y0);
                return Lerp(Lerp(grid[x0,y0],grid[x1,y0],a),Lerp(grid[x0,y1],grid[x1,y1],a),b);
            }
            const int cells = 10;
            int Id(int i) => (i+cells)%cells;
            for(int py=0; py<size; py++)
                for(int px=0; px<size; px++)
                {
                    float x=px/(float)size, y=py/(float)size;
                    float n4=Noise(x,y,4), n8=Noise(x,y,8), n32=Noise(x,y,32), n64=Noise(x,y,64);
                    float broad=.47f*n4+.25f*n8+.17f*Noise(x,y,16)+.08f*n32+.03f*n64;
                    float brush=.21f*n8+.41f*n32+.26f*n64+.12f*Noise(x,y,128);
                    Vector2 point=P(x*cells,y*cells)+P(n32,n64)*.1f;
                    int ix=FloorToInt(point.x), iy=FloorToInt(point.y);
                    float first=10, second=10, pigment=0;
                    for(int oy=iy-1; oy<=iy+1; oy++)
                        for(int ox=ix-1; ox<=ix+1; ox++)
                        {
                            int a=Id(ox), b=Id(oy);
                            Vector2 center=P(ox+.12f+grid[a,b]*.76f,oy+.12f+grid[a+10,b]*.76f);
                            float d=(point-center).sqrMagnitude;
                            if (d<first) { second=first; first=d; pigment=grid[a,b+10]; }
                            else if(d<second) second=d;
                        }
                    float seam = Clamp01((Sqrt(second)-Sqrt(first))*2.8f);
                    data[py*size+px] = new Color(broad,brush,seam,pigment);
                }
            return data;
        }

        static void Save(string path, Color32[] rgba, int size, bool cutout)
        {
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false,!cutout);
            try
            {
                tex.SetPixels32(rgba);
                tex.Apply();
                File.WriteAllBytes(path,tex.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = cutout;
            importer.alphaIsTransparency = cutout;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = cutout;
            importer.alphaTestReferenceValue = .45f;
            importer.filterMode = FilterMode.Trilinear;
            importer.wrapMode = cutout ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        public void Export(string folder)
        {
            Garden();
            Save(folder+"/Windbloom.png",pixels,Size,true);
            Save(folder+"/Patina.png",Ground(512),512,false);
        }
    }
}
