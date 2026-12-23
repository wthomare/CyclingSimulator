"""Offline Blender 4.3 production. Run with bpy==4.3.0 and numpy==1.26.4."""
from pathlib import Path
import math
import bpy
import numpy as np

root = Path(__file__).resolve().parents[3]
out = root / 'src/Game/neopolis'
bpy.ops.wm.read_factory_settings(use_empty=True)

# Glass, interior luminance, warm/cold offices and frame relief in one 2K atlas.
rng = np.random.default_rng(42)
y, x = np.indices((2048, 2048), dtype=np.float32)
u, v = x % 32, y % 64
room = (y // 64 * 32 + x // 64).astype(int)
frame = (u < 2) | (v < 5) | (v > 51) | (v == 39)
shade = rng.uniform(0, 40, 1024)[room]
light = (rng.random(1024)[room] > .57) * rng.uniform(.14, 1, 1024)[room]
blinds = np.where(v < shade, .38 + .22 * (v % 4 < 2), 1)
pixels = np.stack([np.where(frame, .05, light * blinds * (.6 + .4 * v/64)),
                   rng.random(1024)[room], np.where(frame, .06, .46 + .25 * u/32),
                   np.ones_like(x)], axis=-1).astype('f')
image = bpy.data.images.new("Offices", width=2048, height=2048, alpha=False)
image.colorspace_settings.name = 'Non-Color'
image.pixels.foreach_set(pixels.ravel())
image.filepath_raw = str(out / 'offices.png')
image.file_format = 'PNG'
image.save()

# Chamfered floor plans. UV.x selects glass, alloy, strip, crown or roof beacon.
for index in range(6):
    verts, faces, tags = [], [], []

    def block(cx, cy, bottom, top, w, d, tag=0, chamfer=.11, taper=1):
        a = len(verts)
        for z, k in [(bottom, 1), (top, taper)]:
            for i, j in [(-1+chamfer,-1),(1-chamfer,-1),(1,-1+chamfer),(1,1-chamfer),
                         (1-chamfer,1),(-1+chamfer,1),(-1,1-chamfer),(-1,-1+chamfer)]:
                verts.append((cx+i*w*k/2, cy+j*d*k/2, z))
        for i in range(8):
            j = (i+1)%8
            faces.append((a+i,a+j,a+j+8,a+i+8))
            tags.append(tag if tag or i%2==0 else 1)
        faces.extend([tuple(range(a+7,a-1,-1)),tuple(range(a+8,a+16))])
        tags.extend([tag or 1]*2)

    if index == 0:
        block(0,0,-68,88,26,24)
        block(0,0,88,112,20,19)
        for i in range(5):
            block(0,0,89+i*1.1,89.35+i*1.1,22,21,2 if i==0 else 1)
        for s in (-1,1):
            block(s*12,0,-60,99,2.4,15,1)
            block(s*13.23,0,14,99,.12,.43,2)
        block(0,0,111,113,21,20,2)
        block(0,0,113,145,.7,.7,1,taper=.2)
        block(0,0,145,145.5,.5,.5,4)
    elif index == 1:
        for i in range(4):
            w = 32-i*4
            z = -64+i*42
            block(i*1.5,0,z,z+42,w,w*.86,0,.37)
            block(i*1.5,0,z+40,z+42,w+.6,w*.86+.6,1,.37)
            block(i*1.5,0,z+39.6,z+40,w+.3,w*.86+.3,3,.37)
        for i in range(3):
            block(4.5,0,104+i*2,105+i*2,17-i*2,15-i*2,1)
    elif index == 2:
        for s in (-1,1):
            block(s*8,0,-65,114+s*16,13,24,0,.18)
            block(s*8,0,114+s*16,115+s*16,13,24,2)
            for i in range(4):
                block(s*(4+i*2.7),0,-60,114+s*16,.45,24.5,1)
        for z in range(-48,96,24):
            block(0,0,z,z+8,11,14,0)
            block(0,0,z,z+.45,11,14.4,2)
    elif index == 3:
        # Revolved observatory with stacked inhabited drums and suspended crowns.
        def drum(z, h, radius, upper, tag, count=20):
            first = len(verts)
            for level, r in [(z,radius),(z+h,upper)]:
                for i in range(count):
                    a = math.tau*i/count
                    verts.append((r*math.cos(a),r*math.sin(a),level))
            for i in range(count):
                a, b = first+i, first+(i+1)%count
                faces.append((a,b,b+count,a+count))
                tags.append(tag if tag else (1 if i%5==0 else 0))
            faces.extend([tuple(reversed(range(first,first+count))),tuple(range(first+count,first+2*count))])
            tags.extend([1,1])
        drum(-64,181,9,7,0)
        for z,r in [(-14,14),(12,15),(42,12),(75,14),(108,16)]:
            drum(z,4,8,r,1)
            drum(z+4,8,r,r-.6,0)
            drum(z+12,.58,r+.28,r+.28,2)
            drum(z+12.6,1,r,r-1,1)
        drum(117,9,6,3,1)
        drum(126,17,.6,.18,2,8)
    elif index == 4:
        # Rotating offset office plates around a continuous concrete core.
        block(0,0,-66,124,11,11,1)
        for i in range(14):
            z=-60+13*i
            start=len(verts)
            block(0,0,z,z+12.5,26,17,0,.24)
            block(0,0,z+12.5,z+13,26.8,17.8,3 if i%3==0 else 1,.24)
            a=i*.185
            for k in range(start,len(verts)):
                x,y,h=verts[k]
                verts[k]=(x*math.cos(a)-y*math.sin(a),x*math.sin(a)+y*math.cos(a),h)
    else:
        # Two tapering blades with high sky gardens between them.
        for side in (-1,1):
            block(9*side,0,-65,127,11,21,0,.18,.66)
            block(9*side,0,127,131,7.3,14,3)
            for j in range(4):
                block(9*side,(-6+4*j),-64,134+j*3,8,.35,1)
                block(13*side,-6+4*j,0,132+j*3,.21,.23,2)
        for z in [-22,13,51,96]:
            block(0,0,z,z+7,15,12,0)
            block(0,0,z+7,z+8,18,14,1)
            block(0,0,z-.35,z,17,13,3)
    mesh = bpy.data.meshes.new("Spire")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    uv = mesh.uv_layers.new()
    for poly, tag in zip(mesh.polygons, tags):
        for loop in poly.loop_indices:
            uv.data[loop].uv = (tag*.125, .5)
    obj = bpy.data.objects.new("Spire"+str(index), mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.wm.obj_export(filepath=str(out / f'spire{index}.obj'), export_selected_objects=True,
                          export_materials=False, export_triangulated_mesh=True)
    obj.location.x = (index+1)*45
# Geometry Nodes scatters low-poly leaf clusters on the tips of a branched crown.
bpy.ops.object.select_all(action='DESELECT')
buds = []
for k in range(10):
    angle = k*2.39996
    spread = .45 + .11*k
    center = (math.cos(angle)*spread, math.sin(angle)*spread, 2.85-.1*k)
    for _ in range(29):
        buds.append(tuple(rng.normal(center, (.38,.38,.21))))
mesh = bpy.data.meshes.new("Buds")
mesh.from_pydata(buds, [], [])
tree = bpy.data.objects.new("Canopy", mesh)
bpy.context.collection.objects.link(tree)
tree.select_set(True)
bpy.context.view_layer.objects.active = tree
group = bpy.data.node_groups.new('Crown distribution', 'GeometryNodeTree')
for direction in ['INPUT','OUTPUT']:
    group.interface.new_socket(name="Geometry", in_out=direction, socket_type='NodeSocketGeometry')
src = group.nodes.new('NodeGroupInput')
leaf = group.nodes.new('GeometryNodeMeshIcoSphere')
leaf.inputs['Radius'].default_value = .29
leaf.inputs['Subdivisions'].default_value = 1
instances = group.nodes.new('GeometryNodeInstanceOnPoints')
instances.inputs['Scale'].default_value = (1.3,1,.62)
realize = group.nodes.new('GeometryNodeRealizeInstances')
dst = group.nodes.new('NodeGroupOutput')
for i, node in enumerate([src,leaf,instances,realize,dst]):
    node.location = (i*230,0)
group.links.new(src.outputs[0], instances.inputs['Points'])
group.links.new(leaf.outputs[0], instances.inputs['Instance'])
group.links.new(instances.outputs[0], realize.inputs[0])
group.links.new(realize.outputs[0], dst.inputs[0])
tree.modifiers.new('Leaves','NODES').node_group = group
bpy.ops.wm.obj_export(filepath=str(out/'canopy.obj'), export_selected_objects=True,
                      export_materials=False, export_triangulated_mesh=True)
bpy.ops.wm.save_as_mainfile(filepath=str(root / 'artifacts/Neopolis-2.2.blend'))
