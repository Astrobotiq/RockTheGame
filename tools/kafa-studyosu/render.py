# blender -b --factory-startup --python render.py -- ayar.json
# Kafa yağmurunu 3D çizer. Yassılma: her kafa, komşularıyla arasındaki düzlemlerde yumuşakça kesilir.
import bpy, json, math, sys, time
import numpy as np
from mathutils import Matrix, Vector

cfg = json.load(open(sys.argv[sys.argv.index('--') + 1], encoding='utf-8'))
sim = json.load(open(cfg['sim'], encoding='utf-8'))
W, H, FPS, U = sim['W'], sim['H'], sim['fps'], 0.01
SOFT = cfg.get('soft', 1.0)
BG = {'kobalt': '#2343c8', 'krem': '#fff8e6', 'sari': '#ffd23a'}[cfg.get('bg', 'kobalt')]

def col(h, a=1.0):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple(v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in c) + (a,)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
root = sc.collection

# ---------- malzemeler ----------
def mat(name, color, **kw):
    m = bpy.data.materials.new(name); m.use_nodes = True
    p = m.node_tree.nodes['Principled BSDF']; p.inputs['Base Color'].default_value = col(color)
    for k, v in kw.items(): p.inputs[k.replace('_', ' ')].default_value = v
    return m, p
def skin(name):
    k = cfg.get('mat', 'jole')
    if k == 'hamur': return mat(name, '#ff51de', Roughness=.75, Subsurface_Weight=.35, Subsurface_Radius=(.5, .15, .35), Subsurface_Scale=.4)[0]
    if k == 'vinil': return mat(name, '#ff3fd8', Roughness=.12, Coat_Weight=1.0, Coat_Roughness=.03)[0]
    glass = cfg.get('jelly', 'dolu') == 'gecirgen'
    m, p = mat(name, '#ff4fdc', Roughness=.13, IOR=1.2, Coat_IOR=1.3, Coat_Weight=1.0, Coat_Roughness=.03, Specular_Tint=col('#ff8cec'), Coat_Tint=col('#ffb0f2'), Subsurface_Weight=.8, Subsurface_Radius=(1.0, .2, .75), Subsurface_Scale=.5)
    t = m.node_tree; lw = t.nodes.new('ShaderNodeLayerWeight'); lw.inputs['Blend'].default_value = .4
    # Ortası koyu ve doygun, kenarı açık: ışık kalın yerde emilir, ince yerde geçer
    cr = t.nodes.new('ShaderNodeValToRGB'); e = cr.color_ramp.elements
    e[0].position = .05; e[0].color = col('#ff2fd0'); e[1].position = .85; e[1].color = col('#ff6be8')
    t.links.new(lw.outputs['Facing'], cr.inputs['Fac']); t.links.new(cr.outputs['Color'], p.inputs['Base Color'])
    g = t.nodes.new('ShaderNodeNewGeometry'); d = t.nodes.new('ShaderNodeVectorMath'); d.operation = 'DOT_PRODUCT'; d.inputs[1].default_value = Vector((.5, -.45, -.74)).normalized()
    r = t.nodes.new('ShaderNodeMapRange'); r.interpolation_type = 'SMOOTHSTEP'; r.inputs['From Min'].default_value = .35; r.inputs['From Max'].default_value = 1.0; r.inputs['To Min'].default_value = .04; r.inputs['To Max'].default_value = .5
    t.links.new(g.outputs['Normal'], d.inputs[0]); t.links.new(d.outputs['Value'], r.inputs['Value']); t.links.new(r.outputs['Result'], p.inputs['Emission Strength'])
    p.inputs['Emission Color'].default_value = col('#ff7ce8')
    if glass: p.inputs['Transmission Weight'].default_value = .5; m.use_raytrace_refraction = True; m.thickness_mode = 'SPHERE'
    return m
