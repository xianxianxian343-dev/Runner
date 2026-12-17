"""四种动作使用不同轮廓。木栏跳起、横梁翻滚、整车绕行，青色路板沿坡面加速。"""
from atelier import *

JUMP,ROLL,BLOCK=range(3)


def feather(m,center,span,rise,weight,col,style=ICON):
    # 轮廓本身表现方向。两端回折，缩小时不会与跑道上的星币融在一起。
    x,y,z=center
    edge=1 if rise>0 else -1
    m.carving([(x+u*span,y,z+edge*v) for u,v in
              ((-1,0),(-.96,weight*.65),(0,abs(rise)+weight),(.96,weight*.65),(1,0),
               (.57,.023),(0,abs(rise)*.82),(-.57,.023))],Y*.059,col,style)


def crest(m,point,r,action):
    """嵌在木栏上的珐琅扣。铜边投出暗线，中心的彩漆在树荫下也保留亮度。"""
    hue,bg,glow=((GRAIN,'703321','fff9cf'),(SKY,'152e60','dcffff'),(SCARLET,'9a1b2d','fff5d9'))[action]
    with m.at(point,scale=r):
        # 四角微收的八边金框，中心由深至浅分成内圈和外圈。
        n=8
        m.lathe((0,0,0),-Y,[(-.177,.893),(-.009,1.072),(.042,1.024)],
                [INK,INK,GILT],IRON,n)
        m.lathe((0,0,0),-Y,[(.027,1.009),(.082,1.008),(.125,.904)],
                [GILT,LIGHT,GOLD],BRASS,n)
        m.lathe((0,0,0),-Y,[(.091,.894),(.146,.858)],hue,ENAMEL,n)
        m.lathe((0,0,0),-Y,[(.125,.796),(.167,.765)],bg,ENAMEL,n)
        if action==BLOCK:
            for s in (-1,1):
                a=V((s*.418,-.187+s*.012,.418))
                b=V((-s*.418,-.187+s*.012,-.418))
                m.beam(a,b,.196,glow,ICON,.063,.053)
            m.board((0,-.222,0),(.187,.05,.187),IVORY,ICON,.066)
        else:
            sign=1 if action==JUMP else -1
            feather(m,(0,-.214,-.455*sign),.547,.266*sign,.147,hue)
            feather(m,(0,-.205,-.075*sign),.635,.334*sign,.238,glow)
        for s in (-1,1):
            m.fastener((s*.94,-.111,0),.048)


def flank(m,center,width,height,action):
    """星币遮住中央徽章时，玩家仍能从两端判读动作。"""
    x,y,z=center
    up=action==JUMP
    direction=1 if up else -1
    edge,field,light,tint=(GRAIN,'502323','fffadc','ffb837') if up else (SKY,'10264d','e3ffff','63d9ff')
    def layer(shape,back,thick,color,finish,ratio=1):
        # 上下翻转标牌、包边与双羽，让玩家在弱光中也能凭轮廓区分动作。
        m.carving([(x+width*.5*u*ratio,y+back,z+direction*height*.5*v*ratio)
                   for u,v in shape],Y*thick,color,finish)
    silhouette=((-1,-.82),(-1,.508),(0,1),(1,.508),(1,-.82),(.81,-1),(-.81,-1))
    # 外沿接合横梁，釉面和铜圈各自错开，不在同一平面重叠。
    layer(silhouette,.033,.056,INK,IRON)
    layer(silhouette,.023,.017,edge,ENAMEL,.948)
    layer(silhouette,.013,.017,field,ENAMEL,.878)
    # 上下两笔都要能独立表达方向，主笔较亮，辅笔保留原有动作配色。
    for v,c in ((.731,light),(.075,tint)):
        layer(((-.768,v-.756),(-.768,v-.424),(0,v),(.768,v-.424),
               (.768,v-.756),(0,v-.357)),0,.019,c,ICON)


