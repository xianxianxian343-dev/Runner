"""货箱、酒桶与驿车共用的木料。红色封签只用于需要换道避让的整高货物。"""
from markers import *


def turn_out(m,y,h,w,width=1.):
    """侧向折角与中间的交叉封签一起读，不能误导成居中起跳。"""
    for s in (-1,1):
        x=s*w
        pts=[(x+a*s*width,y,h+b) for a,b in ((-.085,.144),(.026,.144),(.144,0),
                                         (.026,-.144),(-.085,-.144),(.011,0))]
        m.carving(pts,Y*.028,IVORY,ICON)


def trunk(m,p,size,cloth=False):
    """榫接木箱，前后护条与侧板互相咬合。上箱以裹布、皮带及黄铜包角固定。"""
    w,d,h=size
    a,b=w*.5,d*.5
    timber=WOOD if not cloth else CEDAR
    with m.at(p):
        m.board((0,0,h*.49),(w-.143,d-.169,h*.873),DARK,OAK_Z,.023)
        for j in range(4):
            z=h*(.144+j*.234)
            color=m.rng.choice(('a65333','ab552f','cd7237','bc5e30'))
            for s in (-1,1):
                m.board((0,s*(b-.075),z),(w-.197,.072,h*.22),color,OAK_X,.009)
                m.board((s*(a-.082),0,z),(.064,d-.174,h*.219),tone(color,.89),OAK_Y,.012)
        for s in (-1,1):
            for j,z in enumerate((.093,h-.095)):
                m.board((0,s*(b-.071),z),(w-.034,.121,.17),HONEY,OAK_X,.022)
                m.board((s*(a-.06),0,z),(.122,d-.213,.151),timber,OAK_Y,.021)
            # 一整根木斜撑连接箱板，两端从包角钢条下穿过。
            if not cloth:
                m.beam((s*(a-.117),s*(b-.042),.118),(-s*(a-.117),s*(b-.042),h-.148),
                       .141,HONEY,OAK_X,.052,.013)
                m.beam((s*(a-.043),-b+.146,.135),(s*(a-.043),b-.132,h-.102),
                       .126,WOOD,OAK_Y,.07,.013,normal=X)
            for v in (-1,1):
                x,y=s*(a-.102),v*(b-.084)
                m.board((x,y,h*.494),(.137,.134,h*.968),timber,OAK_Z,.009)
                for k in (-1,1):
                    z=h-.111 if k>0 else .112
                    m.board((x,y,z),(.219,.187,.197),INK,IRON,.026)
                    m.fastener((x,y+v*.091,z),.029,v*Y)
                    m.fastener((x+s*.106,y,z),.025,s*X)
        m.board((0,0,h-.069),(w-.123,d-.081,.124),timber,OAK_X,.025)
        if cloth:
            # 布盖上方与正面下摆分开落色，铜箍压在帆布外。
            m.board((0,0,h-.082),(w+.037,d+.029,.164),TEAL,CLOTH,.059)
            for s in (-1,1):
                m.board((0,s*b,h-.162),(w-.118,.056,.237),'21706c',CLOTH,.028)
                m.board((0,s*(b+.019),h-.272),(w-.102,.051,.047),LIGHT,BRASS,.018)
                x=s*w*.268
                m.board((x,-b-.012,h*.51),(.129,.073,h*.925),STRAP,CLOTH,.018)
                m.board((x,-b-.046,h*.553),(.162,.045,.177),GOLD,BRASS,.024)
                m.board((x,-b-.061,h*.553),(.111,.042,.12),STRAP,CLOTH,.017)
                m.fastener((x,-b-.084,h*.553),.018)
                m.board((x,0,h-.006),(.127,d+.05,.05),STRAP,CLOTH,.014)
                m.board((x,b-.002,h*.513),(.119,.063,h*.947),STRAP,CLOTH,.013)
            m.board((0,-b-.038,h-.221),(.333,.064,.242),DARK,IRON,.034)
            m.board((0,-b-.067,h-.221),(.241,.042,.176),GILT,BRASS,.032)
            m.fastener((0,-b-.085,h-.235),.046)
        else:
            for x in (-a*.626,a*.626):
                m.board((x,0,.037),(.134,d+.069,.074),OAK,OAK_Y,.022)


