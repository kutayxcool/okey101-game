"""Dördüncü slot grubunun ezgileri: tren (demiryolu havası), masal (müzik kutusu valsi), soygun (gizli iş cazı) ve dört ses: tren düdüğü, yılan, arı, kasa kapısı. Yardımcılar ses3.py ve ses4.py'den gelir."""
import os
_d=os.path.dirname(os.path.abspath(__file__))
_s=open(os.path.join(_d,'ses3.py'),encoding='utf-8').read(); exec(_s[_s.index('import os'):_s.index('# Denizci havası')])
_s=open(os.path.join(_d,'ses4.py'),encoding='utf-8').read(); exec(_s[_s.index('def shaker'):_s.index('# İrlanda')])
if os.environ.get('MOBIL'): S=os.environ['MOBIL']+'/ses/'; os.makedirs(S,exist_ok=True)
# Tren: ray tıkırtısı gibi fırçalı davul, banço ve keman (re majör).
loop('m_tren',160,4,[(62,'maj'),(62,'maj'),(67,'maj'),(62,'maj'),(59,'min'),(67,'maj'),(57,'7'),(62,'maj')],
 lambda r,ch,b,i:[(k,pluck(hz(r-24+n),.5,.44,.35)) for k,n in((0,0),(2,-5 if r>57 else 7))]+[(k/2,pluck(hz(ch[(0,1,2,0,1,2,0,1)[k]%len(ch)]+(12 if k in(2,5) else 0)),.22,.17,.98)) for k in range(8)]+[(k,pluck(hz(m-12),.14,.09,.9)) for k in(1,3) for m in ch],
 [(74,.5),(76,.5),(78,1),(81,1),(78,1),(81,1.5),(78,.5),(74,2),(79,1),(83,.5),(81,.5),(79,1),(74,1),(78,1),(76,.5),(74,.5),(69,2),
  (71,.5),(74,.5),(78,1),(74,1),(71,1),(79,1),(78,.5),(76,.5),(74,1),(71,1),(73,.5),(76,.5),(79,1),(76,.5),(73,.5),(69,1),(74,1),(78,.5),(76,.5),(74,1),(None,1)],lambda f,d:fiddle(f,max(.2,d),.18)+pluck(f,max(.2,d),.14,.9),
 lambda i:[(k/4,(lambda a:lambda:shaker(a,.06))(.15 if k%4==2 else .06 if k%2 else .09)) for k in range(16)]+[(0,lambda:kick(.45)),(2,lambda:kick(.45)),(1,lambda:snare(.16)),(3,lambda:snare(.16)),(3.75,lambda:snare(.08))],wet=.14)
# Masal: müzik kutusu, yumuşak yaylılar, üçte dört vals; araya giren yabancı sesler havayı tuhaflaştırır.
loop('m_masal',148,3,[(60,'maj'),(60,'maj'),(56,'maj'),(60,'maj'),(65,'maj'),(65,'min'),(67,'7'),(67,'7'),(60,'maj'),(64,'min'),(56,'maj'),(65,'min'),(60,'maj'),(67,'7'),(60,'maj'),(60,'maj')],
 lambda r,ch,b,i:[(0,pluck(hz(r-24 if r>59 else r-12),.9,.36,.3))]+[(k,bell(hz(m),.5*b,.07,.6,1)) for k in(1,2) for m in ch[:3]]+[(0,saw(hz(m-12),3*b,.035,1100,.25,.3)) for m in ch[:3]],
 [(79,1),(84,1),(88,1),(86,.5),(84,.5),(79,2),(80,1),(84,1),(87,1),(84,3),(81,1),(84,1),(89,1),(88,.5),(89,.5),(80,2),(83,1),(86,1),(89,1),(86,.5),(83,.5),(79,2),
  (88,1),(84,1),(79,1),(83,1),(88,1),(91,1),(92,1.5),(87,.5),(84,1),(89,1),(80,1),(77,1),(79,1),(84,1),(88,1),(86,1),(83,.5),(81,.5),(79,1),(84,3),(None,3)],lambda f,d:bell(f,max(.7,d*1.6),.26,1.0,4)+.35*bell(f*2,max(.7,d*1.6),.16,.6,3),
 lambda i:[(0,lambda:sleigh(.06)),(1,lambda:wood(1500,.05)),(2,lambda:wood(1500,.05))],wet=.38)
