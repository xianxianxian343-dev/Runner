"""驿站的货车与双轴旅行车。前灯、篷面、轮辐、缎带和捆好的织物均在本文件中建模。"""
from freight import *


def wheel_pair(m):
    """一个整体网格对应现有的一个旋转节点。轴心在原点，所有部件的旋转半径均在 42 厘米内。"""
    m.pin(-.726*X,.726*X,.056,IRON_DARK,IRON,10)
    for s in (-1,1):
        axle=X*s
        origin=axle*.658
        # 轮辋采用空心截面。行进时可以透过八根轮辐看到后方。
        m.lathe(origin,axle,[(-.069,.391),(-.055,.42),(.061,.42),(.078,.399),
                (.079,.362),(.054,.327),(-.052,.327),(-.071,.346)],
                [INK,STEEL,STEEL,IRON_DARK,OAK,WOOD,DARK,INK],IRON,16,loop=True)
        m.lathe(origin,axle,[(.069,.385),(.084,.379),(.084,.354),(.068,.346)],
                [GILT,LIGHT,GOLD,GILT],BRASS,16,loop=True)
        for k in range(8):
            d=Y*cos(k*pi/4)+Z*sin(k*pi/4)
            m.beam(origin+d*.086,origin+d*.363,.051,HONEY,OAK_X,.061,.009,axle)
            m.fastener(origin+axle*.083+d*.36,.014,axle)
        m.lathe(origin,axle,[(-.088,.096),(-.042,.125),(.037,.125),(.104,.108),
                (.127,.087)],[INK,INK,WOOD,IRON_DARK,STEEL],IRON,10)
        m.pin(origin+axle*.115,axle*.797,.073,GOLD,BRASS,8,.061)
        m.pin(axle*.792,axle*.8,.033,INK,IRON,6)


def wheels(suffix):
    m=Kit('Wheels_'+suffix)
    wheel_pair(m)
    return m


def bedding(m,x,z,r,hue,edge):
    """卷起的驼绒地毯。绳箍贴着布卷，筒口用深浅相间的同心纹区分卷边和内芯。"""
    o=V((x,-1.291+x*.329,z))
    m.lathe(o,Y,[(0,r*.92),(.047,r*.991),(.34,r),(1.413,r*.985),(2.008,r),
            (2.05,r*.946)], [edge,hue,tone(hue,1.082),hue,hue,edge],CLOTH,12)
    for d in (.117,.688,1.784):
        strap=GOLD if d==.117 else STRAP
        gap=.021 if d==.117 else .039
        m.lathe(o,Y,[(d-gap,r*1.028),(d+gap,r*1.028),(d+gap,r*.952),(d-gap,r*.952)],
                strap,BRASS if d==.117 else ROPE,12,loop=True)
    for k in range(5):
        a=o-Y*(k*.009)
        col=[hue,edge,tone(hue,.816),hue,DARK][k]
        m.pin(a+Y*.011,a-Y*.009,r*(.81-.17*k),col,CLOTH,12 if k<3 else 8)


def cart():
    m=Kit('Obstacle_Cart')
    with m.at((0,-.372,.42)):
        wheel_pair(m)
    # 旧碰撞盒的中心偏向车头，后方 64 厘米只安排车辕。车脚和轮子都接触地面。
    for s in (-1,1):
        x=s*.428
        m.board((x,-.284,.526),(.149,2.312,.214),CEDAR,OAK_Y,.027)
        m.board((x,-1.231,.258),(.115,.144,.508),WOOD,OAK_Z,.018)
        m.board((x,-1.231,.052),(.168,.171,.104),IRON_DARK,IRON,.022)
        m.board((x,.91,.617),(.104,1.38,.113),HONEY,OAK_Y,.022)
        m.board((x,1.397,.623),(.121,.365,.129),STRAP,ROPE,.017)
        m.board((x,1.228,.623),(.129,.046,.136),GILT,BRASS,.015)
    m.board((0,-.281,.697),(1.123,2.339,.251),OAK,OAK_Y,.043)
    m.board((0,-.271,.879),(1.43,2.364,.145),DARK,OAK_Y,.031)
    m.board((0,-.27,1.229),(1.171,2.132,.632),'722f2d',CLOTH,.117)
    for s in (-1,1):
        x=s*.661
        for height,col in ((.984,HONEY),(1.168,WOOD),(1.362,HONEY)):
            m.board((x,-.284,height),(.112,2.348,.173),col,OAK_Y,.019)
        for y in (-1.292,-.189,.772):
            m.board((x,y,1.146),(.171,.125,.627),CEDAR,OAK_Z,.021)
            m.board((x,y,1.352),(.19,.142,.139),INK,IRON,.025)
            m.fastener((s*.755,y,1.352),.023,X*s)
        m.board((x,-.276,1.443),(.172,2.346,.086),HONEY,OAK_Y,.012)
    for s in (-1,1):
        edge=-1.439 if s<0 else .856
        for height,col in ((.814,CEDAR),(1.001,HONEY),(1.195,WOOD),(1.391,HONEY)):
            m.board((0,edge,height),(1.484,.119,.18),col,OAK_X,.028)
        for t in (-1,1):
            m.board((t*.63,edge+s*.052,1.124),(.109,.084,.738),IRON_DARK,IRON,.036)
            for z in (1.372,.874):
                m.fastener((t*.63,edge+s*.091,z),.025,s*Y)
    m.board((0,-1.516,.683),(1.297,.168,.162),IRON_DARK,IRON,.033)
    m.board((0,-1.472,1.101),(1.332,.076,.395),RED,CLOTH,.047)
    turn_out(m,-1.529,1.109,.475,.653)
    crest(m,(0,-1.508,1.132),.365,BLOCK)
    for s in (-1,1):
        bedding(m,s*.306,1.545,.268,'de5540' if s<0 else '307b89',IVORY)
    bedding(m,0,1.889,.198,'d69541',IVORY)
    # 在最高的滚边略低处用绕绳交叉拢紧地毯。
    for s in (-1,1):
        m.beam((s*.649,-.168,1.394),(s*.11,-.168,2.064),.047,STRAP,ROPE,.088,.01)
    m.board((0,-.168,2.071),(.258,.099,.058),STRAP,ROPE,.018)
    return m


