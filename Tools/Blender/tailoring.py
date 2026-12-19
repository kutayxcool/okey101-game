"""Clothed A-pose models for machines where the MPFB extension isn't readable.
Geometry is laid out in millimetres. All loops carry explicit skin weights.
"""
from math import sin, cos, pi, sqrt, exp
from collections import defaultdict

import bpy
from mathutils import Vector as V

TAU = 2*pi

# Yeni karakterler mevcut dört gövdeden türetilir: (taban, renk değişiklikleri, ölçü ve aksesuarlar).
# Renkler Palette etiketine göre değişir (make_characters.Palette bunları uygular).
VARIANTS = {
    'Hoca': ('Emekli', {'Jacket': 'b9a888', 'Trim': '8a7a5e', 'Shirt': 'f2efe6', 'Pants': '6b604f',
                        'Hair': 'e4e0d8', 'Brow': 'cfc9bd', 'Highlights': 'f4f1ea', 'Tie': '2f4a3a',
                        'Skin': 'c9906c', 'Stubble': 'c9906c', 'Shoes': '3a2a20'},
             dict(width=1.0, belly=70, factor=.99, kufi=True, beard=True,
                  face=dict(W=.97, jaw=.94, nose=1.0, noseLen=1.3, brow=1.45, tilt=3, cheek=.6, chin=0))),
    'Bakkal': ('Amca', {'Jacket': '2e5a3c', 'Trim': '1c3424', 'Shirt': 'e6dcc6', 'Pants': '4a4238',
                        'Tweed': '3f4448', 'Band': '25292c', 'Hair': '2b2522', 'Skin': 'b98463',
                        'Stubble': 'b98463'},
               dict(width=1.12, belly=88, factor=.985,
                    face=dict(W=1.13, jaw=1.14, nose=1.35, noseLen=.85, brow=1.15, tilt=0, cheek=1.8, chin=0))),
    'Muhtar': ('Abi', {'Jacket': '1f2a44', 'Trim': '141b2c', 'Shirt': 'dfe4ea', 'Pants': '1d2333',
                       'Hair': '6d6862', 'Brow': '4b4540', 'Highlights': 'a8a39c', 'Skin': 'c38b66',
                       'Stubble': 'c38b66', 'Tie': '7a1f24'},
               dict(width=1.08, belly=55, factor=1.01, moustache=True,
                    face=dict(W=1.03, jaw=1.17, nose=1.15, noseLen=1.15, brow=1.7, tilt=-5, cheek=.8, chin=1))),
    'Delikanli': ('Genc', {'Jacket': '6e1f25', 'Trim': '3a1013', 'Shirt': 'f1efe9', 'Pants': '2b3440',
                           'Shoes': 'd9d4c8', 'Hair': '7a5232', 'Brow': '4a3020', 'Highlights': 'a8774a', 'Skin': 'c48a62',
                           'Stubble': 'c48a62'},
                  dict(width=.92, belly=0, factor=1.05,
                       face=dict(W=.92, jaw=.86, nose=.82, noseLen=1.05, brow=.85, tilt=2, cheek=.7, chin=.6),
                       shave=True, crown=13)),
}
BASES = ['Amca', 'Emekli', 'Genc', 'Abi']


def variant(name):
    base, colors, shape = VARIANTS.get(name, (name, {}, {}))
    return BASES.index(base), colors, shape


def mix(a,b,t):
    if t <= 0:
        return a
    if t >= 1:
        return b
    return {a:1-t,b:t}


