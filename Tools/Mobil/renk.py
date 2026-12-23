"""Atlas karelerinin baskın rengi: SlotLook.Tints satırları."""
import colorsys,sys,numpy as np; from PIL import Image
D='Assets/Resources/Mobil/'
for g in [int(a) for a in sys.argv[1:]]:
    im=Image.open(D+f's{g}.png').convert('RGBA'); a=np.asarray(im).astype(float)/255; out=[]
    for k in range(a.shape[0]//256*4):
        c=a[k//4*256:k//4*256+256,k%4*256:k%4*256+256].reshape(-1,4); c=c[c[:,3]>.6][:,:3]
        if len(c)<50: break
        mx,mn=c.max(1),c.min(1); s=(mx-mn)/np.maximum(mx,1e-6); w=s**1.5*mx+.004; d=mx-mn+1e-9
        h=np.where(mx==c[:,0],((c[:,1]-c[:,2])/d)%6,np.where(mx==c[:,1],(c[:,2]-c[:,0])/d+2,(c[:,0]-c[:,1])/d+4))/6
        b=np.bincount((h*24).astype(int)%24,w,24); b=b+.5*np.roll(b,1)+.5*np.roll(b,-1); t=b.argmax(); q=np.abs(((h*24-t-.5)+12)%24-12)<1.6; m=np.average(c[q],axis=0,weights=w[q])
        H,S,V=colorsys.rgb_to_hsv(*m); m=colorsys.hsv_to_rgb(H,min(1,S*.92),max(.85,V)); out.append('%02X%02X%02X'%tuple(int(v*255) for v in m))
    print(g,' '.join(out))
