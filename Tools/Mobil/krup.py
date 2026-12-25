import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
def krup(pose):
    """0 bekler, 1 kolunu uzatır, 2 göz kırpar, 3 sevinir."""
    def f():
        SK=mat('#F2B78E',.42,sss=.35,coat=.2); WH=mat('#FAFAFF',.5); VE=mat('#8E1026',.45,coat=.3,bottom='#4A0614'); HA=mat('#3A1E12',.32,coat=.6); BL=DARK()
        # gövde: beyaz gömlek, üstünde bordo yelek
        add(U(ball((.56,.34,.72),(0,0,-.72)),ball((.62,.30,.30),(0,0,-.28)),k=.16),WH)
        body=U(ball((.585,.365,.74),(0,0,-.76)),ball((.50,.31,.24),(0,0,-.33)),k=.14)
        neck=slab([(-.24,.05),(.24,.05),(0,-.62)],1.2,.02,at=(0,-.3,-.06))
        add(D(body,neck,k=.02),VE)
        for z in (-.80,-.98): add(ball(.036,(0,-.375+.012*(z+.8),z)),GOLD())
        # boyun, baş
        add(cap((0,0,-.12),(0,0,.12),.14),SK)
        add(U(ball((.44,.40,.46),(0,0,.46)),ball((.10,.08,.12),(-.45,0,.42)),ball((.10,.08,.12),(.45,0,.42)),k=.04),SK)
        # saç: önden ayrık, arkada topuz
        cut=ball((.40,.40,.42),(0,-.24,.36))
        add(D(U(ball((.49,.46,.50),(0,.05,.52)),ball((.20,.20,.20),(0,.22,1.04)),k=.05),cut,k=.05),HA)
        add(U(ball((.26,.14,.12),(-.20,-.27,.83)),ball((.24,.13,.11),(.22,-.26,.85)),k=.05),HA)
        # yüz
        for s in (-1,1):
            if pose in (2,3): add(tube([(s*.17-.075,-.385,.46),(s*.17,-.40,.50),(s*.17+.075,-.385,.46)],.018),BL)
            else:
                add(ball((.082,.05,.105),(s*.17,-.355,.48)),mat('#FFFFFF',.15,coat=1)); add(ball((.052,.035,.072),(s*.165,-.392,.475)),mat('#3A2414',.1,coat=1)); add(ball(.018,(s*.165+.022,-.425,.51)),mat('#FFFFFF',.2,emit=1))
            add(tube([(s*.09,-.40,.63),(s*.17,-.395,.665),(s*.26,-.355,.64)],.017),HA)
            add(ball((.075,.03,.05),(s*.28,-.335,.36)),mat('#F08A7A',.5,sss=.4))
        add(ball((.040,.045,.040),(0,-.42,.41)),SK)
        if pose==3: add(I(ball((.12,.06,.10),(0,-.375,.29)),box((.4,.4,.12),.02,(0,-.375,.235))),mat('#7A1020',.3)); add(ball((.085,.03,.022),(0,-.415,.285)),mat('#FFFFFF',.2))
        else: add(tube([(-.10,-.385,.29),(0,-.405,.255),(.10,-.385,.29)],.022),mat('#C8303E',.3,coat=.6))
        # papyon
        add(U(slab([(-.17,.08),(0,.02),(0,-.02),(-.17,-.08)],.07,.02,at=(0,-.30,-.10),puff=.02),slab([(.17,.08),(0,.02),(0,-.02),(.17,-.08)],.07,.02,at=(0,-.30,-.10),puff=.02),ball(.042,(0,-.33,-.10)),k=.01),mat('#14101E',.3,coat=.7))
        # kollar
        def arm(s,el,ha):
            sh=(s*.52,0,-.34); add(U(cap(sh,el,.155,.12),cap(el,ha,.12,.095),k=.05),WH)
            d=[ha[i]-el[i] for i in range(3)]; n=math.sqrt(sum(x*x for x in d)); w=tuple(ha[i]+d[i]/n*.05 for i in range(3)); h=tuple(ha[i]+d[i]/n*.15 for i in range(3))
            add(cap(ha,w,.105),mat('#FFFFFF',.4)); add(ball((.095,.075,.095),h),SK)
            for k in (-1,0,1): add(cap(h,tuple(h[i]+d[i]/n*.12+(k*.045 if i==(2 if abs(d[0])>abs(d[2]) else 0) else 0) for i in range(3)),.032,.026),SK)
        if pose==1: arm(-1,(-.70,-.18,-.78),(-.36,-.44,-.98)); arm(1,(.86,-.14,-.50),(1.18,-.36,-.34))
        elif pose==3: arm(-1,(-.88,-.05,-.42),(-.92,-.18,.06)); arm(1,(.88,-.05,-.42),(.92,-.18,.06))
        else: arm(-1,(-.70,-.18,-.78),(-.30,-.46,-.94)); arm(1,(.70,-.18,-.78),(.30,-.46,-.94))
        tilt().location.z=.20; return dict(scale=2.9,size=(512,512))
    return f
run({f'krupiye{i}':krup(i) for i in range(4)},'q_')
