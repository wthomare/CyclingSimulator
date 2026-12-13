"""Optional art check. Sample rigid shoes and lacquered chainstays in rig space (mm)."""
import json
from pathlib import Path
import struct
import numpy as np
from scipy.spatial import cKDTree

GAME = Path(__file__).resolve().parents[3] / 'src/Game'


def triangles(file, name, materials):
    # Both local generators write packed float positions and uint16 indices.
    data = (GAME / file).read_bytes()
    size = struct.unpack_from('<I', data, 12)[0]
    doc = json.loads(data[20:20+size])

    def read(index, dtype, width):
        acc = doc['accessors'][index]
        view = doc['bufferViews'][acc['bufferView']]
        start = 28 + size + view.get('byteOffset', 0) + acc.get('byteOffset', 0)
        return np.frombuffer(data, dtype, count=acc['count']*width, offset=start)

    mesh = next(m for m in doc['meshes'] if m['name'] == name)
    parts = []
    for part in mesh['primitives']:
        if doc['materials'][part['material']]['name'] in materials:
            vertices = read(part['attributes']['POSITION'], '<f4', 3).reshape(-1, 3)
            faces = read(part['indices'], '<u2', 1).reshape(-1, 3)
            parts.append(vertices[faces]*1000)
    return np.concatenate(parts)


def sample(faces, n):
    a,b,c = faces.transpose(1,0,2)
    return np.vstack([a+(b-a)*i/n+(c-a)*j/n for i in range(n+1) for j in range(n+1-i)])


def rotate(angle):
    c,s = np.cos(angle),np.sin(angle)
    return np.array([[1,0,0],[0,c,s],[0,-s,c]])


def verify():
    frame = triangles('bike/aero_assembly.glb', 'Chassis', {'lacquer'})
    stays = frame[(frame[:,:,2].max(1)>120) & (frame[:,:,1].min(1)<420)]
    tree = cKDTree(sample(stays, 12))
    shoe = sample(triangles('rider/peloton.glb', 'RoadLower',
                  {'Microfibre shoe upper', 'Exposed carbon shoe sole'}), 2)
    # Recreate the local shoe coordinates from rest_pose and sample the
    # pitch prescribed by pedal_pose in rider/build.py, every two degrees.
    for side in (-1,1):
        ankle = [side*105, 1005-417*1.75, 148+417*(-.6+np.sqrt(1-.95**2))]
        local = (shoe[shoe[:,0]*side>0]-ankle) @ rotate(.045) + [0,77,105]
        heel = local[local[:,2]>65]
        nearest = np.inf
        for angle in np.linspace(0, 2*np.pi, 180, endpoint=False):
            pedal = [side*105, 310+side*172.5*np.cos(angle), -side*172.5*np.sin(angle)]
            points = heel @ rotate(side*.095*np.sin(angle)-.045) + pedal
            # Only query samples inside the rear triangle's vertical range.
            nearby = points[(points[:,2]>160) & (points[:,1]>275) & (points[:,1]<430)]
            if nearby.size:
                nearest = min(nearest, tree.query(nearby)[0].min())
        print(f'Heel {side:+d} sampled clearance {nearest:.2f} mm')
        if not np.isfinite(nearest) or nearest < 4:
            raise ValueError('Check heel and chainstay clearance')


if __name__ == '__main__':
    verify()
