"""斜坡按实际接触面取高。金色麦捆使用横纹、束腰和独立的碎麦穗。"""
from markers import *


def ramp():
    m=Kit('Obstacle_WoodenRamp')
    # 1.6 × 3.8 米，起坡点为 z=0，坡顶为 z=1.85。
    # Unity 的 RampCollider 沿 X 轴倾斜，上表面恰好经过这两个端点。
    def step(x,y,inset=0):
        return V((x,y,(y+1.9)*(1.85/3.8)-inset))
    def inlay(verts,inset,col,kind,thickness=.022):
        pts=[step(x,y,inset) for x,y in verts]
        m.carving(pts,-Z*thickness,col,kind)
    def strip(x,y0,y1,w,inset,c,k,thickness=.022):
        inlay([(x-w*.5,y0),(x+w*.5,y0),(x+w*.5,y1),(x-w*.5,y1)],
              inset,c,k,thickness)
    # 实心三角芯承托有缝踏板。与入口相接的一块做成单独的尖楔，无倒台阶。
    m.carving([(-.711,-1.812,.001),(-.711,1.892,.001),(-.711,1.892,1.807)],1.422*X,DARK,OAK_Y)
    count=14
    y1=-1.9+3.8/count
    m.carving([(-.8,-1.9,0),(-.8,y1,0),step(-.8,y1,.003)],1.6*X,WOOD,OAK_X)
    for j in range(1,count):
        y0=-1.9+3.8*j/count+.007
        y1=-1.9+3.8*(j+1)/count-.003
        paint=m.rng.choice(('bd693b','da8147','b96133','c76d39'))
        strip(0,y0,y1,1.566,.017,paint,OAK_X,.057)
        strip(0,y0+.015,y0+.042,1.409,.013,'ef9951',OAK_X)
    for s in (-1,1):
        # 斜撑和端帽均在宽度预算内。外框上边线服从实际坡面，不额外抬高边缘。
        x=.726*s
        side=.739*s
        for y in (-.89,.49,1.76):
            h=step(0,y).z-.107
            m.board((x,y,h*.5),(.104,.143,h),HONEY,OAK_Z,.026)
            m.board((x,y,.117),(.136,.216,.209),INK,IRON,.023)
            m.fastener((s*.792,y,.117),.014,s*X)
        m.board((x,.075,.103),(.108,3.062,.143),WOOD,OAK_Y,.017)
        for a,b in ((-.91,.38),(.49,1.692)):
            m.beam((x,a,.115),(x,b,step(0,b).z-.133),.134,CEDAR,OAK_Z,.072,.023,normal=X)
        m.beam((side,-1.601,.064),(side,1.83,1.732),.122,INK,IRON,.102,.017,normal=X)
        strip(.693*s,-1.612,1.9,.214,0,BLUE,IRON,.046)
        strip(.691*s,-1.542,1.81,.086,-.006,GOLD,BRASS)
        for j in range(6):
            y=-1.331+.571*j
            strip(.696*s,y-.061,y+.061,.171,-.011,STEEL,IRON)
            normal=V((0,-1.85,3.8)).normalized()
            m.fastener(step(.695*s,y,-.011),.031,normal)
        # 暗底青铜包边，收束到坡顶横梁。
        m.board((s*.632,1.832,.857),(.15,.131,1.668),CEDAR,OAK_Z,.021)
    m.board((0,1.84,1.655),(1.536,.12,.196),OAK,OAK_X,.031)
    # 三道光羽沿斜面投放。金边之后只做釉色变化，不产生额外碰撞或光源。
    strip(0,-1.675,1.826,1.115,.011,'117371',CLOTH,.037)
    for s in (-1,1):
        strip(.518*s,-1.62,1.741,.022,.004,MINT,ENAMEL)
    for y in (-1.305,-.205,.895):
        def arrow(w,b,bow,thick,inset,col,kind):
            pts=[(-w,b),(-w,b+thick),(0,b+bow+thick),(w,b+thick),(w,b),
                 (w*.71,b),(0,b+bow*.77),(-w*.71,b)]
            inlay(pts,inset,col,kind)
        arrow(.477,y-.051,.533,.294,.002,'24bb9b',ENAMEL)
        arrow(.454,y+.015,.503,.238,-.004,'c4ffdc',JADE)
        inlay([(-.151,y+.033),(0,y+.152),(.151,y+.033),(0,y-.057)],-.003,GOLD,BRASS)
    return m


