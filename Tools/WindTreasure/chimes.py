"""离线合成风声、玻璃铃和动作提示音。只依赖 Python 3 与 NumPy。
从仓库根目录运行 python Tools/WindTreasure/chimes.py Assets/Audio/Wind
"""

import sys
import wave
import math
import numpy as np
from pathlib import Path

RATE = 44100
rng = np.random.default_rng(1253)


def timeline(length):
    return np.arange(round(length*RATE), dtype=float)/RATE


def bell(t, frequency, start, tail, amp=1):
    # 快起音，较高泛音先衰减。轻微失谐保留像玻璃风铃一样的拍频。
    a = np.maximum(0,t-start)
    h = a*math.tau*frequency
    rise = 1-np.exp(-a*440)
    base = np.sin(h+.036*np.sin(h*2)) + .12*np.sin(h*1.004)
    color = np.sin(h*2.012)*.29 + np.sin(h*3.03)*.125
    return amp*rise*(base*np.exp(-a/tail)+color*np.exp(-a*2.7/tail))


def chords(length, notes, delay=.079, tail=.17):
    t = timeline(length)
    return sum(bell(t,f,i*delay,tail,.92**i) for i,f in enumerate(notes))


def breeze(t, rate, freq, slide=1, offset=0):
    a = np.maximum(0,t-offset)
    # 三个尺度的风噪相减，压低极低频和刺耳的高频。
    noise = rng.normal(0,1,len(t))
    def band(width):
        w = np.hanning(width)
        return np.convolve(noise,w/w.sum(),mode='same')
    sound = (band(23)-band(145))*.9 + (band(85)-band(383))*1.6
    pitch = freq * (1+slide*(np.minimum(a*rate,2.5)-.65)*.45)
    whistle = np.sin(math.tau*np.cumsum(pitch)/RATE)
    return (sound*.68 + whistle*.072) * (a*rate)**1.62 * np.exp(-1.95*a*rate)


def save(folder,name,sound,peak):
    # 对尾部做淡出，用全样本峰值留出多音叠加的余量。
    sound[-2200:] *= np.linspace(1,0,2200)**2
    sound -= np.mean(sound)
    sound = sound / max(np.max(np.abs(sound)),1e-6) * peak
    with wave.open(str(folder/(name+'.wav')),'wb') as out:
        out.setparams((1,2,RATE,len(sound),'NONE','NONE'))
        out.writeframes(np.rint(sound*32767).astype('<i2').tobytes())


def folios(folder):
    # 翻页和合页只在弹窗状态改变时响一次。两层短促纸响分别对应手指和书脊。
    for opening in (True, False):
        t = timeline(.34 if opening else .28)
        noise = rng.normal(0, 1, len(t))

        def rub(width):
            kernel = np.hanning(width)
            return np.convolve(noise, kernel/kernel.sum(), mode='same')

        paper = rub(10) - rub(53)
        rustle = np.zeros_like(t)
        for start, length, level in ((.001, .063, .46), (.07, .132, .23), (.162, .038, .21)):
            f = np.clip((t - start)/length, 0, 1)
            rustle += level*paper*np.sin(f*math.pi)**1.4
        first, last = (784, 1174.66) if opening else (987.77, 659.26)
        cue = bell(t, first, .024, .067, .27) + bell(t, last, .079, .072, .18)
        save(folder, 'PageOpen' if opening else 'PageClose', rustle + cue, .39)

    # 用一次较宽的风声连接加载页和起跑，四声上行音的余韵留在淡出区。
    t = timeline(1.24)
    cue = breeze(t, 1.54, 440, .72)*4.6 + breeze(t, 3.9, 329.63, .6)*2.1
    for start, pitch, weight in ((.02, 392, .32), (.125, 587.33, .27),
                                 (.26, 783.99, .25), (.48, 1174.66, .165)):
        cue += bell(t, pitch, start, .265, weight)
    save(folder, 'Depart', cue, .54)


def build(folder):
    folder = Path(folder)
    folder.mkdir(parents=True,exist_ok=True)
    # 星币只敲一次。游戏沿配乐和弦给这枚 D6 玻璃片变调，避免连拾时的两音互相追赶。
    t = timeline(.23)
    body = bell(t,1174.66,0,.047)
    mallet = np.sin(t*math.tau*587.33)*np.exp(-t/.021)*(1-np.exp(-t*820))
    save(folder,'Wish',body + .41*mallet,.34)
    t = timeline(.58)
    save(folder,'Leap',breeze(t,9,430)*4 + bell(t,880,.044,.11,.102),.48)
    t = timeline(.56)
    save(folder,'Tumble',breeze(t,9,209,-1)*5 + np.sin(t*math.tau*(99-38*t))*.16*np.exp(-11*t),.47)
    save(folder,'Feather',chords(.84,[659.26,880,1174.66,1479.98],.077,.16),.57)
    save(folder,'Shield',chords(.78,[493.88,587.33,783.99,987.77],.055,.20),.57)
    save(folder,'Twins',chords(.85,[739.99,880,1174.66,1479.98,1760],.048,.145),.56)
    t = timeline(.81)
    shatter = sum(bell(t,rng.uniform(1150,3560),rng.uniform(.0,.14),.09,.053) for _ in range(21))
    save(folder,'Shatter',breeze(t,13,366,-1)*3 + shatter,.67)
    t = timeline(1.56)
    save(folder,'Soar',breeze(t,3.2,420)*3.8 + chords(1.56,[293.66,440,587.33,739.99,880,1174.66],.098,.25)*.18,.63)
    save(folder,'Arrive',chords(1.36,[880,739.99,587.33,440,587.33],.137,.29),.59)
    save(folder,'Silk',chords(.4,[987.77,1480],.068,.087),.34)
    folios(folder)


if __name__ == '__main__':
    build(sys.argv[1])
