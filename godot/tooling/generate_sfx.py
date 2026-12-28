#!/usr/bin/env python3
"""Original procedural Foley and looping field ambience for Seal of Depths.

No recordings, samples, melodies, speech, or external media. The generators
use filtered noise, resonant physical impulses, irregular event envelopes
and synthesized animal-like calls. Requires Python/numpy/scipy + ffmpeg.
Ogg output is 24 kHz mono for effects and stereo for environmental loops.
"""
from __future__ import annotations
import argparse
import hashlib
import pathlib
import subprocess
import tempfile
import wave
import numpy as np
from scipy import signal

RATE = 24000
TAU = np.pi * 2

def rng_for(label):
    return np.random.default_rng(int.from_bytes(hashlib.sha256(label.encode()).digest()[:8],"big"))

def time(d): return np.arange(max(1, round(d*RATE)), dtype=np.float64)/RATE

def noise(t,rng,lo=80,hi=7000):
    lo=max(15,lo); hi=min(RATE/2-150,hi)
    return signal.sosfilt(signal.butter(2,[lo,hi],btype="bandpass",fs=RATE,output="sos"),rng.standard_normal(len(t)))

def env(t,attack=0.006,decay=0.12):
    return (1-np.exp(-t/max(attack,0.0005)))*np.exp(-t/max(decay,0.005))

def pulse(t,center,width):
    return np.exp(-0.5*((t-center)/max(width,0.0005))**2)

def ring(t,rng,base,partials=(1,1.53,2.14),decay=.18,attack=.002):
    out=np.zeros_like(t)
    for i,ratio in enumerate(partials):
        f=base*ratio*rng.uniform(.98,1.02)
        if f<RATE/2-200:
            out+=np.sin(TAU*f*t+rng.uniform(-np.pi,np.pi))*env(t,attack,decay/(1+i*.36))/(1+i*.45)
    return out

def chirp(t,f0,f1,duration):
    return np.sin(TAU*(f0*t+(f1-f0)*t*t/(2*max(duration,.001))))

def thump(t,rng,base=82,decay=.075):
    return .48*chirp(t,base*1.6,base*.55,max(.14,t[-1]))*env(t,.003,decay)+.45*noise(t,rng,38,450)*env(t,.002,decay)

def gravel(t,rng,count=12,amp=.45,decay=.06):
    out=np.zeros_like(t)
    for _ in range(count):
        c=rng.uniform(.005,min(t[-1],.17)); w=rng.uniform(.002,.012)
        out+=noise(t,rng,rng.uniform(350,1500),rng.uniform(3000,6500))*pulse(t,c,w)*rng.uniform(.2,1.0)*amp
    return out*np.exp(-t/max(.1,decay*5))

def add(dst,src,offset=0,gain=1.0,loop=False):
    first=int(round(offset*RATE)); n=len(dst)
    if loop:
        for i in range(0,len(src),n):
            piece=src[i:i+n]; idx=(np.arange(len(piece))+first+i)%n; dst[idx]+=gain*piece
    elif first<n and first>=0:
        k=min(len(src),n-first); dst[first:first+k]+=gain*src[:k]

