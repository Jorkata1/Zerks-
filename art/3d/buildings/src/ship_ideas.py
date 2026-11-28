# Three ideas for the ship we build in the dock (Joro, 28.11.2026: "now it looks like a boat, I want it to look more
# like a shuttle, give me 2-3 options"). What the ship is (docs/levels.md, "The building and the ship"; docs/concept.md,
# "The battle ship"): it grows in the dock by the Ark, part by part: the frame (levels 12-19), the hull of steel plates
# (22-29), the reactor in the middle of the hull, lowered through a removable panel (32-39), then the engines (40), the
# bridge (50) and so on to the launch at 100. So every idea keeps the same logic: a body of steel plates (light steel)
# with a dark heat shield under it, a panel on the back over the middle where the reactor goes in, the orange stripe,
# the cradles of the dock, the gantry crane on the rails; and every idea is shown twice: at level 39 (hull and reactor
# whole, no engines yet: their sockets are empty) and finished (with the engines that come from level 40).
#   A  the classic shuttle: a round-topped body with a flat dark belly, a blunt nose with the cockpit windows, double
#      delta wings with dark leading edges, one tall fin, the bay doors on the back (the reactor goes in through them),
#      three main engines and two small pods by the fin. The wings need a wider dock and the fin a taller gantry.
#   B  the lifting body: no wings, the wide body itself carries the ship in the air; a rounded teardrop seen from above,
#      flat dark belly, a glass canopy on the nose, two fins canted out at the back, three engines in the stern.
#      It fits the dock as it is (only the gantry stands a little taller).
#   C  the spaceplane: a long slim body with a pointed nose, small canards, swept wings with a fin on each, and the two
#      engines as pods under the wings (at level 39 only their pylons are there). It needs a wider dock.
# Units as in build.py (the dock is 3 units long); bow at -y like the current hull. The windows of the cockpit are dark:
# the bridge comes at level 50.
#   python ship_ideas.py -- <out_dir> [ship-a,ship-a-39,...]
import sys, os, math
HERE = os.path.dirname(os.path.abspath(__file__))
ARGS = sys.argv[sys.argv.index('--') + 1:]
OUTDIR = ARGS[0]
ONLY_IDEAS = ARGS[1].split(',') if len(ARGS) > 1 else None
src = open(os.path.join(HERE, "build.py")).read()
src = src[:src.index("BUILD = {")]
sys.argv = [sys.argv[0], '--', OUTDIR]
exec(compile(src, "build.py", "exec"))
from mathutils import Vector

TAU = 2 * math.pi
def spow(v, e): return math.copysign(abs(v) ** (2.0 / e), v)

def mesh_from(verts, faces, mats, fmat, name, recalc=True):
    """one object from vertices and quads/tris; fmat[i] is the material index of face i"""
    bm = bmesh.new()
    vs = [bm.verts.new(v) for v in verts]
    fs = []
    for f, mi in zip(faces, fmat):
        try:
            ff = bm.faces.new([vs[i] for i in f]); ff.material_index = mi; fs.append(ff)
        except ValueError:
            pass
    if recalc: bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob)
    for m in mats: me.materials.append(m)
    for pl in me.polygons: pl.use_smooth = True
    return ob

def loft(rings, mats, matfn, tip0=None, tip1=None, cap0=None, cap1=None, name='loft'):
    """a smooth skin through closed rings of points (all the same length). tip0/tip1: a point the first/last ring closes
    to (a nose); cap0/cap1: a material index to close the ring flat with. matfn(i, j) gives the material of the quad
    between ring i and i+1, from point j to j+1."""
    n = len(rings[0]); verts = [v for r in rings for v in r]; faces = []; fm = []
    for i in range(len(rings) - 1):
        for j in range(n):
            faces.append((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j)); fm.append(matfn(i, j))
    for (end, tip, cap) in ((0, tip0, cap0), (len(rings) - 1, tip1, cap1)):
        if tip is None and cap is None: continue
        c = tip if tip is not None else tuple(sum(v[k] for v in rings[end]) / n for k in range(3))
        verts.append(c); ci = len(verts) - 1
        for j in range(n):
            faces.append((end * n + j, end * n + (j + 1) % n, ci))
            fm.append(cap if cap is not None else matfn(0 if end == 0 else len(rings) - 2, j))
    return mesh_from(verts, faces, mats, fm, name)

