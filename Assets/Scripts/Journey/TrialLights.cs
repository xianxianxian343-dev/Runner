using UnityEngine;

/// <summary>
/// 追风竞速的终点与纪录燕。沿用委托的动态网格，透明面按从后到前的顺序提交，
/// 用过线进度驱动庆祝效果，不额外创建材质、粒子系统或碰撞体。
/// </summary>
public sealed partial class CommissionLights
{
    private static readonly Color TrialBlue=new Color32(19,55,86,255);
    private static readonly Color TrialJade=new Color32(11,137,151,255);
    private static readonly Color TrialIvory=new Color32(255,248,220,255);
    private static readonly Color TrialCoral=new Color32(255,104,69,255);

    private void FinishArch(float depth,float width,float alpha,float passed)
    {
        if (alpha<=0 || width<=0 || passed>=1) return;
        float t=Mathf.Max(0,passed);
        float a=Mathf.Clamp01(alpha)*(1-Mathf.SmoothStep(0,1,t));
        // 边道滑翔时翼尖会越过路肩。立柱放在人行道上，中心最低点留出 5.3 米净空。
        float half=1.5f*width+1.23f;
        Vector3 origin=Vector3.forward*depth;
        FinishLine(origin+Vector3.up*.043f,1.5f*width+.39f,a);
        for (int side=-1;side<=1;side+=2)
            FinishStandard(origin+Vector3.right*(side*half),side,a);
        FinishRibbon(origin,half,a);
        if (t>0) FinishShower(origin,half,t,alpha);
    }

    // 在实际计时平面两侧对称铺棋盘纹，贴近终点时横幅会离开视野，地面的目标仍然清晰。
    private void FinishLine(Vector3 p,float half,float a)
    {
        Vector3 x=Vector3.right, z=Vector3.forward;
        float cell=half/8;
        for (int row=-1;row<=1;row+=2)
        {
            Panel(p+z*((cell+.09f)*row),x*half,z*.09f,Fade(TrialBlue,a),0,Full);
            Panel(p+z*((cell+.103f)*row),x*half,z*.045f,Fade(Yellow,a),0,Full);
            for (int i=-8;i<8;i++)
            {
                Color ink=(i&1)==0 ? TrialIvory : TrialJade;
                Panel(p+x*((i+.5f)*cell*row)+z*(row*cell*.5f),x*(cell*.5f),z*(cell*.5f),
                      Fade(ink,a),0,Full);
            }
        }
    }

    private void FinishStandard(Vector3 p,int side,float a)
    {
        Vector3 x=Vector3.right*side, y=Vector3.up;
        // 旗尾只朝跑道外侧飘动。三段绸带采用递增的相位差，在镜头侧移时能看见翻折。
        Vector3 tie=p+y*6.53f;
        for (int flag=0;flag<2;flag++)
        {
            Vector3 last=tie;
            Color cloth=flag==0 ? TrialCoral : Sea;
            for (int k=1;k<=3;k++)
            {
                float s=k/3f;
                float wave=Mathf.Sin(time*4.1f-s*4.6f+side+flag);
                Vector3 tip=tie+x*(s*(1.52f-.32f*flag))+y*(s*(.11f-flag*.41f)+wave*.12f*s)
                            +Vector3.forward*(.2f*s*wave);
                float prev=(4-k)*.112f, next=(3-k)*.112f;
                Quad(last-y*prev,tip-y*next,tip,last,Fade(k==2 ? Color.Lerp(cloth,TrialBlue,.23f) : cloth,a));
                Quad(last-y*(prev*.18f),tip-y*(next*.18f),tip,last,Fade(Milk,a));
                last=tip;
            }
            tie-=y*.45f;
        }

        GateCourse(p,.02f,.44f,.36f,.36f,.36f,TrialBlue,a);
        GateCourse(p,.44f,.62f,.34f,.21f,.31f,Yellow,a);
        GateCourse(p,.62f,5.55f,.19f,.142f,.19f,TrialIvory,a);
        GateCourse(p,5.55f,5.72f,.18f,.27f,.23f,Yellow,a);
        GateCourse(p,5.72f,6.68f,.25f,.25f,.25f,TrialBlue,a);
        GateCourse(p,6.68f,6.8f,.29f,.25f,.29f,Yellow,a);
        Vector3 seam=p+Vector3.back*.2f;
        Panel(seam+y*3.08f,x*.089f,y*2.46f,Fade(TrialJade,a),0,Full);
        Quad(seam+y*1.04f,seam+y*2.1f+x*.081f,seam+y*3.44f,seam+y*2.1f-x*.081f,Fade(Yellow,a));
        GateJewel(seam+y*2.1f,.17f,a);
        GateJewel(seam+y*7.12f,.247f,a);
    }

