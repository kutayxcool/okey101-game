"""Üçüncü oyun paketinin sesleri: beş ezgi (İrlanda, yılbaşı, fiesta, gizem, ada) ve yeni hareketlerin efektleri. Yardımcılar ses3.py'den gelir."""
import os
_s=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'ses3.py'),encoding='utf-8').read(); exec(_s[_s.index('import os'):_s.index('# Denizci havası')])
if os.environ.get('MOBIL'): S=os.environ['MOBIL']+'/ses/'; os.makedirs(S,exist_ok=True)
def shaker(a=.10,d=.09): t=T(d); return a*hp(nz(d),6000)[:len(t)]*np.sin(np.pi*t/d)**2
def wood(f,a=.4): t=T(.09); return a*np.sin(PI2*f*t)*np.exp(-t*60)+a*.4*np.sin(PI2*f*2.7*t)*np.exp(-t*90)
def sleigh(a=.10): t=T(.13); return a*sum(np.sin(PI2*f*t+q) for q,f in enumerate((5200,6100,7350,8420)))/4*np.exp(-t*22)*np.minimum(1,t/.004)+a*.3*hp(nz(.13),7000)[:len(t)]*np.exp(-t*30)
def fiddle(f,d,a=.22): t=T(d); v=1+.007*np.sin(PI2*6*t)*np.minimum(1,t/.15); x=((np.cumsum(f*v)/R)%1)*2-1; return a*(lp(x,3400)*.7+bp(x,900,2200)*.5)*np.minimum(1,t/.02)*np.minimum(1,(d-t)/.04)
# İrlanda: altı sekizlik oyun havası, keman ve flüt.
loop('m_irlanda',208,6,[(62,'maj'),(62,'maj'),(67,'maj'),(57,'maj'),(62,'maj'),(67,'maj'),(57,'maj'),(62,'maj')],
 lambda r,ch,b,i:[(0,pluck(hz(r-24),.6,.40,.4)),(3,pluck(hz(r-17),.5,.32,.4))]+[(k,pluck(hz(m),.22,.12,.9)) for k in(1,2,4,5) for m in ch]+[(0,reed(hz(r-12),6*b,.05)),(0,reed(hz(r-5),6*b,.04))],
 [(74,1),(78,1),(81,1),(81,1),(78,1),(81,1),(83,1),(81,1),(78,1),(81,1),(78,1),(74,1),(79,1),(83,1),(86,1),(86,1),(83,1),(79,1),(81,1),(79,1),(76,1),(73,1),(76,1),(81,1),
  (74,1),(78,1),(81,1),(86,1),(85,1),(86,1),(83,1),(86,1),(83,1),(79,1),(83,1),(79,1),(81,1),(79,1),(76,1),(73,1),(76,1),(69,1),(74,2),(78,1),(74,2),(None,1)],lambda f,d:fiddle(f,d,.20)+flute(f,d,.13),
 lambda i:[(0,lambda:tom(88,.6)),(3,lambda:tom(110,.42)),(2,lambda:hat(.05)),(5,lambda:hat(.05)),(1,lambda:shaker(.06)),(4,lambda:shaker(.06))])
# Yılbaşı: kızak çanları ve çelesta.
loop('m_noel',132,4,[(60,'maj'),(65,'maj'),(67,'7'),(60,'maj'),(57,'min'),(62,'m7'),(67,'7'),(60,'maj')],
 lambda r,ch,b,i:[(0,pluck(hz(r-24),.8,.40,.35)),(2,pluck(hz(r-17),.7,.32,.35))]+[(k+.5,pluck(hz(m),.25,.10,.7)) for k in range(4) for m in ch]+[(0,saw(hz(m),4*b,.035,1100,.5,.5)) for m in ch],
 [(79,1),(84,1),(83,.5),(84,.5),(86,1),(88,1.5),(86,.5),(84,1),(81,1),(86,1),(83,1),(79,1),(77,1),(76,1),(79,1),(84,2),(81,1),(84,1),(88,1),(86,.5),(84,.5),(86,1),(81,1),(77,1),(81,1),(83,.5),(84,.5),(86,1),(83,1),(79,1),(84,1),(88,1),(84,1),(None,1)],lambda f,d:bell(f,max(.5,d*1.4),.26,1.0,4)+.10*np.sin(PI2*f*T(max(.5,d*1.4)))*np.exp(-T(max(.5,d*1.4))*5),
 lambda i:[(k/2,(lambda a:lambda:sleigh(a))(.24 if k%2==0 else .14)) for k in range(8)]+[(0,lambda:kick(.42)),(2,lambda:kick(.42)),(1,lambda:snare(.10)),(3,lambda:snare(.10))],wet=.30)