def on_surface(o, at, normal, spin=0.0):
    """turn an object built round the origin (its z up) so its z follows `normal`, and put it at `at`"""
    q = Vector(normal).normalized().to_track_quat('Z', 'Y')
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = q
    if spin:
        from mathutils import Quaternion
        o.rotation_quaternion = o.rotation_quaternion @ Quaternion((0, 0, 1), spin)
    o.location = at
    return o

def disc_on(p, at, normal, r, m, ring_m=None, ring_r=0.012, depth=0.012):
    o = cyl(r, depth, m, (0, 0, -depth / 2), bev=depth * 0.4, verts=28); on_surface(o, at, normal)
    if ring_m is not None:
        t = torus(r + ring_r * 0.3, ring_r, ring_m, (0, 0, 0)); on_surface(t, at, normal)

def bell(p, at, r_exit, length, back=True, rim=True):
    """a rocket nozzle on the ship's stern, its axis along +y: dark, an orange rim, a darker throat inside"""
    x, y, z = at
    cone(r_exit * 0.5, r_exit, length, p['char'], (x, y + length / 2, z), (-math.pi / 2, 0, 0), verts=32)
    hcyl(r_exit * 0.86, 0.012, mat('throat', '#141111', 0.8), (x, y + length - 0.004, z), 'y', bev=0.003)
    if rim: torus(r_exit, 0.011, p['orange'], (x, y + length, z), (math.pi / 2, 0, 0))
    if back: hcyl(r_exit * 0.62, 0.05, p['steel'], (x, y - 0.02, z), 'y', bev=0.01)

def socket(p, at, r):
    """where an engine will go (level 40): a dark ring with an orange edge and a cap on the stern"""
    x, y, z = at
    hcyl(r, 0.02, p['char'], (x, y + 0.008, z), 'y', bev=0.006)
    torus(r, 0.01, p['orange'], (x, y + 0.02, z), (math.pi / 2, 0, 0))
    hcyl(r * 0.45, 0.024, p['steel'], (x, y + 0.012, z), 'y', bev=0.006)

def cradle(p, y, zb, w=0.3, PZ=0.07):
    """a dark block with an orange saddle that the belly rests on"""
    rbox(w, 0.1, zb - PZ - 0.024, 0.02, p['char'], (0, y, PZ), seg=2)
    rbox(w - 0.06, 0.12, 0.024, 0.01, p['orange'], (0, y, zb - 0.024), seg=2)

def wing(st, mats, le_mat=None, top=0, bot=1, side=1, name='wing'):
    """a wing lofted along the span through stations (x, y_le, y_te, thickness, z): a rounded leading edge, a thin
    trailing edge; the underside takes material `bot`, the top `top`, the leading edge `le_mat` if given"""
    N = 28; rings = []
    for (x, yl, yt, th, z) in st:
        r = []
        for k in range(N):
            s = TAU * k / N; c = (1 - math.cos(s)) / 2
            r.append((side * x, yl + (yt - yl) * c, z + th / 2 * math.sin(s) * (1 - 0.55 * c)))
        rings.append(r)
    def mf(i, j):
        s = TAU * (j + 0.5) / N; c = (1 - math.cos(s)) / 2
        if le_mat is not None and c < 0.05: return le_mat
        return bot if math.sin(s) < 0 else top
    return loft(rings, mats, mf, cap0=top, cap1=top, name=name)

def fin(st, mats, tip_mat=None, name='fin'):
    """a fin lofted upward through stations (z, y_le, y_te, thickness, x); the top station takes `tip_mat`"""
    N = 24; rings = []
    for (z, yl, yt, th, x) in st:
        r = []
        for k in range(N):
            s = TAU * k / N; c = (1 - math.cos(s)) / 2
            r.append((x + th / 2 * math.sin(s) * (1 - 0.55 * c), yl + (yt - yl) * c, z))
        rings.append(r)
    nt = len(st)
    return loft(rings, mats, lambda i, j: (tip_mat if (tip_mat is not None and i >= nt - 3) else 0), cap0=0,
                cap1=(tip_mat if tip_mat is not None else 0), name=name)

def stripe(pts, p, r=0.012): tube(pts, r, p['orange'])