def crates():
    m=Kit('Obstacle_CrateStack')
    trunk(m,(0,0,0),(1.562,1.282,1.207))
    trunk(m,(.028,.047,1.153),(1.411,1.119,1.028),True)
    # 框体两侧伸至原占地边界，前后铁滑橇控制深度。
    for s in (-1,1):
        m.board((s*.741,0,.078),(.118,1.4,.156),IRON_DARK,IRON,.029)
    m.board((0,-.599,1.134),(1.318,.071,.343),RED,CLOTH,.037)
    turn_out(m,-.649,1.132,.439,.673)
    crest(m,(0,-.606,1.177),.375,BLOCK)
    return m


def cask(m,origin,axis,length,r,sideways=False):
    """桶身中段起鼓，深色窄槽和宽浅亮面交替。箍带按每一段对应的直径切削。"""
    u,v,w=axes(axis)
    o=V(origin)
    n=16
    shape=((0,.794),(.138,.868),(.5,1),(.862,.868),(1,.794))
    pts=[];colors=[];faces=[]
    palette=[m.rng.choice(('b85b30','e58446','c47340','9b4c32','c96437'))for i in range(n)]
    for k,(d,radius) in enumerate(shape):
        for j in range(n):
            for frac,fac,c in ((0,1,palette[j]),(.906,1,palette[j]),(.944,.984,DARK)):
                a=TAU*(j+frac)/n
                pts.append(o+w*(d*length)+(u*cos(a)+v*sin(a))*r*radius*fac)
                colors.append(c)
        if k:
            base=(k-1)*3*n
            for j in range(3*n):
                a=base+j;b=base+(j+1)%(3*n)
                faces.append((a,b,b+3*n,a+3*n))
    faces.extend((tuple(reversed(range(3*n))),tuple(range(len(pts)-3*n,len(pts)))))
    m.patch(pts,faces,colors,OAK_Y if sideways else OAK_Z)

    def rim(t):
        return .794+.074*t/.138 if t<.138 else .868+.132*(t-.138)/.362
    for s in (-1,1):
        for j,(center,half) in enumerate(((.069,.051),(.281,.036))):
            a,b=center-half,center+half
            if s>0:a,b=1.-b,1.-a
            d0,d1=length*a,length*b
            r0,r1=r*rim(min(a,1.-a)),r*rim(min(b,1.-b))
            border=GILT if j else INK
            # 外圈反光压边与桶箍内侧同一封闭截面，不使用重叠圆柱。
            m.lathe(o,w,[(d0,r0+.019),(d1,r1+.018),(d1,r1-.028),(d0,r0-.029)],
                    [border,GOLD if j else STEEL,INK,DARK],BRASS if j else IRON,n,loop=True)
            if j:continue
            for k in range(8):
                direction=u*cos(k*pi/4)+v*sin(k*pi/4)
                center=o+direction*((r0+r1)*.5+.014)+w*((d0+d1)*.5)
                m.fastener(center,.017,direction)
    if not sideways:
        m.pin(o+Z*(length-.038),o+Z*(length+.009),r*.791,WOOD,OAK_X,n)
    else:
        m.pin(o+Y*.026,o-Y*.026,r*.781,'da8940',OAK_Z,16)
        for x in (-.207,.207):
            m.board((x,o.y-.024,o.z),(.018,.012,.583),CEDAR,OAK_Z,0)


def barrels():
    m=Kit('Obstacle_Barrels')
    for s in (-1,1):
        # 两只竖桶落地。顶层横桶用前后两根木枕及四个楔块防滚。
        cask(m,(s*.404,0,0),Z,1.141,.396)
        m.board((0,s*.431,1.122),(1.51,.152,.166),CEDAR,OAK_X,.021)
        for j in (-1,1):
            x=j*.514
            m.beam((x,s*.427,1.164),(x*.768,s*.427,1.423),.128,HONEY,OAK_Z,.108,.027)
            m.fastener((x*.887,s*.482,1.303),.021,s*Y)
    for x in (-.62,.62):
        m.board((x,0,1.066),(.14,1.3,.129),IRON_DARK,IRON,.023)
        for s in (-1,1):
            m.board((x,s*.492,1.057),(.161,.134,.133),GILT,BRASS,.022)
    cask(m,(0,-.516,1.687),Y,1.126,.513,True)
    m.board((0,-.503,1.283),(.94,.071,.139),RED,CLOTH,.022)
    crest(m,(0,-.517,1.675),.395,BLOCK)
    return m