class Mesh:
    def __init__(self):
        self.v, self.f, self.uv, self.ids, self.mats = [], [], [], [], []
        self.groups = defaultdict(list)
        self.bone = 'Head'

    def vertex(self, xyz, weights):
        i = len(self.v)
        self.v.append(V(xyz)*.001)
        if isinstance(weights,str):
            weights = {weights:1.}
        for k,w in weights.items():
            self.groups[(k,round(w,4))].append(i)
        return i

    def face(self, verts, mat, uv=None):
        if mat not in self.mats:
            self.mats.append(mat)
        self.ids.append(self.mats.index(mat))
        self.f.append(verts)
        self.uv.extend(uv or [(0,0)]*len(verts))

    def rings(self, rows, mat, weights=None, caps=True, repeat=1):
        n = len(rows[0])
        prev = None
        for j,row in enumerate(rows):
            w = weights(j) if weights else self.bone
            now = [self.vertex(p,w) for p in row]
            if prev is not None:
                for i in range(n):
                    a = (i+1)%n
                    u,v = i*repeat/n, (j-1)*repeat/(len(rows)-1)
                    du,dv = repeat/n, repeat/(len(rows)-1)
                    m = mat(j,i) if callable(mat) else mat
                    self.face((prev[i],prev[a],now[a],now[i]),m,
                              [(u,v),(u+du,v),(u+du,v+dv),(u,v+dv)])
            elif caps:
                self.face(now[::-1],mat(1,0) if callable(mat) else mat)
            prev = now
        if caps:
            self.face(prev,mat(j,0) if callable(mat) else mat)

    def loft(self, sections, mat, n=20, **kw):
        self.rings([[(x+rx*sin(i*TAU/n),y-ry*cos(i*TAU/n),z) for i in range(n)]
                    for z,rx,ry,x,y in sections],mat,**kw)

    def oval(self,p,r,mat,n=12,k=8):
        x,y,z = p
        a,b,c = r
        self.loft([(z+c*sin(t),a*cos(t),b*cos(t),x,y)
                   for t in [(i/k-.5)*3.08 for i in range(k+1)]],mat,n)

    def tube(self,points,radii,mat,n=8,weights=None,aspect=1,repeat=1):
        rows = []
        pts = list(map(V,points))
        up = V((0,1,0))
        for j,p in enumerate(pts):
            tangent = (pts[min(j+1,len(pts)-1)] - pts[max(0,j-1)]).normalized()
            if abs(tangent.dot(up)) > .999:
                up = V((1,0,0))
            side = up.cross(tangent).normalized()
            up = tangent.cross(side)
            r = radii[j] if isinstance(radii,(tuple,list)) else radii
            rows.append([p+r*(side*cos(i*TAU/n)+up*aspect*sin(i*TAU/n)) for i in range(n)])
        self.rings(rows,mat,weights,repeat=repeat)

    def panel(self,points,mat,weights=None):
        ids = [self.vertex(p,weights(p[2]) if weights else self.bone) for p in points]
        if (V(points[1])-V(points[0])).cross(V(points[2])-V(points[0])).y > 0:
            ids.reverse()
            points = points[::-1]
        self.face(ids,mat,[(x*.005,z*.005) for x,y,z in points])

    def build(self,name,rig):
        data = bpy.data.meshes.new(name)
        data.from_pydata(self.v,[],self.f)
        data.update()
        for mat in self.mats:
            data.materials.append(mat)
        data.polygons.foreach_set('material_index',self.ids)
        data.polygons.foreach_set('use_smooth',[True]*len(self.f))
        uv = data.uv_layers.new()
        uv.uv.foreach_set('vector',[v for pair in self.uv for v in pair])
        obj = bpy.data.objects.new(name,data)
        bpy.context.collection.objects.link(obj)
        for (bone,w),indices in self.groups.items():
            g = obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
            g.add(indices,w,'REPLACE')
        obj.parent = rig
        obj.modifiers.new('Skin','ARMATURE').object = rig
        return obj


def make_rig(name, specs):
    arm = bpy.data.armatures.new(name+'Skeleton')
    rig = bpy.data.objects.new(name, arm)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for key,p,q,parent in specs:
        b = arm.edit_bones.new(key)
        b.head,b.tail = V(p)*.001,V(q)*.001
        if parent:
            b.parent = arm.edit_bones[parent]
            b.use_connect = (b.head-b.parent.tail).length < .0001
    bpy.ops.object.mode_set(mode='OBJECT')
    return rig


def moustache(m, mid, hair, fleck, scale=1):
    for s in (-1,1):
        def pt(x,y,z):
            return V(mid)+scale*V((s*x,y,z))
        m.tube([pt(0,0,1),pt(8,-2,1),pt(17,-1,0),pt(26,3,-2),pt(32,7,-6),
                pt(36,10,-12)],[5,7.8,8,7,5,1],hair,10,aspect=.8)
        for i in range(10):
            x = 1+i*2.9
            y = -.008*x*x
            z = -.006*x*x
            m.tube([pt(x,-4-y,z+4),pt(x+3,-8-y,z),pt(x+7,-5-y,z-7)],
                   [.3,.73,.25],fleck if i%4==0 else hair,4)


