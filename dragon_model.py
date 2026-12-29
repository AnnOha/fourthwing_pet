# Sculpts, poses and renders the dragons. Run: blender -b --factory-startup -P dragon_model.py -- <outdir> <what> [scale%] [tairn|sgaeyl|andarna]
#   <what>: comma list of clip names, or "test" for a few stills
# Units: 1 = 92 pet pixels. x forward, y his left, z up. Yaw 0 faces right; the camera looks along +y.
import bpy, sys, os, math
import numpy as np

args = sys.argv[sys.argv.index('--') + 1:]
OUT, WHAT = args[0], args[1]
PCT = int(args[2]) if len(args) > 2 else 100
WHO = args[3] if len(args) > 3 else 'tairn'
# What makes each dragon themselves. All three share one skeleton, so they all move the same way.
K = dict(body=1, neck=1, neckl=1, bulk=1.17, tail=1, hs=.74, hy=1, snout=1, crown=1, crownr=1, teeth=1, spikes=1, spiker=1, brow=1, browz=0, browf=0, eye=.054, eyey=.127, eyez=.078, scowl=16, lid=.3, slit=.12, wing=1, scars=1, tear=1.24, scale=1, end='star',
         skin=[(.0035, .0035, .005), (.014, .014, .019), (.02, .018, .024), (.002, .002, .003)], belly=[(.004, .004, .005), (.034, .032, .036)], rough=(.44, .62), horn=[(.007, .007, .008), (.028, .026, .027)],
         web=[(.006, .005, .008), (.028, .022, .03), (.012, .008, .01)], glow=(.035, .012, .018), glowk=.22, tip=(.02, .02, .025), metal=0, spec=.5)
if WHO == 'sgaeyl': K.update(body=.9, neck=.84, neckl=1.1, bulk=1.04, tail=.9, hs=.66, hy=.88, snout=1.08, crown=1.0, crownr=.7, teeth=.85, spikes=1.0, spiker=.75, brow=.9, eyey=.13, scowl=20, lid=.32, scars=0, tear=1.45, scale=1.1, end='dagger',
         skin=[(.0015, .007, .042), (.005, .021, .11), (.007, .036, .155), (.0008, .002, .012)], belly=[(.003, .011, .045), (.018, .055, .16)], rough=(.42, .6), spec=.3, horn=[(.006, .012, .035), (.03, .055, .12)],
         web=[(.003, .008, .035), (.01, .026, .1), (.002, .005, .018)], glow=(.01, .035, .15), glowk=.25, tip=(.03, .12, .27), metal=.75)
if WHO == 'andarna': K.update(body=.97, neck=.92, neckl=.74, bulk=1.2, tail=.85, hs=.94, hy=1.04, snout=.55, crown=.5, crownr=.62, teeth=.5, spikes=.42, spiker=.7, brow=.62, browz=-.004, browf=.008, eye=.096, eyey=.11, eyez=.072, scowl=0, lid=.02, slit=.36, wing=.86, scars=0, tear=9, scale=1.3, end='feathers',
         skin=[(.40, .15, .006), (.66, .30, .014), (.78, .42, .04), (.27, .095, .006)], belly=[(.42, .2, .03), (.82, .54, .16)], rough=(.46, .62), spec=.22, horn=[(.34, .2, .07), (.66, .48, .24)],
         web=[(.4, .16, .018), (.62, .3, .045), (.22, .08, .01)], glow=(.75, .27, .03), glowk=.35, tip=(.74, .38, .035))
rng = np.random.RandomState(5)
V = lambda *a: np.array(a, float)

# ---------- helpers ----------
def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def spline(pts, n):
    p = np.array(pts, float); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    out = []
    for u in np.linspace(0, len(p) - 3 - 1e-6, n):
        i = int(u); t = u - i; a, b, c, d = p[i:i + 4]
        out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out)

def T(v): m = np.eye(4); m[:3, 3] = v; return m
def R(axis, deg):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a); m = np.eye(4)
    i, j = {'x': (1, 2), 'y': (2, 0), 'z': (0, 1)}[axis]
    m[i, i] = m[j, j] = c; m[i, j] = -s; m[j, i] = s; return m
def about(p, m): return T(p) @ m @ T(-np.asarray(p))
def app(m, p): p = np.atleast_2d(p); return p @ m[:3, :3].T + m[:3, 3]

_ico = None
def ico():
    global _ico
    if _ico is None:
        import bmesh
        b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=2, radius=1)
        _ico = (np.array([v.co[:] for v in b.verts]), [[v.index for v in f.verts] for f in b.faces]); b.free()
    return _ico

def tube(pts, rad, sides=10, ry=None):
    """Closed tapered tube; verts, faces."""
    pts = np.asarray(pts, float); n = len(pts); tan = np.gradient(pts, axis=0); tan /= np.linalg.norm(tan, axis=1)[:, None] + 1e-9
    up = V(0, 0, 1) if abs(tan[0][2]) < .9 else V(1, 0, 0); vs = []
    side = np.cross(tan[0], up); side /= np.linalg.norm(side)
    for i in range(n):
        side = side - tan[i] * side.dot(tan[i]); side /= np.linalg.norm(side); o = np.cross(side, tan[i])
        a = np.arange(sides) * 2 * math.pi / sides
        vs.append(pts[i] + np.outer(np.cos(a), side) * (ry[i] if ry is not None else rad[i]) + np.outer(np.sin(a), o) * rad[i])
    vs = np.vstack(vs + [pts[:1], pts[-1:]]); f = []
    for i in range(n - 1):
        for k in range(sides):
            q = (k + 1) % sides; f.append([i * sides + k, i * sides + q, (i + 1) * sides + q, (i + 1) * sides + k])
    e = n * sides
    for k in range(sides):
        q = (k + 1) % sides; f.append([e, q, k]); f.append([e + 1, (n - 1) * sides + k, (n - 1) * sides + q])
    return vs, f

def cone(base, tip, r, bend=(0, 0, 0), sides=8, flat=1.0):
    base, tip = np.asarray(base, float), np.asarray(tip, float); t = np.linspace(0, 1, 7)
    pts = base + np.outer(t, tip - base) + np.outer(np.sin(t * math.pi), bend)
    rad = r * (1 - t ** 1.3) + .0008
    return tube(pts, rad, sides, rad * flat)

# ---------- skeleton (rest pose) ----------
SP = [(-.62, 0, .66), (-.42, 0, .66), (-.1, 0, .665), (.2, 0, .69), (.42, 0, .84), (.57, 0, 1.02), (.66, 0, 1.2), (.75, 0, 1.36), (.87, 0, 1.46)]
TL = [(-.62, 0, .66), (-.85, 0, .60), (-1.08, 0, .52), (-1.31, 0, .45), (-1.54, 0, .40), (-1.76, 0, .38), (-1.98, 0, .39), (-2.2, 0, .42), (-2.42, 0, .47)]
SP = SP[:4] + [tuple(np.array(SP[3]) + (np.array(p) - SP[3]) * K['neckl']) for p in SP[4:]]
bones = {}   # name -> (parent, pivot)
bones['torso'] = (None, V(-.1, 0, .64))
bones['pelvis'] = ('torso', V(-.25, 0, .66)); bones['chest'] = ('torso', V(.05, 0, .67))
for i in range(4): bones['neck%d' % i] = ('chest' if i == 0 else 'neck%d' % (i - 1), np.array(SP[4 + i]) - (V(.06, 0, .06) if i == 0 else 0))
HB = np.array(SP[8]) - V(0, 0, .01); bones['head'] = ('neck3', HB)
for i in range(8): bones['tail%d' % i] = ('pelvis' if i == 0 else 'tail%d' % (i - 1), V(*TL[i]))
HS = K['hs']; HTILT = R('y', 14)
def H(p, side=1): p = np.array(p, float); p[0] = p[0] if p[0] < .24 else .24 + (p[0] - .24) * K['snout']; p = p * V(1, side * K['hy'], 1) * HS; return app(HTILT, p)[0] + HB
bones['jaw'] = ('head', H((-.02, 0, -.09)))
LEG = {'f': [V(.24, .2, .66), V(.10, .27, .40), V(.25, .27, .17), V(.27, .27, .055)],
       'h': [V(-.40, .17, .62), V(-.20, .28, .41), V(-.52, .27, .23), V(-.42, .27, .055)]}
