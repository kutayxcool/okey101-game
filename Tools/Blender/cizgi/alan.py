"""Çizgi film karakterleri için yontma takımı: numpy ile uzaklık alanı -> OpenVDB -> ağ -> sadeleştirme -> doku.

Ölçü metre, kişi eksi Y'ye bakar, +X kişinin sol yanıdır. Değerler SCALE ile büyütülmeden önceki yontma ölçüsüdür.
"""
import math

import bpy
import numpy as np
import openvdb as vdb
from mathutils import Matrix, Vector


# ---------- uzaklık alanı işlemleri ----------
def U(*f, k=0):
    r = f[0]
    for g in f[1:]:
        if k:
            h = np.clip(.5 + .5 * (g - r) / k, 0, 1)
            r = g + (r - g) * h - k * h * (1 - h)
        else:
            r = np.minimum(r, g)
    return r


def D(a, b, k=0):
    return -U(-a, b, k=k)


def I(a, b, k=0):
    return -U(-a, -b, k=k)


def ss(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def rot(x, y, a):
    c, s = math.cos(a), math.sin(a)
    return x * c + y * s, -x * s + y * c


def curve(points, n=28):
    """Noktalardan geçen yumuşak eğri (Catmull-Rom)."""
    c = np.array(points, float)
    c = np.vstack([2 * c[0] - c[1], c, 2 * c[-1] - c[-2]])
    out = []
    for u in np.linspace(0, len(points) - 1, n):
        i = min(int(u), len(points) - 2)
        t = u - i
        a, b, d, e = c[i:i + 4]
        out.append(.5 * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t * t + (3 * b - a - 3 * d + e) * t ** 3))
    return np.array(out, np.float32)


