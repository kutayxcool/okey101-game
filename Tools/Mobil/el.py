import sys, os; os.environ['KITN'] = '216'; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup(256, 96); S = .60
def c(a, b, r1, r2=None): return cap([q * S for q in a], [q * S for q in b], r1 * S, (r1 if r2 is None else r2) * S)
def t(pts, r1, r2): 
    n = len(pts) - 1; f = None
    for i in range(n): d = c(pts[i], pts[i + 1], r1 + (r2 - r1) * i / n, r1 + (r2 - r1) * (i + 1) / n); f = d if f is None else U(f, d, k=.018)
    return f
def el(w, tip=0, out=0):
    """Telefonu soldan tutan el: baş parmak solda, dört parmak sağ kenardan öne kıvrılır. w: telefonun yarı genişliği."""
    skin = mat('#E9B08C', .42, sss=.28, coat=.08, noise=('#DE9E78', 5, .3, .75)); nail = mat('#F6CDB8', .18, coat=.9)
    palm = U(box((.40 * S, .13 * S, .46 * S), .11 * S, (-.02 * S, .28 * S, -.42 * S)), c((-.26, .30, -.80), (.20, .30, -.80), .19, .17), k=.10); arm = c((-.06, .34, -.95), (-.16, .52, -2.2), .24, .30); hand = U(palm, arm, k=.12)
    thumb = t([(-.24, .24, -.78), (-w - .06, .13, -.50), (-w - .11 - out * .6, -.02, -.18), (-w - .02 - out, -.15, .10)], .165, .098); hand = U(hand, thumb, k=.06); nails = [(ball((.066 * S, .03 * S, .095 * S), ((-w + .015 - out) * S, -.247 * S, .115 * S), ry=20, rx=-18))]
    for z, r, l in ((.16, .092, .0), (-.08, .098, .03), (-.32, .094, .02), (-.54, .080, -.03)):
        f = t([(w - .20, .30, z - .10), (w + .06, .24, z - .02), (w + .125, .06, z + .02), (w + .06 - l * .3, -.10, z + .035), (w - .055 - l + tip, -.145, z + .04)], r * 1.12, r * .86); hand = U(hand, f, k=.022); nails.append(ball((.062 * S, .032 * S, .050 * S), ((w - .055 - l + tip) * S, -.222 * S, (z + .04) * S), rz=-22))
    add(hand, skin); add(U(*nails), nail); sl = mat('#3A4A66', .8, noise=('#2E3C54', 14)); add(D(c((-.115, .44, -1.55), (-.20, .56, -2.6), .37, .44), c((-.11, .43, -1.50), (-.13, .46, -1.72), .30, .30)), sl); add(I(torus(9, .1), torus(9, .1)) if False else U(torus(.365 * S, .05 * S, (-.115 * S, .44 * S, -1.56 * S), axis='z', rx=-6)), sl)
def holdout():
    m = bpy.data.materials.new('h'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); o = nt.nodes.new('ShaderNodeOutputMaterial'); h = nt.nodes.new('ShaderNodeHoldout'); nt.links.new(h.outputs[0], o.inputs[0]); return m
def hand(w, h):
    def f(): 
        el(w, .10, .055); add(rounded(w, h, .07, .11), holdout()); return dict(scale=2.6 * S * 1.0, size=(1000, 1000))
    return f
def rounded(w, h, d, r, at=(0, 0, 0)):
    a = np.abs(X - at[0] * S) - (w - r) * S; c_ = np.abs(Z - at[2] * S) - (h - r) * S; q = np.sqrt(np.maximum(a, 0) ** 2 + np.maximum(c_, 0) ** 2) + np.minimum(np.maximum(a, c_), 0) - r * S; e = min(.035, d * .7) * S; y = np.abs(Y - at[1] * S) - d * S + e; q = q + e
    return np.minimum(np.maximum(q, y), 0) + np.sqrt(np.maximum(q, 0) ** 2 + np.maximum(y, 0) ** 2) - e
def tuslu(with_hand):
    def f():
        W, H = .46, .98
        if with_hand: el(W, .10, .055); add(rounded(W, H, .10, .17), holdout()); return dict(scale=2.6 * S, size=(1000, 1000))
        body = rounded(W, H, .10, .17); add(body, mat('#2E3F63', .35, coat=.5, bottom='#1C2844')); add(rounded(.385, .33, .03, .07, (0, -.10, .52)), mat('#0E1420', .15, coat=1)); add(rounded(.325, .255, .03, .03, (0, -.118, .515)), mat('#A9C48A', .5, emit=.35))
        k = mat('#D7DEE8', .35, coat=.5, bottom='#AAB4C4'); add(rounded(.15, .055, .03, .05, (0, -.115, .08)), mat('#8FA6C8', .25, coat=.8)); add(rounded(.085, .045, .03, .04, (-.27, -.115, .08)), mat('#3FBF6A', .3, coat=.6)); add(rounded(.085, .045, .03, .04, (.27, -.115, .08)), mat('#E0484A', .3, coat=.6))
        lab = [('1', ''), ('2', 'ABC'), ('3', 'DEF'), ('4', 'GHI'), ('5', 'JKL'), ('6', 'MNO'), ('7', 'PRS'), ('8', 'TUV'), ('9', 'YZ'), ('*', ''), ('0', '+'), ('#', '')]; ink = mat('#1E2A44', .6)
        for i, (a, b) in enumerate(lab):
            x, z = (i % 3 - 1) * .27, -.10 - (i // 3) * .195; add(rounded(.11, .066, .03, .055, (x, -.115, z)), k); text(a, ink, 'arialbd.ttf', size=.115 * S, depth=.002, bevel=0, at=((x - (.035 if b else 0)) * S, -.152 * S, z * S))
            if b: text(b, ink, 'arialbd.ttf', size=.052 * S, depth=.002, bevel=0, at=((x + .048) * S, -.152 * S, (z - .012) * S))
        text('KIVILCIM', mat('#C8D4E8', .3, .6), 'arialbd.ttf', size=.062 * S, depth=.002, bevel=0, at=(0, -.128 * S, .815 * S)); return dict(scale=2.6 * S, size=(1000, 1000))
    return f
run(dict(el1=hand(.50, 1.02), el0=tuslu(True), tuslu=tuslu(False)), 't_')