for k in 'fh':
    for s, sg in (('l', 1), ('r', -1)):
        for j in range(3): bones[k + s + str(j)] = ('ik', LEG[k][j if j < 2 else 2] * V(1, sg, 1))
names = list(bones); idx = {n: i for i, n in enumerate(names)}; NB = len(names)

# ---------- flesh: ellipsoids that carry bone weights ----------
class Flesh:
    def __init__(s): s.c, s.r, s.w = [], [], []
    def ball(s, c, r, w):
        s.c.append(np.asarray(c, float)); s.r.append(np.ones(3) * np.asarray(r, float)); a = np.zeros(NB)
        for k, v in w.items(): a[idx[k]] += v
        s.w.append(a / a.sum())
    def chain(s, pts, rad, ws, dens=5):
        L = sum(np.linalg.norm(np.subtract(pts[i + 1], pts[i])) for i in range(len(pts) - 1)); rad = [np.ones(3) * np.asarray(x, float) for x in rad]
        n = max(4, int(L / np.mean([x.min() for x in rad]) * dens)); p = spline(pts, n); q = np.maximum(spline(rad, n), .003)
        for i in range(n):
            u = i / (n - 1) * (len(pts) - 1); j = min(int(u), len(pts) - 2); f = u - j; w = {}
            for k, v in ws[j].items(): w[k] = w.get(k, 0) + v * (1 - f)
            for k, v in ws[j + 1].items(): w[k] = w.get(k, 0) + v * f
            s.ball(p[i], q[i], w)
    def mesh(s, voxel, iters):
        iv, jf = ico(); vs, fs = [], []
        for i, (c, r) in enumerate(zip(s.c, s.r)): vs.append(iv * r + c); fs += [[a + i * len(iv) for a in f] for f in jf]
        me = bpy.data.meshes.new('t'); me.from_pydata(np.vstack(vs).tolist(), [], fs); ob = bpy.data.objects.new('t', me); bpy.context.collection.objects.link(ob)
        m = ob.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = voxel
        m = ob.modifiers.new('s', 'SMOOTH'); m.factor = .5; m.iterations = iters
        ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        co = np.empty(len(ev.vertices) * 3); ev.vertices.foreach_get('co', co); co = co.reshape(-1, 3); f = [list(p.vertices) for p in ev.polygons]
        bpy.data.objects.remove(ob); C, Rr, W = np.array(s.c), np.array(s.r), np.array(s.w); w = np.empty((len(co), NB))
        for a in range(0, len(co), 4000):
            d = np.linalg.norm((co[a:a + 4000, None] - C) / Rr, axis=2) - 1; k = np.exp(-(d - d.min(1)[:, None]) * 9); w[a:a + 4000] = k @ W / k.sum(1)[:, None]
        return co, f, w

body = Flesh()
BULK = K['bulk']   # a massive dragon
bw = [{'pelvis': .7, 'tail0': .3}, {'pelvis': 1}, {'torso': 1}, {'chest': 1}, {'chest': .6, 'neck0': .4}, {'neck0': .5, 'neck1': .5}, {'neck1': .5, 'neck2': .5}, {'neck2': .5, 'neck3': .5}, {'neck3': .5, 'head': .5}]
br = [(.16, .14, .16), (.2, .185, .21), (.2, .195, .22), (.23, .22, .275), (.17, .15, .19), (.13, .12, .145), (.11, .105, .125), (.1, .095, .112), (.095, .09, .1)]
br = [tuple(np.array(q) * k) for q, k in zip(br, np.array((1.12, 1.12, 1.14, 1.16, 1.25, 1.3, 1.3, 1.3, 1.25)) * ([K['body']] * 4 + [K['neck']] * 5))]
body.chain(SP, br, bw, 6)
tr = [r * K['tail'] for r in (.18, .152, .128, .107, .09, .075, .062, .051, .042)]
body.chain(TL, [(r, r * .92, r) for r in tr], [{'pelvis': .6, 'tail0': .4}] + [{'tail%d' % (i - 1): .5, 'tail%d' % min(i, 7): .5} for i in range(1, 9)], 6)
def leg_chain(pts, rad, ws): body.chain(pts, [np.ones(3) * np.asarray(q) * BULK for q in rad], ws)
for sg, s in ((1, 'l'), (-1, 'r')):
    m = lambda p: np.asarray(p, float) * V(1, sg, 1)
    f0, f1, f2, h0, h1, h2 = 'f%s0' % s, 'f%s1' % s, 'f%s2' % s, 'h%s0' % s, 'h%s1' % s, 'h%s2' % s
    L = LEG['f']
    leg_chain([m((.24, .13, .78)), m((.24, .2, .64)), m((.17, .25, .5)), m(L[1])], [(.13, .08, .15), (.135, .095, .15), (.095, .075, .11), (.066, .06, .075)], [{'chest': 1}, {'chest': .5, f0: .5}, {f0: 1}, {f0: .5, f1: .5}])
    leg_chain([m(L[1]), m((.15, .275, .33)), m(L[2]), m(L[3])], [.07, (.07, .062, .075), .045, .052], [{f0: .5, f1: .5}, {f1: 1}, {f1: .5, f2: .5}, {f2: 1}])
    leg_chain([m((.3, .06, .56)), m((.22, .15, .6))], [(.12, .1, .13), (.12, .09, .14)], [{'chest': 1}, {'chest': 1}])      # chest muscle
    leg_chain([m((.12, .1, .84)), m((-.18, .12, .8))], [(.12, .08, .08), (.1, .07, .07)], [{'chest': 1}, {'torso': 1}])     # wing muscle
    L = LEG['h']
    leg_chain([m((-.42, .12, .7)), m((-.36, .2, .58)), m((-.26, .255, .48)), m(L[1])], [(.17, .09, .15), (.17, .105, .165), (.115, .085, .12), (.075, .07, .08)], [{'pelvis': 1}, {'pelvis': .4, h0: .6}, {h0: 1}, {h0: .5, h1: .5}])
    leg_chain([m(L[1]), m((-.32, .28, .35)), m(L[2])], [.075, (.078, .066, .078), .044], [{h0: .5, h1: .5}, {h1: 1}, {h1: .5, h2: .5}])
    leg_chain([m(L[2]), m(L[3])], [.044, .055], [{h1: .5, h2: .5}, {h2: 1}])
    for foot, b in ((LEG['f'][3], f2), (LEG['h'][3], h2)):
        for a in (-34, -8, 20):
            d = V(math.cos(math.radians(a)), math.sin(math.radians(a)), 0)
            leg_chain([m(foot + d * .02), m(foot + d * .1 + V(0, 0, .012)), m(foot + d * .165 + V(0, 0, -.018))], [.036, .034, .026], [{b: 1}] * 3)

head, jaw = Flesh(), Flesh(); hw, jw = {'head': 1}, {'jaw': 1}
def hc(fl, pts, rad, w, sides=(1, -1), dens=6):
    for s in sides: fl.chain([H(p, s) for p in pts], [np.ones(3) * np.asarray(r) * HS * V(1, K['hy'], 1) for r in rad], [w] * len(pts), dens)
