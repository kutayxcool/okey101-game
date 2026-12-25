"""Lobi kartları (arka plan + büyük simgeler + ad) ve oyun atlasları."""
import os,sys; from PIL import Image, ImageFilter; import numpy as np
S=os.environ.get('MOBIL',os.path.dirname(os.path.abspath(__file__)))+'/out/'; D=S+'../son/'; os.makedirs(D,exist_ok=True); W,H=480,320
pick={0:('g0_s0','g0_s10','g0_s2'),1:('g1_s3','g1_s0','g1_s5'),2:('g2_s9','g2_s11','g2_s0'),3:('g3_s0','g3_s9','g3_s1'),4:('g4_s10','g4_s15','g4_s14'),5:('g5_s1','g5_s11','g5_s2'),6:('g6_s0','g6_s10','g6_s1'),7:('g7_s11','g7_s2','g7_s1'),8:('g8_s1','g8_s12','g8_s0'),9:('g9_s0','g9_s7','g9_s2'),10:('g10_s0','g10_s2','g10_s3'),11:('g11_s0','g11_s7','g11_s3'),
 24:('g24_s14','g24_s18','g24_s15'),25:('g25_s0','g25_s12','g25_s2'),26:('viking','g26_s1','g26_s3'),27:('g27_s0','g27_s3','g27_s1'),28:('g28_s8','g28_s2','g28_s0'),29:('g29_s7','g29_s0','g29_s10'),30:('g30_s16','g30_s1','g30_s14'),34:('g34_s0','g34_s15','g34_s12'),35:('g35_s0','g35_s12','g35_s1'),36:('g36_s1','g36_s0','g36_s12'),37:('g37_s13','g37_s0','g37_s12'),38:('g38_s0','g38_s1','g38_s11'),39:('g39_s9','g39_s0','g39_s1'),40:('g40_s0','g40_s8','g40_s9'),41:('g41_s0','g41_s12','g41_s2'),42:('g42_s8','g42_s0','g42_s1'),43:('g43_s8','g43_s0','g43_s1'),44:('g44_s10','g44_s11','g44_s14'),45:('g45_s17','g45_s0','g45_s12'),46:('g46_s9','g46_s11','g46_s1'),47:('g47_s0','g47_s8','g47_s1'),48:('g48_s7','g48_s0','g48_s2'),49:('g49_s0','g49_s9','g49_s1'),50:('g50_s9','g50_s10','g50_s0'),51:('g51_s0','g51_s11','g51_s1'),52:('g52_s10','g52_s2','g52_s0'),53:('g53_s1','g53_s0','g53_s3'),54:('g54_s12','g54_s0','g54_s1'),55:('g55_s0','g55_s10','g55_s1'),56:('g56_s10','g56_s0','g56_s1'),57:('g57_s0','g57_s1','g57_s2'),58:('g58_s0','g58_s1','g58_s8'),59:('g59_s7','g59_s0','g59_s2'),60:('g60_s9','g60_s11','g60_s1'),61:('g61_s0','g61_s10','g61_s2'),62:('g62_s3','g62_s4','g62_s1'),63:('g63_s10','g63_s1','g63_s9'),64:('g64_s9','g64_s14','g64_s11'),65:('g65_s0','g65_s10','g65_s3'),66:('g66_s10','g66_s2','g66_s1'),67:('g67_s8','g67_s14','g67_s0'),68:('g68_s10','g68_s0','g68_s12'),69:('g69_s0','g69_s1','g69_s12'),70:('g70_s10','g70_s0','g70_s1'),31:('q_keno1','q_keno0','q_keno2'),32:('q_bardak','q_bilye'),33:('q_at0_2','q_at3_4'),
 12:('q_ucak',),13:('q_elmas','q_mayin'),14:('q_top',),15:('q_tavuk1','q_araba2'),16:('q_kapi0','q_kuru'),17:('KART',),18:('ZAR',),19:('q_kaleci1','q_futbol'),20:('q_altin','q_hediye0'),21:('CARK',),22:('q_rulet',),23:('KART2','q_cip')}