class Alan:
    """Bir parçanın ızgarası. c: orta, h: yarı boy (tek sayı ya da üçlü), step: aralık."""

    kaba = 1.  # deneme çiziminde büyütülür: daha seyrek ızgara, daha hızlı

    def __init__(self, c, h, step=.0024):
        h = (h,) * 3 if np.isscalar(h) else h
        step = step * Alan.kaba
        self.step = step
        axes = [np.arange(-k, k + step, step, dtype=np.float32) + m for k, m in zip(h, c)]
        self.at = [float(a[0]) for a in axes]
        self.axes = axes
        self.X, self.Y, self.Z = np.meshgrid(*axes, indexing='ij')
        self.turned = False

    def local(self, origin, frame):
        """Izgarayı yerinde bırakıp koordinatları başka bir eksen takımına çevirir (el, bilek)."""
        x, y, z = self.X - origin[0], self.Y - origin[1], self.Z - origin[2]
        self.X, self.Y, self.Z = (sum(np.float32(frame[j, i]) * c for j, c in enumerate((x, y, z))) for i in range(3))
        self.turned = True
        return self

    def E(self, at, r, rx=0, ry=0, rz=0):
        """Elipsoit."""
        x, y, z = self.X - at[0], self.Y - at[1], self.Z - at[2]
        if rx: y, z = rot(y, z, math.radians(rx))
        if ry: x, z = rot(x, z, math.radians(ry))
        if rz: x, y = rot(x, y, math.radians(rz))
        a, b, c = (r, r, r) if np.isscalar(r) else r
        q = np.sqrt((x / a) ** 2 + (y / b) ** 2 + (z / c) ** 2) + 1e-6
        g = np.sqrt((x / a / a) ** 2 + (y / b / b) ** 2 + (z / c / c) ** 2) + 1e-6
        return q * (q - 1) / g

    def C(self, a, b, r1, r2=None):
        """İki ucu yuvarlak, kalınlığı değişen çubuk."""
        r2 = r1 if r2 is None else r2
        a = np.array(a, np.float32)
        d = np.array(b, np.float32) - a
        t = np.clip(((self.X - a[0]) * d[0] + (self.Y - a[1]) * d[1] + (self.Z - a[2]) * d[2]) / float(d @ d), 0, 1)
        return np.sqrt((self.X - a[0] - t * d[0]) ** 2 + (self.Y - a[1] - t * d[1]) ** 2 + (self.Z - a[2] - t * d[2]) ** 2) - (r1 + (r2 - r1) * t)

    def T(self, pts, radii, n=24, along=False, far=.07):
        """Noktalardan geçen, kalınlığı değişen boru. along: en yakın yerin 0-1 oranını da verir. Yalnız çevresi hesaplanır."""
        p = curve(pts, n)
        r = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(radii)), radii).astype(np.float32)
        box = []
        for k, ax in enumerate(self.axes):
            lo, hi = np.searchsorted(ax, [p[:, k].min() - r.max() - far, p[:, k].max() + r.max() + far])
            box.append(slice(lo, hi))
        box = (slice(None),) * 3 if self.turned else tuple(box)
        full = np.full(self.X.shape, far, np.float32)
        part = np.zeros(self.X.shape, np.float32) if along else None
        x, y, z = self.X[box], self.Y[box], self.Z[box]
        if x.size == 0:
            return (full, part) if along else full
        f = np.full(x.shape, 9, np.float32)
        w = np.zeros(x.shape, np.float32)
        for i in range(n - 1):
            a, d = p[i], p[i + 1] - p[i]
            t = np.clip(((x - a[0]) * d[0] + (y - a[1]) * d[1] + (z - a[2]) * d[2]) / max(1e-12, float(d @ d)), 0, 1)
            g = np.sqrt((x - a[0] - t * d[0]) ** 2 + (y - a[1] - t * d[1]) ** 2 + (z - a[2] - t * d[2]) ** 2) - (r[i] + (r[i + 1] - r[i]) * t)
            m = g < f
            f = np.where(m, g, f)
            if along: w = np.where(m, (i + t) / (n - 1), w)
        full[box] = np.minimum(f, far)
        if not along: return full
        part[box] = w
        return full, part

    def B(self, at, size, r=.01, rx=0, ry=0, rz=0):
        """Köşesi yuvarlak kutu."""
        x, y, z = self.X - at[0], self.Y - at[1], self.Z - at[2]
        if rx: y, z = rot(y, z, math.radians(rx))
        if ry: x, z = rot(x, z, math.radians(ry))
        if rz: x, y = rot(x, y, math.radians(rz))
        a, b, c = np.abs(x) - size[0] + r, np.abs(y) - size[1] + r, np.abs(z) - size[2] + r
        return np.sqrt(np.maximum(a, 0) ** 2 + np.maximum(b, 0) ** 2 + np.maximum(c, 0) ** 2) + np.minimum(np.maximum(a, np.maximum(b, c)), 0) - r

    def mir(self, f):
        """+X yarısını öteki yana da kopyalar (ızgara x = 0'a göre bakışık olmalı)."""
        return np.minimum(f, f[::-1])

    def mesh(self, f, name):
        """Sıfır yüzeyini sık ağa çevirir."""
        g = vdb.FloatGrid(background=4 * self.step)
        g.copyFromArray(np.clip(f, -4 * self.step, 4 * self.step).astype(np.float32), tolerance=0)
        g.transform = vdb.createLinearTransform(voxelSize=float(self.step))
        v, q = g.convertToQuads(isovalue=0.0)
        if len(q) == 0: raise RuntimeError(name + ': boş biçim')
        v = np.asarray(v) + np.array(self.at)
        return ag(name, v, np.asarray(q))


# ---------- ağ ----------
def ag(name, v, f):
    me = bpy.data.meshes.new(name)
    me.from_pydata(np.asarray(v).tolist(), [], f.tolist() if isinstance(f, np.ndarray) else [tuple(q) for q in f])
    me.update()
    me.shade_smooth()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


def co(o):
    a = np.empty(len(o.data.vertices) * 3, np.float32)
    o.data.vertices.foreach_get('co', a)
    return a.reshape(-1, 3)


def setco(o, a):
    o.data.vertices.foreach_set('co', np.asarray(a, np.float32).ravel())
    o.data.update()


def nor(o):
    a = np.empty(len(o.data.vertices) * 3, np.float32)
    o.data.vertices.foreach_get('normal', a)
    return a.reshape(-1, 3)