def barricade(wide=False):
    label='WideLowBarrier' if wide else 'LowBarricade'
    m=Kit('Obstacle_'+label)
    r=1.8 if wide else .80
    depth=.55 if wide else .5
    for s in (-1,1):
        x=s*(r-.117)
        # 木支脚之间留出视线，板面顶部就是 85 厘米的跳跃高度。
        m.board((x,0,.061),(.206,depth,.122),IRON_DARK,IRON,.047)
        m.board((x,0,.134),(.154,.316,.078),GILT,BRASS,.026)
        m.board((x,.042,.441),(.115,.157,.781),CEDAR,OAK_Z,.021)
        m.board((x,.029,.798),(.187,.208,.085),STEEL,IRON,.035)
        m.board((x,.029,.837),(.15,.17,.026),LIGHT,BRASS,.016)
        for t in (-1,1):
            m.beam((x,t*(depth*.5-.044),.097),(x,.038,.392),.071,DARK,OAK_Z,.073,normal=X)
    # 后面是整幅承力横梁，金漆告示板压在前面。
    m.board((0,.103,.431),(2*r-.14,.082,.206),OAK,OAK_X,.027)
    for z,h in ((.274,.154),(.598,.328)):
        m.board((0,-.085,z),(r*2,.117,h),DARK,OAK_X,.047)
        m.board((0,-.143,z),(r*2-.085,.048,h-.032),HONEY if z<.4 else GRAIN,OAK_X,.021)
        if z>.4:
            m.board((0,-.166,z),(r*2-.153,.029,.225),'943f26',ENAMEL,.018)
        for s in (-1,1):
            x=(r-.092)*s
            m.board((x,-.162,z),(.136,.067,h+.007),IRON_DARK,IRON,.022)
    # 两道矮栏的每一道都独立保留左右箭头，换道途中至少能看见一侧。
    for lane in ((-1,1) if wide else (0,)):
        for s in (-1,1):
            flank(m,(lane+s*.569,-.244,.495),.424,.590,JUMP)
    if wide:
        for s in (-1,1):
            x=s
            m.board((x,.036,.44),(.106,.104,.63),CEDAR,OAK_Z,.021)
            crest(m,(x,-.181,.486),.297,JUMP)
        # 双车道共用贯通的横梁，中间不立脚。
        m.board((0,-.17,.45),(.168,.072,.552),STEEL,IRON,.046)
        for z in (.253,.674):m.fastener((0,-.211,z),.032)
    else:
        crest(m,(0,-.176,.471),.329,JUMP)
    return m


def overhead():
    m=Kit('Obstacle_OverheadBeam')
    for s in (-1,1):
        x=.756*s
        # 门柱只占两侧。正中通行口低沿和 BoxCollider 下沿同为 1.25 米。
        m.board((x,0,.121),(.238,.556,.242),'8e8591',IRON,.039)
        m.board((x,0,.222),(.222,.492,.088),BLUE,IRON,.019)
        m.board((x,0,.274),(.214,.376,.044),GILT,BRASS,.017)
        m.board((x,0,1.257),(.147,.249,2.097),CEDAR,OAK_Z,.022)
        m.board((x,-.117,.81),(.094,.043,1.114),BLUE,ENAMEL,.024)
        for z in (.38,1.156,2.158):
            m.board((x,-.013,z),(.188,.281,.1),INK,IRON,.018)
            m.fastener((x,-.154,z),.027)
        m.board((x,0,2.302),(.205,.306,.279),BLUE,IRON,.033)
        m.lathe((x,0,2.421),Z,[(-.024,.094),(.013,.117),(.056,.073),(.129,.033)],GOLD,BRASS,8)
    m.board((0,.018,1.776),(1.48,.201,.913),OAK,OAK_X,.046)
    m.board((0,-.051,1.439),(1.71,.281,.344),DARK,OAK_X,.061)
    m.board((0,-.129,1.736),(1.684,.146,.886),NAVY,CLOTH,.053)
    m.board((0,-.152,1.279),(1.668,.174,.058),LIGHT,BRASS,.026)
    m.board((0,-.11,2.212),(1.733,.363,.139),BLUE,ENAMEL,.059)
    m.board((0,-.129,2.287),(1.713,.303,.055),GOLD,BRASS,.018)
    # 向下的羽片保留在上梁范围内，翻滚净高仍由原浅色包边控制。
    for s in (-1,1):
        flank(m,(s*.664,-.282,1.726),.389,.793,ROLL)
    crest(m,(0,-.192,1.717),.431,ROLL)
    # 短篷向后收回。七块釉瓦交错压低，板缝不会落在同一个平面内。
    for i in range(7):
        x=(i-3)*.25
        c=BLUE if i%2 else '31659d'
        h=(i%2)*.007
        m.carving([(x-.125,-.300,2.273-h),(x+.125,-.300,2.273-h),
                   (x+.125,.262,2.459-h),(x-.125,.262,2.459-h)],-Z*.033,c,ENAMEL)
    m.board((0,.261,2.433),(1.736,.078,.109),INK,IRON,.023)
    return m