M_SKIN = skin('kafa')
M_WHITE = mat('goz', '#ffffff', Emission_Color=col('#f1eaff'), Emission_Strength=.22, Roughness=.12, Coat_Weight=.6, Subsurface_Weight=.25, Subsurface_Radius=(.4, .35, .6), Subsurface_Scale=.2)[0]
_t = M_WHITE.node_tree; _l = _t.nodes.new('ShaderNodeLayerWeight'); _l.inputs['Blend'].default_value = .35
_c = _t.nodes.new('ShaderNodeValToRGB'); _c.color_ramp.elements[0].position = .25; _c.color_ramp.elements[0].color = (1, 1, 1, 1); _c.color_ramp.elements[1].color = col('#a48be0')
_t.links.new(_l.outputs['Facing'], _c.inputs['Fac']); _t.links.new(_c.outputs['Color'], _t.nodes['Principled BSDF'].inputs['Base Color'])
M_INK = mat('bebek', '#140C1C', Roughness=.08, Coat_Weight=1.0)[0]
M_GOLD = mat('tac', '#ffcb0a', Emission_Color=col('#ffb000'), Emission_Strength=.22, Specular_Tint=col('#ffe36a'), Roughness=.2, Coat_Weight=.8, Subsurface_Weight=.4, Subsurface_Radius=(1, .6, .1), Subsurface_Scale=.3)[0]
M_MOUTH = mat('agiz', '#5a0a4c', Roughness=.35)[0]
M_DARK = mat('agizici', '#3a0820', Roughness=.5)[0]
M_TONG = mat('dil', '#ff5c7c', Roughness=.2, Coat_Weight=.6)[0]
M_GLINT = mat('isilti', '#ffffff', Emission_Color=(1, 1, 1, 1), Emission_Strength=1.2)[0]

# ---------- ortak mesh'ler (yerel: x sağ, z yukarı, -y kameraya) ----------
def mesh(name, v, f, m, smooth=True):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(p) for p in v], [], f); me.materials.append(m)
    if smooth: me.shade_smooth()
    me.update(); return me
def ico(sub):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=1); o = bpy.context.object; me = o.data; bpy.data.objects.remove(o); me.shade_smooth(); return me
def patch(name, fx, m, nu=40, nr=10, R=1.012, c=(0, 0)):
    """Göz küresine yapışan yama. fx(açı) -> kenar noktası (x, z)."""
    v, f = [(c[0], -math.sqrt(R * R - c[0] ** 2 - c[1] ** 2), c[1])], []
    for j in range(1, nr + 1):
        for i in range(nu):
            x, z = fx(i / nu * math.tau); x = c[0] + x * j / nr; z = c[1] + z * j / nr; v.append((x, -math.sqrt(max(.01, R * R - x * x - z * z)), z))
    for i in range(nu): f.append((0, 1 + i, 1 + (i + 1) % nu))
    for j in range(nr - 1):
        for i in range(nu): a = 1 + j * nu + i; b = 1 + j * nu + (i + 1) % nu; f.append((a, a + nu, b + nu, b))
    return mesh(name, v, f, m)
def tube(name, pts, rad, m):
    cu = bpy.data.curves.new(name, 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = rad; cu.bevel_resolution = 5; cu.use_fill_caps = True
    s = cu.splines.new('POLY'); s.points.add(len(pts) - 1)
    for p, q in zip(s.points, pts): p.co = (*q, 1)
    o = bpy.data.objects.new(name, cu); root.objects.link(o); bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); me.materials.clear(); me.materials.append(m); me.shade_smooth(); return me
SPH = ico(5); SPH_W = SPH.copy(); SPH_W.materials.append(M_WHITE)
BODY = ico(6); BODY.materials.append(M_SKIN)
DIRS = np.empty(len(BODY.vertices) * 3, np.float32); BODY.vertices.foreach_get('co', DIRS); DIRS = DIRS.reshape(-1, 3); DIRS /= np.linalg.norm(DIRS, axis=1, keepdims=True)
PUP = patch('bebek', lambda a: (.35 * math.cos(a), .55 * math.sin(a)), M_INK)
PUP_S = patch('bebek_k', lambda a: (.2 * math.cos(a), .32 * math.sin(a)), M_INK)
GLINT = patch('isilti', lambda a: (.1 * math.cos(a), .13 * math.sin(a)), M_GLINT, 24, 4, 1.022, (-.12, .24))
def bar(s):
    out = []
    for i in range(13): t = (i / 12 - .5) * .74; out.append((t, -math.sqrt(1.0 - 2 * t * t) if t * t < .45 else -.3, t * s))
    return out