# Soygun: yürüyen kontrbas, parmak şıklatması, titrek vibrafon (la minör).
sik=lambda a=.3: bp(nz(.05),1600,5200)*np.exp(-T(.05)*95)*a+a*.5*np.sin(PI2*1900*T(.05))*np.exp(-T(.05)*130)
bas=((0,3,4,5),(7,6,5,3),(0,2,3,5),(0,-2,-4,-5),(0,4,7,9),(0,4,7,8),(0,3,7,10),(0,-1,-3,-1))
def vib(f,d,a=.3): t=T(max(.5,d*1.4)); return a*(np.sin(PI2*f*t)+.18*np.sin(PI2*f*4*t)*np.exp(-t*9))*(1+.22*np.sin(PI2*5.5*t))*np.exp(-t*2.6)*np.minimum(1,t/.004)*np.minimum(1,(t[-1]-t+1e-4)/.05)
loop('m_soygun',122,4,[(57,'min'),(57,'min'),(62,'min'),(57,'min'),(65,'7'),(64,'7'),(57,'min'),(64,'7')],
 lambda r,ch,b,i:[(k,pluck(hz(r-(12 if r<60 else 24)+n),.62,.50,.25)) for k,n in enumerate(bas[i])]+[(q,pluck(hz(m),.16,.09,.7)) for q in(1.66,3) for m in ch],
 [(None,1),(76,.66),(75,.34),(76,1),(72,1),(69,2),(None,1),(68,.66),(69,.34),(None,1),(74,.66),(77,.34),(81,1),(80,.66),(77,.34),(76,2),(72,1),(69,1),
  (None,.66),(75,.34),(77,1),(81,.66),(79,.34),(75,1),(76,1.66),(74,.34),(71,1),(68,1),(69,.66),(72,.34),(76,1),(81,1),(84,1),(83,1.66),(80,.34),(76,1),(None,1)],vib,
 lambda i:[(1,lambda:sik(.34)),(3,lambda:sik(.34))]+[(q,(lambda a:lambda:hat(a,.07))(a)) for q,a in((0,.07),(1,.05),(1.66,.05),(2,.07),(3,.05),(3.66,.05))]+[(0,lambda:kick(.28))],wet=.26)
# Tren düdüğü: üç sesli buharlı düdük ve üç tıkırtı.
t=T(1.15); w=(np.minimum(1,t/.05)*np.minimum(1,(1.15-t)/.18)); bend=1-.05*np.exp(-t*16); x=sum(np.sin(PI2*np.cumsum(f*bend)/R+.6*np.sin(PI2*f*2*t))*a for f,a in((466,.5),(554,.45),(698,.4),(932,.12)))
save('tren',mix(1.5,[(0,(x*.6+bp(nz(1.15),900,5200)[:len(t)]*.30)*w)]+[(.85+k*.16,lp(nz(.12),1500)*np.exp(-T(.12)*30)*(1.1-.2*k)) for k in range(4)]),.55,rev=.25)
# Yılan tıslaması, arı vızıltısı, kasa kapısı.
t=T(.62); save('tisla',hp(nz(.62),3600)[:len(t)]*(.65+.35*np.sin(PI2*31*t))*np.minimum(1,t/.06)*np.exp(-t*3.4),.34,rev=.08)
t=T(.55); f=205+28*np.sin(PI2*4.2*t)+60*t; x=((np.cumsum(f)/R)%1)*2-1; save('viz',(bp(x,250,2600)+.4*bp(((np.cumsum(f*1.014)/R)%1)*2-1,300,3000))*np.sin(np.pi*t/.55)**.8,.32,rev=.06)
save('kasa',mix(1.2,[(0,kick(1)),(0,bell(196,.9,.5,2.2,1.41)),(0,bell(311,.6,.3,2.0,2.76)),(0,bp(nz(.10),500,5000)*np.exp(-T(.10)*45)*.9),(.16,bell(1480,.12,.22,1.2,2.1)),(.24,bell(1240,.12,.22,1.2,2.1)),(.34,lp(nz(.3),900)*np.exp(-T(.3)*12)*.7)]),.62,rev=.22)
