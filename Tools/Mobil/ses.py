"""Mobil oyunların sesleri: hepsi numpy ile üretilir."""
import sys,os,numpy as np, soundfile as sf; from scipy.signal import butter,sosfilt,fftconvolve
S=os.path.dirname(os.path.abspath(__file__))+'/ses/'; R=44100; rg=np.random.RandomState(7); PI2=2*np.pi
T=lambda d:np.arange(int(d*R))/R
def lp(x,f,o=2): return sosfilt(butter(o,min(f,R*.45),'low',fs=R,output='sos'),x)
def hp(x,f,o=2): return sosfilt(butter(o,f,'high',fs=R,output='sos'),x)
def bp(x,a,b,o=2): return sosfilt(butter(o,[a,b],'band',fs=R,output='sos'),x)
def env(n,a=.004,r=None,k=5): t=np.arange(n)/R; d=n/R; return np.minimum(1,t/a)*np.exp(-k*t/d)*np.minimum(1,(d-t)/.01)
hz=lambda m:440*2**((m-69)/12)
def bell(f,d,a=.5,i=3.0,r=3.5): t=T(d); e=np.exp(-t*5/d); return a*np.sin(PI2*f*t+i*e*np.sin(PI2*f*r*t))*e*np.minimum(1,t/.002)*np.minimum(1,(d-t)/.02)
def marimba(f,d=.5,a=.5): t=T(d); return a*np.minimum(1,t/.002)*(np.sin(PI2*f*t)*np.exp(-t*7)+.35*np.sin(PI2*f*3.93*t)*np.exp(-t*22)+.12*np.sin(PI2*f*9.6*t)*np.exp(-t*50))*np.minimum(1,(d-t)/.02)
def pluck(f,d,a=.5,b=.5,damp=.996):
    n=int(R/f); buf=lp(rg.uniform(-1,1,n),6000*b+1200); N=int(d*R); o=np.empty(N); 
    k=int(np.ceil(N/n)); cur=buf.copy()
    for i in range(k): o[i*n:min(N,(i+1)*n)]=cur[:min(N,(i+1)*n)-i*n]; cur=damp*.5*(cur+np.roll(cur,1))
    return a*o*np.minimum(1,(np.arange(N)[::-1])/(.03*R))
def saw(f,d,a=.4,cut=2500,at=.01,rel=.05,det=.006): t=T(d); x=sum(((t*f*(1+q)+rg.rand())%1)*2-1 for q in(-det,0,det))/3; return a*lp(x,cut)*np.minimum(1,t/at)*np.minimum(1,(d-t)/rel)
def brass(f,d,a=.4): t=T(d); e=np.minimum(1,t/.04)*np.minimum(1,(d-t)/.08); x=sum(((t*f*(1+q))%1)*2-1 for q in(-.004,.003))/2; return a*(lp(x,900)*.5+lp(x,2600)*.5*e)*e
def kick(a=.9): t=T(.28); return a*np.sin(PI2*(48*t+ 38*(1-np.exp(-t*28))/28*6))*np.exp(-t*13)
def snare(a=.5): t=T(.2); return a*(bp(rg.randn(len(t)),900,7000)*np.exp(-t*22)*.6+np.sin(PI2*185*t)*np.exp(-t*26)*.5)
def hat(a=.2,d=.05): t=T(d); return a*hp(rg.randn(len(t)),7500)*np.exp(-t*5/d)
def clap(a=.4): t=T(.18); n=bp(rg.randn(len(t)),900,3800); e=np.exp(-t*28)+sum(np.exp(-np.maximum(0,t-q)*220)*(t>=q) for q in(.0,.011,.022)); return a*n*e*.6
def mix(d,parts):
    o=np.zeros(int(d*R)+R)
    for at,x in parts: i=int(at*R); j=min(len(o),i+len(x)); o[i:j]+=x[:j-i]
    return o[:int(d*R)]
def room(x,s=.22,d=.5,seed=3): n=int(d*R); g=np.random.RandomState(seed); ir=np.stack([g.randn(n)*np.exp(-np.arange(n)/R*7/d) for _ in(0,1)]); ir=np.stack([lp(q,5200) for q in ir]); ir/=np.sqrt((ir**2).sum(1,keepdims=True)); y=np.stack([x,x]) if x.ndim==1 else x; w=np.stack([fftconvolve(y[k],ir[k])[:y.shape[1]] for k in(0,1)]); return y+w*s
def save(n,x,pk=.8,st=False,rev=0):
    if rev: x=room(np.concatenate([x,np.zeros(int(.35*R))]),rev)
    if x.ndim==2 and not st: x=x.mean(0)
    x=x/np.abs(x).max()*pk; sf.write(S+n+'.wav',x.T.astype(np.float32),R,subtype='PCM_16')