hc(head, [(-.16, 0, -.02), (.02, 0, .05), (.2, 0, .055)], [(.15, .13, .16), (.18, .15, .155), (.15, .135, .14)], hw, (1,))
hc(head, [(.16, 0, .045), (.38, 0, .03), (.58, 0, .015), (.72, 0, 0)], [(.13, .128, .13), (.11, .108, .115), (.1, .094, .102), (.075, .082, .085)], hw, (1,))   # deep, blunt snout
hc(head, [(.7, 0, .0), (.785, 0, -.045), (.805, 0, -.105)], [(.06, .07, .07), (.042, .05, .055), (.022, .026, .03)], hw, (1,))      # hooked upper lip
hc(head, [(-.06, .11, .15 + K['browz']), (.12, .142, .165 + K['browz']), (.28, .132, .125 + K['browz'] + K['browf']), (.40, .085, .085 + K['browz'] * .4 + K['browf'])], [r * K['brow'] for r in (.045, .056, .047, .024)], hw)                 # heavy scowling brow
hc(head, [(.3, .032, .125), (.5, .036, .105), (.64, .042, .09)], [.036, .032, .03], hw)                                            # nose ridge
hc(head, [(.64, .052, .075), (.71, .058, .05)], [.042, .036], hw)                                                                  # nostrils
hc(head, [(-.1, .125, -.05), (.06, .132, -.07)], [(.12, .06, .15), (.1, .05, .1)], hw)                                             # jaw muscle
hc(head, [(-.02, .152, .03), (.2, .142, .0), (.4, .104, .0)], [.042, .042, .026], hw)                                              # cheekbone
LIPX = [.08, .22, .36, .5, .62, .72, .78]; LIPY = [.132, .126, .112, .1, .092, .072, .045]; LIPZ = [-.055, -.088, -.082, -.072, -.088, -.098, -.1]      # the mouth line dips and curls up at the cheek
hc(head, list(zip(LIPX, LIPY, LIPZ)), [.03, .028, .026, .026, .028, .028, .024], hw)
JY = lambda x: np.interp(x, [0, .3, .55, .68, .73], [.112, .092, .076, .056, .03])
hc(jaw, [(x, JY(x), z) for x, z in ((-.04, -.15), (.16, -.158), (.36, -.155), (.54, -.148), (.66, -.158), (.725, -.155))], [.055, .044, .038, .036, .036, .03], jw)
hc(jaw, [(-.06, 0, -.2), (.25, 0, -.215), (.5, 0, -.205), (.68, 0, -.195)], [(.1, .108, .07), (.09, .092, .062), (.08, .076, .058), (.05, .056, .055)], jw, (1,))
hc(jaw, [(.58, 0, -.225), (.67, 0, -.25)], [(.07, .052, .048), (.04, .042, .038)], jw, (1,))                                          # chin
for s_ in (1, -1):   # skin of the cheek, stretches when he opens his mouth
    head.chain([H((.1, .112, -.06), s_), H((.09, .11, -.11), s_), H((.08, .104, -.16), s_)], [np.ones(3) * .034 * HS] * 3, [{'head': 1}, {'head': .5, 'jaw': .5}, {'jaw': 1}], 8)

# ---------- mesh objects ----------
objs = []
class Part:   # a mesh that follows the bones
    def __init__(s, name, co, faces, w, mat, attrs=None, shade=True):
        s.rest, s.w = np.asarray(co, float), w; me = bpy.data.meshes.new(name); me.from_pydata(s.rest.tolist(), [], faces)
        a = me.attributes.new('rest', 'FLOAT_VECTOR', 'POINT'); a.data.foreach_set('vector', s.rest.ravel())
        for k, v in (attrs or {}).items(): a = me.attributes.new(k, 'FLOAT', 'POINT'); a.data.foreach_set('value', np.asarray(v, np.float32))
        me.polygons.foreach_set('use_smooth', [shade] * len(me.polygons)); me.materials.append(mat); s.me = me
        s.ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(s.ob); objs.append(s)
    def set(s, co): s.me.vertices.foreach_set('co', co.ravel()); s.me.update()
    def pose(s, M):   # M: NB x 4 x 4
        h = np.c_[s.rest, np.ones(len(s.rest))]; p = np.einsum('bij,vj->vbi', M[:, :3, :], h, optimize=True); s.set(np.einsum('vb,vbi->vi', s.w, p, optimize=True))

class Rigid:  # collects cones and tubes glued to single bones
    def __init__(s): s.v, s.f, s.b, s.t = [], [], [], []; s.n = 0
    def add(s, vf, bone):
        v, f = vf; s.v.append(v); s.f += [[a + s.n for a in q] for q in f]; s.n += len(v); s.b += [idx[bone]] * len(v)
    def part(s, name, mat, attrs=None): w = np.zeros((s.n, NB)); w[np.arange(s.n), s.b] = 1; return Part(name, np.vstack(s.v), s.f, w, mat, attrs)

def mat(name, build):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; bs = nt.nodes['Principled BSDF']; build(nt, bs); return m
def node(nt, kind, **kw):
    n = nt.nodes.new(kind)
    for k, v in kw.items():
        if k in n.inputs: n.inputs[k].default_value = v
        else: setattr(n, k, v)
    return n
def attr(nt, name, out='Fac'): return node(nt, 'ShaderNodeAttribute', attribute_name=name).outputs[out]
def math_(nt, op, a, b=None):
    n = node(nt, 'ShaderNodeMath', operation=op)
    for i, x in enumerate((a, b)):
        if x is None: continue
        if isinstance(x, (int, float)): n.inputs[i].default_value = x
        else: nt.links.new(x, n.inputs[i])
    return n.outputs[0]
def ramp(nt, src, stops):
    n = node(nt, 'ShaderNodeValToRGB'); e = n.color_ramp.elements
    while len(e) < len(stops): e.new(.5)
    for x, (p, c) in zip(e, stops): x.position = p; x.color = tuple(c) + (1,) if len(c) == 3 else c
    nt.links.new(src, n.inputs[0]); return n.outputs[0]
def mix(nt, f, a, b):
    n = node(nt, 'ShaderNodeMixRGB')
    for i, x in enumerate((f, a, b)):
        if isinstance(x, (int, float)): n.inputs[i].default_value = x
        elif isinstance(x, tuple): n.inputs[i].default_value = x + (1,)
        else: nt.links.new(x, n.inputs[i])
    return n.outputs[0]

def skin_nodes(scale, body_attrs):
    def f(nt, bs, scale=scale):
        L = nt.links; rest = attr(nt, 'rest', 'Vector')
        scale = scale * K['scale']; vo = node(nt, 'ShaderNodeTexVoronoi', feature='DISTANCE_TO_EDGE', Scale=scale); L.new(rest, vo.inputs['Vector'])
        vc = node(nt, 'ShaderNodeTexVoronoi', Scale=scale); L.new(rest, vc.inputs['Vector'])
        no = node(nt, 'ShaderNodeTexNoise', Scale=4.0, Detail=6.0); L.new(rest, no.inputs['Vector'])
        fine = node(nt, 'ShaderNodeTexNoise', Scale=scale * 5, Detail=3.0); L.new(rest, fine.inputs['Vector'])
        plate = ramp(nt, vo.outputs['Distance'], [(0, (0, 0, 0)), (.16, (.8, .8, .8)), (.5, (1, 1, 1))])
        sep = node(nt, 'ShaderNodeSeparateColor'); L.new(vc.outputs['Color'], sep.inputs[0])
        col = mix(nt, sep.outputs[0], K['skin'][0], K['skin'][1])
        col = mix(nt, ramp(nt, no.outputs['Fac'], [(.45, (0, 0, 0)), (.75, (.6, .6, .6))]), col, K['skin'][2])
        col = mix(nt, plate, K['skin'][3], col); h = plate
        if body_attrs:
            band = math_(nt, 'FRACT', math_(nt, 'MULTIPLY', attr(nt, 'along'), 14.0)); bh = ramp(nt, band, [(0, (0, 0, 0)), (.14, (1, 1, 1)), (1, (.45, .45, .45))]); be = attr(nt, 'belly')
            col = mix(nt, be, col, mix(nt, bh, K['belly'][0], K['belly'][1])); h = mix(nt, be, h, bh)
        sc = attr(nt, 'scar'); col = mix(nt, sc, col, (.15, .11, .105)); h = mix(nt, sc, h, (.25, .25, .25))
        h = mix(nt, .16, h, fine.outputs['Fac'])
        bu = node(nt, 'ShaderNodeBump', Strength=.6, Distance=.012); L.new(h, bu.inputs['Height']); L.new(bu.outputs[0], bs.inputs['Normal'])
        L.new(col, bs.inputs['Base Color']); L.new(ramp(nt, no.outputs['Fac'], [(.3, (K['rough'][0],) * 3), (.7, (K['rough'][1],) * 3)]), bs.inputs['Roughness'])
        bs.inputs['Specular IOR Level'].default_value = K['spec']
    return f
