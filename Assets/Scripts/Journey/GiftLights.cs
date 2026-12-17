using UnityEngine;

/// <summary>
/// 每圈交界处的三座祈愿台。沿用委托网格、图章和同一次绘制，
/// 不挂碰撞体。聚光跟随角色所在的车道，经过时由物理步锁定选择。
/// </summary>
public sealed partial class CommissionLights
{
    private static readonly Color GiftInk=new Color32(22,43,68,255);

    // 左为舒展的风羽，中间为骑士盾，右为日轮。颜色之外保留三种不同的剪影。
    private readonly struct GiftGlass
    {
        public readonly Color Shade, Glass, Gleam;
        public readonly FestivalArt Icon;
        public GiftGlass(Color shade,Color glass,Color gleam,FestivalArt icon)
        {
            Shade=shade;
            Glass=glass;
            Gleam=gleam;
            Icon=icon;
        }
    }

    private static readonly GiftGlass Feathers=new GiftGlass(new Color32(15,106,105,255),
        new Color32(26,227,164,255),new Color32(177,255,219,255),FestivalArt.Plume);
    private static readonly GiftGlass Aegis=new GiftGlass(new Color32(40,80,163,255),
        new Color32(47,165,255,255),new Color32(177,232,255,255),FestivalArt.Pin);
    private static readonly GiftGlass Harvest=new GiftGlass(new Color32(166,71,32,255),
        new Color32(255,146,24,255),new Color32(255,234,148,255),FestivalArt.Mark);

    // depth 是跑道上的绝对坐标。committed 为负数时还可换道，经过台面后由 0 增长到 1。
    private void GiftSteles(float depth,float width,int selected,float alpha,float committed,float lift)
    {
        if (alpha<=0 || committed>=1 || width<=0) return;
        // 只提升石托和徽章。最高处约 6.45 米，低于废墟末端拱顶的悬环。
        lift=Mathf.Clamp(lift,0,3.3f);
        float t=Mathf.Max(0,committed);
        float scale=Mathf.Min(1,width*.5f);
        for (int lane=-1;lane<=1;lane++)
        {
            bool chosen=lane==selected;
            var tint=lane<0 ? Feathers : lane==0 ? Aegis : Harvest;
            Vector3 foot=new Vector3(lane*width,.045f,depth);
            Vector3 seat=foot+Vector3.up*lift;
            // 镜头落后角色约四米。经过时立刻散开图章，避免图案从角色背后盖到镜头前。
            float a=alpha*(1-Mathf.SmoothStep(0,1,t*(chosen ? 9 : 4.5f)));
            if (a>0)
            {
                float wave=Mathf.Sin(time*2.8f+lane*.51f);
                float pulse=.5f+.5f*Mathf.Sin(time*5.4f);
                float h=1.48f+.05f*wave+(chosen ? .081f : 0);
                Vector3 center=seat+Vector3.up*(scale*h);
                float size=scale*(chosen ? 1 : .924f)*(1-t*.91f);
                GiftStand(foot,seat,scale,wave,tint,chosen,pulse,a);
                GiftEmblem(center,size,lane,tint,chosen,pulse,a);
            }
            if (chosen && t>0) GiftFlourish(seat,tint,scale,t,alpha);
        }
    }

    // 从路面反光、悬空的石托到图章由后往前叠放。石托尖端悬在路面上方，不形如实体路障。
    private void GiftStand(Vector3 foot,Vector3 seat,float size,float wave,GiftGlass tint,bool chosen,float pulse,float a)
    {
        var x=Vector3.right*size;
        var y=Vector3.up*size;
        var z=Vector3.forward*size;
        Panel(foot,x*.93f,z*1.63f,Fade(GiftInk,.72f*a),2,Full);
        Panel(foot,x*.86f,z*1.26f,Fade(tint.Glass,(chosen ? 1 : .64f)*a),3,Full);
        Panel(foot,x*.92f,z*2.26f,Fade(tint.Glass,.48f*a),2,Full);

        if (chosen)
        {
            for(int i=0;i<2;i++)
            {
                Vector3 tip=foot-z*(1.06f+.55f*i+.16f*(1-pulse));
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 side=tip+x*(s*.51f)-z*.23f;
                    Quad(tip,side,side-z*.22f,tip-z*.22f,Fade(GiftInk,.81f*a));
                    Quad(tip,side,side-z*.14f,tip-z*.14f,Fade(i==0 ? Milk : Yellow,a));
                }
            }
        }