nz=lambda d:rg.randn(int(d*R))
def sweep(a,b,d,k=1): t=T(d); f=a*(b/a)**(t/d)**k if False else a*(b/a)**(t/d); return np.sin(PI2*np.cumsum(f)/R)
# ---- arayüz ve telefon
save('tik',mix(.06,[(0,marimba(1500,.05,.6)),(0,hat(.2,.02))]),.45); save('ac',mix(.3,[(0,bell(660,.2,.4,1)),(.07,bell(990,.22,.4,1))]),.45); save('kapat',mix(.3,[(0,bell(880,.2,.4,1)),(.07,bell(587,.22,.4,1))]),.4)
save('bildirim',mix(.7,[(0,bell(1175,.35,.5,1.2)),(.12,bell(1568,.5,.5,1.2))]),.55,rev=.15); save('zil',mix(1.9,[(i*.09+(0 if i<6 else .35),marimba(hz(m),.3,.6)) for i,m in enumerate([76,79,83,88,83,79,76,79,83,88,83,79])]),.6,rev=.15)
sq=lambda f,d:np.sign(np.sin(PI2*f*T(d)))*np.minimum(1,np.minimum(T(d)/.003,(d-T(d))/.003)); save('tus',lp(sq(1050,.05),3500),.3); save('tuszil',lp(np.concatenate([np.concatenate([sq(hz(m),.12),np.zeros(int(.02*R))]) for m in(76,74,66,68,73,71,62,64,71,69,61,64,69)]),4200),.35); save('cal',lp(np.concatenate([(np.sin(PI2*440*T(1))+np.sin(PI2*480*T(1)))*.5,np.zeros(int(.6*R))]),2000),.35)
save('para',mix(.5,[(0,bell(1319,.25,.5,1.6)),(.08,bell(1760,.42,.6,1.6)),(0,hat(.2,.05))]),.55,rev=.1); save('hata',lp(np.concatenate([sq(196,.09),np.zeros(int(.03*R)),sq(156,.14)]),1500),.35); save('klik',np.concatenate([nz(.004)*1,nz(.02)*np.exp(-T(.02)*200)*.4]),.4); save('deklansor',mix(.25,[(0,bp(nz(.05),1500,8000)*np.exp(-T(.05)*70)),(.09,bp(nz(.09),900,6000)*np.exp(-T(.09)*45))]),.6)
# ---- slot
save('cevir',bp(nz(.32),500,5000)*np.sin(np.pi*T(.32)/.32)**1.5*.8+sweep(240,720,.32)*np.sin(np.pi*T(.32)/.32)*.18,.45); save('dur',mix(.16,[(0,marimba(196,.15,.7)),(0,bp(nz(.05),300,2500)*np.exp(-T(.05)*80)*.7)]),.55); save('dus',mix(.1,[(0,marimba(330,.09,.5)),(0,hat(.1,.02))]),.4)
for i,m in enumerate((0,2,4,7,9,12,14,16)): save(f'patla{i}',mix(.42,[(0,marimba(hz(72+m),.3,.6)),(.03,bell(hz(84+m),.35,.25,1.5)),(0,bp(nz(.08),1200,9000)*np.exp(-T(.08)*50)*.4)]),.55)
for i,m in enumerate((72,76,79,84,88)): save(f'sacilim{i}',mix(1.0,[(0,bell(hz(m),.9,.5,2.2)),(.05,bell(hz(m+7),.8,.35,2.2)),(.1,bell(hz(m+12),.8,.35,2.2)),(0,hp(nz(.5),6000)*np.exp(-T(.5)*7)*.10)]),.6,rev=.3)
save('kazan0',mix(.7,[(i*.07,marimba(hz(m),.35,.6)) for i,m in enumerate((72,76,79,84))]),.5,rev=.12); save('kazan1',mix(1.1,[(i*.075,bell(hz(m),.5,.4,1.6)) for i,m in enumerate((67,72,76,79,84,88))]+[(.45,bell(hz(91),.6,.4,1.6))]),.55,rev=.2)
save('kazan2',mix(2.0,[(a,brass(hz(m),d,.3)) for a,d,ms in((0,.16,(60,64,67)),(.18,.16,(60,64,67)),(.36,.2,(62,65,69)),(.58,1.2,(64,67,72,76))) for m in ms]+[(.58+i*.07,bell(hz(m),.6,.25,2)) for i,m in enumerate((76,79,84,88,91,96))]+[(0,kick()),(.58,kick()),(.58,hp(nz(1.1),5000)*np.exp(-T(1.1)*3.5)*.22)]),.7,rev=.25)
save('carpan',mix(.6,[(0,sweep(300,1500,.25)*np.minimum(1,T(.25)/.02)*.35*np.minimum(1,(.25-T(.25))/.05)),(.2,bell(1568,.4,.5,2.4)),(.24,bell(2093,.35,.4,2.4))]),.55,rev=.15); save('bomba',mix(.9,[(0,kick(1)),(0,lp(nz(.8),1100)*np.exp(-T(.8)*6)*1.1),(0,bp(nz(.25),1500,9000)*np.exp(-T(.25)*16)*.4),(.1,bell(1319,.6,.25,3))]),.75,rev=.2)
save('simsek',mix(1.3,[(0,hp(nz(.16),2500)*np.exp(-T(.16)*22)*1.0),(.03,lp(nz(1.2),420)*np.exp(-T(1.2)*3.2)*2.6),(.09,bp(nz(.3),400,3000)*np.exp(-T(.3)*12)*.6)]),.8,rev=.25)
save('bonus',mix(3.2,[(a,brass(hz(m),d,.28)) for a,d,ms in((0,.14,(67,71,74)),(.16,.14,(67,71,74)),(.32,.14,(67,71,74)),(.48,.42,(72,76,79)),(.95,.18,(74,77,81)),(1.15,1.7,(76,79,84))) for m in ms]+[(q,kick(.9)) for q in(0,.48,.95,1.15)]+[(1.15+i*.09,bell(hz(76+m),.7,.22,2.2)) for i,m in enumerate((0,3,8,12,15,20,24))]+[(1.15,hp(nz(1.8),5200)*np.exp(-T(1.8)*2.4)*.22)]),.75,rev=.3)
save('ozet',mix(2.6,[(i*.11,marimba(hz(m),.5,.5)) for i,m in enumerate((60,64,67,72,76,79,84))]+[(.8,brass(hz(m),1.5,.2)) for m in(60,67,72,76)]+[(.8,hp(nz(1.4),5000)*np.exp(-T(1.4)*3)*.18)]),.65,rev=.25)
save('say',mix(.06,[(0,bell(1760,.055,.5,1.2))]),.32); save('gerilim',mix(2.4,[(0,saw(hz(45),2.4,.25,500,.3,.3)),(0,saw(hz(57),2.4,.18,900,.8,.3))]+[(i*.12,hat(.16+.01*i,.05)) for i in range(19)]+[(i*.12,marimba(hz(57+i*.7),.15,.12+.012*i)) for i in range(19)]),.5)
# ---- hızlı oyunlar
t=T(2.0); f=92; x=sum(np.sin(PI2*f*k*t+(k*1.7))*a for k,a in((1,.5),(2,.6),(3,.4),(4,.35),(6,.2),(8,.12))); x=x*(1+.35*np.sin(PI2*23*t))+lp(rg.randn(len(t)),900)*.25; n=int(.2*R); w=np.linspace(0,1,n); x[:n]=x[:n]*w+x[-n:]*(1-w); save('motor',x[:-n],.5)
save('patlama',mix(1.4,[(0,lp(nz(1.4),700)*np.exp(-T(1.4)*4)*2),(0,bp(nz(.4),900,7000)*np.exp(-T(.4)*12)*.6),(0,kick(1.2))]),.85,rev=.2); save('cek',mix(.9,[(i*.05,bell(hz(m),.4,.4,1.8)) for i,m in enumerate((79,84,88,91,96))]+[(.2,hat(.2,.2))]),.6,rev=.18); save('adim',mix(.3,[(0,marimba(523,.25,.6)),(.05,marimba(784,.25,.5))]),.5); save('elmas',mix(.5,[(0,bell(1319,.4,.45,2)),(.05,bell(1976,.4,.35,2))]),.5,rev=.15); save('kaybet',mix(.9,[(i*.16,saw(hz(m),.2,.4,1200)) for i,m in enumerate((60,58,55))]+[(.48,saw(hz(51),.4,.4,900,.01,.2))]),.5)
save('civi',mix(.08,[(0,marimba(1046,.07,.5))]),.3); save('kart',bp(nz(.09),1500,9000)*np.sin(np.pi*T(.09)/.09)*.8,.4); save('vurus',mix(.3,[(0,kick(1)),(0,bp(nz(.05),400,3500)*np.exp(-T(.05)*70)*.9)]),.75); save('direk',mix(.5,[(0,bell(520,.45,.6,1.2,2.76)),(0,kick(.6))]),.6)
def crowd(d,seed): g=np.random.RandomState(seed); n=int(d*R); x=np.zeros(n)
def crowd(d,seed,up):
    g=np.random.RandomState(seed); n=int(d*R); x=np.zeros(n); t=np.arange(n)/R
    for _ in range(46): f=g.uniform(180,420)*(1+.10*up*np.minimum(1,t/.4)); v=1+.02*np.sin(PI2*g.uniform(4,7)*t+g.rand()*6); ph=np.cumsum(f*v)/R+g.rand(); s=((ph%1)*2-1); x+=s*g.uniform(.4,1)
    x=bp(x/14,350,2600)+bp(g.randn(n),500,4000)*.35; return x*np.minimum(1,t/.12)*np.exp(-np.maximum(0,t-d*.35)*2.6/d)