def third(f): m=round(69+12*np.log2(f/440)); k=[2,4,6,7,9,11,13]; q=[o*12+n for o in range(11) for n in k]; return hz(q[max(0,min(range(len(q)),key=lambda i:abs(q[i]-m))-2)]) # re majörde iki ses aşağısı
# Fiesta: borular, gitar ve marakas.
loop('m_meksika',116,4,[(62,'maj'),(57,'7'),(57,'7'),(62,'maj'),(67,'maj'),(62,'maj'),(57,'7'),(62,'maj')],
 lambda r,ch,b,i:[(0,pluck(hz(r-24),.6,.46,.4)),(1.5,pluck(hz(r-24),.4,.34,.4)),(2,pluck(hz(r-17),.6,.40,.4)),(3,pluck(hz(r-12),.4,.32,.4))]+[(k+j,pluck(hz(m),.20,.12,.95)) for k in range(4) for j in(.5,.75) for m in ch],
 [(None,.5),(69,.5),(74,.5),(78,.5),(81,1),(78,.5),(74,.5),(79,.75),(78,.25),(76,1),(73,1),(69,1),(None,.5),(69,.5),(73,.5),(76,.5),(79,1),(76,.5),(73,.5),(78,.75),(76,.25),(74,1),(69,1),(74,1),
  (83,1),(83,.5),(81,.5),(79,1),(74,1),(81,1),(81,.5),(79,.5),(78,1),(74,1),(76,.5),(78,.5),(79,.5),(81,.5),(79,.5),(76,.5),(73,1),(74,1),(78,.5),(74,.5),(74,1),(None,1)],lambda f,d:brass(f,d,.17)+brass(third(f),d,.10),
 lambda i:[(k/4,(lambda a:lambda:shaker(a))(.20 if k%4==0 else .10)) for k in range(16)]+[(0,lambda:kick(.55)),(2,lambda:kick(.45)),(1,lambda:clap(.20)),(3,lambda:clap(.20)),(2.5,lambda:clap(.12))])
# Gizem: minör vals, müzik kutusu ve derin yaylılar.
loop('m_gizem',126,3,[(57,'min'),(57,'min'),(62,'min'),(57,'min'),(53,'maj'),(62,'min'),(64,'7'),(57,'min'),(57,'min'),(65,'maj'),(62,'min'),(64,'7')],
 lambda r,ch,b,i:[(0,saw(hz(r-24),3*b,.16,420,.12,.4))]+[(k,pluck(hz(m),.45,.13,.45)) for k in(1,2) for m in ch]+[(0,saw(hz(m-12),3*b,.045,700,.5,.5)) for m in ch],
 [(76,2),(81,1),(80,1),(81,1),(84,1),(82,2),(77,1),(76,3),(81,1),(77,1),(72,1),(74,1),(77,1),(81,1),(80,2),(83,1),(81,3),(88,2),(84,1),(81,1),(84,1),(89,1),(86,1),(82,1),(77,1),(80,2),(None,1)],lambda f,d:bell(f,max(.7,d*1.3),.24,.8,3)+flute(f/2,max(.7,d*1.3),.07),
 lambda i:[(0,lambda:tom(52,.42)),(1,lambda:shaker(.05)),(2,lambda:shaker(.05))]+([(2.5,lambda:wood(900,.10))] if i%2 else []),wet=.45)
