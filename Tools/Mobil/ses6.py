"""Seçmeli oyunların sesleri: iki ezgi (gece konağı, savana) ve kanat sesi. Yardımcılar ses3.py ve ses4.py'den gelir."""
import os
_d=os.path.dirname(os.path.abspath(__file__))
_s=open(os.path.join(_d,'ses3.py'),encoding='utf-8').read(); exec(_s[_s.index('import os'):_s.index('# Denizci havası')])
_s=open(os.path.join(_d,'ses4.py'),encoding='utf-8').read(); exec(_s[_s.index('def shaker'):_s.index('# İrlanda')])
if os.environ.get('MOBIL'): S=os.environ['MOBIL']+'/ses/'; os.makedirs(S,exist_ok=True)
# Gece konağı: üç vuruşlu ağır vals; müzik kutusu, çembalo ve karanlık yaylılar (re minör).
loop('m_konak',104,3,[(62,'min'),(62,'min'),(58,'maj'),(57,'7'),(62,'min'),(55,'min'),(57,'7'),(62,'min')],
 lambda r,ch,b,i:[(0,saw(hz(r-24),2.9*b,.17,360,.05,.4))]+[(0,saw(hz(m-12),3*b,.055,900,.5,.6)) for m in ch]+[(k,pluck(hz(m),.45,.11,.95)) for k in(1,2) for m in ch[1:]]+[(k/2,bell(hz(ch[(0,1,2,1,2,1)[k]%len(ch)]+24),.5,.035,.8,4)) for k in range(6)],
 [(74,1.5),(77,.5),(81,1),(82,1),(81,2),(77,1.5),(74,.5),(70,1),(73,2),(76,1),(81,1.5),(82,.5),(84,.5),(82,.5),(79,2),(74,1),(76,1),(79,.5),(77,.5),(76,1),(74,3)],lambda f,d:bell(f,max(.5,d*1.4),.22,1.0,4)+fiddle(f/2,max(.5,d*1.4),.08),
 lambda i:[(0,lambda:tom(52,.45)),(1,lambda:wood(900,.06)),(2,lambda:wood(760,.05))]+([(2.5,lambda:tom(70,.22))] if i%2 else []),pk=.8,wet=.5)
# Savana: üçlü el davulları, marimba ve koro gibi yaylılar (fa majör).
loop('m_savana',108,4,[(65,'maj'),(65,'maj'),(70,'maj'),(65,'maj'),(62,'min'),(70,'maj'),(60,'7'),(65,'maj')],
 lambda r,ch,b,i:[(k,pluck(hz(r-24+n),b*.7,.42,.25)) for k,n in((0,0),(1.5,0),(2,7),(3,0),(3.5,7))]+[(k/2,marimba(hz(ch[(0,2,1,2,0,1,2,1)[k]%len(ch)]),.35,.15)) for k in range(8)]+[(0,saw(hz(m),4*b,.040,1200,.35,.5)) for m in ch],
 [(77,1),(81,.5),(84,1.5),(81,1),(82,.5),(81,.5),(77,1),(72,2),(82,1),(86,.5),(82,1.5),(79,1),(81,.5),(79,.5),(77,3),(74,1),(77,.5),(81,1.5),(77,1),(82,1),(81,.5),(77,.5),(74,2),(76,.5),(79,.5),(82,1),(79,1),(76,1),(77,3),(None,1)],lambda f,d:marimba(f,max(.4,d),.34)+flute(f,max(.4,d),.13),
 lambda i:[(k,(lambda f,a:lambda:tom(f,a))(f,a)) for k,f,a in((0,62,.65),(.75,96,.32),(1.25,118,.22),(1.5,96,.36),(2,62,.5),(2.5,118,.26),(3,96,.38),(3.5,140,.22),(3.75,140,.16))]+[(k/2,lambda:shaker(.06)) for k in range(8)]+[(2,lambda:clap(.10))],wet=.3)
# Kanat: yarasa sürüsünün çırpınışı.
def flap(a): t=T(.075); return a*bp(nz(.075),250,1900)[:len(t)]*np.sin(np.pi*t/.075)**2
g=np.random.RandomState(4); save('kanat',mix(1.5,[(.02+k*.085+g.uniform(-.012,.012),flap(.9*np.sin(np.pi*(k+1)/17))) for k in range(16)]+[(k*.071+.1,flap(.5)) for k in range(15)]+[(g.uniform(.1,1.2),sweep(4200,3100,.045)*np.hanning(len(T(.045)))*.10) for _ in range(5)]),.5,rev=.3)
