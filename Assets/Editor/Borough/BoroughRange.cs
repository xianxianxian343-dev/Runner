using System;
using static System.Math;

namespace Mondstadt.Wilds
{
    /// <summary>
    /// 跑道远景手稿。相机前方 180 度共用一张原画，避免把旧主页里的建筑与飞鸟放大到天空。
    /// 单位为画布像素，纵轴从下向上；地平线位于第 120 行。绘制顺序为天空、层云、雪线、
    /// 斜照山脊、针叶林与湖岸。材质中由同一张图负责远雾和湖面倒影。
    /// </summary>
    public sealed class BoroughRange
    {
        const int W=4096, H=1024;
        readonly byte[] image=new byte[W*H*3];
        readonly Random rand=new Random(41703);
        readonly float[] noise=new float[256*256];
        float R(float a,float b) => a+(b-a)*(float)rand.NextDouble();
        static float F(float x) => x<0?0:x>1?1:x;
        static float Blend(float a,float b,float f) => a+(b-a)*f;
        static float Ease(float a,float b,float x)
        {
            var t=F((x-a)/(b-a));
            return t*t*(3-2*t);
        }
        static int RGB(float r,float g,float b)
        {
            int Byte(float v) => v>=255?255:v<=0?0:(int)(v+.5f);
            return (Byte(r)<<16)|(Byte(g)<<8)|Byte(b);
        }
        static int Mix(int a,int b,float f)
        {
            f=F(f);
            return RGB(Blend(a>>16,b>>16,f),Blend((a>>8)&255,(b>>8)&255,f),Blend(a&255,b&255,f));
        }
        int Get(int x,int y)
        {
            var i=(x+W*y)*3;
            return image[i]<<16|image[i+1]<<8|image[i+2];
        }
        void Put(int x,int y,int rgb)
        {
            int i=(x+W*y)*3;
            image[i]=(byte)(rgb>>16);image[i+1]=(byte)(rgb>>8);image[i+2]=(byte)rgb;
        }
        // 固定噪声格子只作笔触扰动。轮廓用数个不同尺度的纸纹打散。
        float Grain(float x,float y)
        {
            x+=4096;y+=4096;
            int ix=(int)x,iy=(int)y;
            float u=Ease(0,1,x-ix),v=Ease(0,1,y-iy);
            int a=ix&255,b=(ix+1)&255,row=(iy&255)<<8,next=((iy+1)&255)<<8;
            return Blend(Blend(noise[a+row],noise[b+row],u),Blend(noise[a+next],noise[b+next],u),v);
        }
        float Wash(float x,float y)
            => Grain(x*.057f,y*.062f)*.59f+Grain(x*.138f+.47f,y*.116f)*.29f+Grain(x*.31f,y*.36f)*.12f;

        void Sky()
        {
            for(int y=0;y<H;y++)
            {
                float rise=Ease(100,641,y);
                int col=Mix(0xfff8e2,0x84d6ff,Ease(85,294,y));
                col=Mix(col,0x248ff1,rise);
                col=Mix(col,0x1068d7,Ease(508,1045,y));
                for(int x=0;x<W;x++)
                {
                    float sun=Ease(1204,0,Abs(x-1498))*Ease(868,198,y);
                    int c=Mix(col,0xfff1d6,sun*.20f);
                    // 高空羽状层云沿同一个上扬弧度拉出互相岔开的细笔触。
                    float h=y-.09f*(x-2048)-.000039f*(x-2048)*(x-2048);
                    float streak=Grain(x*.0044f,h*.043f)+.54f*Grain(x*.009f,h*.165f);
                    float brush=Ease(.59f,1.15f,streak)*Ease(315,534,y);
                    c=Mix(c,0xe0f5ff,brush*(.34f+.21f*Grain(x*.004f,h*.013f)));
                    Put(x,y,c);
                }
            }
        }