# Ada: ahşap tokmaklı çalgı, bongo ve deniz esintisi.
loop('m_tiki',118,4,[(60,'maj'),(60,'maj'),(65,'maj'),(67,'maj'),(57,'min'),(65,'maj'),(67,'7'),(60,'maj')],
 lambda r,ch,b,i:[(0,pluck(hz(r-24),.7,.46,.3)),(1.5,pluck(hz(r-17),.5,.34,.3)),(2.5,pluck(hz(r-12),.5,.34,.3))]+[(k,marimba(hz(ch[j%len(ch)]),.4,.17)) for j,k in enumerate((0,.5,1,1.5,2,2.5,3,3.5))]+[(k,pluck(hz(m),.25,.07,.9)) for k in(1,3) for m in ch],
 [(76,.5),(79,.5),(84,1),(79,.5),(76,.5),(79,1),(81,.5),(79,.5),(76,1),(72,2),(77,.5),(81,.5),(84,1),(81,.5),(77,.5),(81,1),(83,.5),(81,.5),(79,1),(74,2),(76,.5),(81,.5),(84,1),(83,.5),(81,.5),(76,1),(77,1),(81,1),(84,.5),(86,.5),(84,1),(83,1),(81,.5),(79,.5),(77,1),(74,1),(72,1),(76,.5),(79,.5),(84,1),(None,1)],lambda f,d:marimba(f,max(.6,d*1.4),.46)+flute(f,max(.6,d*1.4),.06),
 lambda i:[(k,(lambda f,a:lambda:tom(f,a))(f,a)) for k,f,a in((0,96,.55),(.75,150,.32),(1.5,150,.36),(2,96,.45),(2.75,196,.30),(3,196,.34),(3.5,150,.32))]+[(k/2,lambda:shaker(.09)) for k in range(8)],wet=.26)
# ---- efektler
save('kapak',mix(.6,[(0,bp(nz(.24),250,1800)*np.sin(np.pi*T(.24)/.24)*.8),(.20,wood(330,.9)),(.20,tom(76,.8)),(.26,wood(240,.5)),(.20,bp(nz(.12),900,5000)*np.exp(-T(.12)*34)*.4)]),.6,rev=.18)
save('davul',mix(1.0,[(0,tom(64,1.1)),(.13,tom(82,.8)),(.24,tom(110,.8)),(.24,bp(nz(.05),400,3000)*np.exp(-T(.05)*50)*.4)]),.65,rev=.3)
g=np.random.RandomState(9); save('zar',mix(1.0,[(k,wood(g.uniform(820,1700),q)+0) for k,q in((0,.5),(.07,.7),(.13,.5),(.20,.8),(.30,.6),(.38,.7),(.50,.55),(.60,.5),(.72,.6),(.80,.35))]+[(k,tom(120,.22)) for k in(.07,.20,.38,.60,.80)]),.55,rev=.12)
t=T(.7); save('gecit',mix(1.0,[(0,sweep(180,900,.7)[:len(t)]*np.sin(np.pi*t/.7)**2*.35),(0,bp(nz(.7),300,2600)[:len(t)]*np.sin(np.pi*t/.7)*(1+.6*np.sin(PI2*13*t))*.55),(.34,bell(620,.6,.30,2.2,1.5)),(.38,bell(930,.6,.22,2,1.5))]),.55,rev=.35)
save('sayfa',mix(1.5,[(0,bp(nz(.30),1200,8000)*np.sin(np.pi*T(.30)/.30)**1.5*.8),(.16,bp(nz(.26),700,6000)*np.sin(np.pi*T(.26)/.26)**1.5*.6)]+[(.30+i*.09,bell(hz(m),.9,.26,1.6,1.41)) for i,m in enumerate((69,72,75,78))]+[(.25,saw(55,1.1,.25,260,.3,.5))]),.55,rev=.5)
save('silah',mix(.9,[(0,nz(.05)*np.exp(-T(.05)*50)*1.1),(0,lp(nz(.5),1600)*np.exp(-T(.5)*13)*1.3),(0,kick(1.2)),(.02,hp(nz(.3),2500)*np.exp(-T(.3)*16)*.4)]),.6,rev=.35)
save('doldur',mix(.7,[(0,wood(1500,.5)),(0,bell(2600,.12,.22,2,1.7)),(.13,bp(nz(.16),1800,8000)*np.sin(np.pi*T(.16)/.16)*.35)]+[(.14+i*.05,wood(2100+i*160,.30)) for i in range(4)]+[(.40,wood(1100,.8)),(.40,bell(1900,.2,.25,2.4,1.41))]),.5,rev=.12)
save('pinyata',mix(1.5,[(0,lp(nz(.3),2600)*np.exp(-T(.3)*17)*1.1),(0,tom(92,1)),(.02,hp(nz(.4),4000)*np.exp(-T(.4)*9)*.35)]+[(.10+g.uniform(0,.8),bell(g.uniform(1500,3400),.3,g.uniform(.08,.2),1.4)) for _ in range(22)]+[(.10+g.uniform(0,.9),wood(g.uniform(900,2200),g.uniform(.1,.25))) for _ in range(18)]),.6,rev=.25)