def awning(m):
    """雨篷的起伏由两道铜梁之间的垂度控制。正面徽章和侧面流苏投射实际几何阴影。"""
    def arch(radius,lift):
        return [(cos(i*pi/12)*radius,1.781+sin(i*pi/12)*lift) for i in range(13)]
    pts=[];colors=[];faces=[]
    for j,y in enumerate((-1.961,-1.914,-1.497,-.969,-.537,-.021,.452,.969,1.398,1.916,1.98)):
        crestline=((j&1) or j==0 or j==10)
        for i,(x,z) in enumerate(arch(.723 if crestline else .71,.486 if crestline else .461)):
            pts.append((x,y,z))
            colors.append(mix(TEAL,'35b4a8',sin(pi*i/12)*(.78 if crestline else .93)))
        if j:
            a=13*(j-1)
            faces.extend((a+i,a+i+1,a+i+14,a+i+13) for i in range(12))
            faces.append((a+12,a,a+13,a+25))
    faces.extend((tuple(reversed(range(13))),tuple(range(len(pts)-13,len(pts)))))
    # 正面的圆弧点列从右向左，正面法线朝 -Y，背面反向，侧向四边形同样反向。
    m.patch(pts,[f[::-1]for f in faces],colors,CLOTH)

    for j,y in enumerate((-1.922,-.968,-.023,.968,1.918)):
        width=.102 if j in (0,4) else .069
        c=LIGHT if j in (0,4) else STRAP
        section=[(x,z if z>1.785 else 1.767) for x,z in arch(.759,.519)+arch(.686,.438)[::-1]]
        m.carving([(x,y-width*.5,z)for x,z in section],Y*width,c,BRASS if j in (0,4) else ROPE)
    for s in (-1,1):
        x=s*.708
        m.board((x,0,1.77),(.104,3.976,.113),INK,IRON,.029)
        m.board((x,0,1.738),(.096,3.951,.039),LIGHT,BRASS,.009)
        for j in range(8):
            y=(j-3.5)*.478
            # 顺着篷边落下的布檐。每隔一片做浅色织边。
            shape=((-1,.043),(-.964,-.103),(-.64,-.142),(0,-.189),(.64,-.142),(.964,-.103),(1,.043))
            m.carving([(s*.749,y+a*.235,1.698+b)for a,b in shape],-s*X*.103,
                      WIND if j&1 else TEAL,CLOTH)
            m.fastener((s*.748,y,1.579),.019,s*X)
    # 四角铜星与双翅在车篷前后盖上，沿纵向有真实的挤出厚度。
    for face in (-1,1):
        y=-1.985 if face<0 else 2.002
        m.carving([(a,y,2.008+b)for a,b in ((0,.189),(.041,.043),(.166,0),(.041,-.04),
                   (0,-.18),(-.041,-.04),(-.166,0),(-.041,.043))],-Y*face*.041,IVORY,ICON)
        for s in (-1,1):
            for k in range(2):
                dx=.027*k
                m.carving([(s*(a-dx),y,2.008+b-.095*k) for a,b in
                       ((.166,.038),(.424,.113),(.493,.096),(.351,.008),(.128,-.042))],
                       -Y*face*.038,GOLD,BRASS)