XA, XB = tube('xa', bar(1), .14, M_INK), tube('xb', bar(-1), .14, M_INK)
def lid():
    v, f, nu, nv = [], [], 40, 12
    for j in range(nv + 1):
        for i in range(nu): a, e = i / nu * math.tau, j / nv * math.pi / 2; v.append((1.05 * math.cos(a) * math.cos(e), 1.05 * math.sin(a) * math.cos(e), 1.05 * math.sin(e)))
    for j in range(nv):
        for i in range(nu): a = j * nu + i; b = j * nu + (i + 1) % nu; f.append((a, b, b + nu, a + nu))
    return mesh('kapak', v, f, M_SKIN)
LID = lid()
LASH = tube('kirpik', [(1.05 * math.cos(math.pi + i / 32 * math.pi), 1.05 * math.sin(math.pi + i / 32 * math.pi), 0) for i in range(33)], .035, M_MOUTH)
SMILE = tube('gulus', [(.25 * (i / 8 - 1), 0, .14 * (i / 8 - 1) ** 2) for i in range(17)], .05, M_MOUTH)
FLAT = tube('duz', [(.27 * (i / 4 - 1), 0, 0) for i in range(9)], .05, M_MOUTH)
OH = SPH.copy(); OH.materials.append(M_DARK)
TONG = SPH.copy(); TONG.materials.append(M_TONG)
def crown():
    pts = [(-44, 20), (-70, -58), (-26, -24), (-6, -46), (12, -26), (36, -86), (46, 20)]
    cu = bpy.data.curves.new('tac', 'CURVE'); cu.dimensions = '2D'; cu.fill_mode = 'BOTH'; cu.extrude = .16; cu.bevel_depth = .07; cu.bevel_resolution = 5
    s = cu.splines.new('POLY'); s.points.add(len(pts) - 1); s.use_cyclic_u = True
    for p, (x, y) in zip(s.points, pts): p.co = (x * 1.05 / 72, -y * 1.05 / 72, 0, 1)
    o = bpy.data.objects.new('tac', cu); root.objects.link(o); bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o)
    me.transform(Matrix.Rotation(math.pi / 2, 4, 'X')); me.materials.clear(); me.materials.append(M_GOLD); return me
CROWN = crown()

# ---------- kafalar ----------
FACES = ['canli', 'saskin', 'olu']
def link(me, name): o = bpy.data.objects.new(name, me); root.objects.link(o); return o
heads = []
for i in range(sim['count']):
    face = cfg.get('face', 'canli'); face = FACES[i % 3] if face == 'karisik' else face
    h = {'face': face, 'body': link(BODY.copy(), f'k{i}'), 'parts': {}}
    p = h['parts']
    for s in 'LR':
        p['eye' + s] = link(SPH_W, f'g{i}{s}')
        if face == 'olu': p['xa' + s], p['xb' + s] = link(XA, 'xa'), link(XB, 'xb')
        else: p['pup' + s] = link(PUP_S if face == 'saskin' else PUP, 'b'); p['gl' + s] = link(GLINT, 'i'); p['lid' + s] = link(LID, 'l'); p['lash' + s] = link(LASH, 'lash')
    p['oh'] = link(OH, 'oh'); p['tong'] = link(TONG, 't')
    p['mouth'] = link(FLAT if face == 'olu' else SMILE, 'm')
    if cfg.get('crown', True): p['crown'] = link(CROWN, 'c')
    heads.append(h)

smooth = lambda x: (lambda t: t * t * (3 - 2 * t))(min(1, max(0, x)))
def radius(d, R, planes, q=16.0):
    acc = np.full(len(d), R ** -q, np.float64)
    for nx, nz, dist in planes: acc += (np.clip(d[:, 0] * nx + d[:, 2] * nz, 0, None) / dist) ** q
    return acc ** (-1 / q)

