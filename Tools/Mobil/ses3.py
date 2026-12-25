"""İkinci oyun paketinin sesleri: beş yeni ezgi ve yeni oyunların efektleri. Yardımcılar ses.py'den gelir."""
import os
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'ses.py'),encoding='utf-8').read(); exec(src.split('# ---- arayüz')[0]); exec(src[src.index('def ogg('):src.index("CH={")]); CH={'maj':(0,4,7),'min':(0,3,7),'7':(0,4,7,10),'m7':(0,3,7,10),'5':(0,7,12)}
os.makedirs(S,exist_ok=True)
def flute(f,d,a=.3): t=T(d); v=1+.006*np.sin(PI2*5.2*t)*np.minimum(1,t/.25); p=PI2*np.cumsum(f*v)/R; return a*(np.sin(p)+.28*np.sin(2*p)+.10*np.sin(3*p)+.05*lp(nz(d),4000)[:len(t)])*np.minimum(1,t/.05)*np.minimum(1,(d-t)/.07)
def reed(f,d,a=.3): t=T(d); v=1+.004*np.sin(PI2*5.6*t); p=(np.cumsum(f*v)/R); x=sum(((p*(1+q))%1)*2-1 for q in(-.003,.004))/2; return a*bp(x,280,3000)*np.minimum(1,t/.03)*np.minimum(1,(d-t)/.05)
def tom(f,a=.8): t=T(.42); return a*np.sin(PI2*np.cumsum(f*(1+.7*np.exp(-t*24)))/R)*np.exp(-t*8.5)+a*.18*lp(nz(.42),900)*np.exp(-t*30)
def loop(name,bpm,beats,chords,parts,lead,voice,drums,pk=.55,wet=.18):
    """parts(kök, akor sesleri, ölçü süresi) → (vuruş, ses); drums → bir ölçüdeki (vuruş, ses)."""
    b=60/bpm; D=len(chords)*beats*b; p=[]
    for i,(r,q) in enumerate(chords):
        t0=i*beats*b; ch=[r+k for k in CH[q]]
        for at,x in parts(r,ch,b,i): p.append((t0+at*b,x))
        for at,x in drums(i): p.append((t0+at*b,x()))
    at=0
    for m,d in lead:
        if m: p.append((at*b,voice(hz(m),max(.16,d*b*.96))))
        at+=d
    assert abs(at-len(chords)*beats)<1e-6,(name,at,len(chords)*beats)
    x=mix(D+1.2,p); n=int(D*R); y=x[:n].copy(); y[:len(x)-n]+=x[n:]; y=room(np.concatenate([y,y]),wet,.6)[:,n:2*n]; y=y/np.abs(y).max()*pk; ogg(S+name+'.ogg',y.T.astype(np.float32)); print(name,round(D,1),'sn')
# Denizci havası: altı sekizlik, körük ve düdük.
loop('m_deniz',176,6,[(62,'min'),(60,'maj'),(62,'min'),(57,'min'),(65,'maj'),(60,'maj'),(57,'7'),(62,'min')],
 lambda r,ch,b,i:[(0,pluck(hz(r-24),.7,.42,.4)),(3,pluck(hz(r-17),.6,.34,.4))]+[(k,pluck(hz(m),.3,.13,.8)) for k in(1,2,4,5) for m in ch]+[(0,reed(hz(m),6*b,.045)) for m in ch],
 [(74,2),(74,1),(77,2),(74,1),(72,2),(72,1),(76,2),(72,1),(74,2),(74,1),(77,1),(79,1),(81,1),(79,1),(77,1),(76,1),(74,3),(81,2),(81,1),(81,1),(79,1),(77,1),(79,2),(76,1),(72,3),(77,1),(76,1),(74,1),(73,2),(76,1),(74,3),(74,2),(None,1)],lambda f,d:reed(f,d,.26)+0*T(d),
 lambda i:[(0,lambda:kick(.5)),(3,lambda:clap(.24)),(2,lambda:hat(.05)),(5,lambda:hat(.05))])