def portrait(m,pal,idx,skin,shape=None):
    shape = shape or {}
    m.bone = 'Head'
    hair = pal('Hair',['403633','aea9a1','241d1b','362720'][idx],.68,'cloth')
    dark = pal('Brow',['352922','736962','221817','35251f'][idx])
    fleck = pal('Highlights',['72635a','dcd6c9','44342c','5a4137'][idx])
    shadow = pal('Crease',['975e48','a16f59','af7056','965739'][idx])
    lip = pal('Lips',['ac6756','b77563','b76e60','a55c48'][idx],.48)
    line = pal('Line','48271f')
    eye = pal('Ivory','e6d8be',.34)
    iris = pal('Iris',['493023','605439','523324','362620'][idx],.32)
    pupil = pal('Pupil','100e0d',.28)
    stubble = pal('Stubble',['c78964','cc9574','d39871','bd805c'][idx],.65,'stubble')
    face = shape.get('face', {})
    W = face.get('W', [1.05,1.09,.96,1.06][idx])
    # A continuous jaw, cheek, brow and cranium with paired orbital depressions.
    skull = [(-119,16,27,-51),(-115,32,48,-34),(-108,43,62,-23),
             (-98,54,71,-14),(-86,61,78,-6),(-75,65,83,3),(-65,68,86,5),
             (-55,70,89,6),(-44,72,90,6),(-34,74,91,7),(-24,77,93,8),
             (-13,78,94,9),(-4,77,94,9),(5,76,96,8),(14,76,98,8),
             (22,76,99,8),(35,77,99,9),(48,77,97,9),(61,74,94,10),
             (73,70,89,11),(85,63,80,12),(95,54,68,12),(104,40,51,12),
             (110,25,33,12),(113,9,12,12)]
    rows = []
    for z,rx,ry,cy in skull:
        row = []
        for i in range(56):
            a = TAU*i/56
            jaw = face.get('jaw', [1.03,1.07,.91,1.09][idx]) if z< -68 else 1
            x = W*rx*sin(a)*jaw
            y = cy-ry*cos(a)
            if cos(a)>0:
                def bulge(cx,cz,sx,sz):
                    return exp(-((abs(x)-cx)/sx)**2-((z-cz)/sz)**2)
                y += 8*bulge(32,-8,21,11)-6*face.get('cheek',1)*bulge(40,-30,24,19)-5*bulge(31,11,29,9)
                y -= 7*face.get('chin',0)*bulge(0,-104,20,10)
                y -= 5*bulge(16,-65,29,19)+4*bulge(9,-99,30,11)
            row.append((x,y,z+1610))
        rows.append(row)
    m.rings(rows,stubble if idx>=2 and not shape.get('shave') else skin)
    def oval(x,y,z,rx,ry,rz,mat,n=12,k=7):
        m.oval((x,y,1610+z),(rx,ry,rz),mat,n,k)
    def stroke(points,r,mat,n=6):
        m.tube([(x,y,1610+z) for x,y,z in points],r,mat,n)
    nl = face.get('noseLen',1)
    m.loft([(1610+z,rx*face.get('nose',[1.1,1.08,.86,1.16][idx]),ry,0,-84+(y+84)*nl) for z,rx,ry,y in [
        (-48,6,7,-91),(-44,13,12,-94),(-39,15,15,-96),(-33,12,16,-96),
        (-23,10,15,-91),(-8,9,12,-86),(7,10,9,-84),(16,12,6,-83)]],skin,16)
    for s in (-1,1):
        x = s*32*W
        nw = face.get('nose',1)
        oval(s*12*nw,-84-13*nl,-42,7*nw,9,6,skin)
        oval(s*11*nw,-84-20*nl,-45,4,2.2,1.9,line,8,5)
        oval(s*76*W,1,-22,12,15,32,skin)
        oval(s*80*W,-10,-21,7,5,19,shadow,10)
        oval(s*79*W,-14,-26,4,4,10,skin,8)
        oval(x,-74,-8,15.8,9.3,6.9,eye,16)
        oval(x,-82,-8,5.9,2,6,iris)
        oval(x,-83.6,-8,2.9,1,3.5,pupil,8)
        oval(x-1.6,-84.6,-6,1,.6,1,eye,6,4)
        for sign in (1,-1):
            pts = [(x+s*dx,-83+dx*.24+.014*dx*dx,-8+sign*h+dx*.06)
                   for dx,h in [(-16,0),(-10,4),(-3,6),(4,6),(11,4),(16,0)]]
            stroke(pts,[1,2,2,2,1.6,.6],dark if sign==1 else skin)
        bw, tilt = face.get('brow',1), face.get('tilt',0)
        stroke([(s*11,-94,7+tilt),(s*22,-94,10+tilt*.6),(s*34,-89,13+tilt*.2),(s*45,-81,13),
                (s*55,-69,8)],[2.5*bw,4.8*bw,4.6*bw,3.5*bw,.8],dark,8)
        if idx!=2:
            stroke([(s*18,-86,-19),(s*32,-81,-22),(s*46,-73,-18)],[.3,.9,.2],shadow)
            stroke([(s*20,-88,-43),(s*29,-83,-55),(s*34,-80,-69)],[.2,.9,.2],shadow)
        stroke([(0,-89,-64),(s*6,-90,-63),(s*16,-88,-65),(s*27,-82,-67)],
               [2.7,3.2,2.4,.6],lip)
    oval(0,-87,-69,21,4,4,lip,16)
    stroke([(-27,-83,-67),(-14,-90,-66.5),(0,-92,-67),(14,-90,-66.5),(27,-83,-67)],
           [.4,.8,1,.8,.4],line)
    if idx<2:
        for z in [28,37,46]:
            stroke([(x,-90+x*x*.009+(z-28)*.09,z+.002*x*x) for x in (-44,-25,0,25,44)],
                   [.1,.6,.75,.6,.1],shadow)
    if idx==0:
        moustache(m,(0,-92,1552),dark,fleck)
        cap = pal('Tweed','615248',.82,'check')
        band = pal('Band','40332b',.73,'cloth')
        m.loft([(1640,82,103,0,7),(1653,86,108,0,7),(1662,85,105,0,7)],band,32)
        m.loft([(1651,85,108,0,5),(1659,99,121,0,0),(1679,101,121,0,0),
                (1702,85,104,0,9),(1722,55,73,0,17),(1732,15,20,0,17)],cap,32,repeat=2)
        oval(0,-81,38,80,65,6,band,24)
        oval(0,17,123,9,9,5,band)
        for s in (-1,1):
            stroke([(s*61,-96,51),(s*61,-94,69),(s*51,-75,92),(s*33,-42,112),
                    (0,17,122)],1.4,band)
            oval(s*70,-20,11,10,30,32,hair)
    if idx in (1,2):
        # Cropped sideburns and swept crown. Receding temples for the pensioner.
        for s in (-1,1):
            oval(s*71*W,10,27,11,49,49,hair,12)
            oval(s*70*W,-25,10,7,15,31,hair,10)
        crown = []
        for j in range(15):
            row = []
            t = j/14
            for i in range(72):
                a = i*TAU/72
                h = ((63 if idx==1 else 39)+12*sin(3*a)**2)*max(cos(a),0)**.6
                h -= max(-cos(a),0)*54
                h += 2*sin(17*a)+sin(29*a)
                z = h+(113-h)*t
                k = next(k for k,r in enumerate(skull) if r[0]>=z-1e-5)
                lo,hi = skull[k-1],skull[k]
                f = (z-lo[0])/(hi[0]-lo[0])
                _,rx,ry,cy = [u+(v-u)*f for u,v in zip(lo,hi)]
                rise = sin(t*pi/2)
                ridge = 1.35*sin(23*a-4*t)+.6*sin(31*a-4*t)
                bulk = 1+4*rise+ridge+sin(pi*t)*shape.get('crown',7 if idx==2 else 2)
                row.append(((rx+bulk)*W*sin(a)-t*6,cy-(ry+bulk)*cos(a),
                            1610+z+(8 if idx==1 else 17)*rise+ridge*rise))
            crown.append(row)
        m.rings(crown,hair,caps=False)
        oval(-6,12,118 if idx==1 else 127,21,22,6,hair,18)
    if idx==1:
        frame = pal('Tortoise','3b2b20',.28)
        for s in (-1,1):
            def rounded(t):
                return abs(t)**.66 * (1 if t>=0 else -1)
            stroke([(s*(35+28*rounded(cos(t))),-101+6*rounded(cos(t)), -10+19*rounded(sin(t)))
                    for t in [i*TAU/24 for i in range(25)]],2.1,frame)
            stroke([(s*62,-96,-4),(s*80,-65,-1),(s*82,8,1),(s*82,20,-12)],2.2,frame)
        stroke([(-9,-106,-6),(0,-109,-3),(9,-106,-6)],2.1,frame)
    if shape.get('moustache') and idx!=0:
        moustache(m,(0,-92,1552),dark,fleck,.9)
    if shape.get('beard'):
        # Kısa, kırpılmış sakal: çene hattını izleyen ince halkalar.
        # Çeneyi saran tek parça kısa sakal; arka yarısı kafanın içinde kalır.
        jw = [1.03,1.07,.91,1.09][idx]
        rows = []
        for z,rx,ry,cy,th in [(-70,66,85,4,1.5),(-80,63,81,-1,4.5),(-92,58,75,-10,6),(-103,49,67,-18,6),
                              (-111,38,56,-28,5),(-117,24,38,-38,3.5),(-120,8,14,-44,1)]:
            row = []
            for i in range(40):
                a = TAU*i/40
                front = cos(a) > 0
                mouth = exp(-((sin(a)*rx)/26)**2-((z+68)/7)**2)
                d = (th - 6*mouth) if front else -12
                row.append(((rx+d)*W*jw*sin(a), cy-(ry+d)*cos(a), 1610+z))
            rows.append(row)
        m.rings(rows,hair,caps=False)
    if shape.get('kufi'):
        # Beyaz örgü takke.
        kufi = pal('Kufi','f1ede2',.86,'cloth')
        m.loft([(1694,91,105,0,8),(1710,93,107,0,8),(1728,82,94,0,10),(1740,56,64,0,12),
                (1745,14,16,0,12)],kufi,32)