    private static Vector3 FinishHem(Vector3 p,float half,float u)
    {
        return p+new Vector3(half*u,5.32f+.45f*u*u,-.48f+.2f*u*u);
    }

    private void FinishRibbon(Vector3 p,float half,float a)
    {
        Vector3 y=Vector3.up;
        // 双排格子跟随弧线一起起伏，底色与金边分开绘制，确保淡出时仍保留明暗交错。
        Vector3 left=FinishHem(p,half,-1);
        for (int i=0;i<20;i++)
        {
            Vector3 right=FinishHem(p,half,(i+1)*.1f-1);
            Vector3 midL=left+y*.45f, midR=right+y*.45f;
            Color blue=(i<4 || i>=16) ? TrialJade : TrialBlue;
            Quad(left,right,right+y*.066f,left+y*.066f,Fade(Yellow,a));
            Quad(left+y*.066f,right+y*.066f,midR,midL,Fade((i&1)==0 ? TrialIvory : blue,a));
            Quad(midL,midR,midR+y*.384f,midL+y*.384f,Fade((i&1)==0 ? blue : TrialIvory,a));
            Quad(midL+y*.384f,midR+y*.384f,midR+y*.45f,midL+y*.45f,Fade(Yellow,a));
            left=right;
        }

        // 展翅星章和纪录燕使用相同的蓝绿、白金配色。
        Vector3 crest=p+y*6.02f+Vector3.back*.52f;
        for (int side=-1;side<=1;side+=2)
        {
            Vector3 x=Vector3.right*side;
            for (int k=0;k<3;k++)
            {
                Vector3 basePt=crest+x*.52f+y*(.2f-k*.19f);
                Vector3 end=basePt+x*(1.09f-k*.22f)+y*(.52f-.082f*k);
                Quad(basePt-y*.2f,end-x*.32f-y*.28f,end,basePt,Fade(TrialBlue,a));
                Quad(basePt-y*.145f,end-x*.3f-y*.245f,end-x*.095f-y*.045f,basePt,Fade(k==0 ? Milk : Yellow,a));
            }
        }
        Disc(crest,1.31f,Fade(Sea,.52f*a),2);
        Disc(crest,.81f,Fade(TrialBlue,a),3);
        Spark(crest,.51f,Fade(Yellow,a));
        Spark(crest,.34f,Fade(Milk,a));
        GateJewel(crest,.118f,a);
    }

    private void FinishShower(Vector3 p,float half,float t,float alpha)
    {
        // 计时发生在镜头前方约四米处，纸花往前散开而不飞向镜头。
        for (int k=0;k<16;k++)
        {
            int side=(k&1)==0 ? -1 : 1;
            float arc=.2f+.8f*((k*5)%13)/12f;
            float angle=k*2.4f+12*t;
            Vector3 center=p+new Vector3(side*(half-t*(1.9f+arc*2.8f)),
                1.25f+t*(5+arc*7-7*t),t*(11+arc*6));
            Vector3 x=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*.065f;
            Color ink=k%3==0 ? TrialCoral : k%3==1 ? Yellow : Sky;
            Panel(center,x,new Vector3(-x.y,x.x,0)*1.85f,Fade(ink,alpha*(1-t)),0,Full);
        }
    }

