"""Çizilen yazıya yuvarlak köşeli iki kat çerçeve ekler."""
import re,sys,os; import numpy as np; from PIL import Image; from scipy.ndimage import distance_transform_edt as edt
AD=next((a for a in sys.argv[1:] if not a.isdigit()),'logow') # hangi ad betiği: logow ya da logov
S=os.environ.get('MOBIL',os.path.dirname(os.path.abspath(__file__))); src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),AD+'.py'),encoding='utf-8').read()
def rgb(h): h=h.lstrip('#'); return np.array([int(h[i:i+2],16) for i in (0,2,4)],float)
sheet=Image.new('RGB',(1350,840),(70,90,130))
ONLY=[int(a) for a in sys.argv[1:] if a.isdigit()] or range(34,46)   # çerçeve bir kez eklenir: yeniden çizilen adların numarasını verin
for i in ONLY:
    m=re.search(rf"    l{i}=logo\((.*)\),\n",src).group(1); cols=re.findall(r"#[0-9A-F]{6}",m); back=rgb(cols[-1]); rim=(rgb(cols[-3]),rgb(cols[-2]))
    a=np.asarray(Image.open(f'{S}/out/l{i}.png').convert('RGBA')).astype(float); al=a[...,3]/255; H,W=al.shape
    d=edt(al<.5); d=np.where(al>=.5,0,d); g=np.linspace(0,1,H)[:,None,None]
    ring=lambda r,s=0: np.clip(r-np.roll(d,s,0)+.5,0,1)
    out=np.zeros((H,W,4)); 
    def over(col,cov):
        global out
        c=cov[...,None]; oa=out[...,3:4]; na=c+oa*(1-c); out[...,:3]=np.where(na>0,(col*c+out[...,:3]*oa*(1-c))/np.maximum(na,1e-6),0); out[...,3:4]=na
    dark=np.broadcast_to(back,(H,W,3)); over(dark*.55,np.maximum(ring(17,9),ring(17,5))); over(dark,ring(17))
    over(rim[0]*(1-g)+rim[1]*g,ring(8)); over(a[...,:3],al)
    im=Image.fromarray(np.dstack([out[...,:3],out[...,3]*255]).clip(0,255).astype('uint8'),'RGBA'); b=im.getbbox(); im=im.crop(b); im.save(f'{S}/out/L{i}.png')
    k=min(440/im.width,205/im.height); t=im.resize((int(im.width*k),int(im.height*k)),Image.LANCZOS); n=list(ONLY).index(i); sheet.paste(t,((n%3)*450+225-t.width//2,(n//3)*210+105-t.height//2),t)
sheet.save(S+'/w.png')
