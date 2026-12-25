import os,numpy as np; from PIL import Image; from scipy.ndimage import gaussian_filter as gf, zoom, map_coordinates
S=os.path.dirname(os.path.abspath(__file__))+'/out/'; W,H=512,1024; y,x=np.mgrid[0:H,0:W].astype(np.float32); u=x/W; v=y/H; hx=lambda h:np.array([int(h[i:i+2],16)/255 for i in (0,2,4)],np.float32)
def grad(*st):
    p=[a for a,_ in st]; return np.dstack([np.interp(v,p,[hx(c)[k] for _,c in st]) for k in range(3)])
def n(s,seed,sy=None): sy=sy or s; g=np.random.RandomState(seed); return zoom(g.rand(int(H/sy)+4,int(W/s)+4),(sy,s),order=3)[:H,:W]
def fbm(s,seed): return .5*n(s,seed)+.27*n(s/2,seed+1)+.15*n(s/4,seed+2)+.08*n(s/8,seed+3)
def save(k,i): Image.fromarray((np.clip(i,0,1)*255).astype('uint8')).save(S+f'w{k}.jpg',quality=92)
i=grad((0,'060818'),(.55,'1A1F55'),(.85,'4A3A8A'),(1,'7A4A8A')); m=np.clip(fbm(190,3)-.42-np.abs(u*.9+v*.5-.75)*.5,0,1); i+=m[...,None]*hx('8A9AFF')*1.5; g=np.random.RandomState(4)
s=np.zeros((H,W));
for _ in range(900): s[g.randint(H),g.randint(W)]=g.rand()**4*9
i+=(s[...,None]+gf(s,1.4)[...,None]*2.2)*np.array([.9,.95,1]); save(1,i)
def silk(a,b,c,seed,k=9): f=fbm(260,seed); w=map_coordinates(f,[np.clip(y+60*np.sin(u*5+f*6),0,H-1),np.clip(x+80*np.sin(v*4+f*7),0,W-1)],order=1); t=np.sin((w*k+u*1.4+v*.9)*3.1)*.5+.5; gy,gx=np.gradient(gf(t,3)); l=np.clip(gx*38+gy*26,-1,1); i=hx(a)*(1-t[...,None])+hx(b)*t[...,None]; return i*(1+l[...,None]*.35)+hx(c)*(np.clip(l,0,1)**3)[...,None]*.5
save(3,silk('04382A','1FA876','C8FFE8',8)); save(6,silk('3A1E10','B8824E','FFF0D8',12,7))
f=fbm(230,21); f=np.abs(f-.5)*2; ve=np.exp(-(f/.03)**2)+.4*np.exp(-(np.abs(fbm(110,31)-.5)*2/.02)**2); i=grad((0,'16161C'),(1,'0A0A0E'))*(1+fbm(60,41)[...,None]*.9); go=hx('FFD98A')*(.55+.6*n(20,51))[...,None]; i=i*(1-np.clip(ve,0,1)[...,None])+go*np.clip(ve,0,1)[...,None]; save(7,i+gf(ve,14)[...,None]*hx('B8741A')*.25)
i=grad((0,'0A0626'),(.5,'3A0F6A'),(.72,'C8308A'),(1,'FF7A6A')); g=np.random.RandomState(9)
for L,(c,y0) in enumerate((('4A1A80',.46),('2A0E58',.56),('12062E',.66))):
    X=0
    while X<W:
        w=g.randint(34,86); h=int(H*(y0+g.uniform(-.10,.09))); i[h:,X:X+w]=hx(c); 
        for a in range(h+12,H,16):
            for b in range(X+6,min(X+w-8,W-6),12):
                if g.rand()<.34-.05*L: i[a:a+7,b:b+6]=hx(['FFD86A','6AE8FF','FF6AC8'][g.randint(3)])*(.45+.55*L/2)
        if L==2: i[h:h+3,X:X+w]=hx(['FF4FC8','4FE8FF'][g.randint(2)])
        X+=w
gl=np.dstack([gf(i[...,k]*(i.max(2)>.75),12) for k in range(3)]); save(4,i+gl*.9)