        // 展翼时，用上升的星屑串起脚下的光圈和半空中的祈愿台。
        float lift=seat.y-foot.y;
        if (lift>.03f)
        {
            for (int k=0;k<3;k++)
            {
                float u=Mathf.Repeat(time*.52f+k/3f,1);
                float angle=u*4.63f+foot.x*1.4f+k;
                Vector3 drift=x*(.21f*Mathf.Cos(angle))+z*(.13f*Mathf.Sin(angle));
                Vector3 rising=foot+drift+Vector3.up*(.11f+u*lift);
                float strength=Mathf.Sin(u*Mathf.PI)*Mathf.Clamp01(lift)*a;
                Disc(rising,.269f*size,Fade(tint.Glass,.79f*strength),2);
                Spark(rising,(k==0 ? .129f : .085f)*size,Fade(tint.Gleam,strength));
            }
        }
        Vector3 p=seat+y*(.48f+wave*.038f);
        Vector3 nose=p-z*.34f, bottom=p-y*.31f;
        Panel(p+y*.25f,x*.59f,y*.71f,Fade(tint.Glass,.85f*a),2,Full);
        for (int s=-1;s<=1;s+=2)
        {
            Vector3 edge=p+x*(s*.54f);
            Vector3 baseEdge=edge-x*(s*.13f)-y*.108f;
            Quad(bottom,baseEdge,edge,nose,Fade(GiftInk,a));
            Quad(bottom+y*.038f,baseEdge,nose,nose,Fade(s<0 ? tint.Shade : tint.Glass,a));
            Quad(nose,edge,edge+y*.066f,nose+y*.066f,Fade(s<0 ? Yellow : tint.Gleam,a));
            Quad(nose+y*.066f,edge+y*.066f,p+y*.066f+z*.34f,p+y*.066f,Fade(tint.Shade,a));
            Quad(nose+y*.065f,edge+y*.065f,edge+y*.102f,nose+y*.102f,Fade(Milk,a));
        }
        Vector3 gem=nose-y*.069f;
        Quad(gem-y*.146f,gem+x*.115f,gem+y*.146f,gem-x*.115f,Fade(GiftInk,a));
        Quad(gem-y*.103f,gem+x*.076f,gem+y*.103f,gem-x*.076f,Fade(Yellow,a));
        Spark(gem,.075f*size,Fade(Milk,a));
    }

    // 羽片和日芒共用四边形切面，深色轮廓在云和浅色石砖前仍清晰可辨。
    private void GiftFacet(Vector3 root,Vector3 ridge,Vector3 tip,Vector3 edge,GiftGlass tint,float a)
    {
        Quad(root,ridge,tip,edge,Fade(GiftInk,a));
        Vector3 mid=Vector3.Lerp(root,tip,.61f);
        Vector3 point=Vector3.Lerp(tip,mid,.17f);
        Vector3 top=Vector3.Lerp(ridge,mid,.17f);
        Vector3 low=Vector3.Lerp(edge,mid,.17f);
        Quad(root,top,point,mid,Fade(tint.Gleam,a));
        Quad(root,mid,point,low,Fade(tint.Glass,a));
        Quad(root,Vector3.Lerp(mid,low,.49f),low,low,Fade(tint.Shade,a));
    }

    private void GiftShield(Vector3 p,Vector3 side,Vector3 up,GiftGlass tint,float a)
    {
        Vector3 crest=p+up*.917f;
        Vector3 shoulder=p+up*.54f+side*.814f;
        Vector3 edge=p-up*.297f+side*.727f;
        Vector3 toe=p-up*.828f;
        Quad(crest,shoulder,edge,toe,Fade(GiftInk,a));
        Vector3 inner=p+side*.14f;
        Vector3 b=Vector3.Lerp(shoulder,inner,.067f), c=Vector3.Lerp(edge,inner,.071f);
        Quad(p+up*.871f,b,c,p-up*.788f,Fade(Yellow,a));
        Quad(p+up*.809f,Vector3.Lerp(b,inner,.104f),Vector3.Lerp(c,inner,.104f),p-up*.735f,
             Fade(tint.Shade,a));
        Quad(p+side*.39f,b-side*.075f,c-side*.086f,p-up*.703f,Fade(tint.Glass,a));
        Quad(p+side*.35f+up*.46f,b-side*.072f,c-side*.114f,p+side*.51f,Fade(tint.Gleam,a));
        Quad(p+side*.518f+up*.16f,b-side*.114f-up*.079f,c-side*.153f,p+side*.323f-up*.396f,
             Fade(tint.Shade,a));
    }

    private void GiftEmblem(Vector3 p,float size,int lane,GiftGlass tint,bool chosen,float pulse,float a)
    {
        var x=Vector3.right*size;
        // 稍微仰起图章，兼顾地面和飞行镜头。图章与金边共享这对局部轴。
        var y=new Vector3(0,.989f,.148f)*size;
        Disc(p,size*1.23f,Fade(tint.Glass,a*(chosen ? .88f : .6f)),2);
        if (lane==1)
        {
            for(int k=0;k<8;k++)
            {
                float angle=k*Mathf.PI*.25f;
                float w=Mathf.Cos(angle),h=Mathf.Sin(angle);
                Vector3 ray=x*w+y*h;
                Vector3 tangent=(y*w-x*h)*.185f;
                float radius=k==6 ? .792f : (k&1)==0 ? .934f : .868f;
                GiftFacet(p+ray*.342f,p+ray*.586f+tangent,p+ray*radius,p+ray*.586f-tangent,tint,a);
            }
        }
        else for(int s=-1;s<=1;s+=2)
        {
            Vector3 u=x*s;
            if (lane==0) GiftShield(p,u,y,tint,a);
            else
            {
                GiftFacet(p+u*.22f+y*.09f,p+u*.532f+y*.555f,p+u*.93f+y*.746f,p+u*.76f+y*.23f,tint,a);
                GiftFacet(p+u*.22f-y*.164f,p+u*.552f+y*.158f,p+u*.921f+y*.251f,p+u*.745f-y*.082f,tint,a);
                GiftFacet(p+u*.216f-y*.466f,p+u*.528f-y*.163f,p+u*.819f-y*.077f,p+u*.664f-y*.371f,tint,a);
            }
        }

        float spin=.32f*time+.18f*lane;
        Vector3 right=x*Mathf.Cos(spin)+y*Mathf.Sin(spin);
        Vector3 up=y*Mathf.Cos(spin)-x*Mathf.Sin(spin);
        Panel(p,right*.726f,up*.726f,Fade(GiftInk,a),3,Full);
        Panel(p,right*.649f,up*.649f,Fade(tint.Shade,a),3,Full);
        Panel(p,x*.641f,y*.641f,Fade(Color.white,a),1,FestivalIcons.UV(tint.Icon));
        if (!chosen) return;

        // 选中的车道上下各有一个指向图章的金色记号。上记号在角色腾空时仍可看见。
        Vector3 point=p+y*(1.037f+.078f*pulse);
        for (int s=-1;s<=1;s+=2)
        {
            Vector3 end=point+x*(s*.344f)+y*.21f;
            Quad(point-y*.053f,end+x*(s*.033f),end+x*(s*.033f)+y*.181f,point+y*.226f,Fade(GiftInk,a));
            Quad(point,end,end+y*.146f,point+y*.184f,Fade(Yellow,a));
            Quad(point+y*.173f,end+y*.12f,end+y*.148f,point+y*.211f,Fade(Milk,a));
            float rise=Mathf.Repeat(time*.65f+(s+1)*.25f,1);
            Vector3 mote=p+x*(s*(.826f-.19f*rise))+y*(rise*1.35f-.49f);
            Spark(mote,.123f*size,Fade(Milk,a*Mathf.Sin(Mathf.PI*rise)));
        }
        Spark(point+y*.121f,.126f*size,Fade(Milk,a));
    }

    // 星屑沿两条弧线随玩家前进，避开中间的角色与下一排星币。
    private void GiftFlourish(Vector3 seat,GiftGlass tint,float size,float t,float a)
    {
        for (int s=-1;s<=1;s+=2)
        {
            for (int k=0;k<7;k++)
            {
                // 用固定相位错开亮点，暂停时不抖动，也不改变跑道生成的随机序列。
                float phase=k/6f;
                float flutter=Mathf.Sin(2.73f*k+s*.68f);
                float bow=Mathf.Sin((.074f+.824f*phase)*Mathf.PI);
                float spread=t*(2-t);
                Vector3 p=seat+new Vector3(
                    s*size*(.45f+.18f*bow+spread*(.36f+1.14f*bow)+.144f*flutter),
                    .36f+phase*1.63f+.087f*flutter+spread*(.84f+phase*1.14f+.22f*flutter),
                    t*(5.64f+phase*.72f+flutter*.24f));
                float r=size*(.124f+.046f*(k%3)+.031f*flutter)*(1-t)*Mathf.Clamp01(t*11);
                Disc(p,r*2.45f,Fade(tint.Glass,a*(1-t)),2);
                Spark(p,r,Fade((k&1)==0 ? Milk : tint.Gleam,a*(1-t*t)));
            }
        }
    }
}