# ======================================================================================
# the dock, as in build.py (b_dock), with its width, the rails and the gantry's height as parameters. The gantry waits
# at the pad with an empty hook (level 39: the reactor is whole, the next part comes at level 40).
# ======================================================================================
PZ, PL, PDY = 0.07, 3.0, 1.38
def dock(p, PW=1.26, RX=0.5, GZ=0.98):
    rbox(PW + 0.04, PL + 0.04, 0.03, 0.12, p['char'], (0, 0, 0.0))
    rbox(PW, PL, 0.05, 0.12, p['cream2'], (0, 0, 0.02))
    rbox(PW + 0.012, PL + 0.012, 0.012, 0.12, p['orange'], (0, 0, 0.042))
    for sx in (-1, 1):
        for sy in (-1, 1): light(p, (sx * (PW / 2 - 0.05), sy * (PL / 2 - 0.05), PZ + 0.004), 0.018)
    for sx in (-1, 1): rbox(0.04, PL - 0.1, 0.022, 0.008, p['char'], (sx * RX, 0, PZ), seg=2)
    PDX = -RX + 0.26
    rbox(0.4, 0.3, 0.006, 0.02, p['orange'], (PDX, PDY, PZ), seg=2)
    rbox(0.34, 0.24, 0.009, 0.015, p['char'], (PDX, PDY, PZ), seg=2)
    light(p, (PDX + 0.23, PDY - 0.16, PZ + 0.004), 0.016)
    gy, tx = PDY, 0.0
    for sx in (-1, 1):
        rbox(0.08, 0.2, 0.05, 0.02, p['char'], (sx * RX, gy, PZ + 0.02), seg=2)
        for sy in (-1, 1): cyl(0.022, 0.012, p['char'], (sx * RX + sx * 0.045, gy + sy * 0.06, PZ + 0.02), (0, math.pi / 2, 0), bev=0.004)
        rbox(0.06, 0.1, GZ - PZ - 0.07, 0.025, p['cream'], (sx * RX, gy, PZ + 0.07), seg=3)
        light(p, (sx * (RX + 0.07), gy, GZ + 0.04), 0.016)
    rbox(2 * RX + 0.14, 0.1, 0.08, 0.03, p['orange'], (0, gy, GZ), seg=3)
    rbox(0.14, 0.14, 0.06, 0.02, p['char'], (tx, gy, GZ - 0.06), seg=2)
    ball(0.02, p['lampw'], (tx + 0.1, gy, GZ - 0.01), seg=10)
    hz = GZ - 0.14
    tube([(tx, gy, GZ - 0.06), (tx, gy, hz + 0.03)], 0.007, p['char'])
    torus(0.022, 0.007, p['char'], (tx, gy, hz), (math.pi / 2, 0, 0))
    for sx in (-1, 1):
        mx, my = sx * (PW / 2 - 0.05), -1.38
        cyl(0.035, 0.03, p['char'], (mx, my, PZ), bev=0.01)
        cyl(0.02, 0.82, p['cream'], (mx, my, PZ + 0.02), bev=0.008, verts=16)
        rbox(0.1, 0.07, 0.05, 0.02, p['char'], (mx - sx * 0.02, my + 0.02, PZ + 0.84), (D2R(-25), 0, D2R(sx * 30)), seg=2)
        ball(0.022, p['lampw'], (mx - sx * 0.035, my + 0.05, PZ + 0.855), seg=10)

def plates(): return mat('hullplate', '#c3ccd4', 0.4)
def shield(): return mat('heatshield', '#2e2a2a', 0.7)
def cockpit_glass(): return mat('cockpit', '#2a3550', 0.12)
def seam_m(): return mat('seam', '#8e99a3', 0.5)

def body_surface(sec, ys, NT=40):
    """rings of a body: sec(y) -> (a, zc, btop, bbot, etop, ebot), t = 0 on top, growing toward +x"""
    rings = []
    for y in ys:
        a, zc, bt, bb, et, eb = sec(y)
        r = []
        for k in range(NT):
            t = TAU * k / NT; s, c = math.sin(t), math.cos(t)
            r.append((a * spow(s, et if c >= 0 else eb), y, zc + (bt * spow(c, et) if c >= 0 else bb * spow(c, eb))))
        rings.append(r)
    return rings

def SP(sec, y, t, off=0.0):
    """a point on the body's surface (a little outside it by `off`) and its outward normal"""
    def pt(y_, t_):
        a, zc, bt, bb, et, eb = sec(y_)
        s, c = math.sin(t_), math.cos(t_)
        return Vector(((a + off) * spow(s, et if c >= 0 else eb), y_, zc + ((bt + off) * spow(c, et) if c >= 0 else (bb + off) * spow(c, eb))))
    p0 = pt(y, t); dy = pt(y + 0.004, t) - pt(y - 0.004, t); dt = pt(y, t + 0.004) - pt(y, t - 0.004)
    n = dt.cross(dy)
    if n.dot(p0 - Vector((0, y, sec(y)[1]))) < 0: n = -n
    return p0, n.normalized()

