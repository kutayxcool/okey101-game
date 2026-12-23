"""Dokuz dilim çerçeveler: boyanabilen kenar, siyah çerçeve, ekran maskesi. 4 kat örnekleme."""
import os,numpy as np; from PIL import Image; S=os.path.dirname(os.path.abspath(__file__))+'/out/'
def rr(n,inset,r): 
    y,x=np.mgrid[0:n,0:n].astype(np.float32)+.5; c=n/2; h=n/2-inset; a=np.abs(x-c)-h+r; b=np.abs(y-c)-h+r; return np.sqrt(np.maximum(a,0)**2+np.maximum(b,0)**2)+np.minimum(np.maximum(a,b),0)-r
def cov(d): return np.clip(.5-d,0,1)
n=256; y,x=np.mgrid[0:n,0:n].astype(np.float32)/n
def save(name,l,a): l=np.broadcast_to(l,(n,n)) if np.ndim(l)<3 else l; rgb=np.dstack([l]*3) if l.ndim==2 else l; Image.fromarray(np.dstack([rgb*255,a*255]).clip(0,255).astype('uint8'),'RGBA').save(S+name+'.png')
# Kenar: dış yarıçap 92, kalınlık 13; ışık üstten, iç ve dış pah.
o=rr(n,1,92); i=rr(n,14,79); d=-o; prof=np.clip(d/13,0,1); shade=.62+.50*np.exp(-((prof-.30)/.16)**2)+.10*np.exp(-((prof-.85)/.10)**2)-.28*np.exp(-(prof/.09)**2); gy,gx=np.gradient(o); light=np.clip(-(gx*-.45+gy*.89)*-1,-1,1); shade=shade*(1+.20*(-gy*.8-gx*.35)); save('kenar',np.clip(shade,0,1),cov(o)*(1-cov(i+1)))
b=rr(n,13,80); s=rr(n,24,69); l=np.full((n,n),.035)+.05*np.exp(-((b+1.5)/1.2)**2); save('siyah',l,cov(b)*(1-cov(s+.5))); save('ekran',1.0,cov(rr(n,1,69)))