# Kuzey: davullar ve boş beşliler, boynuz sesi.
loop('m_kuzey',84,4,[(50,'5'),(50,'5'),(48,'5'),(50,'5'),(53,'5'),(48,'5'),(45,'5'),(50,'5')],
 lambda r,ch,b,i:[(0,saw(hz(m-12),4*b,.13,800,.3,.5)) for m in ch]+[(k,saw(hz(r-12),b*.28,.16,900)) for k in(0,.75,1.5,2,2.75,3.5)],
 [(62,2),(65,1),(67,1),(69,3),(67,1),(67,1.5),(65,.5),(64,1),(60,1),(62,4),(69,2),(72,1),(69,1),(67,2),(64,2),(65,1),(64,1),(62,1),(60,1),(62,3),(None,1)],lambda f,d:brass(f,d,.20),
 lambda i:[(0,lambda:tom(62,1)),(.75,lambda:tom(62,.5)),(1.5,lambda:tom(84,.7)),(2,lambda:tom(62,.9)),(2.75,lambda:tom(84,.5)),(3.5,lambda:tom(104,.6))]+([(3.75,lambda:tom(104,.5))] if i%2 else []),wet=.34)
# Uzay: geniş tuşlar ve kayan arpej.
loop('m_uzay',104,4,[(57,'m7'),(53,'maj'),(60,'maj'),(55,'maj'),(57,'m7'),(53,'maj'),(62,'m7'),(64,'min')],
 lambda r,ch,b,i:[(0,saw(hz(m),4*b,.075,700+260*(i%4),.7,.8,.010)) for m in ch]+[(k/4,bell(hz(ch[(k*3)%len(ch)]+12*(1+(k//2)%2)),.34,.085,1.2,2)) for k in range(16)]+[(k,saw(hz(r-24),b*.42,.32,380)) for k in(0,1.5,2.5)],
 [(76,3),(79,1),(81,2),(77,2),(79,3),(76,1),(74,4),(84,2),(83,1),(79,1),(81,3),(77,1),(77,1),(76,1),(74,2),(71,2),(74,2)],lambda f,d:flute(f,d,.16),
 lambda i:[(0,lambda:kick(.5)),(2,lambda:kick(.5)),(1,lambda:snare(.14)),(3,lambda:snare(.14))]+[(k/2,lambda:hat(.045)) for k in range(8)],wet=.36)
# Ejder: beş sesli dizi, çekme telli ve flüt.
loop('m_ejder',92,4,[(57,'5'),(57,'5'),(60,'5'),(55,'5'),(57,'5'),(62,'5'),(55,'5'),(57,'5')],
 lambda r,ch,b,i:[(k,pluck(hz(m),.9,.22,.8)) for k,m in zip((0,.5,1,1.5,2,2.5,3,3.5),[(r-12),(r),(r+7),(r+12),(r+14),(r+12),(r+7),(r)])]+[(0,saw(hz(r-24),4*b,.10,420,.3,.4))],
 [(76,1),(79,.5),(81,.5),(79,1),(76,1),(74,.5),(76,.5),(72,1),(69,2),(72,1),(74,.5),(76,.5),(79,2),(81,1),(79,.5),(76,.5),(74,2),(81,1.5),(84,.5),(81,1),(79,1),(86,1),(84,.5),(81,.5),(79,2),(76,.5),(79,.5),(76,.5),(74,.5),(71,1),(74,1),(72,1),(74,.5),(72,.5),(69,2)],lambda f,d:flute(f,d,.24),
 lambda i:[(0,lambda:tom(70,.5)),(2.5,lambda:tom(94,.35)),(2,lambda:tom(70,.35)),(1,lambda:hat(.05)),(3,lambda:hat(.05))],wet=.3)
# Yarış: dörtnala ritim, borular.
loop('m_yaris',152,4,[(60,'maj'),(60,'maj'),(65,'maj'),(60,'maj'),(57,'min'),(62,'7'),(55,'7'),(60,'maj')],
 lambda r,ch,b,i:[(k+j,pluck(hz(ch[(k+(j>0))%len(ch)]-12),.25,.22,.7)) for k in range(4) for j in(0,.5,.75)]+[(k,saw(hz(r-24+(7 if k%2 else 0)),b*.6,.30,600)) for k in range(4)],
 [(72,.5),(72,.25),(72,.25),(76,1),(79,1),(79,1),(76,.5),(79,.5),(84,2),(None,1),(81,.5),(81,.25),(81,.25),(84,1),(81,1),(77,1),(79,.5),(76,.5),(72,2),(None,1),(76,.5),(76,.25),(76,.25),(81,1),(84,1),(83,.5),(81,.5),(78,1),(81,1),(86,1),(84,1),(83,.5),(83,.25),(83,.25),(86,1),(83,1),(79,1),(84,2),(72,.5),(76,.5),(79,1)],lambda f,d:brass(f,d,.17),
 lambda i:[(k+j,(lambda a:lambda:snare(a))(.16 if j==0 else .09)) for k in range(4) for j in(0,.5,.75)]+[(0,lambda:kick(.5)),(2,lambda:kick(.5))])
# ---- efektler
t=T(.42); save('itis',mix(.75,[(0,lp(nz(.42),700)*np.exp(-t*9)*1.2),(0,saw(70,.36,.5,500,.02,.1)),(.27,tom(58,1.1)),(.27,bp(nz(.10),300,3000)*np.exp(-T(.10)*40)*.7)]),.7,rev=.2)
t=T(.62); z=np.sin(PI2*np.cumsum(2600*np.exp(-t*5.2)+240)/R); save('lazer',mix(.95,[(0,(z+.5*np.sign(z))*np.exp(-t*5)*.5),(0,hp(nz(.62),3500)*np.exp(-t*7)*.35),(0,kick(.8))]),.6,rev=.25)
save('yildiz',mix(1.5,[(i*.05,bell(hz(m),.8,.32,1.4)) for i,m in enumerate((72,76,79,84,88,91,96))]+[(0,sweep(300,2400,.5)*T(.5)*1.0*np.minimum(1,(.5-T(.5))/.1)*.3)]),.55,rev=.4)
t=T(1.6); gr=(lp(nz(1.6),420)+.8*saw(52,1.6,1,300,.1,.4)[:len(t)]*(1+.7*np.sin(PI2*27*t)))*np.sin(np.pi*np.minimum(1,t/1.6)**.6); save('kukreme',mix(1.7,[(0,gr),(0,bp(nz(1.6),700,2600)*np.sin(np.pi*(t/1.6)**.5)*.4),(.02,tom(44,1))]),.75,rev=.45)
save('boynuz',mix(1.7,[(0,brass(hz(50),1.5,.6)),(0,brass(hz(57),1.5,.4)),(.02,brass(hz(38),1.5,.4))]),.6,rev=.5)
def hoof(f,a): t=T(.10); return a*(np.sin(PI2*np.cumsum(f*(1+.8*np.exp(-t*60)))/R)*np.exp(-t*38)+.6*bp(nz(.10),500,2600)[:len(t)]*np.exp(-t*60))
x=mix(1.92,[(k*.48+j*.10+d,hoof(150+q*24+rg.uniform(-12,12),rg.uniform(.5,.9)*g)) for k in range(4) for d,q,g in((0,0,1),(.041,2,.6),(.23,1,.7)) for j in range(3)]); save('nal',x,.5)
save('bardak',mix(.32,[(0,bp(nz(.26),500,3000)*np.sin(np.pi*T(.26)/.26)**2*.7),(.22,marimba(420,.09,.5)),(.22,bp(nz(.02),900,5000)*.5)]),.4)
save('kenotop',mix(.35,[(0,sweep(420,980,.09)*np.exp(-T(.09)*16)*.8),(.05,marimba(1180,.2,.35))]),.42); save('kenotut',mix(.6,[(0,bell(1175,.35,.5,1.2)),(.06,bell(1760,.45,.45,1.2))]),.5,rev=.15)
save('start',mix(1.0,[(0,bell(880,.9,.7,2.2,1.5)),(0,bell(1320,.7,.3,2,1.5)),(.30,bp(nz(.3),300,3400)*np.exp(-T(.3)*14)*.9),(.30,kick(.8))]),.6,rev=.2)
save('kilic',mix(.8,[(0,bp(nz(.22),1500,9000)*np.sin(np.pi*T(.22)/.22)*.6),(.14,bell(2100,.6,.5,2.4,1.41)),(.14,bell(3170,.5,.25,2,1.7)),(.14,kick(.5))]),.5,rev=.25)
