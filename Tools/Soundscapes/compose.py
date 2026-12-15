"""风起蒙德 · 四种无缝声音环境。Python 3.10+、NumPy、含 libvorbis 的 FFmpeg。

原料为生成的随机噪声、微粒、衰减共振与手画的频率轨迹，不读取任何外部录音。
同一场景固定随机种子，素材写在工程 Assets/Audio/Soundscapes 下。
"""
from pathlib import Path
import argparse
import math
import re
import subprocess
import numpy as np

RATE = 48000
TAU = 2 * np.pi
# 名称 → 随机种子、2048 帧的块数。各区周期错开，避免短时间重听同一句鸟叫。
SCENES = {"Lake": (1275, 900), "City": (3107, 768), "Forest": (9251, 960), "Ruins": (5944, 840)}
DEFAULT = Path(__file__).resolve().parents[2] / "Assets" / "Audio" / "Soundscapes"

# 对数频率的谱包络，每对为 Hz 和相对 dB。低频底噪优先留在中央，高处枝叶和水沫向两边打开。
AIR = (18,-72, 46,-12, 85,0, 156,-3, 270,-7, 570,-17, 1150,-25, 2600,-34, 7300,-53, 14500,-80)
BREEZE = (55,-60, 145,-20, 265,-6, 480,0, 720,-4, 1070,-7, 2130,-14, 4250,-23, 7600,-37, 12300,-68)
CROWN = (95,-70, 300,-23, 640,-10, 875,-9, 1360,-4, 1780,-6, 2550,-2, 3200,-4, 4350,-5, 7500,-10, 11000,-25, 16000,-65)
LEAF = (240,-80, 710,-16, 1200,-7, 1830,-5, 3450,-2, 4260,-6, 6200,-1, 8300,-6, 12000,-15, 16200,-70)
WATER = (65,-62, 130,-23, 275,-6, 370,0, 555,-3, 745,-7, 1045,-8, 2080,-13, 3630,-20, 6300,-31, 12200,-69)
FOAM = (96,-75, 420,-24, 750,-10, 1120,-3, 1660,-2, 2800,-7, 4280,-5, 6700,-10, 10600,-19, 15400,-68)
CLOTH = (46,-65, 119,-13, 235,0, 422,-3, 570,-9, 835,-8, 1390,-12, 2790,-22, 5450,-31, 11000,-80)
STONE = (165,-73, 375,-20, 675,-8, 1030,-10, 1720,-3, 2460,-7, 3490,-4, 5770,-8, 8450,-16, 13450,-60)


def rms(x):
    return float(np.sqrt(np.mean(x*x, dtype=np.float64)))


def unit(x):
    return x/max(1e-10, rms(x))


def seconds(t):
    return np.arange(round(t*RATE), dtype=np.float32)/RATE


def smooth(x):
    q = np.clip(x, 0, 1)
    return q*q*(3-2*q)


def arc(p, a=1., b=1.):
    """归一化单峰曲线。a、b 控制不对称的起落时间，两端自然回到零。"""
    peak = a/(a+b)
    return (p/peak)**a * ((1-p)/(1-peak))**b


