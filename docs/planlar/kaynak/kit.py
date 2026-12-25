import math, subprocess, os
HERE=os.path.dirname(os.path.abspath(__file__))
def D(d): return " stroke-dasharray='"+d+"'" if d else ""
class Plan:
    def __init__(s,x0,z0,x1,z1,k,bg,head=70,foot=0,ink='#f2e9d8'):
        s.x0,s.z1,s.k,s.head=x0,z1,k,head; s.W=int((x1-x0)*k); s.H=int((z1-z0)*k)+head+foot; s.o=[]; s.t=[]; s.ink=ink
        s.o.append(f'<rect width="{s.W}" height="{s.H}" fill="{bg}"/>')
    def X(s,x): return (x-s.x0)*s.k
    def Z(s,z): return (s.z1-z)*s.k+s.head
    def rect(s,x,z,w,d,f,st='none',sw=1,r=0,op=1,rot=0,dash=''):
        a=f' transform="rotate({-rot} {s.X(x+w/2):.1f} {s.Z(z+d/2):.1f})"' if rot else ''
        s.o.append(f'<rect x="{s.X(x):.1f}" y="{s.Z(z+d):.1f}" width="{w*s.k:.1f}" height="{d*s.k:.1f}" rx="{r*s.k:.1f}" fill="{f}" stroke="{st}" stroke-width="{sw}" opacity="{op}"{a}{D(dash)}/>')
    def circ(s,x,z,r,f,st='none',sw=1,op=1,rz=None,dash=''):
        s.o.append(f'<ellipse cx="{s.X(x):.1f}" cy="{s.Z(z):.1f}" rx="{r*s.k:.1f}" ry="{(rz or r)*s.k:.1f}" fill="{f}" stroke="{st}" stroke-width="{sw}" opacity="{op}"{D(dash)}/>')
    def poly(s,p,f,st='none',sw=1,op=1):
        s.o.append('<polygon points="'+' '.join(f'{s.X(x):.1f},{s.Z(z):.1f}' for x,z in p)+f'" fill="{f}" stroke="{st}" stroke-width="{sw}" opacity="{op}"/>')
    def line(s,p,st,sw=2,dash='',arrow=False,op=1):
        d='M'+' L'.join(f'{s.X(x):.1f} {s.Z(z):.1f}' for x,z in p)
        s.o.append(f'<path d="{d}" fill="none" stroke="{st}" stroke-width="{sw}" stroke-linecap="round" stroke-linejoin="round" opacity="{op}"'+(f' stroke-dasharray="{dash}"' if dash else '')+(' marker-end="url(#ok)"' if arrow else '')+'/>')
    def text(s,x,z,v,size=15,f=None,anchor='middle',w=600,chip=None):
        ls=v.split('\n'); X,Z=s.X(x),s.Z(z); y0=Z-(len(ls)-1)*size*.6
        if chip:
            wd=max(len(l) for l in ls)*size*.52+16; h=len(ls)*size*1.2+8; lx={'middle':X-wd/2,'start':X-8,'end':X-wd+8}[anchor]
            s.t.append(f'<rect x="{lx:.1f}" y="{y0-size*.6-4:.1f}" width="{wd:.1f}" height="{h:.1f}" rx="6" fill="{chip}" opacity=".88"/>')
        for i,l in enumerate(ls):
            s.t.append(f'<text x="{X:.1f}" y="{y0+i*size*1.2+size*.35:.1f}" font-size="{size}" font-weight="{w}" fill="{f or s.ink}" text-anchor="{anchor}">{l}</text>')
    def stairs(s,x,z,w,d,n,f,st,vert=True):
        s.rect(x,z,w,d,f,st,1)
        for i in range(1,n):
            s.line([(x,z+d*i/n),(x+w,z+d*i/n)] if vert else [(x+w*i/n,z),(x+w*i/n,z+d)],st,1.2)
    def chair(s,x,z,a,f='#5a3a22',r=.23):
        s.rect(x-r,z-r,2*r,2*r,f,'#00000066',1,.07,1,a)
    def man(s,x,z,f): s.circ(x,z,.2,f,'#fff',1.6)
    def seats(s,x,z,n,r,f='#5a3a22',a0=0,rz=None):
        for i in range(n):
            a=math.radians(a0+360*i/n); s.chair(x+math.cos(a)*r,z+math.sin(a)*(rz or r),a0+360*i/n,f)
    def scale(s,x,z,c,n=5):
        s.line([(x,z),(x+n,z)],c,3); [s.line([(x+i,z-.12),(x+i,z+.12)],c,2) for i in range(n+1)]; s.text(x+n/2,z+.42,f'{n} metre',15,c)
    def title(s,a,b,c):
        s.t.append(f'<text x="26" y="34" font-size="25" font-weight="700" fill="{c}">{a}</text><text x="26" y="58" font-size="16" fill="{c}" opacity=".85">{b}</text>')
    def save(s,name):
        svg=f'<svg xmlns="http://www.w3.org/2000/svg" width="{s.W}" height="{s.H}" viewBox="0 0 {s.W} {s.H}" font-family="Segoe UI"><defs><marker id="ok" viewBox="0 0 10 10" refX="7" refY="5" markerWidth="5" markerHeight="5" orient="auto-start-reverse"><path d="M0 0L10 5L0 10z" fill="context-stroke"/></marker></defs>'+''.join(s.o+s.t)+'</svg>'
        h=os.path.join(HERE,name+'.html'); open(h,'w',encoding='utf-8').write('<meta charset=utf-8><style>body{margin:0}svg{display:block}</style>'+svg)
        subprocess.run([r'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe','--headless=new','--disable-gpu','--hide-scrollbars','--force-device-scale-factor=1.5',f'--user-data-dir={os.path.join(HERE,"edge_"+name)}',f'--window-size={s.W},{s.H}',f'--screenshot={os.path.join(HERE,name+".png")}','file:///'+h.replace('\\','/')],check=True,capture_output=True,timeout=60)
        print(name,s.W,s.H)