def rounded(rows):
    """Add a Catmull-Rom midpoint to each interval, keeping the tailored landmarks."""
    result = []
    for i,(b,c) in enumerate(zip(rows,rows[1:])):
        a,d = rows[max(0,i-1)],rows[min(len(rows)-1,i+2)]
        result.extend((b,tuple((9*(y+z)-x-w)/16 for x,y,z,w in zip(a,b,c,d))))
    return result+[rows[-1]]


def pant_leg(m,rows,weight,s,width,seam,material):
    # The two circular legs open along the inseam and share front/back vertices
    # from the fork to the waist. No separate capped pelvis intersects the cloth.
    prev = None
    stripes = [[],[]]
    for j,(z,rx,ry,x,y) in enumerate(rows):
        t = min(1,max(0,(z-766)/81))
        t = t*t*(3-2*t)
        row = []
        for k in range(21):
            a = k*pi/10
            taper = max(0,min(1,(z-655)/110))
            px = abs(x)-rx*cos(a)-max(0,-cos(a))*taper*11*width
            py = y-ry*sin(a)
            px += (width*(187-max(0,z-850)*.16)*sin(a/2)-px)*t
            py += (-width*115*cos(a/2)-py)*t
            if z>=766 and k in (0,20):
                key = (j,k if z>766 else 0)
                if key not in seam:
                    weights = {'Hips':t,'LeftUpperLeg':(1-t)/2,'RightUpperLeg':(1-t)/2}
                    seam[key] = m.vertex((0,py,z),weights)
                row.append(seam[key])
            elif k==20:
                row.append(row[0])
            else:
                row.append(m.vertex((s*px,py,z),weight(j)))
        if z<=875:
            # Attach the tapes directly to the same panels through the hip transition.
            for stripe,k in zip(stripes,(8.6,8.0)):
                i = int(k)
                point = m.v[row[i]].lerp(m.v[row[i+1]],k-i)*1000
                stripe.append(point)
        if prev:
            for k in range(20):
                face = [prev[k],prev[k+1],row[k+1],row[k]]
                uv = [(k/10,(j-1)/10),((k+1)/10,(j-1)/10),((k+1)/10,j/10),(k/10,j/10)]
                m.face(face[::s],material,uv[::s])
        prev = row
    return stripes