        // 模拟薄厚不同的云团。笔触先组成连续深度场，再一次性受光，
        // 透明的低云与水平拉开的云脚留出一条透蓝的天际线。
        void Cloud(int center,int baseY,int span,int height,float opacity)
        {
            int w=span*2,h=height+112;
            int x0=center-span,y0=baseY-70;
            var mass=new float[w*h];
            void Puff(float cx,float cy,float radius,float tall,float thick,float drift)
            {
                int a=Max(1,(int)(cx-radius*1.23f)),b=Min(w-2,(int)(cx+radius*1.23f));
                int u=Max(1,(int)(cy-tall*1.21f)),v=Min(h-2,(int)(cy+tall*1.21f));
                for(int j=u;j<=v;j++)
                {
                    float t=(j-cy)/tall;
                    for(int i=a;i<=b;i++)
                    {
                        float sx=(i-cx-t*drift)/radius;
                        float m=1-t*t-sx*sx;
                        if(m<=-.23f)continue;
                        int k=j*w+i;
                        // 小块纹理只在边缘抖动，主体轮廓保持舒展。
                        m+=.161f*Wash((i+x0)*.71f,(j+y0)*.7f)*(.07f+.93f*Ease(.34f,-.04f,m));
                        if(m<=0)continue;
                        float depth=thick*(float)Sqrt(m);
                        float overlap=Max(0,4.5f-Abs(mass[k]-depth));
                        mass[k]=Max(mass[k],depth)+overlap*overlap/18;
                    }
                }
            }

            float peak=span*R(.77f,1.25f);
            for(int k=0;k<15;k++)
            {
                float x=span*(.26f+1.49f*k/14f)+R(-.05f,.05f)*span;
                float envelope=Ease(span*.82f,0,Abs(x-peak));
                float top=height*(.17f+.69f*envelope)*R(.79f,1.10f);
                float r=Max(9,Min(span*.218f,top*R(.58f,1.13f)));
                float a=R(-8,14);
                Puff(x,70+top*.36f+a,r*1.35f,top*.56f,r*.84f,r*.17f);
                for(int s=0;s<12;s++)
                {
                    float q=R(-1,1);
                    float z=top*R(.28f,.93f)*(.92f-.33f*q*q);
                    float rr=r*R(.135f,.503f);
                    Puff(x+q*r*.91f,69+z+a,rr,rr*R(.71f,1.19f),rr*1.19f,R(-.17f,.17f)*rr);
                }
            }
            for(int k=0;k<33;k++)
            {
                float x=span*R(.15f,1.84f);
                float r=span*R(.05f,.166f);
                float y=R(57,86)+x*.012f;
                Puff(x,y,r,Min(39,r*.46f),Min(72,r*.73f),r*.13f);
            }

            for(int j=1;j<h-1;j++)
            {
                int y=y0+j;
                if (y<0 || y>=H)continue;
                for(int i=1;i<w-1;i++)
                {
                    int x=x0+i,k=j*w+i;
                    float depth=mass[k];
                    if (x<0 || x>=W || depth<=.8f) continue;
                    float noise1=Wash(x,y);
                    int reach=Min(7,Min(Min(w-i-1,i),Min(h-j-1,j)));
                    float gradient=((mass[k+reach]-mass[k-reach])*.29f-(mass[k+w*reach]-mass[k-w*reach])*.79f)/reach;
                    float f=Ease(56,109+height*.61f,j);
                    // 阳面用暖白，背面保留蓝紫和天空反光，云脚沿风向逐渐消散。
                    float wisps=Grain(.027f*x+.017f*y,.037f*y)+.61f*noise1;
                    float value=.342f+.193f*gradient+.311f*f+.135f*wisps;
                    float rim=Ease(17,1,depth)*Ease(44,112,j);
                    int shade=Mix(0x84ace6,0xd7e9ff,.29f+f*.44f+noise1*.11f);
                    int c=Mix(shade,0xfffbef, Ease(.529f,.61f,value)*.504f+.44f*Ease(.43f,1.18f,value));
                    c=Mix(c,0xfffcf6, .472f*Ease(.78f,.92f,value+noise1*.059f));
                    c=Mix(c,0xfff9e8,rim*.63f);
                    float alpha=opacity*Ease(.7f,4.1f,depth)*Ease(32,96,j+noise1*12)*Ease(.03f,.2f,(float)i/span)*Ease(1.96f,1.79f,(float)i/span);
                    Put(x,y,Mix(Get(x,y),c,alpha));
                }
            }
        }

