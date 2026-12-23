"""Dördüncü paketin sesleri: iki ezgi (kurtlu gece, yıldız sarayı) ve kurt uluması. Yardımcılar ses3.py ve ses4.py'den gelir."""
import os
_d=os.path.dirname(os.path.abspath(__file__))
_s=open(os.path.join(_d,'ses3.py'),encoding='utf-8').read(); exec(_s[_s.index('import os'):_s.index('# Denizci havası')])
_s=open(os.path.join(_d,'ses4.py'),encoding='utf-8').read(); exec(_s[_s.index('def shaker'):_s.index('# İrlanda')])
if os.environ.get('MOBIL'): S=os.environ['MOBIL']+'/ses/'; os.makedirs(S,exist_ok=True)
# Kurtlu gece: davul halkası, kamış flüt ve uzak yaylılar (la minör, beş sesli).
loop('m_gece',88,4,[(57,'min'),(57,'min'),(65,'maj'),(67,'maj'),(57,'min'),(62,'min'),(67,'maj'),(57,'min')],
 lambda r,ch,b,i:[(0,saw(hz(r-24),4*b,.10,320,.2,.5)),(0,pluck(hz(r-24),1.0,.40,.3)),(2.5,pluck(hz(r-17),.7,.26,.3))]+[(0,saw(hz(m-12),4*b,.045,760,.6,.7)) for m in ch]+[(k,pluck(hz(ch[j%len(ch)]),.5,.10,.6)) for j,k in enumerate((1,1.5,2,3,3.5))],
 [(76,1.5),(74,.5),(72,1),(69,1),(72,1),(74,1),(69,2),(77,1.5),(76,.5),(72,1),(69,1),(74,1),(71,1),(67,2),(81,2),(79,.5),(76,.5),(74,1),(77,1),(74,1),(69,2),(74,1),(76,.5),(74,.5),(71,1),(67,1),(69,3),(None,1)],lambda f,d:flute(f,max(.6,d*1.15),.26)+reed(f/2,max(.6,d*1.15),.05),
 lambda i:[(0,lambda:tom(56,.75)),(.75,lambda:tom(74,.30)),(1.5,lambda:tom(74,.42)),(2,lambda:tom(56,.55)),(3,lambda:tom(88,.40)),(3.5,lambda:tom(88,.26))]+[(k/2,lambda:shaker(.05)) for k in range(8)],wet=.5)
# Yıldız sarayı: hızlı ve parlak, çan ezgisi, yumuşak yaylılar, dörtlük davul.
loop('m_yildiz',138,4,[(65,'maj'),(67,'maj'),(64,'min'),(57,'min'),(65,'maj'),(67,'maj'),(60,'maj'),(60,'maj')],
 lambda r,ch,b,i:[(k,saw(hz(r-24),.42*b,.26,700,.01,.05)) for k in(0,.75,1.5,2,2.75,3.5)]+[(0,saw(hz(m),4*b,.05,1900,.25,.4)) for m in ch]+[(k/2,pluck(hz(ch[k%len(ch)]+12),.22,.09,.95)) for k in range(8)],
 [(84,.5),(81,.5),(84,.5),(88,1),(86,.5),(84,1),(86,.5),(83,.5),(79,.5),(83,1),(86,.5),(88,1),(91,1),(88,.5),(86,.5),(83,1),(79,1),(81,1),(84,.5),(83,.5),(81,1),(76,1),
  (77,.5),(81,.5),(84,.5),(89,1),(88,.5),(86,1),(86,.5),(88,.5),(86,.5),(83,1),(79,.5),(83,1),(84,1.5),(88,.5),(91,1),(96,1),(91,2),(88,1),(None,1)],lambda f,d:bell(f,max(.4,d*1.3),.24,1.1,4)+flute(f/2,max(.4,d*1.3),.10),
 lambda i:[(k,lambda:kick(.55)) for k in range(4)]+[(1,lambda:clap(.24)),(3,lambda:clap(.24))]+[(k+.5,lambda:hat(.10)) for k in range(4)]+([(3.5,lambda:clap(.12)),(3.75,lambda:clap(.12))] if i%4==3 else []),wet=.34)
# Uluma: aşağıdan yükselen, uzun duran ve sonunda düşen iki kurt sesi.
def howl(f0,f1,d,a=1.):
    t=T(d); k=t/d; f=np.interp(k,[0,.16,.30,.72,.90,1],[f0,f1*.92,f1,f1*1.02,f1*.86,f0*.95]); f=f*(1+.010*np.sin(PI2*5.2*t)*np.clip((k-.3)*4,0,1)); p=np.cumsum(f)/R
    x=sum(np.sin(PI2*n*p+n)*w for n,w in((1,1),(2,.55),(3,.26),(4,.12),(5,.05)))+.05*bp(nz(d),f1*.8,f1*3)[:len(t)]
    return a*x*np.interp(k,[0,.10,.30,.75,1],[0,.6,1,.85,0])
save('uluma',mix(3.0,[(0,howl(230,520,2.1)),(.75,howl(200,415,1.9,.45))]),.6,rev=.6)