save('gol',crowd(2.4,2,1),.65,rev=.3); save('kacti',crowd(1.5,5,-2)*.9,.5,rev=.3); save('duduk',mix(.5,[(0,np.sin(PI2*2700*T(.4)+3*np.sin(PI2*38*T(.4)))*np.minimum(1,T(.4)/.02)*np.minimum(1,(.4-T(.4))/.05))]),.35)
def cluck(f): t=T(.09); return np.sin(PI2*np.cumsum(f*(1+.5*np.exp(-t*40)))/R+2.2*np.sin(PI2*f*2*t))*np.sin(np.pi*t/.09)
save('gidak',mix(.75,[(0,cluck(620)),(.13,cluck(600)),(.26,cluck(640)),(.42,np.sin(PI2*np.cumsum(760+260*np.sin(np.pi*T(.28)/.28))/R+1.8*np.sin(PI2*1500*T(.28)))*np.sin(np.pi*T(.28)/.28))]),.5); save('korna',mix(.55,[(0,saw(392,.2,.4,2600)),(0,saw(494,.2,.4,2600)),(.26,saw(392,.28,.4,2600)),(.26,saw(494,.28,.4,2600))]),.5); save('ezil',mix(.5,[(0,kick(1.1)),(0,bp(nz(.14),300,2600)*np.exp(-T(.14)*26)),(.07,bp(nz(.2),1500,8000)*np.exp(-T(.2)*20)*.3)]),.7)
save('kazi',bp(nz(.5),2200,9000)*(.6+.4*np.abs(np.sin(PI2*9*T(.5))))*np.minimum(1,np.minimum(T(.5)/.02,(.5-T(.5))/.05)),.3); save('cita',mix(.05,[(0,marimba(880,.045,.5)),(0,bp(nz(.012),1500,8000)*.7)]),.38); save('kapi',mix(.7,[(0,saw(82,.45,.4,700,.05,.1)*(1+.5*np.sin(PI2*17*T(.45)))),(.4,kick(.8)),(.4,bp(nz(.08),200,1800)*np.exp(-T(.08)*50))]),.5); save('kahkaha',mix(1.0,[(i*.17,saw(150-i*8,.12,.5,1300)) for i in range(5)]),.5,rev=.35); save('kutuac',mix(.8,[(0,bp(nz(.1),500,5000)*np.exp(-T(.1)*30)*.6)]+[(.08+i*.06,bell(hz(m),.45,.35,2)) for i,m in enumerate((76,80,83,88,92))]),.55,rev=.2)
t=T(3.0); x=bp(rg.randn(len(t)),900,5200)*(.5+.5*np.sin(PI2*7*t)**2)*.6+lp(rg.randn(len(t)),260)*.7; n=int(.2*R); w=np.linspace(0,1,n); x[:n]=x[:n]*w+x[-n:]*(1-w); save('top_doner',x[:-n],.35); save('top_duser',mix(1.0,[(q,mix(.08,[(0,marimba(1700+rg.uniform(-200,300),.06,a)),(0,bp(nz(.02),2000,9000)*a*.6)])) for q,a in((0,.7),(.13,.6),(.22,.5),(.36,.45),(.44,.35),(.55,.3),(.61,.2))]),.5)
def ogg(p,y):
    with sf.SoundFile(p,'w',R,2,format='OGG',subtype='VORBIS') as f:
        for i in range(0,len(y),8192): f.write(y[i:i+8192])
