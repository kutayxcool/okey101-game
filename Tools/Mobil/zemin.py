"""Düz zeminli oyunların arka planı: renk geçişi, ışık huzmesi, bulanık ışıklar, çuha dokusu."""
import sys,os; import numpy as np; from PIL import Image; from scipy.ndimage import gaussian_filter as gf, zoom
S=os.path.dirname(os.path.abspath(__file__))+'/out/'; W,H=1024,576; y,x=np.mgrid[0:H,0:W].astype(np.float32); u=(x-W/2)/(W/2); v=(y-H/2)/(H/2)
hx=lambda h:np.array([int(h[i:i+2],16)/255 for i in (0,2,4)],np.float32)
def grad(a,b,c=None,cx=0,cy=-.2,r=1.25):
    d=np.clip(np.sqrt((u-cx)**2+((v-cy)*.8)**2)/r,0,1)[...,None]; d=d*d*(3-2*d); return hx(a)*(1-d)+hx(b)*d
def rays(img,col,n=18,k=.10,cy=-.2,seed=1,ph=0):
    a=np.arctan2(v-cy,u); s=np.clip(np.sin(a*n+ph)*3,-1,1)*.5+.5; f=np.clip(1-np.sqrt(u*u+(v-cy)**2)/1.6,0,1); return img+hx(col)*(s*f*k)[...,None]
def bokeh(img,cols,n,r=(14,54),k=.22,seed=2,ymax=1):
    g=np.random.RandomState(seed)
    for i in range(n):
        cx,cy=g.uniform(0,W),g.uniform(0,H*ymax); q=g.uniform(*r); d=np.sqrt((x-cx)**2+(y-cy)**2); m=np.clip((q-d)/3,0,1)*(.65+.35*np.clip(d/q,0,1)**4); img=img+hx(cols[g.randint(len(cols))])*(m*k*g.uniform(.3,1))[...,None]
    return img
def felt(img,k=.05,seed=3):
    g=np.random.RandomState(seed); n=gf(g.randn(H,W),(.6,1.6))+gf(g.randn(H,W),(1.6,.6)); return img*(1+n[...,None]*k*2.2)
def vig(img,k=.5): return img*(1-k*np.clip(u*u*.6+v*v*.6,0,1))[...,None]
def noise(sc,seed): g=np.random.RandomState(seed); return zoom(g.randn(H//sc+3,W//sc+3),sc,order=3)[:H,:W]
def save(n,img): Image.fromarray((np.clip(img,0,1)*255).astype('uint8')).save(S+n+'.jpg',quality=91)
i=grad('2C6CB8','07132C'); i=rays(i,'58A8FF',14,.07); i+=hx('4FC3FF')*(np.clip(noise(90,1),0,3)*.05)[...,None]; save('b13',vig(bokeh(i,['6FD0FF','B0E4FF'],24,k=.10)))
i=grad('7A2FD0','14062E',cy=-.4); i=rays(i,'E060FF',20,.09,-.9); save('b14',vig(bokeh(i,['FF5AD0','6A8BFF','FFC24A','5AF0E0'],46,(8,40),.2)))
i=grad('157A4C','03241A',cy=-.1); i=felt(i); save('b17',vig(i+hx('FFE8B0')*(np.exp(-((u*1.1)**2+(v+.35)**2)*2.6)*.18)[...,None],.55))
i=grad('B01E3A','2A0410',cy=-.1); i=felt(i); save('b18',vig(i+hx('FFD0A0')*(np.exp(-((u*1.1)**2+(v+.3)**2)*2.6)*.16)[...,None],.55))
wood=grad('9A5E30','3A1C0C'); g=np.sin(v*38+noise(120,4)*2.2+np.sin(u*2)*1.5)*.5+.5; g2=gf(np.random.RandomState(5).randn(H,W),(.7,26)); wood=wood*(.86+.16*g+g2*.9)[...,None]; pl=(np.abs(((v+1)*3)%1-.5)>.485); wood=wood*(1-.55*pl)[...,None]; save('b20',vig(wood+hx('FFD9A0')*(np.exp(-((u)**2+(v+.4)**2)*2)*.16)[...,None],.6))
i=grad('D03A8A','2A0838',cy=-.3); i=rays(i,'FFD070',22,.14,-.3); save('b21',vig(bokeh(i,['FFE08A','FF8AC8','FFFFFF'],50,(4,20),.32)))
i=grad('5A1A22','0C0408',cy=-.5); i=bokeh(i,['FFB040','FF7A3A','FFE0A0','C83A2A'],64,(14,52),.24,8,.62); save('b22',vig(i,.5))
i=grad('16503E','040E0A',cy=-.5); i=bokeh(i,['FFC860','8AF0C0','FFE8B0','3AC890'],60,(14,50),.22,9,.6); save('b23',vig(i,.5))
i=grad('6FC24A','2E7A2A',cy=0,r=1.5); n=noise(9,6)*.03+gf(np.random.RandomState(7).randn(H,W),1)*.10; save('b15',i*(1+n)[...,None])
i=grad('3A1A78','0A0620',cy=-.6); i=rays(i,'8A5AFF',16,.08,-1.1); i=bokeh(i,['FF4FB8','5A7BFF','FFC24A'],30,(20,90),.10,4); save('lobi',vig(i,.35))
i=grad('16305E','060C1C',cy=-.6); i=bokeh(i,['4FA0FF','7AD0FF'],16,(40,140),.05,4); save('banka',vig(i,.3))