def ring_seam(sec, y, t0, t1, off=0.006, r=0.005):
    tube([tuple(SP(sec, y, t0 + (t1 - t0) * k / 16, off)[0]) for k in range(17)], r, seam_m())

def line_on(sec, ys, t, off=0.006, r=0.006, m=None):
    tube([tuple(SP(sec, y, t, off)[0]) for y in ys], r, m)

def body_mat_fn(NT, ys, belly=1.0, cap=None):
    """quads near the bottom (|t - pi| < belly) are the heat shield (1), the rest steel plates (0); in front of y = cap
    the nose is a dark cap all round"""
    def f(i, j):
        t = TAU * (j + 0.5) / NT; y = (ys[i] + ys[i + 1]) / 2
        if cap and y < cap: return 1
        return 1 if abs(t - math.pi) < belly else 0
    return f

def patch(sec, y0, y1, t0, t1, off, m, nu=5, nv=7, round_=0.0):
    """a piece of skin lying on the body over y0..y1 and t0..t1, `off` outside it, its corners rounded by `round_`
    (a share of the size): the panes of the windows, the hatches"""
    verts = []; faces = []
    for i in range(nu):
        for j in range(nv):
            u, v = i / (nu - 1), j / (nv - 1)
            if round_:                                   # pull the corners onto a rounded square (a superellipse)
                du, dv = (u - 0.5) * 2, (v - 0.5) * 2
                nn = 2 + 6 * (1 - round_)
                k = 1.0 / max(1.0, (abs(du) ** nn + abs(dv) ** nn) ** (1 / nn))
                u, v = 0.5 + du * k / 2, 0.5 + dv * k / 2
            verts.append(tuple(SP(sec, y0 + (y1 - y0) * u, t0 + (t1 - t0) * v, off)[0]))
    for i in range(nu - 1):
        for j in range(nv - 1):
            q = [i * nv + j, (i + 1) * nv + j, (i + 1) * nv + j + 1, i * nv + j + 1]
            a, b, c = Vector(verts[q[0]]), Vector(verts[q[1]]), Vector(verts[q[2]])
            n_out = SP(sec, y0 + (y1 - y0) * (i + 0.5) / (nu - 1), t0 + (t1 - t0) * (j + 0.5) / (nv - 1))[1]
            if (b - a).cross(c - a).dot(n_out) < 0: q.reverse()
            faces.append(q)
    return mesh_from(verts, faces, [m], [0] * len(faces), 'patch', recalc=False)

def windows(p, sec, rows, cols, gap_y=0.012, gap_t=0.05):
    """the cockpit's windows: dark glass panes on a charcoal frame, lying on the nose. rows: (y0, y1) pairs, cols:
    (t0, t1) pairs"""
    ya, yb = min(r[0] for r in rows), max(r[1] for r in rows); ta, tb = min(c[0] for c in cols), max(c[1] for c in cols)
    patch(sec, ya - gap_y, yb + gap_y, ta - gap_t * 0.6, tb + gap_t * 0.6, 0.004, p['char'], 6, 12, 0.5)
    for (y0, y1) in rows:
        for (t0, t1) in cols: patch(sec, y0, y1, t0, t1, 0.008, cockpit_glass(), 4, 5, 0.6)

def cols_between(t0, t1, n, gap=0.05):
    w = (t1 - t0 - gap * (n - 1)) / n
    return [(t0 + k * (w + gap), t0 + k * (w + gap) + w) for k in range(n)]

def crew_hatch(p, sec, y, t, dy=0.15, dt=0.3):
    """the round-cornered hatch in the side, its orange frame, the teal light by it"""
    patch(sec, y - dy / 2, y + dy / 2, t - dt / 2, t + dt / 2, 0.005, p['char'], 5, 6, 0.7)
    edge = [(y - dy / 2 - 0.012, t - dt / 2 - 0.03), (y + dy / 2 + 0.012, t - dt / 2 - 0.03), (y + dy / 2 + 0.012, t + dt / 2 + 0.03), (y - dy / 2 - 0.012, t + dt / 2 + 0.03)]
    pts = []
    for k in range(4):
        (ya_, ta_), (yb_, tb_) = edge[k], edge[(k + 1) % 4]
        pts += [tuple(SP(sec, ya_ + (yb_ - ya_) * q / 6, ta_ + (tb_ - ta_) * q / 6, 0.008)[0]) for q in range(6)]
    pts.append(pts[0])
    tube(pts, 0.008, p['orange'])
    at2, _ = SP(sec, y - dy / 2 - 0.05, t - dt / 2 + 0.04, 0.01); light(p, tuple(at2), 0.013)