def tailor(name,pal):
    idx, _, shape = variant(name)
    m = Mesh()
    skin = pal('Skin',['c78964','cc9574','d39871','bd805c'][idx],.62,'skin')
    coat = pal('Jacket',['3a3433','475264','16483e','392921'][idx],
               .41 if idx==3 else .73,'check' if idx==1 else 'cloth')
    trim = pal('Trim',['211f21','2b3546','102d2a','211c1a'][idx],.43,'cloth')
    shirt = pal('Shirt',['f4ecda','ccd9df','eee9dd','69645b'][idx],.68,'cloth')
    shoes = pal('Shoes',['36261f','251f1d','e0ded6','2c211e'][idx],.34,'cloth')
    sole = pal('Sole','1c1917')
    trousers = pal('Pants',['343237','333e4d','132a38','292a30'][idx],.74,'cloth')
    accent = pal('Metal','bf9e64',.31)
    tie = pal('Tie','792d2c',.54,'cloth')
    width = shape.get('width',[1.05,1.10,.89,1.14][idx])
    belly = shape.get('belly',[44,117,0,32][idx])
    hip = 97*width
    sx = 201*width
    specs = [
        ('Hips',(0,0,860),(0,0,988),None),
        ('Spine',(0,0,988),(0,0,1190),'Hips'),
        ('Chest',(0,0,1190),(0,0,1410),'Spine'),
        ('Neck',(0,0,1410),(0,0,1510),'Chest'),
        ('Head',(0,0,1510),(0,0,1700),'Neck')]
    def torso(z):
        if z<1090:
            return mix('Hips','Spine',(z-927)/133)
        return mix('Spine','Chest',(z-1115)/152)
    m.bone = 'Neck'
    m.loft([(1390,84,83,0,7),(1450,66,67,0,6),(1498,58,61,0,7),
            (1550,57,59,0,9)],skin,20,weights=lambda j:['Chest','Neck',mix('Neck','Head',.36),'Head'][j])
    head = Mesh()
    portrait(head,pal,idx,skin,shape)
    seam = {}
    sections = [(874,193,126,.32),(904,195,130,.47),(946,191,127,.67),(984,190,125,.84),
                (1034,188,124,.97),(1090,185,123,1),(1155,184,122,.87),(1220,191,126,.63),
                (1290,204,130,.33),(1355,214,123,.14),(1397,202,108,.07),
                (1416,169,96,.02),(1440,101,78,0),(1448,71,68,0)]
    if idx==1:
        sections = [(z,r+45*b,d,b) for z,r,d,b in sections]
    if idx==3:
        sections = [(z,r+13*exp(-((z-1300)/125)**2),d+5,b) for z,r,d,b in sections]
    sections = rounded(sections)
    def section(row):
        z,r,d,b = row
        return z,r*width,d*width+b*belly*.5,0,-b*belly*.5
    def front(x,z):
        for a,b in zip(sections,sections[1:]):
            if b[0]>=z:
                t = (z-a[0])/(b[0]-a[0])
                _,r,d,_,y = section([p*(1-t)+q*t for p,q in zip(a,b)])
                return (x,y-d*sqrt(max(0,1-(x/r)**2))-3,z)
        return (x,-70,z)
    def fabric(j,i):
        if idx>=2 and j<=2:
            return trim
        return coat
    m.loft(list(map(section,sections)),fabric,40,weights=lambda j:torso(sections[j][0]),repeat=2)
    def pipe(x,zs,r,mat,offset=0):
        pts = [front(x,z) for z in zs]
        m.tube([(a,b-offset,c) for a,b,c in pts],r,mat,6,weights=lambda i:torso(zs[i]))
    zs = [r[0] for r in sections[::2]]
    pipe(0,zs[:7] if idx<2 else zs,3.1 if idx>=2 else 2,trim)
    m.bone = 'Chest'
    if idx>=2:
        m.loft([(1416,102,100,0,0),(1459,81,82,0,0),(1472,79,79,0,0)],
               trim,22,caps=False)
        x,y,z = front(0,1397)
        m.oval((0,y-6,z),(5,4,14),accent,8,5)
        pipe(0,zs,1.35,accent,3)
    if idx==0:
        pipe(0,zs[6:12],1.6,shirt,8)
        for z in (1230,1305,1380):
            x,y,z = front(0,z)
            m.oval((0,y-12,z),(5,3,5),shirt,8,5)
    for s in (-1,1):
        if idx<2:
            lapel = [(0,1155),(31,1220),(56,1290),(77,1355),(88,1397),(75,1416),(58,1440)]
            for (x,z),(a,b) in zip(lapel,lapel[1:]):
                w = 11 if idx==0 else 39
                for left,right,material,offset in [(0,.5,shirt,4),(.5,1,shirt,4),(1,2,trim,8)]:
                    def lapel_pt(u,v,h):
                        r = v*u if u<=1 else v+w
                        xx,yy,zz = front(s*r,h)
                        return xx,yy-offset,zz
                    pts = [lapel_pt(left,x,z),lapel_pt(right,x,z),
                           lapel_pt(right,a,b),lapel_pt(left,a,b)]
                    if x==0 and right<=1:
                        pts.pop(0)
                    m.panel(pts,material,torso)
            m.panel([(s*x,y,z) for x,y,z in [(4,-157,1392),(49,-169,1335),(85,-124,1417),
                                               (56,-76,1463),(27,-106,1435)]],shirt)
        if idx==3:
            for z in (1290,1298):
                m.tube([front(s*x,z+.19*x) for x in range(6,183,16)],2.1,trim,6)
            pipe(s*129,zs[1:9],2.3,trim)
            if s==1:
                pts = [front(x,1210+.16*x) for x in range(47,148,10)]
                m.tube(pts,5,trim,8)
                m.tube([(x,y-5,z) for x,y,z in pts],1.7,accent,6)
                x,y,z = pts[0]
                m.oval((x,y-8,z-6),(4,3,10),accent,8,5)
        if idx==2:
            for z in (1290,1300):
                m.tube([front(s*x,z+.26*x) for x in range(7,167,10)],3.3,shirt,6)
        # Hip pocket welts follow the curvature of the coat.
        pts = [front(s*(89+10*k),997+13*k) for k in range(6)]
        m.tube(pts,4,trim,6,weights=lambda i:torso(pts[i][2]))
    if idx<2:
        for z in (940,1010,1080,1150):
            m.bone = torso(z)
            x,y,z = front(6,z)
            m.oval((x,y-4,z),(7,4,7),accent if idx==0 else trim,10,5)
    if idx==1:
        m.bone='Chest'
        m.loft([(z,rx,7,0,front(0,z)[1]-13) for z,rx in
                [(1162,1),(1200,20),(1220,21),(1290,17),(1368,11),(1393,23)]],tie,8)
    for s,side in [(-1,'Right'),(1,'Left')]:
        def p(x,z,y=0):
            return (s*x,y,z)
        thigh,shin,foot,toe = [side+k for k in ('UpperLeg','LowerLeg','Foot','Toes')]
        sh,arm,fore,hand = [side+k for k in ('Shoulder','UpperArm','LowerArm','Hand')]
        knee,ankle = hip+16,hip+31
        shoulder,elbow,wrist = p(sx,1362),p(sx+195,1134,-8),p(sx+375,925,-48)
        specs += [(thigh,p(hip,868),p(knee,487,-13),'Hips'),
                  (shin,p(knee,487,-13),p(ankle,106),thigh),
                  (foot,p(ankle,106),p(ankle,49,-144),shin),
                  (toe,p(ankle,49,-144),p(ankle,43,-205),foot),
                  (sh,p(48,1383),shoulder,'Chest'),(arm,shoulder,elbow,sh),
                  (fore,elbow,wrist,arm),(hand,wrist,p(sx+444,847,-59),fore)]
        leg = [(78,70,76,2),(97,75,80,1),(114,79,84,-1),(135,71,76,1),(157,76,81,0),
               (188,70,76,4),(285,73,80,7),(367,77,83,5),(441,73,81,-1),
               (460,78,83,-9),(480,75,84,-10),(500,81,85,-12),(518,76,83,-8),
               (546,79,88,-4),(654,89,99,0),(727,96,108,0),(766,100,112,0),
               (788,99,114,0),(811,98,115,0),(831,97,114,0),(850,96,112,0),
               (875,95,111,0),(904,93,109,0),(936,89,107,0)]
        def leg_w(j):
            z = leg[j][0]
            if z<240:
                return mix(foot,shin,(z-70)/80)
            if z>730:
                return mix(thigh,'Hips',(z-766)/108)
            return mix(shin,thigh,(z-427)/119)
        rows = [(z,rx*width,ry*width,s*(ankle-31*(z-100)/768),y) for z,rx,ry,y in leg]
        stripes = pant_leg(m,rows,leg_w,s,width,seam,trousers)
        if idx==2:
            for stripe in stripes:
                m.tube(stripe,4,shirt,6,leg_w)
        m.bone=foot
        m.loft([(z,rx,ry,s*ankle,y) for z,rx,ry,y in
                [(0,52,133,-70),(7,59,144,-70),(24,60,146,-70),(29,57,142,-70)]],
               trim if idx==2 else sole,20)
        m.loft([(z,rx,ry,s*ankle,y) for z,rx,ry,y in
                [(26,57,142,-70),(48,57,139,-70),(61,55,129,-61),(73,51,100,-34),
                 (99,49,71,-14),(128,47,55,0)]],shoes,20)
        for j in range(4):
            m.tube([p(ankle+dx,80+j*5-abs(dx)*.29,-127+12*j) for dx in (-31,-16,0,16,31)],
                   2.5,trim if idx==2 else sole,5)
        sleeve = shirt if idx==0 else coat
        points = [p(sx+x,z,y) for x,z,y in [
            (-67,1364,0),(-34,1358,0),(0,1342,0),(32,1319,0),(70,1282,0),
            (120,1221,-2),(164,1167,-6),(179,1152,-7),(194,1135,-8),(210,1117,-11),
            (224,1102,-15),(246,1076,-20),(293,1021,-30),(338,969,-40),
            (347,957,-43),(355,948,-45),(376,923,-48)]]
        radii = [28,46,57,60,62,62,60,63,60,63,60,61,54,46,48,42,40]
        profile = rounded([(*point,r*width) for point,r in zip(points,radii)])
        points,radii = [row[:3] for row in profile],[row[3] for row in profile]
        def arm_w(j):
            j *= .5
            if j<1:
                return mix('Chest',sh,j)
            if j<5:
                return mix(sh,arm,(j-1)/2.5)
            if j>=15:
                return mix(fore,hand,(j-15)*.44)
            return mix(arm,fore,(j-6)/4)
        m.tube(points,radii,lambda j,i:(shirt if idx<2 else trim) if j>30 else sleeve,
               20,arm_w,aspect=1.04,repeat=2)
        if idx==2:
            for d in (.47,.68):
                m.tube([(x+s*.76*r*cos(d),y-1.04*r*sin(d),z+.65*r*cos(d))
                        for (x,y,z),r in zip(points,radii)],4,shirt,6,arm_w)
        m.bone=hand
        def palm(t,u=0,v=0):
            a,b = .77*u+.64*v,.64*u-.77*v
            return p(sx+375+.65*t+.76*a,925-.76*t+.65*a,-48-.13*t+b)
        m.rings([[palm(t,r*1.82*cos(i*TAU/12),s*r*sin(i*TAU/12)) for i in range(12)]
                 for t,r in [(-6,15),(10,17),(46,21),(76,20),(90,14)]],skin)
        # Articulated 2-joint finger bones (Index, Middle, Ring, Pinky) + Thumb for realistic gripping & tespih!
        finger_names = ('Index','Middle','Ring','Pinky')
        for j,(fname,length) in enumerate(zip(finger_names,(71,80,75,60))):
            u = j*18-27
            f1,f2 = side+fname+'1', side+fname+'2'
            f_pts = [palm(76+t*length,u*(1+.11*t),v) for t,v in
                     [(0,0),(.33,-1),(.61,-4),(.92,-10),(1,-14)]]
            specs += [(f1,f_pts[0],f_pts[2],hand), (f2,f_pts[2],f_pts[4],f1)]
            def make_fw(b1,b2):
                def fw(k):
                    if k==0: return mix(hand,b1,.35)
                    if k==1: return b1
                    if k==2: return mix(b1,b2,.5)
                    return b2
                return fw
            m.tube(f_pts,[10,9,8.5,7,4],skin,8,make_fw(f1,f2))
        th1,th2 = side+'Thumb1', side+'Thumb2'
        th_pts = [palm(t,u,v) for t,u,v in [(22,-17,0),(39,-37,-3),(60,-50,-8),
                                            (78,-55,-15),(84,-55,-19)]]
        specs += [(th1,th_pts[0],th_pts[2],hand), (th2,th_pts[2],th_pts[4],th1)]
        def thumb_w(k, b1=th1, b2=th2):
            if k==0: return mix(hand,b1,.45)
            if k==1: return b1
            if k==2: return mix(b1,b2,.5)
            return b2
        m.tube(th_pts,[16,15,12,10,5],skin,9,thumb_w)
    factor = shape.get('factor',[.998,.982,1.065,1.035][idx])
    rig = make_rig(name,[(key,V(a)*factor,V(b)*factor,parent) for key,a,b,parent in specs])
    m.v = [v*factor for v in m.v]
    head.v = [v*factor for v in head.v]
    return rig,[m.build(name+'_Clothed',rig),head.build(name+'_Portrait',rig)]
