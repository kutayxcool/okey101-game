import sys,os,numpy as np; from PIL import Image; from scipy.ndimage import zoom, map_coordinates, gaussian_filter as gf
S=os.path.dirname(os.path.abspath(__file__))+'/out/'; W,H=1024,576; g=np.random.RandomState(3); y,x=np.mgrid[0:H,0:W].astype(np.float32); h=1-y/H
def n(sx,sy,s): r=np.random.RandomState(s).rand(int(H/sy)+4,int(W/sx)+4); return zoom(r,(sy,sx),order=3)[:H,:W]
f=.5*n(110,170,1)+.28*n(52,90,2)+.15*n(24,44,3)+.07*n(11,20,4); wx=(n(70,110,5)-.5)*90*h; f=map_coordinates(f,[np.clip(y,0,H-1),np.clip(x+wx,0,W-1)],order=1)
side=np.abs(x/W-.5)*2; top=.30+.50*side**1.6; m=np.clip((f-.5)*2.6+(top-h)*2.3+.35,0,1.6)
ramp=np.array([[18,2,2],[90,8,2],[210,38,6],[255,120,14],[255,205,70],[255,246,190]],float); t=np.clip(m/1.5*5,0,4.999); i=t.astype(int); fr=(t-i)[...,None]; c=ramp[i]*(1-fr)+ramp[i+1]*fr
gl=gf(m,60)[...,None]*np.array([120,30,8]); base=np.array([26,4,4])+(h[...,None]*np.array([10,0,6])); a=np.clip(m*2.2,0,1)[...,None]; o=base*(1-a)+c*a+gl*.55
for _ in range(150): cx,cy,r=g.uniform(0,W),g.uniform(0,H*.8),g.uniform(.8,2.6); d=np.sqrt((x-cx)**2+(y-cy)**2); o+=np.exp(-(d/r)**2)[...,None]*np.array([255,150,50])*g.uniform(.4,1)
Image.fromarray(o.clip(0,255).astype('uint8')).save(S+'b9.jpg',quality=91)