M_BODY = mat('skin', skin_nodes(34, True)); M_HEAD = mat('headskin', skin_nodes(56, False)); M_ARM = mat('armskin', skin_nodes(34, False))
def horn_nodes(nt, bs):
    L = nt.links; rest = attr(nt, 'rest', 'Vector'); n = node(nt, 'ShaderNodeTexNoise', Scale=22.0, Detail=5.0); L.new(rest, n.inputs['Vector'])
    L.new(ramp(nt, n.outputs['Fac'], [(.3, K['horn'][0]), (.7, K['horn'][1])]), bs.inputs['Base Color']); bs.inputs['Roughness'].default_value = .5
    w = node(nt, 'ShaderNodeTexWave', Scale=18.0, Distortion=2.0); L.new(rest, w.inputs['Vector']); b = node(nt, 'ShaderNodeBump', Strength=.14, Distance=.005); L.new(w.outputs['Fac'], b.inputs['Height']); L.new(b.outputs[0], bs.inputs['Normal'])
M_HORN = mat('horn', horn_nodes)
def plain(c, rough, **kw):
    def f(nt, bs):
        bs.inputs['Base Color'].default_value = c + (1,); bs.inputs['Roughness'].default_value = rough
        for k, v in kw.items(): bs.inputs[k.replace('_', ' ')].default_value = v
    return f
M_TOOTH = mat('tooth', plain((.62, .56, .44), .3)); M_MOUTH = mat('mouth', plain((.10, .012, .016), .35)); M_BLACK = mat('black', plain((.001, .001, .001), .5))
def eye_nodes(nt, bs):   # golden iris with a slit; 'ex' forward and 'ez' up on the eyeball, -1..1
    L = nt.links; ex, ez = attr(nt, 'ex'), attr(nt, 'ez')
    slit = math_(nt, 'ADD', math_(nt, 'ABSOLUTE', ex), math_(nt, 'MULTIPLY', math_(nt, 'MULTIPLY', ez, ez), .22)); rad = math_(nt, 'SQRT', math_(nt, 'ADD', math_(nt, 'MULTIPLY', ex, ex), math_(nt, 'MULTIPLY', ez, ez)))
    iris = ramp(nt, rad, [(0, (1, .62, .06)), (.45, (1, .36, .01)), (.85, (.35, .07, .0)), (.97, (.01, .004, .0))])
    c = mix(nt, ramp(nt, slit, [(K['slit'], (0, 0, 0)), (K['slit'] + .06, (1, 1, 1))]), (.0, .0, .0), iris)
    L.new(c, bs.inputs['Base Color']); L.new(c, bs.inputs['Emission Color']); bs.inputs['Emission Strength'].default_value = 1.7; bs.inputs['Roughness'].default_value = .06
M_EYE = mat('eye', eye_nodes)
def wing_nodes(nt, bs):
    L = nt.links; uv = node(nt, 'ShaderNodeCombineXYZ'); L.new(attr(nt, 'ws'), uv.inputs[0]); L.new(attr(nt, 'wt'), uv.inputs[1])
    n = node(nt, 'ShaderNodeTexNoise', Scale=5.0, Detail=8.0, Roughness=.65); L.new(uv.outputs[0], n.inputs['Vector'])
    ve = node(nt, 'ShaderNodeTexVoronoi', feature='DISTANCE_TO_EDGE', Scale=5.0); L.new(uv.outputs[0], ve.inputs['Vector']); vein = ramp(nt, ve.outputs['Distance'], [(0, (0, 0, 0)), (.07, (1, 1, 1))])
    c = mix(nt, n.outputs['Fac'], K['web'][0], K['web'][1]); L.new(mix(nt, vein, K['web'][2], c), bs.inputs['Base Color'])
    bs.inputs['Roughness'].default_value = .72; bs.inputs['Specular IOR Level'].default_value = .18; b = node(nt, 'ShaderNodeBump', Strength=.5, Distance=.02); L.new(mix(nt, .5, vein, n.outputs['Fac']), b.inputs['Height']); L.new(b.outputs[0], bs.inputs['Normal'])
    tr_ = node(nt, 'ShaderNodeBsdfTranslucent'); tr_.inputs[0].default_value = K['glow'] + (1,); mx = node(nt, 'ShaderNodeMixShader'); mx.inputs[0].default_value = K['glowk']
    ho = node(nt, 'ShaderNodeBsdfTransparent'); tear = node(nt, 'ShaderNodeMixShader')
    edge = math_(nt, 'GREATER_THAN', math_(nt, 'ADD', math_(nt, 'MULTIPLY', n.outputs['Fac'], 1.0), math_(nt, 'MULTIPLY', attr(nt, 'ws'), .62)), K['tear'])   # ragged where the edge is thin
    L.new(bs.outputs[0], mx.inputs[1]); L.new(tr_.outputs[0], mx.inputs[2]); L.new(edge, tear.inputs[0]); L.new(mx.outputs[0], tear.inputs[1]); L.new(ho.outputs[0], tear.inputs[2])
    L.new(tear.outputs[0], nt.nodes['Material Output'].inputs['Surface'])
M_WING = mat('membrane', wing_nodes)