def finish(x,peak=.77):
    x=np.asarray(x,dtype=float); x=x-np.mean(x,axis=0)
    if len(x)>RATE//100:
        # A true zero-crossing fade avoids clicks in short effects.
        n=min(int(RATE*.008),len(x)//4)
        ramp=np.linspace(0,1,n)
        if x.ndim==2:ramp=ramp[:,None]
        x[:n]*=ramp; x[-n:]*=ramp[::-1]
    m=np.max(np.abs(x))
    return np.clip(x*peak/max(m,1e-10),-peak,peak)

def step(surface,rng):
    t=time(.34 if surface=="water" else .25); d=rng.uniform(.83,1.2)
    x=thump(t,rng,85*d,.065)*.72
    if surface=="stone":
        x+=.62*noise(t,rng,900,5700)*env(t,.001,.04)+gravel(t,rng,8,.35)
        x+=ring(t,rng,310*d,(1,1.82,3.8),.05)*.13
    elif surface in ("dirt","sand"):
        x+=.55*noise(t,rng,230 if surface=="dirt" else 600,2800)*env(t,.01,.095)+gravel(t,rng,16,.22)
    elif surface=="grass":
        x+=noise(t,rng,500,4800)*env(t,.014,.078)*.47+gravel(t,rng,10,.21)
        x+=noise(t,rng,1700,6800)*pulse(t,.08,.026)*.17
    elif surface=="wood":
        x+=ring(t,rng,154*d,(1,1.8,2.9,5.1),.072)*.36
        x+=noise(t,rng,900,4200)*env(t,.003,.035)*.30
    elif surface=="metal":
        x+=ring(t,rng,260*d,(1,1.42,2.23,3.8,6.2),.12)*.38
        x+=noise(t,rng,1700,7000)*env(t,.002,.025)*.3
    elif surface=="snow":
        x+=noise(t,rng,500,2900)*env(t,.015,.11)*.65+gravel(t,rng,20,.17)
    elif surface=="water":
        x*=.43
        x+=noise(t,rng,300,5100)*env(t,.018,.13)*.85
        for c in [.03,.07,.11,.15]:
            add(x,chirp(time(.08),rng.uniform(450,850),rng.uniform(150,300),.08)*env(time(.08),.004,.016),c+rng.uniform(-.01,.01),.1)
    return x

def blade_whoosh(rng,duration=.39):
    t=time(duration)
    x=(.45*noise(t,rng,330,1800)+.72*noise(t,rng,1300,7800))*pulse(t,duration*.43,duration*.15)
    x+=chirp(t,950,190,duration)*pulse(t,duration*.46,duration*.07)*.09
    return x
def impact(rng,metal=False):
    t=time(.64 if metal else .37)
    x=thump(t,rng,76,.095)*.85
    x+=noise(t,rng,900,7100)*env(t,.001,.025)*.8
    if metal:
        x+=ring(t,rng,622,(1,1.44,2.06,2.72,4.4,7.1),.28)*.78
        add(x,ring(time(.24),rng,860,(1,1.32,2.65),.058),.045,.24)
    else:
        x+=noise(t,rng,90,850)*env(t,.005,.105)*.55
        add(x,noise(time(.12),rng,250,2200)*env(time(.12),.005,.047),.048,.32)
    return x
def magic(rng,kind):
    d={"magic":.94,"rune":1.20,"heal":.85,"level":1.10}[kind]
    t=time(d)
    x=noise(t,rng,300,3600)*pulse(t,d*.35,d*.19)*.22
    # Inharmonic energy bloom / scattering grains, no melody or score.
    bases={"magic":(320,530,870),"rune":(230,440,690),"heal":(390,710,1050),"level":(310,650,1170)}[kind]
    for i,f in enumerate(bases):
        c=d*(.14+i*.10)
        out=ring(time(d*.73),rng,f,(1,1.41,2.36),.24+.03*i,.014+.02*i)
        add(x,out,c,.22/(i+1)**.2)
    for _ in range(12):
        c=rng.uniform(d*.25,d*.85)
        y=chirp(time(.10),rng.uniform(2000,4500),rng.uniform(650,1800),.1)*env(time(.1),.006,.022)
        add(x,y,c,.09)
    if kind=="magic":
        add(x,thump(time(.24),rng,100,.07),d*.30,.29)
    return x
def call(rng,kind):
    d=2.2 if kind=="wolf" else 1.65
    t=time(d); duration=t[-1]
    if kind=="wolf":
        freq=280+195*np.sin(np.pi*t/duration)**1.4+14*np.sin(TAU*4.9*t)+9*np.sin(TAU*1.2*t)
        env_=np.sin(np.pi*np.clip(t/duration,0,1))**1.8
        phase=TAU*np.cumsum(freq)/RATE
        x=env_*(.67*np.sin(phase)+.27*np.sin(2*phase+.48)+.09*np.sin(3*phase-1.6)+.05*noise(t,rng,650,3200))
        add(x,x.copy(),.23,.13)
    else:
        freq=67+34*np.sin(np.pi*t/duration)-27*t/duration+8*np.sin(TAU*7.7*t)
        phase=TAU*np.cumsum(freq)/RATE
        waveform=np.sin(phase)+.50*np.sin(2*phase+.3)+.21*np.sin(3*phase-.2)+.18*np.sin(5*phase+.1)
        envelop=(1-np.exp(-t/.09))*np.maximum(0,1-t/duration)**1.2
        breath=noise(t,rng,90,1400)*(.7+.3*np.sin(TAU*13*t))
        x=envelop*(.5*waveform+.65*breath)
        add(x,noise(time(.9),rng,350,2400)*env(time(.9),.09,.34),.35,.35)
        add(x,x.copy(),.17,.12)
    return x

def foley(kind,rng):
    if kind.startswith("step_"):return step(kind[5:],rng)
    if kind=="swing":return blade_whoosh(rng)
    if kind=="hit":return impact(rng,False)
    if kind=="guard":return impact(rng,True)
    if kind in ("magic","rune","heal","level"):return magic(rng,kind)
    if kind in ("wolf","dragon"):return call(rng,kind)
    if kind=="hurt":
        t=time(.5)
        return thump(t,rng,58,.12)+.8*noise(t,rng,90,540)*pulse(t,.12,.06)+.32*noise(t,rng,300,1500)*env(t,.012,.11)
    if kind=="chest" or kind=="door":
        t=time(.85 if kind=="chest" else .98)
        x=np.zeros_like(t)
        add(x,ring(time(.15),rng,520,(1,1.8,3.5),.03)+noise(time(.15),rng,600,5000)*env(time(.15),.005,.04),.035,.27)
        creak=chirp(t,150,62,t[-1])*(.6+.4*np.sin(TAU*16*t))*pulse(t,.34,.15)
        x+=creak*.25+noise(t,rng,120,1900)*pulse(t,.34,.17)*.37
        add(x,thump(time(.25),rng,85,.09),.55,.65)
        if kind=="chest":add(x,ring(time(.18),rng,740,(1,2.25,4.62),.095),.61,.12)
        return x
    if kind in ("loot","trade"):
        t=time(.68 if kind=="loot" else .52);x=np.zeros_like(t)
        for i in range(5 if kind=="loot" else 3):
            add(x,ring(time(.22),rng,rng.uniform(730,1330),(1,1.56,2.47,3.85),.09)+noise(time(.22),rng,900,5000)*env(time(.22),.002,.03)*.16,.035+i*.065+rng.uniform(0,.026),.27)
        return x
    if kind=="craft":
        t=time(1.05);x=noise(t,rng,160,1100)*pulse(t,.47,.29)*.08
        for c in [.09,.39,.69]:add(x,impact(rng,True),c,.56)
        return x
    if kind=="gather":
        t=time(.52)
        return noise(t,rng,500,5900)*pulse(t,.16,.07)*.78+gravel(t,rng,13,.4)+noise(t,rng,230,2000)*pulse(t,.23,.012)*.60
    if kind in ("mine","chop","build","break"):
        t=time(.85 if kind=="break" else .62);x=thump(t,rng,65,.14)
        if kind=="mine":
            x+=ring(t,rng,430,(1,1.7,2.9,4.3),.12)*.58+noise(t,rng,800,5500)*env(t,.003,.035)*.72+gravel(t,rng,14,.32)
        elif kind=="chop":
            x+=noise(t,rng,130,2600)*env(t,.008,.075)*.7+ring(t,rng,165,(1,1.62,3.44),.07)*.36
            add(x,gravel(time(.24),rng,7,.2),.12)
        elif kind=="build":
            add(x,ring(time(.21),rng,190,(1,1.84,2.82),.075),.08,.7)
            add(x,impact(rng,True),.23,.28)
        else:
            x+=noise(t,rng,100,5100)*env(t,.003,.12)*.78
            add(x,gravel(time(.5),rng,30,.28),.13)
        return x
    if kind in ("water","potion"):
        t=time(.74 if kind=="water" else .50);x=noise(t,rng,300,3800)*pulse(t,.24,.14)*.66
        for c in [.04,.15,.22,.35,.47]:
            e=time(.105); add(x,chirp(e,rng.uniform(390,700),rng.uniform(130,320),.105)*env(e,.009,.038),c,.14)
        return x
    if kind in ("transition","jump","ui"):
        d=.76 if kind=="transition" else .25;t=time(d)
        if kind=="transition":
            return blade_whoosh(rng,d)*.58+noise(t,rng,120,600)*pulse(t,d*.47,d*.26)*.55
        if kind=="jump":
            return thump(t,rng,108,.065)*.7+noise(t,rng,450,2500)*env(t,.01,.04)*.35
        return noise(t,rng,650,3400)*env(t,.003,.02)*.75+ring(t,rng,540,(1,1.75),.026)*.25
    raise ValueError(kind)

def circular_noise(n,rng,lo,hi):
    f=np.fft.rfftfreq(n,1/RATE)
    # Smooth frequency profile ensures periodic filtering.
    band=(1-np.exp(-(f/max(lo,1))**4))*np.exp(-(f/max(hi,1))**4)
    x=np.fft.irfft(np.fft.rfft(rng.standard_normal(n))*band,n)
    return x/(np.std(x)+1e-9)

def bird(rng):
    t=time(.26)
    f0=rng.uniform(1750,2800)
    return chirp(t,f0,f0+rng.uniform(-1100,1100),.26)*np.sin(np.pi*t/.26)**2*(.68+.25*np.sin(TAU*22*t))
def cricket(rng):
    t=time(.19)
    return noise(t,rng,2700,4600)*np.sin(np.pi*t/.19)**2*(.25+.75*np.maximum(0,np.sin(TAU*23*t)))**2
def drip(rng):
    t=time(.27)
    return chirp(t,rng.uniform(500,950),rng.uniform(110,220),.27)*env(t,.004,.045)+noise(t,rng,400,2200)*env(t,.002,.025)*.1
def ambience(area,night,rng):
    d=14; t=time(d); n=len(t)
    # Loop-compatible stereo field: independent gentle noise and periodic
    # events/reverb; no music and no hard loop cut.
    channels=[]
    for ch in range(2):
        tide=.72+.20*np.sin(TAU*t/d+ch*.8)+.08*np.sin(TAU*t/d*3+ch*.25)
        if area in ("dungeon","cave"):
            x=circular_noise(n,rng,20,145)*.025+tide*circular_noise(n,rng,130,900)*.014
            if area=="cave":x+=tide*circular_noise(n,rng,210,3100)*.023
            for _ in range(6 if area=="dungeon" else 10):
                c=rng.uniform(0,d); y=drip(rng)
                add(x,y,c,.095,True);add(x,y,c+.18,.027,True);add(x,y,c+.39,.013,True)
        elif area=="coast":
            tide=(.55+.45*np.sin(TAU*t/d*3+ch*.3))**2
            x=circular_noise(n,rng,55,680)*(.02+.025*tide)+circular_noise(n,rng,300,2800)*tide*.033
        else:
            x=tide*(circular_noise(n,rng,70,480)*.026+circular_noise(n,rng,300,2800)*.012)
            if area=="town":
                x+=circular_noise(n,rng,150,550)*.017*(.65+.35*np.sin(TAU*t/d*2+ch))
                for _ in range(6 if not night else 2):
                    add(x,ring(time(.25),rng,rng.uniform(150,250),(1,1.9,3.2),.08),rng.uniform(0,d),.024,True)
            if area=="forest":x+=tide*circular_noise(n,rng,1000,3800)*.022
        if area not in ("dungeon","cave"):
            if night:
                for _ in range({"forest":20,"road":12,"town":6,"coast":7}[area]):
                    c=rng.uniform(0,d);add(x,cricket(rng),c,.023,True);add(x,cricket(rng),c+.23,.017,True)
            else:
                for _ in range({"forest":7,"road":4,"town":3,"coast":3}[area]):
                    c=rng.uniform(0,d);add(x,bird(rng),c,.028,True);add(x,bird(rng),c+.22,.014,True)
        channels.append(x)
    stereo=np.stack(channels,axis=1)
    # Preserve the continuous circular field; no per-loop silence/fade.
    stereo-=np.mean(stereo,axis=0)
    return stereo*.56/(max(np.max(np.abs(stereo)),1e-9))

def encode(path,x):
    if path.exists():path.unlink()
    channels=1 if x.ndim==1 else x.shape[1]
    pcm=np.rint(np.clip(x,-1,1)*32767).astype("<i2")
    with tempfile.TemporaryDirectory() as work:
        wav=pathlib.Path(work)/"temp.wav"
        with wave.open(str(wav),"wb") as w:
            w.setnchannels(channels);w.setsampwidth(2);w.setframerate(RATE);w.writeframes(pcm.tobytes())
        subprocess.run(["ffmpeg","-v","error","-nostdin","-y","-fflags","+bitexact","-i",str(wav),"-c:a","libvorbis","-q:a","4","-map_metadata","-1",str(path)],check=True)

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out",type=pathlib.Path,default=pathlib.Path(__file__).resolve().parents[1]/"assets"/"sfx")
    args=parser.parse_args();args.out.mkdir(parents=True,exist_ok=True)
    steps=["stone","dirt","grass","wood","metal","snow","sand","water"]
    effects=["swing","hit","guard","loot","chest","rune","magic","heal","hurt","craft","gather","mine","chop","water","wolf","dragon","level","transition","door","potion","trade","jump","build","break","ui"]
    for kind in [*("step_"+s for s in steps),*effects]:
        count=4 if kind.startswith("step_") else 3 if kind in ("swing","hit","guard","gather","mine","chop","craft","wolf","dragon") else 2
        for i in range(count):
            name=f"{kind}_{i+1}"
            encode(args.out/(name+".ogg"),finish(foley(kind,rng_for(name))))
    for area in ["dungeon","cave","forest","town","road","coast"]:
        for night in ([False] if area in ("dungeon","cave") else [False,True]):
            name="amb_"+area+("_night" if night else "")
            encode(args.out/(name+".ogg"),ambience(area,night,rng_for(name)))
    print("Original audio:",len(list(args.out.glob("*.ogg"))),"tracks")

if __name__=="__main__":main()