# ---- müzik döngüleri (sessiz, tekrar eden)
CH={'maj':(0,4,7),'min':(0,3,7),'7':(0,4,7,10),'m7':(0,3,7,10)}
def song(name,bpm,chords,lead,style,scale=1):
    b=60/bpm; bars=len(chords); D=bars*4*b; p=[]
    for i,(r,q) in enumerate(chords):
        t0=i*4*b; ch=[r+k for k in CH[q]]
        if style=='pop':
            for k in range(8): p.append((t0+k*b/2,marimba(hz(ch[(0,1,2,1)[k%4]%len(ch)]+12*(1+(k==4))),.35,.20)))
            for k in(0,1.5,2,3.5): p.append((t0+k*b,saw(hz(r-24 if r-24>28 else r-12),b*.4,.34,420)))
            for m in ch: p.append((t0,saw(hz(m),4*b,.055,1500,.2,.3)))
        elif style=='epik':
            for m in ch: p.append((t0,saw(hz(m-12),4*b,.13,1100,.25,.4))); p.append((t0,saw(hz(m),4*b,.07,2200,.4,.4)))
            for k in range(8): p.append((t0+k*b/2,saw(hz(r-24),b*.3,.26,600))); p.append((t0+k*b/2,pluck(hz(ch[k%len(ch)]+12),.5,.14)))
        elif style=='dogu':
            for k in(0,1,1.5,2.5,3): p.append((t0+k*b,pluck(hz(r-12+(7 if k==2.5 else 0)),.7,.34,.4)))
            p.append((t0,saw(hz(r-12),4*b,.09,700,.4,.4))); p.append((t0,saw(hz(r-5),4*b,.06,900,.4,.4)))
        elif style=='bati':
            for k in range(4): p.append((t0+k*b,pluck(hz(r-24+(7 if k%2 else 0)),.6,.34,.4))); 
            for k in(.5,1.5,2.5,3.5): [p.append((t0+k*b,pluck(hz(m),.35,.12,.8))) for m in ch]
        elif style=='retro':
            for k in range(16): f=hz(ch[k%len(ch)]+12*(k//8)); p.append((t0+k*b/4,lp(sq(f,b*.2),2600)*.07))
            for k in range(8): p.append((t0+k*b/2,saw(hz(r-24),b*.35,.34,700)))
        elif style=='salon':
            for m in ch: p.append((t0,bell(hz(m),3.6*b,.09,.8,1))); p.append((t0+2.5*b,bell(hz(m),1.2*b,.06,.8,1)))
            for k,iv in enumerate((0,7,10 if q!='maj' else 9,7)): p.append((t0+k*b,pluck(hz(r-24+iv),.7,.34,.3)))
        dr={'pop':((0,1.5,2),(1,3)),'epik':((0,2,2.5),(1,3)),'dogu':((0,2.5),(1.5,3)),'bati':((0,2),(1,3)),'retro':((0,1,2,3),(1,3)),'salon':((0,2),())}[style]
        for k in dr[0]: p.append((t0+k*b,kick(.42 if style!='salon' else .22)))
        for k in dr[1]: p.append((t0+k*b,(clap(.22) if style in('pop','retro') else snare(.16))))
        for k in range(8): p.append((t0+k*b/2+(b*.08 if k%2 and style=='salon' else 0),hat(.06 if k%2 else .035)))
    at=0
    for m,d in lead:
        if m: g=dict(pop=lambda:bell(hz(m),max(.35,d*b),.17,1.6),epik=lambda:brass(hz(m),d*b*.95,.13),dogu=lambda:pluck(hz(m),max(.4,d*b*1.2),.36,.9),bati=lambda:pluck(hz(m),max(.4,d*b*1.1),.30,1),retro=lambda:lp(sq(hz(m),d*b*.85),3200)*.10,salon=lambda:marimba(hz(m),max(.4,d*b),.22))[style](); p.append((at*b,g))
        at+=d
    x=mix(D+1.2,p); n=int(D*R); y=x[:n].copy(); y[:len(x)-n]+=x[n:]; y=room(np.concatenate([y,y]),.18,.6)[:,n:2*n]; y=y/np.abs(y).max()*.55; ogg(S+name+'.ogg',y.T.astype(np.float32)); print(name,round(D,1),'sn',at,'vuruş',bars*4)
C,Dm,Em,F,G,Am=(60,'maj'),(62,'min'),(64,'min'),(65,'maj'),(55,'maj'),(57,'min')
song('m_seker',118,[C,Am,F,G,C,Am,F,G],[(79,1),(76,.5),(72,.5),(74,1),(76,1),(72,1),(69,.5),(72,.5),(76,2),(77,1),(76,.5),(77,.5),(81,1),(77,1),(79,1.5),(74,.5),(71,2),(79,1),(84,1),(83,.5),(81,.5),(79,1),(76,1),(81,1),(79,.5),(76,.5),(72,1),(77,1),(81,.5),(77,.5),(76,1),(74,1),(71,.5),(74,.5),(79,1),(83,2)],'pop')
song('m_epik',96,[(57,'min'),(53,'maj'),(60,'maj'),(55,'maj'),(57,'min'),(53,'maj'),(62,'min'),(64,'maj')],[(69,2),(72,1),(76,1),(77,3),(76,1),(72,2),(67,2),(71,3),(None,1),(76,2),(74,1),(72,1),(69,2),(72,2),(74,2),(77,2),(76,1.5),(74,.5),(71,2)],'epik')
song('m_dogu',104,[(57,'min'),(57,'min'),(58,'maj'),(57,'min'),(62,'min'),(58,'maj'),(64,'maj'),(57,'min')],[(69,1),(70,.5),(73,.5),(74,1),(73,.5),(70,.5),(69,2),(None,.5),(76,.5),(74,.5),(73,.5),(74,1),(73,.5),(70,.5),(70,1),(73,1),(69,3),(None,1),(74,1),(76,.5),(77,.5),(76,1),(74,1),(77,1),(76,.5),(74,.5),(73,1),(70,1),(71,1),(74,.5),(73,.5),(71,1),(68,1),(69,3),(None,1)],'dogu')
song('m_bati',112,[(55,'maj'),(55,'maj'),(60,'maj'),(55,'maj'),(52,'min'),(60,'maj'),(50,'7'),(55,'maj')],[(74,.5),(71,.5),(67,1),(71,.5),(74,.5),(79,1),(78,.5),(76,.5),(74,1),(71,2),(76,.5),(79,.5),(76,1),(72,1),(76,1),(74,1.5),(71,.5),(67,2),(71,.5),(74,.5),(76,1),(79,1),(76,1),(72,.5),(76,.5),(79,1),(76,2),(78,.5),(76,.5),(74,.5),(72,.5),(69,1),(74,1),(67,3),(None,1)],'bati')
song('m_retro',128,[(57,'min'),(53,'maj'),(60,'maj'),(55,'maj')]*2,[(81,.5),(76,.5),(72,.5),(76,.5),(81,1),(84,1),(81,1),(77,1),(72,2),(79,.5),(76,.5),(72,.5),(76,.5),(79,1),(84,1),(83,1),(79,1),(74,2),(76,.5),(77,.5),(79,.5),(81,.5),(84,1),(81,1),(77,1),(81,1),(84,2),(83,.5),(84,.5),(83,.5),(79,.5),(76,1),(79,1),(74,1),(71,1),(74,2)],'retro')
song('m_salon',92,[(60,'maj'),(57,'m7'),(62,'m7'),(55,'7'),(64,'m7'),(57,'7'),(62,'m7'),(55,'7')],[(76,1.5),(79,.5),(83,1),(79,1),(76,1),(72,1),(None,2),(77,1.5),(81,.5),(84,1),(81,1),(77,1),(74,1),(None,2),(79,1),(83,.5),(81,.5),(79,1),(76,1),(73,1),(76,1),(81,2),(77,1),(76,.5),(74,.5),(72,1),(69,1),(71,2),(None,2)],'salon')
