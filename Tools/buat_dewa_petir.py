"""Memodelkan dewa petir bergaya mitologi Nordik (desain orisinal) dan mengekspornya ke FBX.
Jalankan: blender -b -P buat_dewa_petir.py -- <folder proyek> <pratinjau.png>"""
import bpy, math, random, sys
from mathutils import Vector
PROJ, PREV = sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(3)

def mat(n, c, rough=.6, metal=0, emit=0, tex=None):
    m = bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if emit: b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = emit
    if tex:
        t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(tex); m.node_tree.links.new(t.outputs[0], b.inputs['Base Color'])
    m.diffuse_color = (*c, 1); return m
def srgb(h): return tuple(((int(h[i:i+2], 16)/255+.055)/1.055)**2.4 for i in (0, 2, 4))
KULIT = mat('Kulit', srgb('D29A78')); RAMBUT = mat('Rambut', srgb('8E3B1E'), .6); RAMBUT2 = mat('RambutTerang', srgb('AE5A2C'), .6)
WOL = mat('Wol', srgb('4E6340'), .9); PINGGIR = mat('Pinggir', srgb('D3A047'), .8); CELANA = mat('Celana', srgb('6E5B48'), .9)
SAMAK = mat('Samak', srgb('5A3520'), .6); BULU = mat('Bulu', srgb('8D8378'), .9); BULU2 = mat('BuluTerang', srgb('CFC6B6'), .9)
BESI = mat('Besi', srgb('7E858C'), .35, .7); BAJA = mat('Baja', srgb('D5DCE2'), .25, .7); PERUNGGU = mat('Perunggu', srgb('BF8440'), .35, .7)
BATU = mat('Batu', srgb('5E6268'), .9); PETIR = mat('Petir', srgb('8FE4FF'), .4, 0, 2); KAYU = mat('Kayu', srgb('6B452A'), .6)
PUTIH = mat('Putih', srgb('F2EEE8'), .3); IRIS = mat('Iris', srgb('4F7F6A'), .3); GELAP = mat('Gelap', srgb('1C1614'), .5)

def beri(o, m, halus=True):
    o.data.materials.clear(); o.data.materials.append(m)
    if halus:
        for p in o.data.polygons: p.use_smooth = True
    return o
def bola(p, s, m, rot=(0, 0, 0), seg=28):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg//2, location=p, rotation=rot); o = bpy.context.object
    o.scale = s if hasattr(s, '__len__') else (s, s, s); return beri(o, m)
def putar(titik, m, p=(0, 0, 0), seg=40, skala=(1, 1, 1), rot=(0, 0, 0), ulang=6):
    """Benda putar dari profil [(jari, z), ...], dengan UV."""
    v, f = [], []; n = len(titik)
    for i in range(seg+1):
        a = 2*math.pi*i/seg
        for r, z in titik: v.append((r*math.cos(a), r*math.sin(a), z))
    for i in range(seg):
        for k in range(n-1): f.append((i*n+k, (i+1)*n+k, (i+1)*n+k+1, i*n+k+1))
    me = bpy.data.meshes.new('putar'); me.from_pydata(v, [], f); uv = me.uv_layers.new()
    for l in me.loops: i, k = divmod(l.vertex_index, n); uv.data[l.index].uv = (i/seg*ulang, k/(n-1)*1.5)
    o = bpy.data.objects.new('putar', me); bpy.context.collection.objects.link(o); o.location = p; o.scale = skala; o.rotation_euler = rot
    return beri(o, m)
def tabung(a, b, r1, r2, m, seg=20):
    a, b = Vector(a), Vector(b); d = b-a; r = [(0, 0), (r1, 0), (r1+(r2-r1)*.5, d.length/2), (r2, d.length), (0, d.length)]
    return putar(r, m, a, seg, rot=d.to_track_quat('Z', 'Y').to_euler())
def donat(p, R, r, m, rot=(0, 0, 0), s=(1, 1, 1)):
    bpy.ops.mesh.primitive_torus_add(location=p, major_radius=R, minor_radius=r, major_segments=40, minor_segments=12, rotation=rot); o = bpy.context.object; o.scale = s; return beri(o, m)
