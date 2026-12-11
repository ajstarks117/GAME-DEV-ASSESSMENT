from pathlib import Path
import numpy as np,wave
root=Path(__file__).resolve().parent
sr=48000
mix=np.zeros(sr*75)
rng=np.random.default_rng(409)
def add(start,tone):
 i=round(start*sr); n=min(len(tone),len(mix)-i)
 if n>0: mix[i:i+n]+=tone[:n]
def osc(hz,t):return np.sin(2*np.pi*hz*t)
for bar in range(38):
 start=2*bar
 note=[38,34,41,36][bar%4]
 freq=440*2**((note-69)/12)
 t=np.arange(sr*2)/sr
 chord=sum(osc(freq*2**(k/12),t)+.24*osc(freq*2**(k/12)*1.004,t) for k in [0,7,15])
 add(start,.055*chord*np.minimum(t*3,1)*np.minimum((2-t)*2,1))
 for beat in range(4):
  s=start+beat*.5
  if s>=69:continue
  t=np.arange(int(sr*.46))/sr
  add(s,(.10+.09*s/75)*np.sin(2*np.pi*(46*t+2*(1-np.exp(-24*t))))*np.exp(-12*t))
  if s>12:
   add(s+.25,.08*osc(freq*[2,3,4,3][beat],t)*np.exp(-8*t)*np.minimum(80*t,1))
  if s>32 and beat in (1,3):
   noise=rng.normal(0,.08,len(t))
   add(s,np.diff(noise,prepend=0)*np.exp(-21*t))
for s in [0,4,12,19,27,35,43,50,57,65,68]:
 t=np.arange(sr)/sr
 add(s,.2*np.sin(2*np.pi*(46*t+3*(1-np.exp(-18*t))))*np.exp(-5*t))
mix[-sr*3:]*=np.linspace(1,0,sr*3)
with wave.open(str(root/'composition'/'score.wav'),'wb') as f:
 f.setparams((1,2,sr,0,'NONE',''));f.writeframes((mix/max(abs(mix))*.79*32767).astype('<i2').tobytes())