def count(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


def apply(o, m):
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.modifier_apply(modifier=m.name)


def copy(o, name):
    p = o.copy()
    p.data = o.data.copy()
    p.name = p.data.name = name
    bpy.context.scene.collection.objects.link(p)
    return p


def flip(o, name):
    """Öteki yana aynalar; doku yerleri aynı kalır."""
    p = copy(o, name)
    setco(p, co(p) * np.array([-1, 1, 1], np.float32))
    p.data.flip_normals()
    return p


def lighten(o, tris):
    """Kenar birleştirerek sadeleştirir."""
    n = count(o)
    if n > tris:
        m = o.modifiers.new('d', 'DECIMATE')
        m.ratio = tris / n
        apply(o, m)
    m = o.modifiers.new('t', 'TRIANGULATE')
    m.quad_method = 'BEAUTY'
    apply(o, m)
    o.data.shade_smooth()


def prune(o, bad):
    """bad(köşe konumları) doğru dönen köşelerin bütün yüzlerini siler (içeride kalan görünmez yüzeyler)."""
    import bmesh
    mask = bad(co(o))
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.verts.ensure_lookup_table()
    gone = [f for f in bm.faces if all(mask[v.index] for v in f.verts)]
    bmesh.ops.delete(bm, geom=gone, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(o.data)
    bm.free()


# ---------- renk ----------
def rgb(h):
    h = h.lstrip('#')
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])


def linear(c):
    c = np.asarray(c, float)
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)


def mixc(a, b, t):
    """a rengi ile b rengini nokta başına t oranında karıştırır."""
    t = np.clip(np.asarray(t), 0, 1)
    if t.ndim: t = t[:, None]
    return np.asarray(a) * (1 - t) + np.asarray(b) * t


def paint(o, c):
    c = np.broadcast_to(np.asarray(c, float), (len(o.data.vertices), 3))
    a = o.data.color_attributes.new('renk', 'FLOAT_COLOR', 'POINT')
    a.data.foreach_set('color', np.concatenate([linear(c), np.ones((len(c), 1))], 1).astype(np.float32).ravel())


# ---------- iskelet ----------
def segments(bones):
    """Sol taraf verilir; sağ aynalanır. ad -> (baş, uç, üst kemik)"""
    out = {}
    for n, (a, b, up) in bones.items():
        out[n] = (np.array(a, float), np.array(b, float), up)
        if n.startswith('Left'):
            f = np.array([-1, 1, 1])
            out['Right' + n[4:]] = (np.array(a) * f, np.array(b) * f, 'Right' + up[4:] if up.startswith('Left') else up)
    return out


def armature(name, seg, scale):
    arm = bpy.data.armatures.new(name + 'Skeleton')
    rig = bpy.data.objects.new(name, arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    for n, (a, b, up) in seg.items():
        e = arm.edit_bones.new(n)
        e.head, e.tail = a * scale, b * scale
        if up:
            e.parent = arm.edit_bones[up]
            e.use_connect = (e.head - e.parent.tail).length < 1e-4
    bpy.ops.object.mode_set(mode='OBJECT')
    return rig


def near(v, seg, names, power=4, top=3):
    """Kemiğe uzaklığa göre yumuşak ağırlık: ad -> n boyunda dizi."""
    w = []
    for n in names:
        a, b, _ = seg[n]
        d = b - a
        t = np.clip(((v - a) @ d) / (d @ d), 0, 1)
        w.append(np.linalg.norm(v - a - t[:, None] * d, axis=1))
    w = 1 / np.maximum(.004, np.array(w).T) ** power
    if w.shape[1] > top:
        k = np.sort(w, 1)[:, -top][:, None]
        w = np.where(w >= k, w, 0)
    w /= w.sum(1, keepdims=True)
    return {n: w[:, i] for i, n in enumerate(names)}


def give(o, weights):
    n = len(o.data.vertices)
    names = list(weights)
    w = np.stack([np.broadcast_to(np.asarray(weights[k], float), (n,)) for k in names], 1)
    # Unity köşe başına dört kemik okur.
    if w.shape[1] > 4:
        k = np.sort(w, 1)[:, -4][:, None]
        w = np.where(w >= k, w, 0)
    w = np.where(w < .01, 0, w)
    w /= w.sum(1, keepdims=True)
    for j, name in enumerate(names):
        idx = np.nonzero(w[:, j] > 0)[0]
        if not len(idx): continue
        g = o.vertex_groups.new(name=name)
        for i in idx: g.add([int(i)], float(w[i, j]), 'REPLACE')
