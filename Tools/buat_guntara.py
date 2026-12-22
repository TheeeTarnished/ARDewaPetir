"""Memodelkan Guntara, Penjaga Badai (karakter orisinal) dan mengekspornya ke FBX.
Jalankan: blender -b -P buat_guntara.py -- <folder proyek> <pratinjau.png>"""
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
KULIT = mat('Kulit', (.50, .25, .13)); ZIRAH = mat('Zirah', (.02, .20, .22), .4, .3); EMAS = mat('Emas', (.85, .50, .10), .3, .8)
AWAN = mat('Awan', (.20, .19, .36), .9); AWAN2 = mat('AwanTerang', (.42, .43, .62), .9); GELAP = mat('Gelap', (.035, .03, .06), .7)
PETIR = mat('Petir', (.35, .9, 1.0), .4, 0, 2.5); KAYU = mat('Kayu', (.16, .07, .04), .6); PUTIH = mat('Putih', (.95, .95, .95), .4)
KAIN = mat('Kain', (.8, .4, .12), .8, 0, 0, PROJ+'/Assets/Textures/Kawung.png')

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

# ---------- badan ----------
b = []
for s in (-1, 1):
    b += [tabung((s*.10, 0, .52), (s*.115, 0, .20), .085, .07, GELAP), putar([(0, 0), (.095, 0), (.10, .03), (.082, .10), (.085, .19), (.098, .215), (.085, .225), (0, .225)], ZIRAH, (s*.115, 0, 0)),
          bola((s*.115, -.065, .045), (.088, .12, .055), ZIRAH), donat((s*.115, 0, .215), .088, .014, EMAS), bola((s*.115, -.09, .16), (.028, .014, .034), PETIR)]
b += [putar([(0, .50), (.165, .50), (.175, .56), (.185, .66), (.205, .76), (.195, .84), (.13, .90), (.07, .92), (0, .92)], ZIRAH, skala=(1, .78, 1)),
      putar([(.18, .56), (.20, .50), (.235, .40), (.265, .31), (.258, .305), (.17, .50)], KAIN, skala=(1, .85, 1), ulang=8),
      donat((0, 0, .31), .262, .010, EMAS, s=(1, .85, 1)), donat((0, 0, .555), .180, .024, EMAS, s=(1, .80, 1)),
      bola((0, -.150, .555), (.045, .022, .045), EMAS), bola((0, -.168, .555), (.026, .014, .026), PETIR),
      pelat([(-.055, 0), (.055, 0), (.07, -.24), (0, -.29), (-.07, -.24)], .014, ZIRAH, (0, -.215, .55), (math.radians(-14), 0, 0)),
      pelat([(-.03, 0), (.03, 0), (.04, -.21), (0, -.245), (-.04, -.21)], .016, EMAS, (0, -.222, .55), (math.radians(-14), 0, 0))]
# hiasan dada: pusaran awan
for k in range(26):
    a = k*.33; r = .012+.0022*k; b.append(bola((r*math.cos(a), -.158+.10*r*r*6, .735+r*math.sin(a)), .010, EMAS, seg=10))
b.append(donat((0, 0, .885), .095, .020, EMAS, s=(1, .85, 1)))
b.append(tabung((0, 0, .88), (0, 0, .97), .055, .055, KULIT))
# praba: hiasan punggung berbentuk daun api, terinspirasi busana wayang
def daun(L, W): return [(0, 0), (W*.55, L*.18), (W, L*.42), (W*.62, L*.66), (W*.45, L*.80), (0, L), (-W*.12, L*.80), (-W*.62, L*.62), (-W, L*.40), (-W*.55, L*.16)]
for k in range(-3, 4):
    a = math.radians(k*31); L = .50-.035*abs(k)
    b.append(pelat(daun(L, .070), .02, EMAS, (0, .19, .70), (0, a, 0))); b.append(pelat(daun(L*.72, .040), .032, ZIRAH, (.05*math.sin(a), .19, .70+.05*math.cos(a)), (0, a, 0)))
b.append(bola((0, .185, .70), (.10, .035, .10), EMAS))
badan = gabung('Badan', b, (0, 0, .5))

# ---------- kepala ----------
H = Vector((0, 0, 1.13)); h = [bola(H, (.205, .185, .20), KULIT, seg=40), bola(H+Vector((0, -.03, -.09)), (.150, .140, .115), KULIT, seg=32)]
for s in (-1, 1):
    h += [bola(H+Vector((s*.205, .01, -.01)), (.032, .045, .055), KULIT), donat(H+Vector((s*.222, -.005, -.07)), .020, .007, EMAS, (0, math.radians(90), 0)),
          bola(H+Vector((s*.075, -.166, .005)), (.042, .022, .050), PUTIH), bola(H+Vector((s*.072, -.182, .003)), (.028, .014, .037), PETIR), bola(H+Vector((s*.071, -.192, .003)), (.014, .008, .022), GELAP),
          bola(H+Vector((s*.066, -.197, .020)), .007, PUTIH, seg=10),
          bola(H+Vector((s*.078, -.176, .074)), (.050, .016, .013), GELAP, (0, math.radians(-s*16), 0))]