def straw_shell(m,xs,ys,zs,colors,kind,profile):
    # 斜切十二边形的下缘压平，使麦捆实际落在地上。每段略微鼓起。
    pts=[];faces=[];inks=[]
    n=len(profile)
    for i,(x,y,z) in enumerate(zip(xs,ys,zs)):
        for j,(a,b) in enumerate(profile):
            pts.append((x,a*y,.425+b*z))
            col=colors[i] if isinstance(colors,list) else colors
            inks.append(tone(col,.904+.109*b+.041*sin(j*1.73)))
            if i:
                k=(i-1)*n
                faces.append((k+j,k+(j+1)%n,k+(j+1)%n+n,k+j+n))
    faces.extend((tuple(reversed(range(n))),tuple(range(len(pts)-n,len(pts)))))
    m.patch(pts,faces,inks,kind)


def hay():
    m=Kit('Obstacle_HayBale')
    shape=((1.,-.322),(1,.391),(.823,.796),(.519,.972),(-.438,1),(-.804,.817),
           (-1,.266),(-1,-.41),(-.802,-.82),(-.491,-1),(.523,-1),(.861,-.79))
    straw_shell(m,[-.788,-.727,-.51,-.42,0,.421,.51,.74,.788],
                [.342,.442,.433,.418,.447,.415,.432,.441,.339],
                [.306,.388,.372,.353,.402,.346,.368,.388,.294],
                ['ef9833','ffd557','edab31','d9852c','ffd357','d5872b','eea430','ffd755','f5ac33'],
                STRAW,shape)
    # 一圈稻草头，外侧的细条以折面接入捆芯，避免单独悬空的碎片。
    for i in range(72):
        a=TAU*i/72
        u=V((0,cos(a),sin(a)))
        v=X.cross(u)
        s=m.rng.choice((-1,1))
        end=m.rng.uniform(.634,.792)*s
        col=m.rng.choice(('e19b27','ffd951','ffeb89','efb039','db812d'))
        center=V((0,0,.424))
        size=m.rng.uniform(.009,.026)
        # 椭圆扇面上取端点，并让几根麦秆探过束带。
        def p(x,r,b):
            return center+X*x+V((0,.452*r*u.y,.411*r*u.z))+v*b
        q0=p(end,.981,0)
        q1=p(.66*s,1.005,-size)
        q2=p(.451*s,.761,0)
        q3=p(.598*s,.987,size)
        m.panel([q0,q1,q2,q3],[IVORY,col,'b87326',col],STRAW,u)
    for s in (-1,1):
        # 草束外圈有绳、深色衬皮和双扣铜首。两道细绳搭在同一张切面上。
        x=.469*s
        straw_shell(m,[x-.096,x-.066,x+.066,x+.096],[.436,.463,.463,.436],[.363,.402,.402,.363],
                    [OAK,STRAP,STRAP,OAK],CLOTH,shape)
        for j in (-1,1):
            q=x+j*.048
            straw_shell(m,[q-.023,q,q+.023],[.442,.473,.442],[.378,.425,.378],
                        ['b88042','fff19b','b78044'],ROPE,shape)
        m.board((x,-.456,.427),(.189,.052,.223),GILT,BRASS,.036)
        m.board((x,-.475,.427),(.131,.041,.152),STRAP,CLOTH,.024)
        m.fastener((x,-.49202,.427),.015)
        m.lathe((s*.788,0,.421),s*X,[(-.013,.257),(.006,.245)],'cd7a2e',STRAW,12)
        # 剖面绕线顺着束腰旋向排布，露在捆外的折尖留出麦秆轮廓。
        for j in range(11):
            a=j*TAU/11
            v=Y*cos(a)+Z*sin(a)
            t=X.cross(v)*s
            q=V((s*.8,.013,.425))
            m.panel([q+v*.094-X*.009*s,q+v*.13+t*.046,q+v*.289+t*.082,
                     q+v*.242+t*.027],['bb7233','df903d','ffd670','f8bd41'],STRAW,X*s)
        for k in range(11):
            q=V((s*(.577+.014*k),-.291+.064*(k%5),.501+.045*(k%3)))
            tip=V((s*(.695+.008*k),-.409+.091*(k%5),.792+.008*(k%4)))
            m.panel([q,tip+X*(s*.021),tip+Z*.033,q-X*(.036*s)],
                    ['b57a24','f5bd32','ffdc63','be6922'],STRAW,V((0,-1,1)))
    # 中央为金色跳跃封签，捆扎条沿正面横向压紧。
    m.board((0,-.426,.425),(1.242,.026,.105),WOOD,CLOTH,.017)
    crest(m,(0,-.433,.425),.306,JUMP)
    m.board((0,.43,.425),(1.113,.14,.118),'c49142',ROPE,.016)
    return m