def reactor_panel(p, sec, y0, y1, half):
    """the removable panel over the middle (levels 32-39): an orange outline on the back, and on it the dark plate with
    the teal light that shows the reactor is in and asleep (as hull/reactor-4 now)"""
    a, zc, bt, bb, et, eb = sec((y0 + y1) / 2)
    tt = math.asin(min(0.99, (half / a) ** (et / 2)))
    for y in (y0, y1): ring_seam(sec, y, -tt, tt, 0.007, 0.007);
    for t in (-tt, tt): tube([tuple(SP(sec, y0 + (y1 - y0) * k / 8, t, 0.007)[0]) for k in range(9)], 0.007, p['orange'])
    for y in (y0, y1):
        tube([tuple(SP(sec, y, -tt + 2 * tt * k / 12, 0.007)[0]) for k in range(13)], 0.007, p['orange'])
    at, n = SP(sec, (y0 + y1) / 2, 0.0, 0.004)
    o = rbox(0.1, 0.06, 0.012, 0.006, p['char'], (0, 0, -0.004), seg=1); on_surface(o, at + Vector((0.12, 0, 0)), n)
    light(p, tuple(at + Vector((0.12, 0, 0.018))), 0.016)

# ======================================================================================
# A: the classic shuttle
# ======================================================================================
def ship_a(p, engines):
    PW, RX, GZ = 1.84, 0.86, 1.42
    dock(p, PW, RX, GZ)
    ZB, ZT_, A0 = 0.27, 0.75, 0.28                    # belly, top, half-width of the body
    YN, YT = -1.24, 1.1
    def sec(y):
        a = A0 if y > -0.5 else A0 * math.sqrt(max(0.0, 1 - ((-0.5 - y) / (-0.5 - YN)) ** 2))
        if y > 0.9: a = A0 - 0.02 * (y - 0.9) / 0.2
        a = max(a, 0.004)
        zt = ZT_ + (0.025 * math.sin(math.pi * (y + 0.98) / 0.5) if -0.98 < y < -0.48 else 0.0)
        if y < -0.82: zt -= 0.32 * ((-0.82 - y) / (-0.82 - YN)) ** 1.6
        zb = ZB + (0.12 * ((-0.62 - y) / (-0.62 - YN)) ** 1.7 if y < -0.62 else 0.0)
        zc = (zt + zb) / 2; b = (zt - zb) / 2
        return (a, zc, b, b, 2.5, 5.0)
    ys = [YN + 0.0005] + [YN + (-0.5 - YN) * (1 - math.cos(math.pi / 2 * k / 14)) for k in range(1, 15)] + [-0.5 + (YT + 0.5) * k / 16 for k in range(1, 17)]
    NT = 40
    rings = body_surface(sec, ys, NT)
    loft(rings, [plates(), shield()], body_mat_fn(NT, ys, 0.95, cap=-1.13), tip0=(0, YN - 0.01, sec(YN)[1]), cap1=1, name='body')
    # the welds over the frame's ribs, on the upper half
    for y in (-0.62, -0.3, 0.02, 0.34, 0.66, 0.98): ring_seam(sec, y, -1.9, 1.9)
    # the orange stripe along both sides, under the bay doors
    for sg in (-1, 1): line_on(sec, [YN + 0.12 + k * (YT - YN - 0.16) / 30 for k in range(31)], sg * 1.62, 0.008, 0.012, p['orange'])
    # the bay doors on the back (the reactor goes in through them): the hinge lines, the seam in the middle
    for sg in (-1, 1): line_on(sec, [-0.42 + k * 1.14 / 12 for k in range(13)], sg * 0.78, 0.007, 0.007, seam_m())
    line_on(sec, [-0.42 + k * 1.14 / 12 for k in range(13)], 0.0, 0.007, 0.006, seam_m())
    reactor_panel(p, sec, -0.1, 0.33, 0.2)
    # the cockpit on the nose: six windows round the front and two on the roof
    windows(p, sec, [(-0.93, -0.86)], cols_between(-1.05, 1.05, 6, 0.06))
    windows(p, sec, [(-0.78, -0.71)], cols_between(-0.34, 0.34, 2, 0.06))
    crew_hatch(p, sec, -0.5, 1.28)
    # the wings: a strake, then the main delta; dark under and on the leading edge
    for sg in (-1, 1):
        st = [(0.22, -0.66, 0.98, 0.07, ZB + 0.04), (0.3, -0.4, 0.98, 0.066, ZB + 0.04), (0.4, -0.12, 0.98, 0.058, ZB + 0.045),
              (0.58, 0.28, 0.97, 0.042, ZB + 0.055), (0.74, 0.64, 0.95, 0.028, ZB + 0.065), (0.76, 0.72, 0.94, 0.014, ZB + 0.066)]
        wing(st, [plates(), shield()], le_mat=1, side=sg)
        # the elevon's line and an orange tip
        tube([(sg * 0.3, 0.88, ZB + 0.075), (sg * 0.72, 0.88, ZB + 0.088)], 0.005, seam_m())
        ball(0.016, p['orange'], (sg * 0.755, 0.86, ZB + 0.067), seg=10)
    # the fin, tall and swept, with an orange top and the rudder's line
    fin([(ZT_ - 0.06, 0.48, 1.1, 0.07, 0), (ZT_ + 0.1, 0.62, 1.12, 0.06, 0), (ZT_ + 0.3, 0.8, 1.15, 0.045, 0),
         (ZT_ + 0.46, 0.94, 1.18, 0.034, 0), (ZT_ + 0.5, 0.97, 1.185, 0.028, 0), (ZT_ + 0.52, 0.99, 1.18, 0.012, 0)],
        [plates(), p['orange']], tip_mat=1)
    tube([(0, 1.06, ZT_ + 0.02), (0, 1.12, ZT_ + 0.44)], 0.005, seam_m())
    # the two pods by the fin (for the small engines that turn the ship in orbit)
    for sg in (-1, 1):
        px, pz = sg * 0.2, ZT_ - 0.07
        prings = []
        for k in range(12):
            y = 0.5 + 0.6 * k / 11; r = 0.06 * math.sqrt(max(0.02, min(1.0, (y - 0.5) / 0.3)))
            prings.append([(px + r * math.sin(TAU * q / 20), y, pz + r * math.cos(TAU * q / 20)) for q in range(20)])
        loft(prings, [plates(), shield()], lambda i, j: 0, tip0=(px, 0.49, pz), cap1=1, name='pod')
        if engines: bell(p, (px, 1.1, pz), 0.036, 0.07)
        else: socket(p, (px, 1.1, pz), 0.03)
    # the stern: three main engines, the body flap under them
    zc = sec(YT)[1]
    for (x, z, r) in ((0.0, zc + 0.1, 0.085), (-0.13, zc - 0.07, 0.08), (0.13, zc - 0.07, 0.08)):
        if engines: bell(p, (x, YT, z), r, 0.17)
        else: socket(p, (x, YT, z), r * 0.8)
    rbox(0.42, 0.16, 0.03, 0.012, p['char'], (0, YT + 0.04, ZB - 0.005), seg=2)
    for y in (-0.6, -0.12, 0.36, 0.8): cradle(p, y, ZB, 0.3)
    light(p, (0, YN - 0.0, sec(YN)[1] + 0.06), 0.012)