def scars(co, segs, r):
    m = np.zeros(len(co))
    for a, b in segs:
        a, b = np.asarray(a, float), np.asarray(b, float); t = np.clip(((co - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1); d = np.linalg.norm(co - a - t[:, None] * (b - a), axis=1); w = r * (.35 + .65 * np.sin(np.pi * np.clip(t, .05, .95)))
        m = np.maximum(m, 1 - smooth(w * .5, w, d))
    return m

co, f, w = body.mesh(.0135, 7)
line = np.vstack([spline(TL[::-1], 90)[:-1], spline(SP, 100)]); ds = np.r_[0, np.cumsum(np.linalg.norm(np.diff(line, axis=0), axis=1))]
near = np.empty(len(co), int)
for a in range(0, len(co), 8000): near[a:a + 8000] = np.argmin(np.linalg.norm(co[a:a + 8000, None] - line, axis=2), axis=1)
tan = np.gradient(line, axis=0); tan /= np.linalg.norm(tan, axis=1)[:, None]; up = np.cross(tan, V(0, 1, 0)); up *= np.sign(up @ V(-.35, 0, 1))[:, None]
off = co - line[near]; off /= np.linalg.norm(off, axis=1)[:, None] + 1e-9
legw = sum(w[:, idx[k + s + str(j)]] for k in 'fh' for s in 'lr' for j in range(3))
belly = smooth(.68, .86, -(off * up[near]).sum(1)) * (1 - smooth(.05, .25, legw))
sg = [((.33, -.30, .74), (.14, -.32, .60)), ((.36, -.29, .68), (.2, -.33, .55)), ((.50, -.14, 1.02), (.62, -.15, .93)), ((-.05, -.22, .78), (-.2, -.24, .62)), ((-.3, -.30, .66), (-.42, -.31, .52))]
sg += [(np.multiply(a, (1, -1, 1)), np.multiply(b, (1, -1, 1))) for a, b in sg]
Part('body', co, f, w, M_BODY, {'belly': belly, 'along': ds[near], 'scar': scars(co, sg, .017) * smooth(.0, .02, np.abs(co[:, 1])) * K['scars']})
co, f, w = head.mesh(.0062, 5)
Part('head', co, f, w, M_HEAD, {'scar': scars(co, [(H((.33, .16, .17), s), H((.42, .13, -.04), s)) for s in (1, -1)] + [(H((.39, .13, .15), s), H((.47, .12, -.01), s)) for s in (1, -1)], .011) * K['scars']})
co, f, w = jaw.mesh(.0062, 5); Part('jaw', co, f, w, M_HEAD, {'scar': np.zeros(len(co))})

horn, tooth, mouth, black = Rigid(), Rigid(), Rigid(), Rigid()
for s in (1, -1):
    CROWN = [([(-.04, .095, .15), (-.24, .15, .27), (-.52, .19, .35), (-.86, .17, .47)], .072),      # great horns
             ([(-.12, .125, .1), (-.3, .2, .17), (-.5, .235, .21), (-.66, .24, .28)], .047), ([(-.14, .15, .02), (-.3, .225, .05), (-.52, .27, .08)], .038),
             ([(-.14, .155, -.06), (-.28, .22, -.06), (-.46, .265, -.05)], .034), ([(-.13, .15, -.13), (-.25, .2, -.16), (-.38, .235, -.19)], .028),      # frill down to the jaw
             ([(-.06, .05, .19), (-.17, .065, .275), (-.31, .07, .33)], .034), ([(.04, .13, .195), (-.05, .16, .265), (-.16, .175, .31)], .03),
             ([(.14, .145, .19), (.07, .165, .245), (-.02, .175, .28)], .023), ([(.23, .14, .165), (.18, .155, .205), (.11, .165, .235)], .017)]           # brow
    for pts, r in CROWN: pts = [np.array(pts[0]) + (np.array(q) - pts[0]) * K['crown'] for q in pts]; r *= K['crownr']; p = spline([H(q, s) for q in pts], 14); t = np.linspace(0, 1, 14); horn.add(tube(p, HS * (r * (1 - t ** 1.5) + .0015), 12), 'head')
    for x, l, r in ((x, l * K['teeth'], r * K['teeth'] ** .5) for x, l, r in ((.2, .035, .011), (.265, .05, .013), (.33, .045, .012), (.395, .062, .014), (.46, .05, .012), (.52, .07, .015), (.58, .06, .013), (.64, .105, .02), (.695, .06, .013), (.74, .085, .016))):
        y, z = np.interp(x, LIPX, LIPY) + .006, np.interp(x, LIPX, LIPZ); tooth.add(cone(H((x, y, z - .008), s), H((x - .02, y * .98 + .004, z - .022 - l), s), r * HS, V(.006, 0, 0), sides=8), 'head')
    for x, l, r in ((x, l * K['teeth'], r * K['teeth'] ** .5) for x, l, r in ((.235, .035, .011), (.3, .042, .012), (.365, .045, .012), (.43, .05, .012), (.49, .05, .012), (.55, .06, .013), (.612, .06, .013), (.668, .085, .017), (.715, .05, .012))):
        y = JY(x) + .012; tooth.add(cone(H((x, y, -.135), s), H((x - .008, y + .004, -.122 + l), s), r * HS, sides=8), 'jaw')
    for x, y, l in ((-.02, .13, .12), (.1, .118, .1), (.22, .104, .085), (.34, .09, .07), (.46, .075, .055)): l *= K['crown'] ** 1.3; horn.add(cone(H((x, y, -.185), s), H((x - l * .95, y * 1.2, -.19 - l * .62), s), .024 * HS * K['crownr']), 'jaw')
    horn.add(cone(H((.62, .022, -.245), s), H((.62 - .07 * K['crown'], .034, -.245 - .085 * K['crown'] ** 2), s), .022 * HS * K['crownr']), 'jaw')
    for x, l in ((.36, .04), (.45, .035), (.54, .03)): horn.add(cone(H((x, .045, .125), s), H((x - l * 1.3, .055, .13 + l * K['crown']), s), .015 * HS * K['crownr']), 'head')      # small spikes on the nose
    v, fa = ico(); black.add((v * HS * V(.022, .01, .013) + H((.738, .083, .052), s), fa), 'head')
mouth.add(tube([H((x, 0, -.145 + .02 * math.sin(x * 5))) for x in np.linspace(.0, .62, 10)], HS * np.linspace(.035, .012, 10), 10, HS * np.linspace(.07, .035, 10)), 'jaw'); mouth.add(tube([H((x, 0, -.066)) for x in np.linspace(-.02, .64, 8)], [.014] * 8, 10, HS * np.linspace(.088, .05, 8)), 'head')
# back plates: spikes down the spine
sl = spline(SP, 100); st = np.gradient(sl, axis=0); st /= np.linalg.norm(st, axis=1)[:, None]; rz = spline([(r[2], 0, 0) for r in br], 100)[:, 0]
def nb(i, ws): u = i / 99 * (len(ws) - 1); j = int(round(u)); return max(ws[j], key=ws[j].get)
i = 4.
while i < 95:
    k = int(i); n = V(-st[k][2], 0, st[k][0]); h = (.11 + .07 * smooth(40, 70, k)) * K['spikes']; b = sl[k] + n * rz[k] * .86
    horn.add(cone(b + st[k] * .015, b + n * h - st[k] * h * .75, .036 * K['spiker'], n * .012, 8, .45), nb(k, bw)); i += 5.2
tl = spline(TL, 100); tt = np.gradient(tl, axis=0); tt /= np.linalg.norm(tt, axis=1)[:, None]
for k in range(5, 90, 6):
    n = V(tt[k][2], 0, -tt[k][0]); r = np.interp(k / 99 * 8, range(9), tr); h = (.11 - .06 * k / 99) * K['spikes']; b = tl[k] + n * r * .85; horn.add(cone(b, b + n * h + tt[k] * h * .8, (.03 - .012 * k / 99) * K['spiker'], n * .01, 8, .45), 'tail%d' % min(7, int(k / 99 * 8)))
# what the tail ends in
M_TIP = mat('tip', plain(K['tip'], .3 if K['metal'] else .55, Metallic=K['metal']))
if K['end'] == 'star':      # morningstar
    bc = V(-2.5, 0, .49); v, fa = ico(); star = Rigid(); star.add((v * .115 + bc, fa), 'tail7')
    for i in range(30):
        z = 1 - 2 * (i + .5) / 30; a = i * 2.39996; d = V(math.sqrt(1 - z * z) * math.cos(a), math.sqrt(1 - z * z) * math.sin(a), z); horn.add(cone(bc + d * .09, bc + d * (.235 if i % 3 else .27), .03), 'tail7')
    star.part('star', M_HEAD, {'scar': np.zeros(star.n)})
elif K['end'] == 'dagger':  # one long blade with two barbs
    blade = Rigid(); p = spline([(-2.34, 0, .45), (-2.46, 0, .49), (-2.62, 0, .55), (-2.83, 0, .65)], 16); u = np.linspace(0, 1, 16)
    blade.add(tube(p, np.interp(u, [0, .16, .34, .7, 1], [.035, .085, .1, .055, .001]), 12, np.interp(u, [0, .3, 1], [.034, .024, .001])), 'tail7')
    for z in (1, -1): blade.add(cone((-2.46, 0, .485 + z * .05), (-2.36, 0, .47 + z * .2), .03, (-.03, 0, 0), 8, .5), 'tail7')
    blade.part('blade', M_TIP)
else:                       # a fan of feathers, and smaller ones along the end of the tail
    fe = Rigid(); fr = np.random.RandomState(3)
    def feather(b, ang, lean, L, bone):
        d = V(-math.cos(ang) * math.cos(lean), math.sin(lean), math.sin(ang)); u = np.linspace(0, 1, 12); p = b + np.outer(u * L, d) + np.outer(u ** 2 * L * .22, V(-.4, 0, 1))
        fe.add(tube(p, L * np.interp(u, [0, .12, .45, .8, 1], [.03, .07, .15, .1, .004]), 8, L * np.interp(u, [0, .2, 1], [.03, .022, .004])), bone)
    for lean, n, L in ((0, 9, .37), (.42, 7, .32), (-.42, 7, .32)):
        for a in np.linspace(-50, 62, n): feather(V(-2.38, 0, .455), math.radians(a), lean, L * (1 - .0022 * abs(a - 6)) * fr.uniform(.9, 1.06), 'tail7')
    for k in range(60, 98, 4):
        for sd in (1, -1): feather(tl[k], math.radians(sd * 38 + 8), sd * .15, .13 + .16 * (k - 58) / 40, 'tail%d' % min(7, int(k / 99 * 8)))
    fe.part('feathers', M_TIP)
for s, sg_ in (('l', 1), ('r', -1)):
    for foot, b in ((LEG['f'][3], 'f%s2' % s), (LEG['h'][3], 'h%s2' % s)):
        for a in (-34, -8, 20):
            d = V(math.cos(math.radians(a)), math.sin(math.radians(a)), 0); q = lambda p: p * V(1, sg_, 1); horn.add(cone(q(foot + d * .165 + V(0, 0, -.01)), q(foot + d * .275 + V(0, 0, -.05)), .024, V(0, 0, .016)), b)
        horn.add(cone(foot * V(1, sg_, 1) + V(-.03, 0, .01), foot * V(1, sg_, 1) + V(-.12, 0, -.04), .018), b)
horn.part('horns', M_HORN); tooth.part('teeth', M_TOOTH); mouth.part('mouth', M_MOUTH); black.part('nostril', M_BLACK)
ev, ef = [], []; ex, ez = [], []; EYES = []
for s in (1, -1):
    import bmesh
    b = bmesh.new(); bmesh.ops.create_uvsphere(b, u_segments=40, v_segments=24, radius=1); v = np.array([q.co[:] for q in b.verts]); fa = [[q.index for q in p.verts] for p in b.faces]; b.free()
    ef += [[a + len(np.vstack(ev)) if ev else a for a in q] for q in fa]; c = H((.225, K['eyey'], K['eyez']), s); ev.append(v * K['eye'] * HS + c); d = app(HTILT[:, :] @ np.eye(4), v)[:, :]; ex += list((v[:, 0] - .22) * 1.35); ez += list(v[:, 2] * 1.35); EYES.append((c, s))
w = np.zeros((len(ex), NB)); w[:, idx['head']] = 1; Part('eyes', np.vstack(ev), ef, w, M_EYE, {'ex': ex, 'ez': ez})
# eyelids: half domes that roll down over the eye
class Lids(Part): pass
lv, lf = [], []
for c, s in EYES:
    b = bmesh.new(); bmesh.ops.create_uvsphere(b, u_segments=32, v_segments=20, radius=1); v = np.array([q.co[:] for q in b.verts]); keep = [[q.index for q in p.verts] for p in b.faces if p.calc_center_median().z > 0]; b.free()
    n0 = sum(len(x) for x in lv); lf += [[a + n0 for a in q] for q in keep]; lv.append(v * (K['eye'] * 1.07 + .001) * HS + c)
w = np.zeros((sum(len(x) for x in lv), NB)); w[:, idx['head']] = 1; LID = Part('lids', np.vstack(lv), lf, w, M_HEAD, {'scar': np.zeros(len(w))}); LID0 = LID.rest.copy()

# ---------- wings: rebuilt from joint positions every frame ----------
RIB = 9; ACROSS = 9
def wing_joints(spread, flap, side):
    S = V(.16, .15, .86)
    fold = dict(E=V(-.2, .33, 1.0), W=V(.2, .40, 1.14), f=[V(-1.22, .28, .92), V(-1.15, .36, .72), V(-.95, .41, .52), V(-.64, .42, .4)], A=V(-.5, .16, .72))
    a1, a2, a3 = math.radians(flap), math.radians(flap * .82 - 6), math.radians(flap * .55 - 12)
    out = lambda o, du, v, a: V(S[0] - v, o[1] + du * math.cos(a), o[2] + du * math.sin(a))
    E = out(S, .5, .2, a1); W = out(E, .5, -.16, a2)
    op = dict(E=E, W=W, f=[out(W, 1.28, .5, a3), out(W, 1.05, 1.02, a3), out(W, .62, 1.25, a3), out(W, .12, 1.22, a3 * .8)], A=V(-.55, .13, .72))
    k = smooth(0, 1, spread); m = V(1, side, 1); lerp = lambda a, b: (a * (1 - k) + b * k) * m
    # arc a little outward half way so opening looks like unfolding, not shrinking
    push = V(0, .25, .25) * math.sin(math.pi * k) * m
    z = lambda p: S * m + (p - S * m) * K['wing']
    return S * m, z(lerp(fold['E'], op['E']) + push * .4), z(lerp(fold['W'], op['W']) + push), [z(lerp(a, b) + push * 1.6) for a, b in zip(fold['f'], op['f'])], lerp(fold['A'], op['A']), k

def wing_geo(spread, flap, side):
    S, E, W, F, A, k = wing_joints(spread, flap, side); s = np.linspace(0, 1, RIB); nrm = np.cross(F[0] - W, F[3] - W); nrm /= np.linalg.norm(nrm) + 1e-9
    if nrm[2] < 0: nrm = -nrm
    if k < .3: nrm = nrm * k / .3 + V(0, side, .3) * (1 - k / .3)
    fing = []
    for i, tip in enumerate(F):
        mid = (W + tip) / 2 + nrm * (.10 * k + .05) + (F[max(0, i - 1)] - tip) * .12; fing.append(np.array([(1 - t) ** 2 * W + 2 * t * (1 - t) * mid + t * t * tip for t in s]))
    ribs = fing + [E + np.outer(s, A - E) + np.outer(np.sin(s * math.pi), nrm) * .05, S + np.outer(s, A - S) - np.outer(np.sin(s * math.pi), V(0, side, 0)) * .02]
    co, ws, wt = [], [], []; t = np.linspace(0, 1, ACROSS)
    for i in range(len(ribs) - 1):
        a, b = ribs[i], ribs[i + 1]; dep = (.24, .22, .2, .16, 0)[i]
        for j, tj in enumerate(t):
            cut = 1 - dep * math.sin(math.pi * tj) ** .8; sj = s * cut; pa = np.array([np.interp(sj, s, a[:, q]) for q in range(3)]).T; pb = np.array([np.interp(sj, s, b[:, q]) for q in range(3)]).T
            sag = -math.sin(math.pi * tj) * (.09 * k + .035 * (1 - k)) * np.sin(s * math.pi * .75); co.append(pa * (1 - tj) + pb * tj + np.outer(sag, nrm)); ws += list(s if i < 4 else s * .3); wt += [i + tj] * RIB
    tri = np.array([S * (1 - p) + (E * (1 - q) + W * q) * p for p in np.linspace(0, 1, RIB) for q in np.linspace(0, 1, ACROSS)])   # skin in front of the elbow
    co = np.vstack(co + [tri]); ws += [.1] * len(tri); wt += [7 + p for p in np.linspace(0, 1, RIB) for q in range(ACROSS)]
    arm = [tube(spline([S, (S + E) / 2 + nrm * .02, E], 8), np.interp(np.linspace(0, 1, 8), [0, .4, 1], [.085, .07, .05]), 10), tube(spline([E, (E + W) / 2 + nrm * .02, W], 8), np.interp(np.linspace(0, 1, 8), [0, .35, 1], [.052, .056, .038]), 10)]
    for i, fg in enumerate(fing): arm.append(tube(fg + nrm * .006, np.linspace(.03, .007, RIB), 8))
    d = (W - E); d /= np.linalg.norm(d); arm.append(cone(W, W + d * .1 + nrm * .12, .028)); arm.append(cone(W + d * .02, W + d * .16 + nrm * .03, .022))
    return co, ws, wt, arm

class WingObj:
    def __init__(s, side):
        s.side = side; co, ws, wt, arm = wing_geo(1, 10, side); faces = []
        for i in range(5):
            for j in range(ACROSS - 1):
                for r in range(RIB - 1): q = (i * ACROSS + j) * RIB + r; faces.append([q, q + 1, q + RIB + 1, q + RIB])
        o = 5 * ACROSS * RIB
        for p in range(RIB - 1):
            for q in range(ACROSS - 1): x = o + p * ACROSS + q; faces.append([x, x + 1, x + ACROSS + 1, x + ACROSS])
        s.skin = Part('membrane', co, faces, None, M_WING, {'ws': ws, 'wt': wt}); m = s.skin.ob.modifiers.new('s', 'SUBSURF'); m.levels = m.render_levels = 2
        av, af, n = [], [], 0
        for v, f in arm: av.append(v); af += [[a + n for a in q] for q in f]; n += len(v)
        s.arm = Part('arm', np.vstack(av), af, None, M_ARM, {'scar': np.zeros(n)}); m = s.arm.ob.modifiers.new('s', 'SUBSURF'); m.levels = m.render_levels = 1
    def pose2(s, spread, flap, M): co, _, _, arm = wing_geo(spread, flap, s.side); s.skin.set(app(M, co)); s.arm.set(app(M, np.vstack([a[0] for a in arm])))
wings = [WingObj(1), WingObj(-1)]

# ---------- posing ----------
def ik(H0, Tg, a, b, bend):   # joint between hip and target, in the xz plane
    d = Tg - H0; L = min(math.hypot(d[0], d[2]), (a + b) * .995); L = max(L, abs(a - b) + .01); g = math.atan2(d[2], d[0]); c = math.acos(np.clip((a * a + L * L - b * b) / (2 * a * L), -1, 1)); g += bend * c
    return V(H0[0] + a * math.cos(g), H0[1] + (Tg[1] - H0[1]) * .5, H0[2] + a * math.sin(g))
def seg(p0, p1, q0, q1):      # rigid move taking the segment p0-p1 onto q0-q1
    ang = lambda a, b: math.degrees(math.atan2(b[2] - a[2], b[0] - a[0])); return T(q0) @ R('y', ang(p0, p1) - ang(q0, q1)) @ T(-p0)

def pose(yaw=-24, dz=0, dx=0, pitch=0, roll=0, neck=(0, 0, 0, 0), nyaw=(0, 0, 0, 0), head=0, hyaw=0, jaw=0, tail=None, tyaw=None, feet=None, spread=0, flap=10, lid=K['lid'], breath=0, turnbend=0):
    M = {}; rot = {}
    M['torso'] = T((dx, 0, dz)) @ about(bones['torso'][1], R('y', pitch) @ R('x', roll))
    rot['pelvis'] = R('z', -turnbend * .4); rot['chest'] = R('z', turnbend * .4) @ R('y', -breath)
    for i in range(4): rot['neck%d' % i] = R('z', nyaw[i] + turnbend * .5) @ R('y', neck[i])
    rot['head'] = R('z', hyaw) @ R('y', head); rot['jaw'] = R('y', jaw)
    for i in range(8): rot['tail%d' % i] = R('z', (tyaw[i] if tyaw is not None else 0) - turnbend * .5) @ R('y', tail[i] if tail is not None else 0)
    for n in names:
        p, piv = bones[n]
        if p in (None, 'ik'): continue
        M[n] = M[p] @ about(piv, rot[n])
    feet = feet or {}; lid = min(lid, K['lid'] + .06) if lid < .5 else lid
    for k in 'fh':
        for s, sg_ in (('l', 1), ('r', -1)):
            m = V(1, sg_, 1); P = [q * m for q in LEG[k]]; fx, fz, fp = feet.get(k + s, (0, 0, 0)); par = M['chest' if k == 'f' else 'pelvis']; H0 = app(par, P[0])[0]
            FM = T(P[3] + V(fx, 0, fz)) @ R('y', fp) @ T(-P[3]); tg = app(FM, P[2])[0]; a, b = [math.hypot(*(P[i + 1] - P[i])[[0, 2]]) for i in (0, 1)]
            J = ik(H0, tg, a, b, -1 if k == 'f' else 1); far = math.hypot(tg[0] - H0[0], tg[2] - H0[2])
            M[k + s + '0'] = seg(P[0], P[1], H0, J); M[k + s + '1'] = seg(P[1], P[2], J, tg); M[k + s + '2'] = FM
            M[k + s + '0'][1, 3] = M[k + s + '1'][1, 3] = 0
    Y = R('z', yaw); q = app(Y @ M['jaw'], H((.72, 0, -.13)))[0]; el_ = math.radians(9); pose.mouth = (round(q[0] * 92), round(-(q[2] * math.cos(el_) + q[1] * math.sin(el_)) * 92)); A = np.array([Y @ M[n] for n in names])
    # lids start above the eye and roll outward over it, front edge lower for a scowl
    r = np.split(LID0, 2)
    LID.rest = np.vstack([app(about(c, HTILT @ R('y', K['scowl'] * (1 - lid)) @ R('x', -sd * (-38 + 128 * lid))), q) for (c, sd), q in zip(EYES, r)])
    for o in objs:
        if o.w is not None: o.pose(A)
    for g in wings: g.pose2(spread, flap, A[idx['chest']])

STAND_T = [3, 2, 0, -3, -5, -6, -6, -6]; STAND_Y = [-3, -5, -7, -8, -8, -7, -6, -5]
def mixp(a, b, t):
    if a is None: return b
    return tuple(np.array(a, float) * (1 - t) + np.array(b, float) * t) if not np.isscalar(a) else a * (1 - t) + b * t
def blend(p, q, t):
    d = dict(neck=(0,) * 4, nyaw=(0,) * 4, tail=STAND_T, tyaw=STAND_Y, yaw=-24, dz=0, dx=0, pitch=0, roll=0, head=0, hyaw=0, jaw=0, spread=0, flap=10, lid=K['lid'], turnbend=0); o = {}
    for k in d: o[k] = mixp(p.get(k, d[k]), q.get(k, d[k]), t)
    o['feet'] = {k: mixp(p.get('feet', {}).get(k, (0, 0, 0)), q.get('feet', {}).get(k, (0, 0, 0)), t) for k in ('fl', 'fr', 'hl', 'hr')}; return o
STAND = dict(tail=STAND_T, tyaw=STAND_Y)
LOAF = dict(dz=-.40, feet={'fl': (.3, 0, 0), 'fr': (.22, 0, 0), 'hl': (.2, 0, 0), 'hr': (.2, 0, 0)}, neck=(-6, -4, 0, 4), head=8, tail=[-11, -4, 3, 6, 4, 1, 0, 0], tyaw=[-5, -8, -10, -12, -12, -10, -8, -6], lid=.36)
SLEEP = dict(LOAF, dz=-.42, neck=(47, 36, -4, -36), nyaw=(-8, -9, -9, -9), head=-51, hyaw=-6, lid=1.0)
def flying(ph, yaw=-24, **kw):
    a = ph * 2 * math.pi; fl = 18 + 50 * math.cos(a); d = dict(yaw=yaw, dz=.10 - .07 * math.cos(a + .5), pitch=-6, neck=(16, 10, 4, -4), head=-22 + 3 * math.sin(a), spread=1, flap=fl, tail=[2 + 3 * math.sin(a - i * .5) for i in range(8)], tyaw=[-2] * 8,
        feet={'fl': (-.14, .36, 50), 'fr': (-.2, .33, 55), 'hl': (-.34, .38, 65), 'hr': (-.4, .35, 70)}); d.update(kw); return d
def walking(ph):
    a = ph * 2 * math.pi; ft = {}
    for k, o in (('hl', 0), ('fl', .25), ('hr', .5), ('fr', .75)):
        q = (ph + o) % 1
        if q < .62: ft[k] = (.17 - .34 * q / .62, 0, 0)
        else: u = (q - .62) / .38; ft[k] = (-.17 + .34 * smooth(0, 1, u), .12 * math.sin(math.pi * u), 26 * math.sin(math.pi * u * 1.2))
    return dict(dz=-.035 + .012 * math.cos(2 * a), roll=1.6 * math.sin(a), pitch=.8 * math.sin(2 * a), neck=(8 + 1.6 * math.sin(2 * a), 5, 2, -4), head=-9 - 1.6 * math.sin(2 * a), feet=ft, tail=STAND_T, tyaw=[y + 4 * math.sin(a - i * .5) for i, y in enumerate(STAND_Y)], hyaw=-1.5 * math.sin(a))
LOOK = [22, 4, -14, -32, -50, -68, -86, -104, -120, -133, -145]
def clips():
    c = {}
    c['look'] = [dict(STAND, nyaw=(y * .2,) * 4, hyaw=y * .2, neck=(p * .3,) * 4, head=p * .9) for p in (-13, 0, 15) for y in LOOK]
    N = 9; c['turn'] = [dict(STAND, yaw=-24 - 66 * i / (N - 1), turnbend=-16 * math.sin(math.pi * (i + 1) / N) if i < N - 1 else -9, feet={('fl', 'hr', 'fr', 'hl')[i % 4]: (.03, .05, 10), ('fl', 'hr', 'fr', 'hl')[(i + 1) % 4]: (0, .02, 4)} if 0 < i else {}) for i in range(N)]
    c['walk'] = [walking(i / 16) for i in range(16)]
    c['fly'] = [flying(i / 14) for i in range(14)]
    c['flyturn'] = [flying(i / 14, -24 - 66 * i / 6, roll=14 * math.sin(math.pi * i / 6 * .9)) for i in range(7)]
    c['open'] = [blend(STAND, flying(0), smooth(0, 1, i / 6)) for i in range(7)]
    c['lie'] = [blend(STAND, LOAF, smooth(0, 1, i / 7)) for i in range(8)]
    c['sleep'] = [blend(LOAF, SLEEP, smooth(0, 1, i / 8)) for i in range(9)]
    rear = dict(STAND, neck=(-9, -9, -6, 0), head=2, jaw=4, spread=.25, flap=30); blow = dict(STAND, neck=(15, 10, 6, 0), head=-12, jaw=30, spread=.42, flap=34, pitch=2)
    c['fire'] = [blend(STAND, rear, smooth(0, 1, i / 4)) for i in range(5)] + [blend(rear, blow, smooth(0, 1, (i + 1) / 4)) for i in range(4)]
    c['eat'] = [dict(STAND, neck=(10, 8, 6, 2), head=2 - 5 * math.sin(i / 6 * 2 * math.pi), jaw=11 - 11 * math.cos(i / 6 * 2 * math.pi)) for i in range(6)]
    c['drag'] = [dict(yaw=-24, pitch=8 + 3 * math.sin(i / 8 * 2 * math.pi), neck=(-6, -6, 0, 6), nyaw=(-10,) * 4, hyaw=-10, head=6, jaw=13, spread=.7, flap=12 + 22 * math.cos(i / 8 * 2 * math.pi), lid=.0, tail=[-7 + 5 * math.sin(i / 8 * 2 * math.pi - j * .6) for j in range(8)],
        feet={k: (-.05 + .1 * math.sin(i / 8 * 2 * math.pi + o), .05 + .04 * math.cos(i / 8 * 2 * math.pi + o), 28) for k, o in (('fl', 0), ('fr', 2), ('hl', 3.4), ('hr', 5))}) for i in range(8)]
    pet = dict(STAND, neck=(12, 10, 8, 4), nyaw=(-10,) * 4, hyaw=-12, head=6, lid=.95); c['pet'] = [blend(STAND, pet, smooth(0, 1, i / 4)) for i in range(5)]
    c['head'] = [c['look'][12], c['fire'][8], c['turn'][8], c['look'][18]]
    c['test'] = [c['look'][12], c['turn'][8], c['fly'][1], c['sleep'][8], c['fire'][8], c['walk'][5], c['lie'][7], c['eat'][0]]
    return c

# ---------- light, camera, render ----------
sc = bpy.context.scene
for o in list(bpy.data.objects):
    if o.type in ('LIGHT', 'CAMERA') or o.name == 'Cube': bpy.data.objects.remove(o)
from mathutils import Vector
def area(loc, power, size, color):
    d = bpy.data.lights.new('a', 'AREA'); d.energy = power; d.size = size; d.color = color; o = bpy.data.objects.new('a', d); o.location = loc; o.rotation_euler = (Vector((0, 0, .8)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); bpy.context.collection.objects.link(o)
# left-right symmetric, because the pet mirrors these pictures when he faces left
area((0, -5, 5.5), 430, 3.0, (1, .95, .88))
for s in (1, -1): area((s * 5, 3.2, 3.6), 620, 1.6, (.72, .82, 1)); area((s * 5.5, -3, 1.6), 90, 2.5, (.85, .9, 1))
area((0, 4.5, 6), 430, 2.5, (.75, .84, 1))
sc.world = sc.world or bpy.data.worlds.new('w'); sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.5, .56, .7, 1); sc.world.node_tree.nodes['Background'].inputs[1].default_value = .35
W, Hh, FX, FY, U = 480, 400, 240, 330, 92.0      # pet pixels; must match Dragon.cs
cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); bpy.context.collection.objects.link(cam); sc.camera = cam
cd.type = 'ORTHO'; cd.ortho_scale = W / U; el = math.radians(9); cz = (FY - Hh / 2) / U
view = Vector((0, math.cos(el), -math.sin(el))); upv = Vector((0, math.sin(el), math.cos(el))); cam.location = upv * cz - view * 12 + Vector(((W / 2 - FX) / U, 0, 0)); cam.rotation_euler = view.to_track_quat('-Z', 'Y').to_euler()
CAM0 = cam.location.copy(); cd.ortho_scale = 1.75 if WHAT == 'head' else cd.ortho_scale
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 720, 600, PCT
sc.render.film_transparent = True; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'; sc.view_settings.view_transform = 'Filmic'; sc.view_settings.look = 'Medium High Contrast'; sc.view_settings.exposure = .05
sc.render.engine = 'CYCLES'; sc.cycles.samples = 40; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.render.use_persistent_data = True
pr = bpy.context.preferences.addons['cycles'].preferences
for kind in ('OPTIX', 'CUDA'):
    try:
        pr.compute_device_type = kind; pr.get_devices(); on = [d for d in pr.devices if d.type == kind]
        if on:
            for d in pr.devices: d.use = d.type == kind
            sc.cycles.device = 'GPU'; sc.cycles.denoiser = 'OPTIX' if kind == 'OPTIX' else 'OPENIMAGEDENOISE'; print('GPU', kind, on[0].name); break
    except Exception as e: print('no', kind, e)

os.makedirs(OUT, exist_ok=True); C = clips()
for n in (C.keys() - {'test', 'head'} if WHAT == 'all' else WHAT.split(',')):
    for i, p in enumerate(C[n]):
        pose(**p); print('mouth', n, i, pose.mouth)
        if n == 'head': cam.location = CAM0 + Vector(((pose.mouth[0] - 25 * (1 if pose.mouth[0] > 40 else 0)) / U, 0, 0)) + upv * ((-pose.mouth[1] + 25) / U - cz)
        sc.render.filepath = os.path.join(OUT, '%s_%02d.png' % (n, i)); bpy.ops.render.render(write_still=True)
print('DONE')