        void Mountains(int layer)
        {
            // 山脊先定大三角形，再用不同尺度的碎折线刻出锯齿和向下延伸的支脊。
            int[] ink={0x75acdf,0x4f95cb,0x3c85b0,0x368b9f,0x368578};
            int[] light={0xa3ccea,0x83bee0,0x6cb6c7,0x68b6ad,0x83b869};
            int[] haze={0xc6e4f6,0xa1d2ec,0x83c1d8,0x64b2c5,0x69bcba};
            float[] heights={305,255,215,160,131};
            float[] relief={145,108,99,69,39};
            float[] h=new float[W];
            for(int x=0;x<W;x++)
            {
                float v=Grain(x*.00341f,12+layer*5.2f);
                float f=.31f+v*.59f+.25f*Grain(x*.011f,38+layer)+.081f*Grain(x*.029f,9+layer);
                float notch=Abs(Grain(x*.025f,39+layer))*.06f;
                float peak=0;
                if(layer==0)peak=Max(0,1-Abs(x-1391)/315f)*.44f+Max(0,1-Abs(x-2697)/254f)*.56f;
                h[x]=heights[layer]+relief[layer]*(f+peak-notch)+4*Wash(x,layer*9);
            }
            for(int x=0;x<W;x++)
            {
                int extent=(int)h[x];
                for(int y=80;y<=extent;y++)
                {
                    float d=h[x]-y;
                    float fleck=Wash(x,y);
                    int shift=Max(0,Min(W-1,(int)(x-d*.67f+6.53f*fleck)));
                    float slope=h[Max(0,shift-6)]-h[Min(W-1,shift+6)];
                    float line=Ease(-.09f,.11f,slope*.076f+fleck*.42f+Grain(x*.025f,y*.02f)*.47f);
                    int c=Mix(ink[layer],light[layer],line*.64f+.29f*(fleck+.63f));
                    if (layer==0)
                    {
                        float ice=y-398+line*24+fleck*14;
                        c=Mix(c,Mix(0xdbe9fb,0xfff7e9,line),Ease(1,6,ice)*Ease(61,16,d+fleck*26));
                    }
                    if(layer>=3)
                    {
                        float field=Ease(.28f,.38f,Grain(x*.021f,(y-.087f*x)*.13f)+fleck*.34f);
                        c=Mix(c,0xd6d970,field*Ease(47,5,d)*.49f);
                    }
                    c=Mix(c,haze[layer],Ease(6,166-layer*27,d)*.88f);
                    if(layer<=1)c=Mix(c,0xe2efff,.39f*Ease(.43f,.89f,Grain(.009f*x,.158f*y-.008f*x)+.13f*fleck));
                    Put(x,y,c);
                }
            }

            if(layer<2)return;
            // 沿山脊分簇画松树和灌丛，背光一侧用更蓝的色块压暗。
            for(int j=0;j<2600;j++)
            {
                int x=rand.Next(18,W-18);
                int y=(int)(h[x]-R(1,21));
                float b=R(.24f,.95f);
                int size=(int)R(4,layer==4?28:17);
                float width=R(.11f,.33f)*size;
                int baseTone=Mix(ink[layer],light[layer],b*.61f);
                for(int v=0;v<size;v++)
                {
                    float t=(float)v/size;
                    int half=(int)(width*(1-t)*R(.8f,1.22f));
                    for(int u=-half;u<=half;u++)
                    {
                        int c=Mix(baseTone,light[layer],t*.38f+(u<0?.18f:.0f));
                        Put(x+u,y+v,c);
                    }
                }
            }
        }

        void Shore()
        {
            for(int x=0;x<W;x++)
            {
                int shore=(int)(84+7*Grain(x*.014f,51)+3*Grain(x*.063f,43)+Wash(x,90));
                for(int y=0;y<120;y++)
                {
                    int c=Get(x,y);
                    float chalk=Ease(1,4,Grain(x*.048f,y*.2f)*3+Wash(x,y)*2);
                    int stone=Mix(0x7db6ad,0xe8e2b2,.36f+chalk*.51f);
                    if(y<=Max(80,shore+3))c=stone;
                    if(y<shore)c=Mix(0x40a5c5,0x9ae1df,Ease(34,86,y));
                    if(Abs(y-shore)<1.49f)c=0xdffff5;
                    Put(x,y,c);
                }
            }
        }

        public byte[] Generate()
        {
            for(int i=0;i<noise.Length;i++)noise[i]=R(-1,1);
            Sky();
            Cloud(580,258,788,246,.58f);
            Cloud(1524,288,563,211,.94f);
            Cloud(2320,235,845,172,.71f);
            Cloud(3421,294,846,232,.73f);
            Cloud(1376,301,416,349,.975f);
            Cloud(2046,282,462,225,.73f);
            Cloud(2243,303,476,421,.985f);
            Cloud(3230,308,389,375,.81f);
            for(int j=0;j<5;j++)Mountains(j);
            Shore();
            return image;
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("工具/风起蒙德/重绘跑道远景")]
        public static void Paint()
        {
            string path=BoroughBuilder.Folder+"/BlueRange.png";
            var pic=new UnityEngine.Texture2D(W,H,UnityEngine.TextureFormat.RGB24,false,true);
            try
            {
                pic.LoadRawTextureData(new BoroughRange().Generate());
                pic.Apply(false,false);
                System.IO.File.WriteAllBytes(path,UnityEngine.ImageConversion.EncodeToPNG(pic));
            }
            finally { UnityEngine.Object.DestroyImmediate(pic); }
            UnityEditor.AssetDatabase.ImportAsset(path,UnityEditor.ImportAssetOptions.ForceSynchronousImport);
            var importer=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
            importer.maxTextureSize=W;
            importer.mipmapEnabled=true;
            importer.wrapMode=UnityEngine.TextureWrapMode.Clamp;
            importer.filterMode=UnityEngine.FilterMode.Trilinear;
            importer.sRGBTexture=true;
            importer.textureCompression=UnityEditor.TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            var sky=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Art/Presentation/Horizon.mat");
            sky.SetTexture("_MainTex",UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(path));
            UnityEditor.EditorUtility.SetDirty(sky);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(sky);
        }
#endif
    }
}