def pelat(garis, tebal, m, p=(0, 0, 0), rot=(0, 0, 0), bevel=.006):
    """Pelat dari garis luar 2D di bidang XZ."""
    n = len(garis); v = [(x, -tebal/2, z) for x, z in garis]+[(x, tebal/2, z) for x, z in garis]
    f = [tuple(range(n)), tuple(reversed(range(n, 2*n)))]+[(i, i+n, (i+1) % n+n, (i+1) % n) for i in range(n)]
    me = bpy.data.meshes.new('pelat'); me.from_pydata(v, [], f); o = bpy.data.objects.new('pelat', me); bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o; o.location = p; o.rotation_euler = rot
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(); bpy.ops.object.mode_set(mode='OBJECT')
    b = o.modifiers.new('b', 'BEVEL'); b.width = bevel; b.segments = 2; return beri(o, m, False)
def gabung(nama, objs, poros):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        bpy.context.view_layer.objects.active = o; o.select_set(True)
        for md in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=md.name)
    bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join(); o = bpy.context.object; o.name = nama
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.context.scene.cursor.location = poros; bpy.ops.object.origin_set(type='ORIGIN_CURSOR'); return o

def lebur(objs, m, voxel=.012, halus=6, sisa=.35):
    """Menyatukan beberapa bentuk menjadi satu permukaan organik (otot, wajah, kain)."""
    o = gabung('lebur', objs, (0, 0, 0))
    for jenis, atur in (('REMESH', dict(mode='VOXEL', voxel_size=voxel)), ('SMOOTH', dict(factor=.5, iterations=halus)), ('DECIMATE', dict(ratio=sisa))):
        md = o.modifiers.new(jenis, jenis)
        for k, v in atur.items(): setattr(md, k, v)
        bpy.ops.object.modifier_apply(modifier=md.name)
    return beri(o, m)
