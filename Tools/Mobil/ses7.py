"""Üçüncü slot grubunun ezgileri: çiftlik (banço ve keman) ve neon (seksenler tuşlusu). Yardımcılar ses3.py ve ses4.py'den gelir."""
import os
_d=os.path.dirname(os.path.abspath(__file__))
_s=open(os.path.join(_d,'ses3.py'),encoding='utf-8').read(); exec(_s[_s.index('import os'):_s.index('# Denizci havası')])
_s=open(os.path.join(_d,'ses4.py'),encoding='utf-8').read(); exec(_s[_s.index('def shaker'):_s.index('# İrlanda')])
if os.environ.get('MOBIL'): S=os.environ['MOBIL']+'/ses/'; os.makedirs(S,exist_ok=True)
# Çiftlik: tıngırdayan banço, bas ve akor sırayla, keman ezgisi (sol majör).
loop('m_ciftlik',138,4,[(67,'maj'),(67,'maj'),(60,'maj'),(67,'maj'),(67,'maj'),(64,'min'),(62,'7'),(67,'maj')],
 lambda r,ch,b,i:[(k,pluck(hz(r-24+n),.5,.42,.35)) for k,n in((0,0),(2,-5))]+[(k,pluck(hz(m-12),.16,.10,.9)) for k in(1,3) for m in ch]+[(k/2,pluck(hz(ch[(0,2,1,2,0,2,1,2)[k]%len(ch)]+(12 if k%4==3 else 0)),.24,.15,.98)) for k in range(8)],
 [(79,.5),(81,.5),(83,1),(86,1),(83,1),(81,.5),(79,.5),(76,1),(74,2),(76,.5),(79,.5),(84,1),(83,.5),(84,.5),(81,1),(79,1),(83,1),(79,2),
  (86,1),(88,.5),(86,.5),(83,1),(79,1),(88,1),(83,.5),(79,.5),(76,2),(78,.5),(81,.5),(84,1),(81,.5),(78,.5),(74,1),(79,1),(83,.5),(81,.5),(79,1),(None,1)],lambda f,d:fiddle(f,max(.2,d),.17)+pluck(f,max(.2,d),.16,.9),
 lambda i:[(0,lambda:kick(.45)),(2,lambda:kick(.45)),(1,lambda:snare(.13)),(3,lambda:snare(.13))]+[(k/2,(lambda a:lambda:shaker(a))(.05 if k%2 else .09)) for k in range(8)]+([(3.5,lambda:wood(820,.10)),(3.75,lambda:wood(980,.10))] if i%2 else []),wet=.16)
# Neon: yürüyen bas, geniş tuşlar ve çınlayan ezgi (fa minör).
loop('m_neon',112,4,[(65,'min'),(61,'maj'),(68,'maj'),(63,'maj'),(65,'min'),(61,'maj'),(70,'min'),(60,'7')],
 lambda r,ch,b,i:[(k/2,saw(hz(r-24+(12 if k%2 else 0)),b*.40,.24,520)) for k in range(8)]+[(0,saw(hz(m-12),4*b,.055,1500,.12,.5,.008)) for m in ch]+[(k/4,bell(hz(ch[(0,1,2,1)[k%4]%len(ch)]+12*(1+(k//4)%2)),.22,.05,.7,2)) for k in range(16)],
 [(84,1.5),(80,.5),(77,1),(80,1),(80,1.5),(77,.5),(73,2),(75,1),(80,1),(84,1),(87,1),(82,3),(79,1),(84,1.5),(87,.5),(89,1),(84,1),(85,1.5),(84,.5),(80,2),(82,1),(85,1),(89,1),(85,1),(84,2),(76,1),(None,1)],lambda f,d:bell(f,max(.4,d),.20,1.1,2)+saw(f,max(.4,d),.05,2600,.03,.2),
 lambda i:[(0,lambda:kick(.6)),(1,lambda:snare(.22)),(2,lambda:kick(.6)),(3,lambda:snare(.22)),(2.5,lambda:kick(.35))]+[(k/2,lambda:hat(.05)) for k in range(8)]+([(3.5,lambda:tom(150,.3)),(3.75,lambda:tom(110,.35))] if i%4==3 else []),wet=.30)