KES={64:.70,66:.76,67:.74,68:.60,70:.655}  # üstünde yazı olan simge: yazının üstünden kesilir, kalanı adın arkasında kalır
def spr(n):
    if n in('KART','KART2'):
        fs=sorted(os.listdir(F)); a=Image.new('RGBA',(420,300)); 
        for k,(c,r) in enumerate((('A',14),('K',-10))): 
            p=[f for f in fs if f.endswith('.png')][(0 if n=='KART' else 26)+(12 if k else 0)]; q=Image.open(F+p).convert('RGBA'); q=q.resize((170,int(170*q.height/q.width))).rotate(r,expand=True,resample=Image.BICUBIC); a.alpha_composite(q,(20+k*150,max(0,(300-q.height)//2)))
        return a.crop(a.getbbox())
    return Image.open(S+n+'.png').convert('RGBA')
F='Assets/Resources/Cards/Faces/' # depo kökünden çalıştırın
def sh(im,r=9): a=im.getchannel('A').filter(ImageFilter.GaussianBlur(r)); o=Image.new('RGBA',im.size,(0,0,0,0)); o.putalpha(a.point(lambda v:int(v*.55))); return o
def paste(c,im,cx,cy,h):
    k=h/im.height; im=im.resize((max(1,int(im.width*k)),int(h)),Image.LANCZOS); P=30; t=Image.new('RGBA',(im.width+2*P,im.height+2*P)); t.paste(im,(P,P)); x,y=int(cx-t.width/2),int(cy-t.height/2); l=Image.new('RGBA',c.size); l.paste(sh(t),(x,y+8)); c.alpha_composite(l); l=Image.new('RGBA',c.size); l.paste(t,(x,y)); c.alpha_composite(l)
def zar(v,col):
    n=300; im=Image.new('RGBA',(n,n)); return im
ONLY=[int(a) for a in sys.argv if a.isdigit()] # yalnız bu oyunlar
if 'kart' in sys.argv:
    for i in ONLY or range(71):
        b=Image.open(S+f'b{i}.jpg').convert('RGBA'); k=max(W/b.width,H/b.height)*1.12; b=b.resize((int(b.width*k),int(b.height*k)),Image.LANCZOS); x=(b.width-W)//2; y=(b.height-H)//2; c=b.crop((x,y,x+W,y+H)); g=np.zeros((H,W,4),np.uint8); g[...,3]=(np.linspace(0,1,H)**2*150)[:,None]; c.alpha_composite(Image.fromarray(g,'RGBA')); p=[q for q in pick[i] if q not in('ZAR','CARK')]
        if i==12: paste(c,spr(p[0]),W/2,118,200)
        elif i==22: paste(c,spr(p[0]),W/2,120,250)
        elif len(p)==1: paste(c,spr(p[0]),W/2,112,190)
        elif i==26: v=Image.open(S+'g26_viking.png').convert('RGBA'); v=v.crop(v.getbbox()); paste(c,spr(p[1]),W*.20,120,150); paste(c,spr(p[2]),W*.80,120,150); paste(c,v,W*.5,196,400)
        elif i==32: paste(c,spr(p[0]),W*.5,104,205); paste(c,spr(p[0]),W*.20,122,150); paste(c,spr(p[0]),W*.80,122,150); paste(c,spr(p[1]),W*.665,176,58)
        elif i==33: paste(c,spr(p[1]),W*.36,88,150); paste(c,spr(p[0]),W*.58,120,200)
        elif len(p)==2: paste(c,spr(p[1]),W*.68,112,170); paste(c,spr(p[0]),W*.36,108,200)
        elif len(p)==3: paste(c,spr(p[1]),W*.20,120,150); paste(c,spr(p[2]),W*.80,120,150); q=spr(p[0]); q=q.crop((0,0,q.width,int(q.height*KES[i]))) if i in KES else q; paste(c,q,W*.5,*((90,176) if i in(46,48) else (112,196) if i in KES else (104,205)))
        if i==31:
            from PIL import ImageDraw, ImageFont
            for t,x_,y_,z_ in (('7',.5,104,92),('21',.20,120,60),('38',.80,120,60)): ImageDraw.Draw(c).text((W*x_,y_),t,font=ImageFont.truetype('C:/Windows/Fonts/ariblk.ttf',z_),fill=(20,30,80),anchor='mm')
        if i==18: paste(c,Image.open(S+'q_zar.png').convert('RGBA'),W/2,110,200)
        if i==21: paste(c,Image.open(S+'q_cark.png').convert('RGBA'),W/2,116,250)
        L=Image.open(S+f'L{i}.png').convert('RGBA'); k=min(W*.88/L.width,(118 if i<12 or 23<i<31 or i>33 else 108)/L.height); paste(c,L,W/2,H-74,L.height*k); c.convert('RGB').save(D+f'k{i}.jpg',quality=90)
if 'atlas' in sys.argv:
    for g in ONLY or (*range(12),*range(24,31),*range(34,71)):
        n=len([f for f in os.listdir(S) if f.startswith(f'g{g}_s')]); rows=(n+3)//4; a=Image.new('RGBA',(1024,256*rows))
        for k in range(n):
            q=np.asarray(Image.open(S+f'g{g}_s{k}.png').convert('RGBA')).copy(); m=q[...,3]==0; q[m,:3]=q[~m][:,:3].mean(0).astype('uint8') if (~m).any() else 0; a.paste(Image.fromarray(q,'RGBA'),(k%4*256,k//4*256))
        a.save(D+f's{g}.png',optimize=True); print(g,n,rows)