def helai(titik, r, m, sisi=2):
    """Untaian meruncing: rambut, janggut, bulu."""
    c = bpy.data.curves.new('h', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = 1; c.bevel_resolution = sisi; c.resolution_u = 3; c.use_fill_caps = True
    sp = c.splines.new('NURBS'); sp.points.add(len(titik)-1); sp.use_endpoint_u = True; sp.order_u = 3
    for q, t, rr in zip(sp.points, titik, r): q.co = (*t, 1); q.radius = rr
    o = bpy.data.objects.new('h', c); bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.convert(target='MESH')
    return beri(bpy.context.object, m)
def V(x, y, z): return Vector((x, y, z))
acak = random.uniform

# ---------- badan ----------
b = [lebur([bola((0, .01, 1.27), (.235, .150, .19), WOL), bola((-.095, -.035, 1.31), (.135, .110, .135), WOL), bola((.095, -.035, 1.31), (.135, .110, .135), WOL),
            bola((-.21, .01, 1.40), .095, WOL), bola((.21, .01, 1.40), .095, WOL), bola((0, .01, 1.45), (.17, .10, .07), WOL), bola((0, -.005, 1.10), (.195, .140, .19), WOL), bola((0, .0, .95), (.185, .14, .11), WOL)], WOL),
     putar([(.150, 1.03), (.190, .99), (.215, .88), (.245, .74), (.250, .69), (.238, .69), (.14, .98)], WOL, skala=(1, .82, 1)),
     putar([(.247, .735), (.254, .735), (.262, .685), (.236, .680)], PINGGIR, skala=(1, .82, 1)),
     lebur([bola((0, 0, 1.50), (.075, .072, .11), KULIT), bola((0, -.03, 1.44), (.11, .08, .05), KULIT)], KULIT)]
# lipatan rok dan belahan depan
for k in range(18):
    a = 2*math.pi*k/18+.1; f = lambda r, z: V(r*math.cos(a), r*.82*math.sin(a), z)
    b.append(helai([f(.185, .985), f(.212, .87), f(.246, .72)], (.006, .014, .017), WOL))
# sabuk lebar
b += [putar([(.17, .955), (.200, .955), (.204, .975), (.200, 1.055), (.196, 1.065), (.17, 1.065)], SAMAK, skala=(1, .80, 1)),
      donat((0, 0, .963), .200, .008, PERUNGGU, s=(1, .80, 1)), donat((0, 0, 1.056), .197, .008, PERUNGGU, s=(1, .80, 1)),
      putar([(0, 0), (.062, 0), (.066, .010), (.052, .022), (.040, .016), (0, .030)], BESI, (0, -.158, 1.01), 24, rot=(math.radians(90), 0, 0)),
      donat((0, -.172, 1.01), .046, .008, PERUNGGU, (math.radians(90), 0, 0))]
for k in range(3):
    a = math.radians(90+120*k); b.append(helai([V(0, -.190, 1.01), V(.022*math.cos(a+.5), -.190, 1.01+.022*math.sin(a+.5)), V(.040*math.cos(a), -.180, 1.01+.040*math.sin(a))], (.007, .006, .003), PETIR))
for x, L in ((-.045, .26), (.03, .20)): b.append(pelat([(-.018, 0), (.018, 0), (.020, -L), (0, -L-.025), (-.020, -L)], .010, SAMAK, (x, -.178, .965), (math.radians(-9), 0, 0), .003))
# kantong kulit dan tali dada
b += [bola((.165, -.115, .90), (.045, .030, .055), SAMAK), bola((.168, -.140, .925), (.036, .012, .025), KAYU)]
for k in range(5):
    z = 1.17+k*.045; b += [helai([V(-.035, -.165, z), V(0, -.185, z+.02), V(.035, -.165, z+.04)], (.005, .005, .005), SAMAK), helai([V(.035, -.166, z), V(0, -.180, z+.02), V(-.035, -.166, z+.04)], (.005, .005, .005), SAMAK)]
# kaki
for s in (-1, 1):
    p, l, m_ = V(s*.105, 0, .86), V(s*.150, -.02, .47), V(s*.165, .01, .10)
    b.append(lebur([tabung(p, l, .105, .070, CELANA), bola(p, .105, CELANA), bola(l, .073, CELANA), tabung(l, m_, .070, .050, CELANA), bola(l.lerp(m_, .3)+V(0, .025, 0), (.062, .062, .11), CELANA)], CELANA))
    for k in range(7):
        q = l.lerp(m_, .16+k*.075); b.append(donat(q+V(0, .012-.002*k, 0), .070-.0025*k, .013, PINGGIR if k in (0,) else BULU2, (math.radians(10), math.radians(s*(14 if k % 2 else -14)), 0)))
    b += [lebur([tabung(V(s*.165, .01, .24), V(s*.165, .01, .05), .073, .068, SAMAK), bola((s*.172, -.06, .045), (.066, .125, .048), SAMAK), bola((s*.165, .03, .045), (.062, .07, .05), SAMAK)], SAMAK),
          pelat([(-.068, 0), (.068, 0), (.068, .020), (-.068, .020)], .24, KAYU, (s*.171, -.045, 0), (0, 0, 0), .009), donat((s*.165, .01, .13), .073, .009, PERUNGGU)]
    for k in range(22):
        a = 2*math.pi*k/22; d = V(math.cos(a), math.sin(a), 0); o = V(s*.165, .01, .245)
        b.append(helai([o+d*.060, o+d*.090+V(0, 0, -.015), o+d*.088+V(0, 0, -acak(.05, .075))], (.013, .013, .001), BULU if k % 3 else BULU2, 1))
# mantel bulu di bahu
for lapis, (R, z, L) in enumerate([(.255, 1.375, .10), (.225, 1.43, .10), (.165, 1.475, .10), (.115, 1.505, .08)]):
    n = [54, 48, 38, 28][lapis]
    for k in range(n):
        a = 2*math.pi*(k+.5*(lapis % 2))/n+acak(-.04, .04); d = V(math.cos(a), math.sin(a)*.70, 0)
        if d.y < -.50 and abs(d.x) < .52-.06*lapis: continue
        o = V(0, .01, z+.02*abs(d.x)); l = L*acak(.8, 1.25)
        b.append(helai([o+d*R*.72+V(0, 0, .025), o+d*(R+.045)+V(0, 0, acak(0, .02)), o+d*(R+.075)+V(acak(-.02, .02), 0, -l*.6), o+d*(R+.062)+V(acak(-.02, .02), 0, -l)], (.022, .026, .017, .001), random.choice([BULU, BULU, BULU2]), 1))
b += [helai([V(-.15, -.150, 1.43), V(0, -.195, 1.385), V(.15, -.150, 1.43)], (.011, .011, .011), SAMAK), donat((0, -.197, 1.385), .030, .008, PERUNGGU, (math.radians(80), 0, 0)), helai([V(-.045, -.205, 1.40), V(.05, -.205, 1.37)], (.005, .003), BESI)]
badan = gabung('Badan', b, (0, 0, .95))

# ---------- kepala ----------
H = V(0, -.015, 1.68)
def K(x, y, z): return H+V(x, y, z)
muka = [bola(K(0, .02, .035), (.112, .130, .125), KULIT), bola(K(0, -.035, -.045), (.088, .085, .095), KULIT), bola(K(0, -.055, -.115), (.055, .050, .040), KULIT), bola(K(0, -.090, .050), (.082, .030, .020), KULIT),
        tabung(K(0, -.108, .040), K(0, -.140, -.022), .013, .019, KULIT), bola(K(0, -.142, -.024), (.020, .018, .016), KULIT)]
for s in (-1, 1): muka += [bola(K(s*.058, -.080, -.022), (.034, .032, .024), KULIT), bola(K(s*.018, -.128, -.029), (.013, .014, .011), KULIT), bola(K(s*.113, .015, .0), (.014, .026, .036), KULIT)]
h = [lebur(muka, KULIT, .007, 3, .4)]
for s in (-1, 1):
    e = K(s*.041, -.098, .018)
    h += [bola(e, (.023, .019, .0135), PUTIH, seg=20), bola(e+V(-s*.001, -.0135, 0), (.0095, .0075, .0100), IRIS, seg=16), bola(e+V(-s*.001, -.0185, 0), (.0048, .0040, .0052), GELAP, seg=12), bola(e+V(-s*.004, -.0215, .004), .0018, PUTIH, seg=8),
          helai([e+V(-s*.024, -.008, .004), e+V(0, -.019, .013), e+V(s*.026, -.004, .003)], (.004, .0065, .004), KULIT), helai([e+V(-s*.022, -.008, -.006), e+V(0, -.015, -.013), e+V(s*.024, -.003, -.004)], (.003, .005, .003), KULIT)]
    for k in range(9):
        t = k/8; q = K(s*(.014+.066*t), -.128+.030*t*t, .044+.016*math.sin(t*2.4)); h.append(helai([q, q+V(s*.016, -.006, .006), q+V(s*.032, .004, .001)], (.007, .0065, .001), RAMBUT, 1))
h.append(helai([K(-.024, -.118, -.066), K(0, -.130, -.064), K(.024, -.118, -.066)], (.003, .007, .003), mat('Bibir', srgb('A8604E')), 2))
# kumis
for s in (-1, 1):
    for k in range(9):
        t = k/8; h.append(helai([K(s*.004, -.134+.004*t, -.044-.007*t), K(s*(.034+.012*t), -.136, -.054-.012*t), K(s*(.066+.010*t), -.112, -.088-.022*t), K(s*(.070+.016*t), -.108, -.130-.055*t)], (.006, .011, .009, .001), RAMBUT2 if k % 3 == 1 else RAMBUT, 1))
# janggut
for baris in range(5):
    n = 23-2*baris
    for k in range(n):
        a = math.radians(-98+196*k/(n-1)); c, d = math.sin(a), math.cos(a); u = baris/4
        akar_ = K(c*(.104-.040*u), .012-d*(.112-.018*u), -.040-.052*d-.028*u); L = (.12+.16*max(d, 0)**1.5)*acak(.85, 1.12)
        if d > .80 and baris == 0: akar_.z -= .018
        x = c*(.105-.055*u); h.append(helai([akar_, akar_+V(c*.022, -d*.026, -L*.25), V(H.x+x*.95+acak(-.01, .01), akar_.y-.030*d-.012, akar_.z-L*.65), V(H.x+x*.55+acak(-.012, .012), akar_.y-.018*d-.010, akar_.z-L)], (.012, .017, .013, .001), RAMBUT2 if random.random() < .28 else RAMBUT, 1))
def kepang(a, bb, r):
    a, bb = Vector(a), Vector(bb); hasil = []; n = round((bb-a).length/(r*.62))
    for k in range(n):
        t = k/(n-1); q = a.lerp(bb, t); g = r*(1-.35*t); hasil.append(bola(q+V((g*.42 if k % 2 else -g*.42), 0, 0), (g*.80, g*.80, g*1.45), RAMBUT2 if k % 2 else RAMBUT, (0, math.radians(32 if k % 2 else -32), 0), 12))
    ujung = bb+(bb-a).normalized()*.045
    return hasil+[donat(bb, r*.80, r*.30, PERUNGGU), helai([bb, bb.lerp(ujung, .5)+V(.006, 0, 0), ujung], (r*.65, r*.8, .001), RAMBUT, 1)]
h += kepang(K(0, -.150, -.205), K(0, -.172, -.375), .026)
for s in (-1, 1): h += kepang(K(s*.050, -.135, -.190), K(s*.070, -.160, -.300), .016)
# rambut panjang, disisir ke belakang
h.append(bola(K(0, .032, .048), (.121, .134, .127), RAMBUT))
h[-1].data.materials[0] = RAMBUT
for baris in range(5):
    n = 30
    for k in range(n):
        a = math.radians(-128+256*k/(n-1)); c, d = math.sin(a), math.cos(a); u = baris/4  # d>0 = belakang
        e = 1.25-1.0*u; R = .128
        q = K(c*R*math.cos(e)*.93, .028+d*R*math.cos(e), .045+R*math.sin(e))
        if d < -.1 and u > .5: continue
        L = acak(.26, .36)*(1 if d > -.2 else .8); w = V(c*.030, .022+.028*max(d, 0), 0)
        h.append(helai([K(c*.02, -.045, .168-.03*u) if u < .3 else q+V(0, -.02, .02), q+w*.5, q+w+V(c*.012, .020, -.10), q+w*1.1+V(c*.030+acak(-.012, .012), .030, -L*.75), q+w+V(c*.030+acak(-.02, .02), .030, -L)], (.010, .017, .018, .015, .001), RAMBUT2 if random.random() < .25 else RAMBUT, 1))
for k in range(17):  # garis rambut depan
    t = k/8-1; h.append(helai([K(t*.088, -.090+.045*t*t, .100-.020*t*t), K(t*.098, -.070+.045*t*t, .152-.040*t*t), K(t*.112, .03, .168-.050*t*t), K(t*.124, .115, .115-.05*t*t)], (.008, .016, .018, .008), RAMBUT2 if k % 4 == 1 else RAMBUT, 1))
for s in (-1, 1): h += kepang(K(s*.118, -.045, -.010), K(s*.152, -.085, -.215), .015)
# ikat kepala perunggu tipis
h += [donat(K(0, .018, .092), .128, .0075, PERUNGGU, (math.radians(-12), 0, 0), (.95, 1.06, 1.3))]
kepala = gabung('Kepala', h, (0, 0, 1.52))

# ---------- lengan ----------
def lengan(s, siku, tangan):
    p, k, t = V(s*.255, .005, 1.395), Vector(siku), Vector(tangan); u = (k-p).normalized(); luar = u.cross(V(0, 1, 0)).normalized(); f = (t-k).normalized()
    if luar.dot((t-k)) < 0: luar = -luar
    o = [lebur([bola(p, .090, KULIT), tabung(p, k, .070, .050, KULIT), bola(p.lerp(k, .55)+luar*.022, (.060, .060, .066), KULIT), bola(p.lerp(k, .5)-luar*.020, (.055, .055, .070), KULIT), bola(k, .054, KULIT), tabung(k, k.lerp(t, .5), .056, .056, KULIT)], KULIT, .010, 5),
         putar([(0, 0), (.098, 0), (.104, .02), (.092, .085), (0, .085)], WOL, p-u*.02, 28, rot=u.to_track_quat('Z', 'Y').to_euler()), putar([(.088, 0), (.097, .004), (.095, .022), (.084, .022)], PINGGIR, p+u*.050, 28, rot=u.to_track_quat('Z', 'Y').to_euler()),
         donat(p.lerp(k, .80), .055, .008, PERUNGGU, u.to_track_quat('Z', 'Y').to_euler()),
         tabung(k.lerp(t, .30), k.lerp(t, .93), .066, .053, BESI, 28)]  # sarung tangan besi
    o.append(bola(p-u*.005, .099, WOL))
    for v, m in ((.30, PERUNGGU), (.55, BESI), (.78, PERUNGGU)): o.append(donat(k.lerp(t, v), .066-.014*v, .008, m, f.to_track_quat('Z', 'Y').to_euler()))
    return o
def kepal(t, arah, s):
    """Tangan bersarung besi yang menggenggam gagang di titik t, gagang searah `arah`."""
    arah = arah.normalized(); rot = arah.to_track_quat('Z', 'Y').to_euler(); o = [bola(t+V(s*.012, .018, 0), (.042, .040, .050), BESI, rot)]
    for k in range(4): o.append(donat(t+arah*(-.036+.024*k), .029, .0135, BESI, rot))
    return o+[bola(t+arah*.050+V(-s*.012, -.026, 0), (.016, .020, .014), BESI, rot)]

# kanan: palu bergagang pendek, kepala segi delapan yang melebar ke kedua muka pukul
T = V(-.53, -.17, 1.50); ka = lengan(-1, (-.475, -.02, 1.255), T)
arah = V(-.10, -.02, 1).normalized(); Q = arah.to_track_quat('Z', 'Y') @ __import__('mathutils').Quaternion((0, 0, 1), math.radians(68)); P = T+arah*.300
ka += kepal(T, arah, -1)+[tabung(T-arah*.115, P, .019, .021, KAYU, 16), bola(T-arah*.120, .028, PERUNGGU), donat(T-arah*.165, .024, .006, SAMAK, (math.radians(90), 0, 0))]
for k in range(6): ka.append(donat(T+arah*(.085+.018*k), .021, .0065, SAMAK, Q.to_euler()))
def di_palu(o):  # dari ruang lokal kepala palu ke dunia
    o.matrix_world = __import__('mathutils').Matrix.LocRotScale(P, Q, None) @ o.matrix_basis; return o
R90 = (0, math.radians(90), 0)
profil = [(0, -.170), (.074, -.170), (.088, -.156), (.088, -.120), (.066, -.098), (.056, -.040), (.056, .040), (.066, .098), (.088, .120), (.088, .156), (.074, .170), (0, .170)]
g = beri(putar(profil, BESI, (0, 0, 0), 8, rot=R90), BESI, False)
for q in g.data.polygons: q.use_smooth = False
bag = [g]+[beri(putar([(.062, 0), (.079, .004), (.079, .016), (.062, .020)], PERUNGGU, (x, 0, 0), 8, rot=R90), PERUNGGU, False) for x in (-.112, .092)]
bag += [donat((x, 0, 0), .058, .007, PERUNGGU, R90) for x in (-.034, .034)]+[putar([(0, 0), (.034, 0), (.030, .018), (.012, .032), (0, .034)], PERUNGGU, (0, 0, .050), 20)]
for sisi in (-1, 1):  # ukiran menyala
    y = sisi*.057
    for a, c_ in (((-.022, -.030), (0, .034)), ((0, .034), (.022, -.030)), ((-.030, .006), (.030, .006))): bag.append(helai([V(a[0], y, a[1]), V(c_[0], y, c_[1])], (.0045, .0045), PETIR, 1))
    for x in (-.138, .138): bag.append(helai([V(x-.010, sisi*.082, .026), V(x+.008, sisi*.083, .004), V(x-.008, sisi*.083, -.004), V(x+.010, sisi*.082, -.026)], (.004, .004, .004, .004), PETIR, 1))
bpy.context.view_layer.update(); ka += [di_palu(o) for o in bag]
kanan = gabung('LenganKanan', ka, (-.255, .005, 1.395))

# kiri: kapak berjanggut khas Viking
T = V(.50, -.20, 1.03); ki = lengan(1, (.435, .02, 1.16), T); arah = V(.12, -.06, 1).normalized(); Q = arah.to_track_quat('Z', 'Y')
ki += kepal(T, arah, 1)+[tabung(T-arah*.34, T+arah*.43, .017, .019, KAYU, 16), bola(T-arah*.345, (.024, .024, .030), PERUNGGU)]
for k in range(7): ki.append(donat(T-arah*(.07+.020*k), .019, .0065, SAMAK, Q.to_euler()))
P = T+arah*.355; rot = (0, math.atan2(arah.x, arah.z), 0)
bilah = [(-.050, -.026), (.020, -.034), (.075, -.040), (.105, -.100), (.170, -.150), (.196, -.070), (.204, .010), (.190, .085), (.160, .125), (.090, .062), (.020, .036), (-.050, .030)]
ki += [pelat(bilah, .030, BESI, P, rot, .008), pelat([(.176, -.156), (.202, -.074), (.211, .010), (.197, .090), (.163, .134), (.158, .108), (.178, .070), (.186, .008), (.178, -.070), (.160, -.134)], .014, BAJA, P, rot, .005), donat(P+arah*.044, .024, .007, PERUNGGU, Q.to_euler()), donat(P-arah*.044, .024, .007, PERUNGGU, Q.to_euler())]
for sisi in (-1, 1): ki.append(helai([P+V(x, sisi*.017, z) for x, z in ((.035, 0), (.075, .022), (.110, -.004), (.090, -.034), (.070, -.014))], (.004,)*5, PERUNGGU, 1))
kiri = gabung('LenganKiri', ki, (.255, .005, 1.395))

# ---------- alas batu bertanda rune ----------
c = [beri(putar([(0, -.12), (.47, -.12), (.485, -.09), (.475, -.03), (.45, -.004), (.33, 0), (0, 0)], BATU, seg=26), BATU, False)]
for q in c[0].data.polygons: q.use_smooth = False
c += [donat((0, 0, 0), .335, .006, PETIR), donat((0, 0, -.004), .445, .006, PETIR)]
rune = [[(0, -1, 0, 1), (0, 1, .6, .4), (0, 0, .6, -.6)], [(0, -1, 0, 1), (0, .9, .6, .3), (0, .3, .6, -.3)], [(0, -1, 0, 1), (-.6, .4, 0, 1), (.6, .4, 0, 1)], [(-.5, -1, -.5, 1), (.5, -1, .5, 1), (-.5, .4, .5, -.4)], [(0, -1, 0, 1), (0, .5, .6, 0), (.6, 0, 0, -.5)], [(-.4, 1, .4, .2), (.4, .2, -.4, -.2), (-.4, -.2, .4, -1)]]
for k in range(18):
    a = 2*math.pi*k/18
    for x1, y1, x2, y2 in rune[k % 6]:
        t = [V(math.cos(a)*(.390+y*.032)-math.sin(a)*x*.028, math.sin(a)*(.390+y*.032)+math.cos(a)*x*.028, 0) for x, y in ((x1, y1), (x2, y2))]; c.append(helai(t, (.005, .005), PETIR, 1))
alas = gabung('Alas', c, (0, 0, 0))

# ---------- pratinjau & ekspor ----------
akar = bpy.data.objects.new('DewaPetir', None); bpy.context.collection.objects.link(akar)
for o in (badan, kepala, kiri, kanan, alas): o.parent = akar
print('SEGITIGA', sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in (badan, kepala, kiri, kanan, alas)))
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=PROJ+'/Assets/Model/DewaPetir.fbx', use_selection=True, object_types={'EMPTY', 'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', path_mode='STRIP')
sc = bpy.context.scene; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.55, .62, .72, 1)
for p, e in (((-2, -3, 4), 260), ((3, -1, 2), 90)):
    l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.size = 2; o = bpy.data.objects.new('l', l); o.location = p; o.rotation_euler = (Vector((0, 0, .7))-Vector(p)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 60
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in type(sc.render).bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
sc.render.resolution_x, sc.render.resolution_y = 640, 800; sc.view_settings.view_transform = 'Standard'
for i, p in enumerate([(0, -4.9, 1.3), (-1.2, -3.6, 3.6), (2.6, 4, 2.2), (0, -2.0, 1.9)]):
    cam.location = p; cam.rotation_euler = (Vector((0, 0, .95 if i < 3 else 1.6))-Vector(p)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = PREV.replace('.png', f'_{i}.png'); bpy.ops.render.render(write_still=True)
