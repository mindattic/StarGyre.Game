"""The game's rocks (RSG-T350) and pieces (RSG-T351), cut down from the ones generated for it to what a stage can hold hundreds of.

Run by Blender (3.3 or later):
    blender -b --python tools/make_rocks.py -- R:/Assets Assets/Resources/Rocks/rocks.bytes [sheet.png]
    blender -b --python tools/make_rocks.py -- R:/Assets Assets/Resources/Rocks/pieces.bytes [sheet.png]

Sources: our own Meshy sets of rocks, each a model holding many separate stones, under the assets folder:
Meshy-*Rock*/ and Generated/Meshy/StarGyre/rock_*/ (made by Auto.MeshyNav from tools/meshy/jobs.json). Nobody else's rocks are used.
Every rock is welded, closed, brought to a round-ish shape about its own middle, no part of it more than 1 away, and kept at three weights.
pieces.bytes takes the other sets, and the cliffs: each piece stands on its own foot at 0, its true shape kept, its longest side 1.
File: int32 count; for each: its set's name (a length byte, then ascii), int32 weights; for each weight: int32 points, int32 corners, points as int16 x y z (32767 = 1), corners as uint16.
"""
import bpy, bmesh, sys, os, glob, struct, math
from mathutils import Vector

args = sys.argv[sys.argv.index('--') + 1:]
root, out, sheet = args[0], args[1], args[2] if len(args) > 2 else None
PIECES = 'pieces' in os.path.basename(out)
WEIGHTS = (4200, 1300, 320) if PIECES else (1400, 420, 120)


def load(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    (bpy.ops.import_scene.fbx if path.lower().endswith('.fbx') else bpy.ops.import_scene.gltf)(filepath=path)
    got = []
    for o in bpy.context.scene.objects:
        if o.type != 'MESH' or any('_LOD%d' % k in o.name for k in range(1, 6)): continue
        b = bmesh.new(); b.from_mesh(o.data); b.transform(o.matrix_world)
        got.append((o.name, b))
    return got


def pieces(b):
    """Its separate rocks: parts that stand well inside one another count as one."""
    b.verts.ensure_lookup_table()
    seen, parts = [False] * len(b.verts), []
    for v in b.verts:
        if seen[v.index]: continue
        seen[v.index] = True
        stack, part = [v], []
        while stack:
            q = stack.pop(); part.append(q.index)
            for e in q.link_edges:
                w = e.other_vert(q)
                if not seen[w.index]: seen[w.index] = True; stack.append(w)
        lo = Vector([min(b.verts[i].co[a] for i in part) for a in range(3)]); hi = Vector([max(b.verts[i].co[a] for i in part) for a in range(3)])
        parts.append([part, lo, hi])
    def size(lo, hi): d = hi - lo; return max(d.x, 0) * max(d.y, 0) * max(d.z, 0) if min(d) > 0 else 0
    parts.sort(key=lambda p: -len(p[0]))
    done = []
    for p in parts:
        for q in done:
            lo = Vector(map(max, p[1], q[1])); hi = Vector(map(min, p[2], q[2]))
            if size(lo, hi) > 0.3 * size(p[1], p[2]):
                q[0] += p[0]; q[1] = Vector(map(min, p[1], q[1])); q[2] = Vector(map(max, p[2], q[2])); break
        else: done.append(p)
    return [p[0] for p in done if len(p[0]) > 300]


def cut(b, keep):
    keep = set(keep); c = b.copy(); c.verts.ensure_lookup_table()
    bmesh.ops.delete(c, geom=[v for v in c.verts if v.index not in keep], context='VERTS')
    return c


def shape(b):
    span = max((Vector([max(v.co[a] for v in b.verts) for a in range(3)]) - Vector([min(v.co[a] for v in b.verts) for a in range(3)])))
    bmesh.ops.remove_doubles(b, verts=b.verts, dist=span * 1e-4)
    bmesh.ops.holes_fill(b, edges=[e for e in b.edges if e.is_boundary], sides=0)
    bmesh.ops.triangulate(b, faces=b.faces)
    bmesh.ops.recalc_face_normals(b, faces=b.faces)
    lo = Vector([min(v.co[a] for v in b.verts) for a in range(3)]); hi = Vector([max(v.co[a] for v in b.verts) for a in range(3)])
    half, mid = (hi - lo) / 2, (hi + lo) / 2
    g = (half.x * half.y * half.z) ** (1 / 3)
    for v in b.verts: v.co = Vector([(v.co[a] - mid[a]) / half[a] * (half[a] / g) ** 0.7 for a in range(3)])
    far = max(v.co.length for v in b.verts)
    for v in b.verts: v.co /= far


def stand(b):
    span = max(max(v.co[a] for v in b.verts) - min(v.co[a] for v in b.verts) for a in range(3))
    bmesh.ops.remove_doubles(b, verts=b.verts, dist=span * 1e-4)
    bmesh.ops.triangulate(b, faces=b.faces)
    lo = Vector([min(v.co[a] for v in b.verts) for a in range(3)]); hi = Vector([max(v.co[a] for v in b.verts) for a in range(3)])
    foot = [v.co for v in b.verts if v.co.z < lo.z + 0.12 * (hi.z - lo.z)]
    at = sum(foot, Vector()) / len(foot); at.z = lo.z
    for v in b.verts: v.co = (v.co - at) / max(hi - lo)
    far = max(max(abs(x) for x in v.co) for v in b.verts)
    if far > 1:
        for v in b.verts: v.co /= far


def weigh(b, most):
    me = bpy.data.meshes.new('r'); b.to_mesh(me); o = bpy.data.objects.new('r', me); bpy.context.scene.collection.objects.link(o)
    d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1.0, most / max(1, len(me.polygons)))
    e = o.modifiers.new('e', 'EDGE_SPLIT'); e.split_angle = math.radians(38)
    n = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); n.calc_loop_triangles()
    # Blender's z is up and it is right-handed; the game's y is up and it is left-handed.
    points = [(max(-1, min(1, v.co.x)), max(-1, min(1, v.co.z)), max(-1, min(1, v.co.y))) for v in n.vertices]
    corners = [i for t in n.loop_triangles for i in (t.vertices[0], t.vertices[2], t.vertices[1])]
    bpy.data.objects.remove(o)
    return points, corners