# ======================================================================================
# B: the lifting body
# ======================================================================================
def ship_b(p, engines):
    PW, RX, GZ = 1.26, 0.5, 1.16
    dock(p, PW, RX, GZ)
    ZB, YN, YT, A0 = 0.25, -1.16, 1.02, 0.44
    def sec(y):
        u = (y - YN) / (YT - YN)
        f = math.sqrt(max(0.0, 1 - (1 - min(1.0, u / 0.16)) ** 2))           # a blunt, round nose over the first sixth
        a = A0 * (0.5 + 0.5 * math.sin(min(1.0, u / 0.75) * math.pi / 2)) * f
        zb = ZB + 0.07 * (1 - min(1.0, u / 0.35)) ** 2
        zt = ZB + 0.42 * (0.5 + 0.5 * math.sin(min(1.0, u / 0.62) * math.pi / 2)) - (0.07 * ((u - 0.62) / 0.38) ** 1.5 if u > 0.62 else 0)
        zc = (zt + zb) / 2; b = (zt - zb) / 2 * f
        return (max(a, 0.004), zc, b, b, 2.3, 6.0)
    ys = [YN + 0.0005] + [YN + (YT - YN) * 0.16 * (1 - math.cos(math.pi / 2 * k / 10)) for k in range(1, 11)] + [YN + (YT - YN) * (0.16 + 0.84 * k / 22) for k in range(1, 23)]
    NT = 44
    rings = body_surface(sec, ys, NT)
    loft(rings, [plates(), shield()], body_mat_fn(NT, ys, 1.05), tip0=(0, YN - 0.008, sec(YN)[1]), cap1=1, name='body')
    for y in (-0.55, -0.2, 0.15, 0.5, 0.85): ring_seam(sec, y, -1.85, 1.85)
    for sg in (-1, 1): line_on(sec, [YN + 0.1 + k * (YT - YN - 0.12) / 30 for k in range(31)], sg * 1.95, 0.008, 0.012, p['orange'])
    reactor_panel(p, sec, -0.1, 0.33, 0.21)
    # the cockpit's windows on the nose, a band of four
    windows(p, sec, [(-0.78, -0.68)], cols_between(-0.95, 0.95, 4, 0.07))
    crew_hatch(p, sec, -0.3, 1.55)
    # the two fins at the back, canted out
    for sg in (-1, 1):
        x0 = sg * 0.27; z0 = sec(0.75)[1] + sec(0.75)[2] * 0.62
        cant = math.tan(D2R(22))
        st = []
        for (dz, yl, yt, th) in ((-0.06, 0.38, 1.0, 0.09), (0.06, 0.5, 1.02, 0.078), (0.2, 0.66, 1.04, 0.06), (0.32, 0.8, 1.06, 0.042), (0.35, 0.84, 1.06, 0.03), (0.365, 0.87, 1.05, 0.012)):
            st.append((z0 + dz, yl, yt, th, x0 + sg * dz * cant))
        fin(st, [plates(), p['orange']], tip_mat=1)
    # the stern: three engines in a row and the flaps under them
    zc = sec(YT)[1]
    for (x, z, r) in ((0.0, zc + 0.06, 0.085), (-0.2, zc - 0.03, 0.075), (0.2, zc - 0.03, 0.075)):
        if engines: bell(p, (x, YT, z), r, 0.16)
        else: socket(p, (x, YT, z), r * 0.8)
    for sg in (-1, 1): rbox(0.26, 0.14, 0.03, 0.012, p['char'], (sg * 0.2, YT + 0.03, ZB - 0.005), seg=2)
    for y in (-0.55, -0.1, 0.35, 0.8): cradle(p, y, ZB, 0.36)