h += [bola(H+Vector((0, -.195, -.045)), (.024, .022, .020), KULIT)]
for k in range(-6, 7): h.append(bola(H+Vector((k*.0085, -.172+abs(k)*.0009, -.098+.00055*k*k)), (.008, .006, .006), GELAP, seg=8))  # senyum
h += [donat(H+Vector((0, .0, .105)), .182, .019, EMAS, (math.radians(-6), 0, 0), (1, .93, 1.3))]
h += [pelat([(-.07, 0), (.07, 0), (.095, .05), (.05, .045), (.055, .10), (0, .17), (-.055, .10), (-.05, .045), (-.095, .05)], .02, EMAS, H+Vector((0, -.182, .085)), (math.radians(8), 0, 0)), bola(H+Vector((0, -.192, .135)), (.020, .012, .030), PETIR)]
# rambut awan badai
for i in range(46):
    a = random.uniform(0, 2*math.pi); e = random.uniform(.12, 1.45); R = .175; d = Vector((math.cos(a)*math.cos(e), math.sin(a)*math.cos(e), math.sin(e)))
    if d.y < -.45 and d.z < .72: continue
    h.append(bola(H+Vector((0, .02, .055))+d*R, random.uniform(.062, .092), AWAN if random.random() < .7 else AWAN2, seg=16))
for x, y, z, r in [(0, .05, .33, .10), (.07, .06, .41, .080), (.045, .06, .49, .060), (-.02, .05, .53, .045), (-.06, .05, .50, .030), (-.12, .13, .02, .085), (.12, .13, .02, .085), (0, .17, .0, .10), (-.07, .17, -.10, .07), (.07, .17, -.10, .07), (0, .18, -.16, .06)]:
    h.append(bola(H+Vector((x, y, z)), r, AWAN if z < .4 else AWAN2, seg=18))
kepala = gabung('Kepala', h, (0, 0, .95))

# ---------- lengan ----------
def lengan(s, siku, tangan):
    p = Vector((s*.215, 0, .83)); k, t = Vector(siku), Vector(tangan)
    return [bola(p, .068, KULIT), tabung(p, k, .058, .050, KULIT), bola(k, .051, KULIT), tabung(k, t, .052, .044, KULIT), bola(t, (.058, .058, .062), KULIT),
            tabung(k.lerp(t, .30), k.lerp(t, .86), .060, .064, ZIRAH), tabung(k.lerp(t, .24), k.lerp(t, .32), .066, .066, EMAS), tabung(k.lerp(t, .82), k.lerp(t, .90), .070, .070, EMAS),
            tabung(p.lerp(k, .50), p.lerp(k, .62), .062, .061, EMAS)]
ki = lengan(1, (.36, .0, .68), (.30, -.14, .55))
for x, y, z, r in [(.235, 0, .90, .070), (.29, -.02, .875, .055), (.25, -.06, .88, .055), (.25, .06, .88, .055), (.19, .0, .915, .05)]: ki.append(bola((x, y, z), r, AWAN2, seg=16))
kiri = gabung('LenganKiri', ki, (.215, 0, .83))
T = Vector((-.40, -.17, .66)); ka = lengan(-1, (-.36, -.01, .66), T)
for x, y, z, r in [(-.235, 0, .90, .070), (-.29, -.02, .875, .055), (-.25, -.06, .88, .055), (-.25, .06, .88, .055), (-.19, .0, .915, .05)]: ka.append(bola((x, y, z), r, AWAN2, seg=16))
# tombak petir bermata dua
ka += [tabung(T+Vector((0, 0, -.56)), T+Vector((0, 0, .58)), .017, .017, KAYU, 14), bola(T+Vector((0, 0, -.57)), (.028, .028, .04), EMAS), putar([(0, 0), (.030, 0), (.045, .03), (.026, .06), (.040, .09), (0, .10)], EMAS, T+Vector((0, 0, .53)), 24)]
kilat = [(0, 0), (.055, .10), (.030, .11), (.085, .22), (.055, .225), (.085, .37), (.012, .20), (.040, .195), (-.012, .09)]
ka += [pelat([(x+.012, z) for x, z in kilat], .024, PETIR, T+Vector((0, 0, .61))), pelat([(-x-.012, z*.82) for x, z in reversed(kilat)], .024, PETIR, T+Vector((0, 0, .61)))]
for z in (-.12, .12, .36): ka.append(donat(T+Vector((0, 0, z)), .019, .007, EMAS))
kanan = gabung('LenganKanan', ka, (-.215, 0, .83))

# ---------- awan pijakan ----------
c = []
for i in range(40):
    a = i*2.399; r = .40*math.sqrt(i/40); c.append(bola((r*math.cos(a)*1.1, r*math.sin(a), -.09-.05*random.random()-r*.05), random.uniform(.085, .135)*(1.15-r*.6), AWAN if i % 3 else AWAN2, seg=16))
awan = gabung('AwanPijakan', c, (0, 0, 0))

# ---------- pratinjau & ekspor ----------
akar = bpy.data.objects.new('Guntara', None); bpy.context.collection.objects.link(akar)
for o in (badan, kepala, kiri, kanan, awan): o.parent = akar
print('SEGITIGA', sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in (badan, kepala, kiri, kanan, awan)))
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=PROJ+'/Assets/Model/Guntara.fbx', use_selection=True, object_types={'EMPTY', 'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', path_mode='STRIP')
sc = bpy.context.scene; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.55, .62, .72, 1)
for p, e in (((-2, -3, 4), 260), ((3, -1, 2), 90)):
    l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.size = 2; o = bpy.data.objects.new('l', l); o.location = p; o.rotation_euler = (Vector((0, 0, .7))-Vector(p)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 60
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in type(sc.render).bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
sc.render.resolution_x, sc.render.resolution_y = 640, 800; sc.view_settings.view_transform = 'Standard'
for i, p in enumerate([(0, -4, 1.1), (-2.4, -3, 1.8), (2.2, 3.2, 1.6)]):
    cam.location = p; cam.rotation_euler = (Vector((0, 0, .74))-Vector(p)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = PREV.replace('.png', f'_{i}.png'); bpy.ops.render.render(write_still=True)
