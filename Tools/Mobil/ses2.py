"""Efekt yenilemesinin sesleri: kalp atışı, havai fişek, rüzgâr, uçan jeton, kutu çınlaması. Yardımcılar ses.py'den gelir."""
import os
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'ses.py'),encoding='utf-8').read().split('# ---- arayüz')[0])
os.makedirs(S,exist_ok=True)
def thump(f,a): t=T(.22); return a*np.sin(PI2*np.cumsum(f*(1+.9*np.exp(-t*38)))/R)*np.exp(-t*17)*np.minimum(1,t/.004)
save('kalp',lp(mix(.34,[(0,thump(58,1)),(.12,thump(50,.7))]),420),.7)
t=T(1.1); pops=np.zeros(len(t))
for k in range(46):
    i=int((.10+.75*rg.rand()**1.5)*R); n=min(int(.012*R),len(t)-i); pops[i:i+n]+=rg.randn(n)*np.exp(-np.arange(n)/R*420)*rg.uniform(.15,.5)
save('havai',mix(1.1,[(0,lp(nz(.6),900)*np.exp(-T(.6)*9)*1.6),(0,kick(.8)),(0,hp(pops,2600)*.9),(0,bp(nz(.12),900,7000)*np.exp(-T(.12)*34)*.5)]),.6,rev=.35)
t=T(1.25); q=t/1.25; cut=np.sin(np.pi*q**.8); a=bp(nz(1.25),250,1400)*np.sin(np.pi*q)**1.4; b=bp(nz(1.25),1400,8000)*(q**2.2)*np.minimum(1,(1.25-t)/.10)
save('vin',a*.8+b*.7+sweep(120,900,1.25)*q**2*np.minimum(1,(1.25-t)/.08)*.22,.6,rev=.2)
save('jeton',mix(.22,[(0,bell(2637,.20,.5,1.1,2.4)),(.022,bell(3520,.16,.35,1.1,2.4)),(0,hat(.12,.012))]),.4)
save('civil',mix(.7,[(i*.045,bell(hz(m),.35,.3,1.6)) for i,m in enumerate((88,91,95,100,103))]),.45,rev=.25)