# ======================================================================================
# C: the spaceplane
# ======================================================================================
def ship_c(p, engines):
    PW, RX, GZ = 1.72, 0.8, 1.02
    dock(p, PW, RX, GZ)
    ZB, A0, YN, YT = 0.29, 0.27, -1.34, 1.12
    def sec(y):
        if y < -0.45: a = A0 * math.sqrt(max(0.0, 1 - ((-0.45 - y) / (-0.45 - YN)) ** 1.8))
        elif y > 0.75: a = A0 - 0.17 * ((y - 0.75) / (YT - 0.75)) ** 1.6
        else: a = A0
        a = max(a, 0.004)
        zt = 0.73
        if -0.95 < y < -0.45: zt += 0.0
        if y < -0.6: zt -= 0.25 * ((-0.6 - y) / (-0.6 - YN)) ** 1.5
        if y > 0.75: zt -= 0.15 * ((y - 0.75) / (YT - 0.75)) ** 1.6
        zb = ZB + (0.15 * ((-0.5 - y) / (-0.5 - YN)) ** 1.6 if y < -0.5 else 0.0) + (0.12 * ((y - 0.75) / (YT - 0.75)) ** 1.6 if y > 0.75 else 0.0)
        zc = (zt + zb) / 2; b = (zt - zb) / 2
        return (a, zc, b, b, 2.2, 3.2)
    ys = [YN + 0.0005] + [YN + (-0.45 - YN) * (1 - math.cos(math.pi / 2 * k / 16)) for k in range(1, 17)] + [-0.45 + (YT + 0.45) * k / 18 for k in range(1, 19)]
    NT = 40
    rings = body_surface(sec, ys, NT)
    loft(rings, [plates(), shield()], body_mat_fn(NT, ys, 0.85), tip0=(0, YN - 0.01, sec(YN)[1]), cap1=1, name='body')
    for y in (-0.7, -0.35, 0.0, 0.35, 0.7): ring_seam(sec, y, -1.9, 1.9)
    for sg in (-1, 1): line_on(sec, [YN + 0.14 + k * (YT - YN - 0.2) / 30 for k in range(31)], sg * 1.55, 0.008, 0.012, p['orange'])
    reactor_panel(p, sec, -0.1, 0.33, 0.19)
    # the canopy: four panes on the top of the nose, two by two
    windows(p, sec, [(-0.9, -0.8), (-0.78, -0.68)], cols_between(-0.62, 0.62, 2, 0.07))
    crew_hatch(p, sec, -0.4, 1.2)
    # the canards
    zc_c = sec(-0.86)[1] - 0.02
    for sg in (-1, 1):
        wing([(0.16, -1.02, -0.78, 0.03, zc_c), (0.3, -0.88, -0.76, 0.022, zc_c + 0.01), (0.37, -0.8, -0.75, 0.012, zc_c + 0.012)],
             [plates(), shield()], le_mat=None, side=sg)
    # the main wings, swept, a fin standing on each, the engine pylons under them
    WZ = ZB + 0.08
    for sg in (-1, 1):
        st = [(0.22, -0.02, 0.86, 0.066, WZ), (0.4, 0.2, 0.88, 0.054, WZ + 0.01), (0.55, 0.38, 0.9, 0.045, WZ + 0.02),
              (0.7, 0.58, 0.9, 0.03, WZ + 0.03), (0.72, 0.63, 0.89, 0.014, WZ + 0.031)]
        wing(st, [plates(), shield()], le_mat=1, side=sg)
        fx = sg * 0.55
        fin([(WZ + 0.0, 0.44, 0.9, 0.05, fx), (WZ + 0.12, 0.54, 0.92, 0.044, fx + sg * 0.01), (WZ + 0.26, 0.68, 0.95, 0.034, fx + sg * 0.025),
             (WZ + 0.34, 0.77, 0.96, 0.026, fx + sg * 0.035), (WZ + 0.36, 0.8, 0.955, 0.012, fx + sg * 0.037)],
            [plates(), p['orange']], tip_mat=1)
        tube([(sg * 0.26, 0.8, WZ + 0.033), (sg * 0.68, 0.84, WZ + 0.045)], 0.005, seam_m())
        # the pylon under the wing, and the pod with the engine (level 40)
        nx, nz, nr = sg * 0.47, WZ - 0.15, 0.085
        rbox(0.035, 0.36, 0.11, 0.014, p['char'], (nx, 0.42, nz + nr - 0.03), seg=2)
        if engines:
            prings = []
            for k in range(16):
                y = 0.02 + 0.92 * k / 15
                if y < 0.12: r = nr * (0.82 + 0.18 * (y - 0.02) / 0.1)
                elif y > 0.72: r = nr * (1 - 0.32 * ((y - 0.72) / 0.22) ** 1.3)
                else: r = nr
                prings.append([(nx + r * math.sin(TAU * q / 24), y, nz + r * math.cos(TAU * q / 24)) for q in range(24)])
            loft(prings, [plates(), p['char'], p['orange']], lambda i, j: (2 if i in (5, 6) else (1 if i == 0 else 0)), cap0=1, cap1=1, name='nacelle')
            torus(nr * 0.86, 0.016, p['char'], (nx, 0.02, nz), (math.pi / 2, 0, 0))
            bell(p, (nx, 0.92, nz), nr * 0.72, 0.13, back=False)
        else:
            rbox(0.09, 0.16, 0.012, 0.006, p['orange'], (nx, 0.42, nz + nr - 0.042), seg=1)
    # the tail: a small dark cap, the jets that steer it in space
    tz = sec(YT)[1]
    hcyl(0.05, 0.03, p['char'], (0, YT + 0.006, tz), 'y', bev=0.008)
    for y in (-0.7, -0.2, 0.3, 0.8): cradle(p, y, ZB if y > -0.5 else ZB + 0.15 * ((-0.5 - y) / (-0.5 - YN)) ** 1.6, 0.28)

IDEAS = [('ship-a', lambda p: ship_a(p, True)), ('ship-a-39', lambda p: ship_a(p, False)),
         ('ship-b', lambda p: ship_b(p, True)), ('ship-b-39', lambda p: ship_b(p, False)),
         ('ship-c', lambda p: ship_c(p, True)), ('ship-c-39', lambda p: ship_c(p, False))]
for name, fn in IDEAS:
    if ONLY_IDEAS and name not in ONLY_IDEAS: continue
    reset(); p = pal(); fn(p); join_all(); export_light(f'{OUTDIR}/{name}.glb'); print('built', name)