class Landscape:
    def __init__(self, name):
        seed, blocks = SCENES[name]
        self.rng = np.random.default_rng(seed)
        self.r = self.rng.uniform
        self.n = blocks * 2048
        self.duration = self.n/RATE
        self.mix = np.zeros((2,self.n), np.float32)
        self.band = np.log(np.maximum(1, np.arange(self.n//2+1, dtype=np.float32)*RATE/self.n))

    def noise(self, shape, n=None):
        """在整圈的频域中造底声，使首尾和任意相邻两帧具有相同统计性质。"""
        size = self.n if n is None else max(512,1 << (int(n)-1).bit_length())
        freqs = self.band if n is None else np.log(np.maximum(1, np.arange(size//2+1, dtype=np.float32)*RATE/size))
        db = np.interp(freqs, np.log(shape[0::2]), shape[1::2]).astype(np.float32)
        z = self.rng.standard_normal((len(db), 2),dtype=np.float32).view(np.complex64).ravel()
        z *= 10**(db/20)
        z[0] = z[-1] = 0
        return unit(np.fft.irfft(z, n=size)[:n].astype(np.float32,copy=False))

    def motion(self, interval, n=None):
        """三次平滑的环形风速控制，避免低频调制产生固定的拍点。"""
        size = self.n if n is None else n
        count = max(3, round(size/(RATE*interval)))
        keys = self.r(-1,1,count).astype(np.float32)
        keys = np.append(keys,keys[0])
        phase = np.arange(size,dtype=np.float32)*(count/size)
        i = np.minimum(phase.astype(np.int32),count-1)
        u = smooth(phase-i.astype(np.float32))
        return keys[i]+(keys[i+1]-keys[i])*u

    def bed(self, curve, level, correlation, envelope, direction):
        """中侧声道构造扩散场。不同层的风速相关，左右响度和频谱并不相同。"""
        mid = self.noise(curve)*math.sqrt(.5+.5*correlation)
        side = self.noise(curve)*math.sqrt(.5-.5*correlation)
        self.mix[0] += (mid+side)*np.sqrt(1-direction)*(level*envelope)
        self.mix[1] += (mid-side)*np.sqrt(1+direction)*(level*envelope)

    def add(self, start, x, level, pan):
        """逐耳加入局部声源，最远端延迟约 0.6 毫秒。跨界的尾声绕回起点。"""
        pan = max(-.95,min(float(pan),.95))
        offset = round(start*RATE)
        for ch,sign in enumerate((-1,1)):
            dot = sign*pan
            at = (offset+round(max(0,-dot)*.00061*RATE)) % self.n
            source = x*(level*math.sqrt(1+dot))
            if dot < -.12 and len(x)>64:
                # 头部遮蔽削弱背离声源一侧的高频，保持正中过渡自然。
                source[1:-1] += (-dot*.24)*(source[2:]+source[:-2]-2*source[1:-1])
            span = min(self.n-at,len(x))
            self.mix[ch,at:at+span] += source[:span]
            if span<len(x):
                self.mix[ch,:len(x)-span] += source[span:]

    def brush(self, at, length, curve, level, pan, attack, fall, ripple=.2):
        t = seconds(length)
        envelope = arc(t/length,attack,fall)
        envelope *= 1 + ripple*self.motion(min(length/7,.058),len(t))
        self.add(at,self.noise(curve,len(t))*envelope,level,pan)

    def sky(self, bass, air, crown):
        """共同气流带动地面低风和高处树冠，高频在阵风中先后浮起。"""
        wind = 1+.31*self.motion(4.9)+.15*self.motion(1.27)
        self.bed(AIR,bass,.74,wind,.16*self.motion(5.7))
        self.bed(BREEZE,air,.32,wind*(1+.28*self.motion(2.53)),.32*self.motion(4.2))
        self.bed(CROWN,crown,.10,wind**1.2*(1+.36*self.motion(1.16)+.11*self.motion(.293)),.42*self.motion(3.31))

    def leaves(self, at, length, level, pan):
        """一小片树叶在不同步地翻转，近处夹有零星短促的叶缘摩擦。"""
        self.brush(at,length,CROWN,level,pan,1.12,1.93,.31)
        for j in range(round(19*length)):
            p = self.rng.beta(2.2,2.95)
            size = self.r(.024,.162)
            power = level*self.r(.09,.51)*arc(p,.4,.7)
            self.brush(at+p*length,size,LEAF,power,pan+self.r(-.27,.27),.58,1.77,.37)
            if j%5 == 1:
                self.brush(at+p*length+.025,size*.46,STONE,power*.61,pan,.25,2.2,.37)

    def wave(self, at, length, level, pan):
        """浪脚先抬起、随后卷出泡沫和回水；细泡随破裂体积变化产生短暂的上扫共鸣。"""
        self.brush(at,length,WATER,level,pan,1.36,2.84,.32)
        self.brush(at+length*.16,length*.74,FOAM,level*.47,pan*.84,.63,2.05,.43)
        self.brush(at+length*.46,length*.86,FOAM,level*.28,pan-.08,1.34,2.1,.51)
        for _ in range(round(168*length)):
            p = self.rng.beta(2,3)
            radius = math.exp(self.r(math.log(.00065),math.log(.0053)))
            frequency = 3.26/radius
            decay = self.r(1.7,6.8)/frequency
            t = seconds(min(.069,decay*5))
            phi = TAU*frequency*t*(1+self.r(-.013,.047)*t/decay)
            y = np.sin(phi)+.17*np.sin(2.06*phi) + .31*self.rng.standard_normal(len(t),dtype=np.float32)
            y *= np.exp(-t/decay)*smooth(t*frequency*1.3)*smooth(5-t/decay)
            power = level*self.r(.12,.94)*arc(p,.43,.86)
            self.add(at+(.12+.86*p)*length, y, power, pan+self.r(-.22,.22))


    def lap(self, at, length, level, pan):
        """水面小波碰到岸边，几簇短暂气泡在不同深度先后闭合。"""
        self.brush(at,length*.65,WATER,.34*level,pan,.78,2.54,.47)
        count = self.rng.integers(7,12)
        for _ in range(count):
            arrival = self.rng.beta(1.2,1.89)
            when = at+arrival*length
            power = self.r(.49,1.3)*level*(1-.46*arrival)
            side = pan+self.r(-.23,.23)
            f0 = math.exp(self.r(math.log(372),math.log(1510)))
            span = length*self.r(.112,.357)
            self.brush(when,span,WATER,power*.32,side,.37,2.69,.49)
            self.brush(when+.008,span*.75,FOAM,power*.23,side,.83,2.62,.38)
            for j in range(self.rng.integers(14,38)):
                u = self.rng.beta(1.13,1.91)
                f = min(4470,f0*math.exp(self.r(-.55,.65)+.43*u))
                decay = self.r(2.8,8.8)/f
                t = seconds(decay*5.5)
                phase = TAU*f*t*(1+self.r(-.022,.148)*(1-np.exp(-t/(decay*1.6))))
                bubble = np.sin(phase)+.11*np.sin(phase*1.94)
                bubble *= smooth(t*f*1.4)*np.exp(-t/decay)*smooth(5.5-t/decay)
                self.add(when+u*span,bubble,power*self.r(.13,.58),side+self.r(-.095,.095))


    def ripple(self, at, level, pan):
        """回水扫过岸边小石时，单个较大的气泡在较为安静的间隔里冒出。"""
        for k in range(self.rng.integers(5,17)):
            f0 = self.r(400,1390)
            decay = self.r(5.0,11.5)/f0
            t = seconds(decay*5)
            p = t/decay
            phi = TAU*f0*t*(1+self.r(.09,.27)*(1-np.exp(-p)))
            value = np.sin(phi)+.15*np.sin(1.97*phi+.45)
            value *= smooth(t*f0*.83)*np.exp(-p)*smooth(5-p)
            self.add(at,value,level*self.r(.37,1.18),pan+self.r(-.1,.1))
            at += self.r(.008,.076)

    def dove(self, at, pan):
        """低处檐下的鸽鸣，开头轻微卷舌，后半声压渐弱。"""
        for i,(pos,span,gain) in enumerate(((0,.19,.154),(.246,.54,.287),(.905,.24,.177))):
            t = seconds(span)
            p = t/span
            f0 = (328,368,302)[i]*self.r(.94,1.03)
            contour = f0*(.89+.17*arc(p,.9,1.27)+.017*self.motion(.024,len(p)))
            phase = TAU*np.cumsum(contour,dtype=np.float64)/RATE
            throat = np.sin(phase)+.31*np.sin(2*phase)+.11*np.sin(3*phase)
            sound = (throat+.12*self.noise(BREEZE,len(p)))*arc(p,.62,1.22)
            sound *= .91+.12*np.sin(TAU*t*27.7)*np.exp(-p*3.82)
            self.add(at+pos,sound.astype(np.float32),gain,pan)

    def bird(self, at, contour, length, level, pan, trill=0):
        """一枚短促的鸟鸣，手绘频率轨迹叠加气流、喉音颤动与轻微双声源偏差。"""
        t = seconds(length)
        u = t/length
        pitch = np.interp(u,np.linspace(0,1,len(contour)),contour).astype(np.float32)
        pitch *= 1+.012*self.motion(.006,len(t))+.007*np.sin(TAU*self.r(27,48)*t)
        phi = TAU*np.cumsum(pitch,dtype=np.float64)/RATE
        throat = np.sin(phi)+.17*np.sin(2*phi+.29)+.057*np.sin(3*phi+1.1)
        throat += .064*np.sin(1.008*phi + .3*np.sin(100*t))
        air = self.noise(CROWN,len(t))
        voice = .93 + .14*self.motion(.015,len(t))
        if trill:
            voice *= .46+.54*(.5+.5*np.sin(TAU*t*trill*(1-.055*u)))**2
        onset = smooth(u*12)*smooth((1-u)*6)
        sound = (throat*arc(u,.28,.51)*voice + .076*air)*onset
        self.add(at,sound.astype(np.float32),level,pan)

    def swallow(self, at, level, pan):
        self.bird(at,(2360,3180,3790,3610,2800),.101,level,pan)
        self.bird(at+.137,(2890,4110,3160,2550,2310),.159,level*.67,pan+.06,39)
        if self.r()>.4:
            self.bird(at+.38,(2430,2650,3520,2700),.087,level*.39,pan+.09)

    def thrush(self, at, level, pan):
        self.bird(at,(2030,2280,2560,2700,2500,2080,1930),.236,level,pan)
        self.bird(at+.306,(2790,2320,2760,3350,2630),.126,level*.76,pan-.02)
        self.bird(at+.448,(2950,2830,3310,3140,2560,1810),.227,level*.6,pan,47)

    def insects(self, at, length, level, pan):
        for _ in range(round(length*2.2)):
            p = self.r()
            t = seconds(self.r(.17,.62))
            f = self.r(3710,4170)
            sound = self.noise((1100,-62, f*.83,-18, f*.97,-6, f,0, f*1.03,-4,
                                f*1.29,-23, 7070,-20, 8590,-26, 10970,-55),len(t))
            trill = (.5+.5*np.sin(TAU*self.r(31,54)*t+.2*np.sin(t*68)))**2
            sound *= arc(t/(t[-1]+1/RATE),.86,1.14)*(.27+trill)
            self.add(at+length*p,sound,level*arc(p,.38,.45)*self.r(.45,1.4),pan+self.r(-.1,.1))

    def wings(self, at, level, side):
        """飞鸟掠过街角。每拍分上下两个扬程，展翅后间距逐渐拉开。"""
        for j in range(8):
            pos = j/7
            pan = side*(.9-1.78*pos)
            amp = level*(.26+.74*math.sin(np.pi*pos)**2)
            self.brush(at,.098,CLOTH,amp,pan,.93,2.9,.23)
            self.brush(at+.026,.06,CROWN,amp*.4,pan,.65,1.67,.32)
            self.brush(at+.081,.067,BREEZE,amp*.57,pan,1.7,.99,.24)
            at += .123+.065*pos+self.r(-.012,.015)

    def hollow(self, at, length, hz, width, level, pan):
        """用两股不相关的缓慢紊流激励石孔。共振随风压漂移，不形成稳定音高。"""
        t = seconds(length)
        u = t/length
        freq = hz*(1+.064*self.motion(.71,len(t))+.13*arc(u,1,2))
        phase = (TAU/RATE*np.cumsum(freq,dtype=np.float64)).astype(np.float32)
        curve = (1,0, width*.63,-1, width,-5, width*2,-12, width*5,-29, width*12,-56, 22000,-85)
        wave = self.noise(curve,len(t))*np.cos(phase)+self.noise(curve,len(t))*np.sin(phase)
        wave *= arc(u,self.r(1.1,2.5),self.r(1.2,2.9))*(1+.38*self.motion(.28,len(t)))
        self.add(at,wave,level,pan)

    def stones(self, at, level, pan):
        """小碎石滚下台阶，碰撞间隔不等，石质余振逐次变短。"""
        for k in range(6):
            size = self.r(.061,.134)
            t = seconds(size)
            a = t/size
            noise = self.noise(STONE,len(t))
            ring = 0
            for f in (560,1130,1620,2860,3910):
                ring += self.r(.1,.6)*np.sin(TAU*f*self.r(.87,1.08)*t)
            y = noise*np.exp(-a*18)+ring*np.exp(-a*7.8)
            y *= smooth(a*335)*smooth((1-a)*5)
            self.add(at,y,level*self.r(.65,1)*(.82**k),pan)
            self.brush(at,size*.52,LEAF,level*.18,pan,.36,1.93)
            at += self.r(.057,.198)*(.84**k)
            pan += .036

    def reflect(self, decay, wet):
        """环形卷积。石壁早反射和高频衰减更快的扩散尾声都自然延续到下一圈。"""
        t = seconds(decay+.15)
        result = np.zeros_like(self.mix)
        for ear in (0,1):
            tail = self.noise(BREEZE,len(t))*np.exp(-6.9*t/decay)
            tail += .62*self.noise(CROWN,len(t))*np.exp(-11.4*t/decay)
            tail *= smooth((t-.018)/.018)
            tail /= math.sqrt(np.sum(tail*tail))
            for j in range(7):
                delay = self.r(.009,.038)*(1+.43*j)
                tail[round(delay*RATE)] += self.r(.12,.39)*self.rng.choice((-1,1))
            signal = self.mix[ear]*.67 + self.mix[1-ear]*.33
            result[ear] = np.fft.irfft(np.fft.rfft(signal)*np.fft.rfft(tail,self.n),self.n)
        self.mix += result * (wet*rms(self.mix)/rms(result))

    def lake(self):
        self.sky(.148,.072,.033)
        self.bed(WATER,.062,.22,1+.36*self.motion(2.4),.27*self.motion(4.3))
        self.bed(FOAM,.021,.08,1+.39*self.motion(1.5),.45*self.motion(3.5))
        at = .4
        while at<self.duration:
            x = self.r(-.76,.76)
            length = self.r(1.15,2.51)
            self.wave(at,length,self.r(.116,.228),x)
            self.wave(at+.52,length*.61,.089,-x*.86)
            at += self.r(1.66,2.87)
        at = .19
        while at<self.duration:
            self.lap(at,self.r(.65,1.36),self.r(.143,.291),self.r(-.79,.79))
            at += self.r(.52,1.29)
        for x in (3.6,12.8,20.3,29.7,34.5):
            self.leaves(x,self.r(1.1,3.18),self.r(.052,.093),self.r(-.9,.9))
        self.swallow(4.01,.17,-.68)
        self.bird(14.2,(2210,3270,2850,1940),.139,.118,.37)
        self.bird(14.43,(2300,2940,2240),.092,.082,.4)
        self.wings(22.5,.151,1)
        self.swallow(23.46,.152,.52)
        self.thrush(32.06,.12,-.25)
        at = .29
        while at < self.duration:
            self.ripple(at,self.r(.10,.328),self.r(-.84,.84))
            at += self.r(.52,1.33)
        self.reflect(.52,.10)

    def city(self):
        self.sky(.272,.198,.047)
        # 远处喷泉和檐下篷布，经过街角时只偶尔漏入近景。
        self.bed(FOAM,.046,.09,1+.45*self.motion(2.2),.54*self.motion(4.31))
        for at, x in ((.7,.74),(7.98,-.34),(16.15,-.58),(24.8,.62),(28.3,.77)):
            self.wave(at,2.7,.108,x)
            self.lap(at+.85,.93,.103,x)
        for at,x in ((1.4,-.69),(8.84,.81),(15.3,.56),(23.9,-.71),(30.5,.46)):
            self.brush(at,2.37,CLOTH,.25,x,1.45,2.25,.26)
            for _ in range(4):
                pos = at+self.r(.2,1.14)
                self.brush(pos,self.r(.09,.235),CLOTH,self.r(.11,.22),x,.39,2.76,.48)
                self.brush(pos+.046,.11,CROWN,.06,x,.7,1.48)
        self.wings(3.76,.251,-1)
        self.dove(7.74,-.63)
        self.dove(26.8,.58)
        self.swallow(5.08,.149,.61)
        self.leaves(10.86,2.52,.129,-.52)
        self.wings(19.65,.178,1)
        self.bird(20.11,(3220,3700,3310,3010,2280),.144,.135,-.21,28)
        self.bird(20.38,(2900,3310,2610),.082,.098,-.35)
        self.leaves(27.31,2.91,.108,.76)
        self.reflect(.91,.24)

    def forest(self):
        self.sky(.189,.153,.077)
        # 高低两层冠幅由不同的气流驱动，偶尔有成串的叶片在近处翻动。
        at = .52
        while at<self.duration:
            x = self.r(-.92,.92)
            self.leaves(at,self.r(1.1,3.52),self.r(.076,.155),x)
            self.leaves(at+.91,self.r(.83,2.71),self.r(.049,.108),-x*.64)
            at += self.r(2.26,3.48)
        self.thrush(2.81,.285,-.61)
        self.swallow(6.04,.125,.74)
        self.insects(.52,4,.048,.56)
        self.insects(8.39,6.2,.043,-.34)
        self.bird(12.47,(1370,1560,1440,1210,1180),.325,.154,.42)
        self.bird(12.97,(1310,1650,1510,1450,1300),.202,.128,.42)
        self.bird(14.24,(2560,3070,2620,2030),.168,.111,-.52,40)
        self.wings(19.58,.13,-1)
        self.insects(17.24,5.2,.044,.76)
        self.swallow(21.21,.191,-.72)
        self.thrush(25.62,.186,.36)
        self.insects(30.1,5.78,.031,-.65)
        self.bird(34.27,(2320,2010,2950,3420,2520),.196,.241,-.21)
        self.bird(34.51,(2870,2530,3060,2260),.145,.167,-.24,31)
        self.bird(35.82,(3080,3500,2320,1950),.143,.129,.71,23)
        self.reflect(.78,.16)

    def ruins(self):
        self.sky(.332,.207,.035)
        self.bed(CLOTH,.084,.27,1+.52*self.motion(2.8),.42*self.motion(4.77))
        for at,duration,hz,width,volume,pan in (
            (-1.4,7.8,181,17,.188,-.46), (1.51,5.23,464,35,.116,.53),
            (6.11,6.93,286,26,.208,.29), (9.23,3.6,645,46,.095,-.68),
            (13.62,8.41,152,19,.251,.27), (15.84,5.54,353,27,.143,-.45),
            (22.17,7.34,244,23,.236,-.52), (25.02,4.72,792,46,.082,.55),
            (29.41,6.68,328,36,.149,.76), (32.48,5.82,512,45,.127,-.52)):
            self.hollow(at,duration,hz,width*.71,volume*1.21,pan)
        self.stones(4.71,.177,.72)
        self.stones(18.78,.143,-.25)
        self.stones(30.14,.188,-.73)
        for at in (1.42,8.7,16.03,24.25,31.5):
            self.leaves(at,self.r(1.52,2.89),self.r(.078,.126),self.r(-.9,.9))
        self.reflect(2.34,.31)

    def render(self, name):
        getattr(self,name.lower())()
        y = self.mix.T.copy()
        y -= y.mean(axis=0,dtype=np.float64)
        # 在原点附近寻找双耳同时低振幅、低斜率的位置，让编码器边界更安静。
        # 不使用首尾淡到静音的做法，循环中的气流和混响会保持连续。
        quiet = y[:RATE*2]
        step = np.diff(quiet,axis=0)
        cost = np.sum(quiet[:-1]**2 + quiet[1:]**2 + .32*step**2,axis=1)
        cut = int(np.argmin(cost))+1
        return np.roll(y,-cut,axis=0)


def run(binary, args, payload=None):
    p = subprocess.run([binary,"-nostdin","-hide_banner","-nostats","-threads","1"]+args,
                       input=payload,stdout=subprocess.PIPE,stderr=subprocess.PIPE)
    log = p.stderr.decode("utf8","replace")
    if p.returncode:
        raise RuntimeError(log)
    return p.stdout, log


INPUT = ["-f","f32le","-ar",str(RATE),"-ac","2","-i","pipe:0"]


def measure(binary, y):
    _,log = run(binary,INPUT+["-af","ebur128=peak=true","-f","null","-"],y.astype("<f4",copy=False).tobytes())
    loudness = float(re.findall(r"^\s+I:\s*([-\d.]+) LUFS",log,re.M)[-1])
    peak = float(re.findall(r"^\s+Peak:\s*([-\d.]+) dBFS",log,re.M)[-1])
    return loudness,peak


def check(binary, data, name):
    # 重新解码实际交付的 Vorbis，避免只验证编码前的数组。比较循环处与普通帧的变化量。
    raw, log = run(binary,["-xerror","-i","pipe:0","-c:a","pcm_f32le","-f","f32le","pipe:1"],data)
    if "48000 Hz, stereo" not in log:
        raise ValueError("声道布局或采样率异常")
    y = np.frombuffer(raw,dtype="<f4").reshape((-1,2))
    loudness, peak = measure(binary,y)
    delta = np.diff(y,axis=0)
    ratio = np.max(np.abs(y[0]-y[-1]))/rms(delta)
    energy = min(rms(y[:960]),rms(y[-960:]))/rms(y)
    corr = np.mean(y[:,0]*y[:,1])/(rms(y[:,0])*rms(y[:,1]))
    balance = 20*math.log10(rms(y[:,0])/rms(y[:,1]))
    offset = np.max(np.abs(np.mean(y,axis=0,dtype=np.float64)))
    print(f"{name}  {len(y)/RATE:.3f}s  {len(data)/1024:.1f} KiB  {loudness:.1f} LUFS  "
          f"真峰值 {peak:.1f} dBTP  双耳差 {balance:+.2f} dB  声道相关 {corr:.2f}  接缝差分 {ratio:.2f}×  边界能量 {energy:.2f}×",flush=True)
    if not (len(y)==2048*SCENES[name][1] and len(data)<4_000_000 and
            np.all(np.isfinite(y)) and offset<.0005 and -.03<corr<.93 and abs(balance)<2 and
            peak<=-3 and -24<=loudness<=-16 and ratio<3 and energy>.28):
        raise ValueError(f"{name} 未通过音频质量检查，采样数 {len(y)}，直流偏置 {offset:.6f}")


def main():
    parser = argparse.ArgumentParser(description="合成或复核蒙德四种无缝立体声音景")
    parser.add_argument("--ffmpeg",default="ffmpeg",help="FFmpeg 可执行文件路径")
    parser.add_argument("--output",type=Path,default=DEFAULT,help="声音素材输出目录")
    parser.add_argument("--scene",choices=SCENES,nargs="+",default=list(SCENES),help="只生成指定地区")
    parser.add_argument("--verify",action="store_true",help="只校验已有文件")
    args = parser.parse_args()
    if not args.verify:
        args.output.mkdir(parents=True,exist_ok=True)
    for name in args.scene:
        path = args.output/(name+".ogg")
        if args.verify:
            check(args.ffmpeg,path.read_bytes(),name)
            continue
        y = Landscape(name).render(name)
        loudness,peak = measure(args.ffmpeg,y)
        y *= 10**(min(-18.4-loudness,-5.5-peak)/20)
        data,_ = run(args.ffmpeg,INPUT+["-map_metadata","-1","-c:a","libvorbis","-q:a","6",
                                         "-bitexact","-f","ogg","pipe:1"],y.astype("<f4",copy=False).tobytes())
        check(args.ffmpeg,data,name)
        path.write_bytes(data)


if __name__ == "__main__":
    main()