def pose(f):
    fr = sim['frames'][f]; seen = set(); opened = f > sim['open']
    for o in fr:
        r = o['r']; X, Z = (o['x'] - W / 2) * U, (H / 2 - o['y']) * U
        if o['y'] - r * 2.6 > H or o['y'] + r * 1.5 < 0: continue
        seen.add(o['id']); h = heads[o['id']]
        pl = [(1, 0, W - o['x']), (-1, 0, o['x'])] + ([] if opened else [(0, -1, H - o['y'])])
        for q in fr:
            if q is o: continue
            dx, dy = q['x'] - o['x'], q['y'] - o['y']; D = math.hypot(dx, dy)
            if 1 < D < (r + q['r']) * 1.35: pl.append((dx / D, -dy / D, (D * D + r * r - q['r'] ** 2) / (2 * D) - 1))
        R = r * (1.02 + .5 * SOFT * smooth(o['near'] / 4.5)); pl = [(a, b, max(c, r * .3)) for a, b, c in pl]
        sp = math.hypot(o['vx'], o['vy']); st = min(.2, max(0, (sp - 500) / 9000)) * SOFT
        va = np.array([o['vx'], 0, -o['vy']]) / (sp or 1)
        def surf(d):
            v = d * radius(d, R, pl)[:, None]
            return (v + np.outer(v @ va, va) * st * 1.5) * (1 - st * .5) if st else v
        co = surf(DIRS) * U; me = h['body'].data
        me.vertices.foreach_set('co', co.astype(np.float32).ravel()); me.update()
        h['body'].location = (X, 0, Z)
        rot = Matrix.Rotation(o['rot'], 4, 'Y'); base = Matrix.Translation((X, 0, Z)) @ rot
        front = co[co[:, 1] < 0]; cr_, sr_ = math.cos(o['rot']), math.sin(o['rot'])
        def at(x, z, sink=0.0):
            """Yerel (x sağ, z yukarı, kafa yarıçapı birimi) noktanın yüzeydeki yeri; sink içeri gömer."""
            wx, wz = (x * cr_ + z * sr_) * r * U, (-x * sr_ + z * cr_) * r * U
            y = front[np.argmin((front[:, 0] - wx) ** 2 + (front[:, 2] - wz) ** 2), 1]
            return Vector((X + wx, y + sink * r * U, Z + wz))
        def top(sink):
            d = np.array(rot.to_3x3() @ Vector((0, 0, 1)))[None]; return Vector((X, 0, Z)) + Vector(surf(d)[0] * U * sink)
        s = r * U * .98
        T = f / FPS + o['bl'] * 3; blink = (T % 1.9) < .12
        k = o['fall']; look = (o['look'][0] * (1 - k) + .2 * k, o['look'][1] * (1 - k) + .8 * k); ouch = o['ouch']
        for S, ex in (('L', -.36), ('R', .45)):
            c = at(ex, .1, .2); e = s * .5
            B = Matrix.Translation(c) @ rot @ Matrix.Scale(e, 4); p = h['parts']; p['eye' + S].matrix_world = B
            if h['face'] == 'olu': p['xa' + S].matrix_world = p['xb' + S].matrix_world = B
            else:
                L = B @ Matrix.Rotation(max(-.5, min(.5, look[0])) * .5, 4, 'Z') @ Matrix.Rotation(max(-.4, min(.6, look[1])) * .5, 4, 'X')
                p['pup' + S].matrix_world = p['gl' + S].matrix_world = L
                a = .85 if blink else (-1.15 if h['face'] == 'saskin' else -.62)
                p['lid' + S].matrix_world = p['lash' + S].matrix_world = B @ Matrix.Rotation(a, 4, 'X')
        m = Matrix.Translation(at(.03, -.56, .0)) @ rot @ Matrix.Rotation(-.5, 4, 'X') @ Matrix.Scale(s, 4)
        P = h['parts']; is_oh = h['face'] == 'saskin' or (h['face'] == 'canli' and ouch); dead = h['face'] == 'olu'
        P['mouth'].matrix_world = m; P['mouth'].hide_render = is_oh
        P['oh'].matrix_world = m @ Matrix.Diagonal((.17, .06, .21, 1)); P['oh'].hide_render = not is_oh
        P['tong'].matrix_world = m @ (Matrix.Translation((.09, -.02, -.19)) @ Matrix.Diagonal((.12, .07, .17, 1)) if dead else Matrix.Translation((0, -.04, -.1)) @ Matrix.Diagonal((.11, .04, .085, 1)))
        P['tong'].hide_render = not (is_oh or dead)
        if 'crown' in P:
            P['crown'].matrix_world = Matrix.Translation(top(.84)) @ rot @ Matrix.Scale(s, 4)
    for i, h in enumerate(heads):
        for o in [h['body'], *h['parts'].values()]:
            if i not in seen: o.hide_render = True
            elif o is not h['parts']['mouth'] and o is not h['parts']['oh'] and o is not h['parts']['tong']: o.hide_render = False