rocks, names = [], []
here = sorted(glob.glob(os.path.join(root, 'Generated/Meshy/StarGyre/*', '*.glb')))
def rock(f): return os.path.basename(f).startswith('rock_') and 'cliff' not in f
files = [f for f in here if not rock(f)] if PIECES else sorted(glob.glob(os.path.join(root, 'Meshy-*Rock*', '*.glb'))) + [f for f in here if rock(f)]
for f in files:
    kind = os.path.basename(f)[:-4].replace('rock_', '') if f in here else 'canyon'
    for name, b in load(f):
        bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5); b.verts.index_update()
        for g in ([[v.index for v in b.verts]] if kind in ('escapement', 'bearing_wreck') else pieces(b)):
            c = cut(b, g); (stand if PIECES else shape)(c)
            if PIECES and len(c.verts) < 700: continue
            made = [weigh(c, w) for w in WEIGHTS]
            rocks.append(made); names.append(kind); print('ROCK', len(rocks) - 1, kind, [len(m[1]) // 3 for m in made], [len(m[0]) for m in made])

os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
with open(out, 'wb') as w:
    w.write(struct.pack('<i', len(rocks)))
    for kind, made in zip(names, rocks):
        w.write(struct.pack('<B', len(kind)) + kind.encode() + struct.pack('<i', len(made)))
        for p, c in made:
            w.write(struct.pack('<ii', len(p), len(c)))
            for q in p: w.write(struct.pack('<hhh', *(int(round(x * 32767)) for x in q)))
            w.write(struct.pack('<%dH' % len(c), *c))
print('WROTE', len(rocks), os.path.getsize(out), 'bytes')

if sheet:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene; wide = 20
    for i, made in enumerate(rocks):
        for k in range(1):
            p, c = made[0]
            me = bpy.data.meshes.new('s'); me.from_pydata([(x, z, y) for x, y, z in p], [], [(c[t], c[t + 2], c[t + 1]) for t in range(0, len(c), 3)]); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
            o = bpy.data.objects.new('s', me); s.collection.objects.link(o); o.location = (i % wide * 2.3, 0, -(i // wide) * 2.1)
    rows = (len(rocks) + wide - 1) // wide
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(wide * 2.3, rows * 2.1 * 1.6); s.collection.objects.link(cam); s.camera = cam
    cam.location = ((wide - 1) * 1.15, -40, -(rows - 1) * 1.05); cam.rotation_euler = (math.radians(90), 0, 0)
    s.render.engine = 'BLENDER_WORKBENCH'; s.display.shading.light = 'STUDIO'; s.display.shading.show_cavity = True; s.display.shading.show_shadows = True
    s.render.resolution_x = 2000; s.render.resolution_y = 1400; s.render.filepath = os.path.abspath(sheet); bpy.ops.render.render(write_still=True)