def lantern(m,x):
    """车灯有六片琥珀玻璃和深色灯罩。发光走同一材质的 LAMP 分支，不实例化点光源。"""
    with m.at((x,-1.967,.828)):
        m.board((0,.066,.003),(.172,.128,.293),INK,IRON,.023)
        m.lathe((0,0,0),Z,[(-.111,.071),(-.069,.093),(.081,.105),(.127,.079)],
                ['ef8039','ffd96e','fff9c0','fff4a8'],LAMP,6,pi/6)
        m.lathe((0,0,0),Z,[(-.178,.027),(-.123,.108),(-.088,.095)],[GOLD,GILT,INK],BRASS,6,pi/6)
        m.lathe((0,0,0),Z,[(.099,.133),(.127,.129),(.201,.057),(.219,.033)],
                [GOLD,INK,STEEL,GILT],IRON,6,pi/6)
        for j in range(6):
            d=X*cos(pi/6+j*pi/3)+Y*sin(pi/6+j*pi/3)
            m.pin(d*.086-Z*.095,d*.108+Z*.111,.009,IRON_DARK,IRON,5)


def carriage():
    """双轴驿车。轮子扫过的范围内，车体只占中央宽 1.10 米，避让轮辐与轮缘。"""
    m=Kit('Obstacle_MovingCarriage')
    for s in (-1,1):
        x=s*.426
        m.board((x,0,.473),(.147,3.828,.266),DARK,OAK_Y,.026)
        for end in (-1,1):
            m.board((x,end*1.25,.49),(.209,.329,.24),IRON_DARK,IRON,.029)
            m.board((x,end*1.908,.537),(.176,.244,.176),INK,IRON,.024)
    m.board((0,.004,.711),(1.092,3.781,.387),CEDAR,OAK_Y,.081)
    m.board((0,.002,1.373),(1.297,3.716,1.021),DARK,OAK_Z,.054)
    for s in (-1,1):
        # 车窗在深蓝木框内。玻璃上下两道色块区分倒影和内侧暖光。
        x=s*.661
        for j in range(4):
            y=(j-1.5)*.932
            m.board((x,y,1.377),(.077,.904,.791),TEAL,ENAMEL,.026)
            m.board((s*.693,y,1.376),(.052,.713,.48),INK,IRON,.079)
            m.board((s*.708,y,1.389),(.042,.629,.421),'4482a2',ENAMEL,.071)
            m.board((s*.716,y,1.241),(.038,.615,.109),'87bec4',ENAMEL,.023)
            m.board((s*.736,y,1.401),(.036,.031,.452),HONEY,OAK_Z,.008)
            m.board((s*.719,y,1.123),(.059,.747,.063),HONEY,OAK_Y,.013)
        for j in range(5):
            y=(j-2)*.934
            m.board((s*.687,y,1.362),(.117,.118,.871),CEDAR,OAK_Z,.021)
            m.board((s*.693,y,1.084),(.125,.147,.177),INK,IRON,.029)
            m.fastener((s*.752,y,1.113),.014,X*s)
        m.board((s*.678,.001,.957),(.141,3.919,.172),HONEY,OAK_Y,.027)
        m.board((s*.704,.025,.889),(.108,3.852,.058),GOLD,BRASS,.011)
        # 车桥外的金属包角与车头护板宽于底盘，不进入轮子运动区。
        m.board((0,s*1.906,.592),(1.406,.272,.159),IRON_DARK,IRON,.037)
        m.board((0,s*1.986,.58),(1.302,.228,.086),GILT,BRASS,.021)

    for s in (-1,1):
        y=s*1.878
        m.board((0,y,1.316),(1.374,.107,1.014),TEAL,CLOTH,.076)
        for j in range(3):
            x=.418*(j-1)
            m.board((x,y+s*.041,1.533),(.389,.056,.391),HONEY,OAK_Z,.042)
            m.board((x,y+s*.065,1.542),(.311,.041,.352),BLUE,ENAMEL,.029)
            m.board((x,y+s*.079,1.555),(.255,.036,.302),'81baca',ENAMEL,.024)
            m.board((x,y+s*.091,1.553),(.026,.035,.313),WOOD,OAK_Z,.007)
        m.board((0,s*1.978,1.768),(1.441,.089,.114),CEDAR,OAK_X,.026)
        m.board((0,s*1.977,1.701),(1.409,.071,.057),LIGHT,BRASS,.016)
        m.board((0,s*1.937,1.057),(1.413,.085,.618),WOOD,OAK_X,.053)
        m.board((0,s*1.909,.771),(1.417,.129,.122),CEDAR,OAK_X,.019)
    # 正面警示牌与双灯。这是唯一会主动迎向角色的车，所有静态货物均无灯。
    m.board((0,-1.966,1.244),(1.371,.093,.367),RED,CLOTH,.052)
    turn_out(m,-2.031,1.244,.503)
    crest(m,(0,-2.006,1.235),.369,BLOCK)
    for s in (-1,1):
        lantern(m,s*.531)
        m.board((s*.46,1.979,1.024),(.127,.064,.652),STRAP,ROPE,.019)
        m.fastener((s*.46,2.008,1.201),.028,Y)
    awning(m)
    return m