    // foot 始终使用回放记录的脚底坐标，跳跃、速降和滑翔的位移均由记录提供。
    private void PaceSwallow(Vector3 foot,float phase,float bank,float alpha)
    {
        if (alpha<=0) return;
        float a=Mathf.Clamp01(alpha);
        float beat=phase*15.3f;
        float shoulder=.23f+.47f*Mathf.Sin(beat);
        float wrist=.11f+.61f*Mathf.Sin(beat-.82f);
        float roll=-Mathf.Clamp(bank,-1,1)*.51f+.056f*Mathf.Sin(phase*3.1f);
        Vector3 x=new Vector3(Mathf.Cos(roll),Mathf.Sin(roll),0);
        Vector3 y=new Vector3(-x.y,x.x,0), z=Vector3.forward;
        Vector3 p=foot+Vector3.up*(2.18f+.044f*Mathf.Sin(beat-.46f));
        Disc(p,.51f,Fade(Sea,.41f*a),2);
        Vector3 head=p+z*.215f+y*.139f;
        Vector3 nape=p+z*.074f+y*.083f;
        Vector3 tail=p-z*.123f-y*.067f;
        for (int side=-1;side<=1;side+=2)
        {
            Vector3 outwards=x*side;
            // 内翼先动，翼尖稍迟；分叉的外轮廓保留燕子回掠的长翼。
            Vector3 root=p+outwards*.029f;
            Vector3 elbow=root+(outwards*Mathf.Cos(shoulder)+y*Mathf.Sin(shoulder))*.191f;
            Vector3 tip=elbow+(outwards*Mathf.Cos(wrist)+y*Mathf.Sin(wrist))*.307f-z*.204f-y*.044f;
            Vector3 leading=elbow+z*.129f+y*.109f;
            Vector3 inner=elbow-z*.105f-y*.055f-outwards*.047f;
            Vector3 split=Vector3.Lerp(inner,tip,.41f)+y*.029f;
            Vector3 pinion=Vector3.Lerp(inner,tip,.71f)-y*.047f-z*.04f;
            Quad(tail,inner,leading,nape,Fade(TrialBlue,a));
            Quad(leading,tip,split,inner,Fade(TrialBlue,a));
            Quad(leading,split,pinion,inner,Fade(TrialJade,a));
            Quad(root,inner,leading-y*.034f,nape,Fade(Sea,a));
            Quad(leading,tip,split+y*.032f,leading-y*.069f,Fade(Sky,a));
            Quad(leading-y*.028f,leading,tip,tip,Fade(Yellow,a));
            Quad(root-y*.009f,inner,leading-y*.091f,root,Fade(TrialJade,a));

            // 双尾向外叉开，尾梢的金线随拍翼轻摆。
            Vector3 fork=tail+outwards*.087f-z*.103f-y*.056f;
            Vector3 end=fork+outwards*.049f-z*.132f-y*(.052f+.036f*Mathf.Sin(beat-.8f+side));
            Quad(p,tail,fork-outwards*.023f,fork+outwards*.026f,Fade(TrialBlue,a));
            Quad(fork-outwards*.023f,end,fork+outwards*.026f,fork,Fade(Sea,a));
            Quad(tail+outwards*.036f,fork,end,fork+outwards*.026f,Fade(Yellow,a));
        }

        // 背部菱纹朝向跟拍镜头，换道侧倾时和双翼保持同一局部坐标系。
        Quad(nape-x*.052f,nape+x*.052f,head+x*.031f,head-x*.031f,Fade(TrialBlue,a));
        Quad(head-x*.031f,head+x*.031f,head+y*.018f,head+y*.018f,Fade(Sky,a));
        Quad(tail,p+x*.082f,nape+y*.027f,p-x*.082f,Fade(TrialBlue,a));
        Quad(tail+y*.01f,p+x*.064f,nape+y*.012f,p-x*.064f,Fade(TrialJade,a));
        Vector3 jewel=p+y*.022f;
        Quad(jewel-y*.091f,jewel+x*.057f,jewel+y*.091f,jewel-x*.057f,Fade(Yellow,a));
        Quad(jewel-y*.056f,jewel+x*.032f,jewel+y*.056f,jewel-x*.032f,Fade(Milk,a));
    }
}
