import sys,glob,os,re
from PIL import Image
d,pre,out=sys.argv[1:4]
f=sorted(glob.glob(os.path.join(d,pre+'*.png')),key=lambda p:[int(t) if t.isdigit() else t for t in re.split(r'(\d+)',os.path.basename(p))])
if len(sys.argv)>4: f=f[:int(sys.argv[4])]
n=len(f); c=min(6,n); r=(n+c-1)//c; S=230; im=Image.new('RGB',(c*S,r*S),(58,44,82))
for i,p in enumerate(f):
    a=Image.open(p).convert('RGBA'); a.thumbnail((S-10,S-10)); im.paste(a,((i%c)*S+(S-a.width)//2,(i//c)*S+(S-a.height)//2),a)
im.save(out); print(n,'simge')