# ---------- fon, ışık, kamera ----------
bg = mesh('fon', [(-40, 5, -40), (40, 5, -40), (40, 5, 40), (-40, 5, 40)], [(0, 1, 2, 3)], mat('fon', BG, Roughness=1.0, Specular_IOR_Level=0.0, Emission_Color=col(BG), Emission_Strength=.9)[0], False); link(bg, 'fon'); bg.materials[0].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = tuple(v * .12 for v in col(BG)[:3]) + (1,)
_t = bg.materials[0].node_tree; _p = _t.nodes['Principled BSDF']; _g = _t.nodes.new('ShaderNodeNewGeometry'); _v = _t.nodes.new('ShaderNodeVectorMath'); _v.operation = 'DISTANCE'; _v.inputs[1].default_value = (0, 5, 2.4)
_c = _t.nodes.new('ShaderNodeValToRGB'); _m = _t.nodes.new('ShaderNodeMath'); _m.operation = 'DIVIDE'; _m.inputs[1].default_value = 15
_a, _b = {'kobalt': ('#3458e6', '#1c36a6'), 'krem': ('#fff8e6', '#eedfc0'), 'sari': ('#ffe14d', '#f5b91c')}[cfg.get('bg', 'kobalt')]
_c.color_ramp.elements[0].color = col(_a); _c.color_ramp.elements[1].color = col(_b)
_t.links.new(_g.outputs['Position'], _v.inputs[0]); _t.links.new(_v.outputs['Value'], _m.inputs[0]); _t.links.new(_m.outputs[0], _c.inputs['Fac']); _t.links.new(_c.outputs['Color'], _p.inputs['Emission Color'])
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (1, .5, .93, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .32
def area(loc, tgt, size, power, c=(1, 1, 1)):
    l = bpy.data.lights.new('a', 'AREA'); l.shape = 'DISK'; l.size = size; l.energy = power; l.color = c; o = bpy.data.objects.new('a', l); root.objects.link(o)
    o.location = loc; o.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
area((-20, -31, 31), (0, 0, 0), 15, 17000, (1, .97, .94))
area((12, -9, -6), (0, 0, -2), 9, 380, (1, .6, .95))
area((9, -3, 14), (0, 0, 0), 4, 900, (1, .8, 1))
cam = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', cam); root.objects.link(co); sc.camera = co
D = 42; co.location = (0, -D, 0); co.rotation_euler = (math.pi / 2, 0, 0); cam.sensor_fit = 'VERTICAL'; cam.sensor_height = 24; cam.lens = 24 * D / (H * U); cam.clip_end = 200

r = sc.render; k = cfg.get('scale', 1.0); r.resolution_x, r.resolution_y = W, H; r.resolution_percentage = round(100 * k); r.fps = FPS
sc.view_settings.view_transform = 'Standard'; r.image_settings.file_format = 'PNG'
if cfg.get('engine') == 'cycles':
    r.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences
    pr.compute_device_type = 'OPTIX' if pr.get_devices_for_type('OPTIX') else 'CUDA'
    for d in pr.get_devices_for_type(pr.compute_device_type): d.use = True
    sc.cycles.device = 'GPU'; sc.cycles.samples = cfg.get('samples', 96); sc.cycles.use_denoising = True
else:
    r.engine = 'BLENDER_EEVEE_NEXT'; sc.eevee.taa_render_samples = cfg.get('samples', 32); sc.eevee.use_raytracing = cfg.get('rays', True)
for i, f in enumerate(cfg['frames']):
    t0 = time.time(); pose(f); r.filepath = f"{cfg['out']}{i:04d}.png"; bpy.ops.render.render(write_still=True)
    print(f'KARE {i + 1}/{len(cfg["frames"])} {time.time() - t0:.2f}', flush=True)
