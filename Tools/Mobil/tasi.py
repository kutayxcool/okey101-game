"""Bitmiş görselleri Assets/Resources/Mobil altına, BC7'nin istediği 4'ün katı boyutlarla taşır."""
import os,sys,glob,shutil,numpy as np; from PIL import Image
S=os.environ.get('MOBIL',os.path.dirname(os.path.abspath(__file__)))+'/'; O=S+'out/'; N=S+'son/'; D='Assets/Resources/Mobil/'; os.makedirs(D+'Ses',exist_ok=True)
def four(im): w,h=-(-im.width//4)*4,-(-im.height//4)*4; o=Image.new('RGBA',(w,h)); o.paste(im,((w-im.width)//2,(h-im.height)//2)); return o
def bleed(im):
    a=np.asarray(im.convert('RGBA')).copy(); m=a[...,3]<3
    if m.any() and (~m).any():
        from scipy.ndimage import distance_transform_edt as edt; i=edt(m,return_distances=False,return_indices=True); a[...,:3]=a[...,:3][i[0],i[1]]
    return Image.fromarray(a,'RGBA')
def put(src,name,maxw=None):
    im=Image.open(src).convert('RGBA')
    if maxw and im.width>maxw: im=im.resize((maxw,round(im.height*maxw/im.width)),Image.LANCZOS)
    bleed(four(im)).save(D+name+'.png',optimize=True)
ONLY=[int(a) for a in sys.argv[1:] if a.isdigit()]; only=[a for a in sys.argv[1:] if not a.isdigit()] # sayı: yalnız bu oyunlar
want=lambda k: not only or k in only
if want('l'): [put(f'{O}L{i}.png',f'l{i}',560) for i in ONLY or range(64)]
if want('y'): [put(f'{O}Y{i}.png',f'y{i}',760) for i in range(9) if os.path.exists(f'{O}Y{i}.png')]
if want('q'):
    for f in glob.glob(O+'q_*.png'):
        if 'q_at' not in f: put(f,os.path.basename(f)[:-4])
    for n in ('cevir','dur','hiz','oto'): put(f'{O}d_{n}.png','d_'+n)
    a=Image.new('RGBA',(2048,1152)); [a.paste(Image.open(f'{O}q_at{h}_{k}.png').convert('RGBA'),(k*256,h*192)) for h in range(6) for k in range(8)]; bleed(a).save(D+'q_atlar.png',optimize=True)
    c=Image.new('RGBA',(512,256)); [c.paste(Image.open(f'{O}d_para{k}.png').convert('RGBA'),(k%4*128,k//4*128)) for k in range(8)]; bleed(c).save(D+'para.png',optimize=True)
if want('u'): [put(f,os.path.basename(f)[:-4]) for f in glob.glob(O+'u_*.png')] # uygulamanın sandığı, kupası, hilali
if want('r'): [put(f,os.path.basename(f)[:-4]) for f in glob.glob(O+'r[0-5][0-2].png')+glob.glob(O+'yt[0-9][0-9].png')] # madalyalar, yetenekler
if want('i'): [put(f,os.path.basename(f)[:-4]) for f in glob.glob(O+'i_*.png')]
if want('t'): [put(O+f't_{n}.png','t_'+n) for n in ('el0','el1','tuslu')]; [put(O+n+'.png',n) for n in ('kenar','siyah','ekran')]
if want('b'):
    for f in [f'{O}b{i}.jpg' for i in ONLY] or glob.glob(O+'b[0-9]*.jpg')+[O+'lobi.jpg',O+'banka.jpg']+glob.glob(O+'w[0-7].jpg'): shutil.copy(f,D)
if want('k'):
    for f in [f'{N}k{i}.jpg' for i in ONLY] or glob.glob(N+'k*.jpg'): shutil.copy(f,D)
if want('s'):
    for i in ONLY or (*range(12),*range(24,31),*range(34,64)): bleed(Image.open(f'{N}s{i}.png')).save(D+f's{i}.png',optimize=True)
if want('p'):
    for n in ('rakam0','rakam1','parca','isin','vinyet'): bleed(Image.open(N+n+'.png')).save(D+n+'.png',optimize=True) if n[:3]=='rak' else shutil.copy(N+n+'.png',D)
if want('ses'):
    for f in glob.glob(S+'ses/*'): shutil.copy(f,D+'Ses/')
for f in sorted(glob.glob(D+'*.*')):
    if f.endswith('.meta'): continue
    w,h=Image.open(f).size
    if w%4 or h%4: print('4 değil',f,w,h)
