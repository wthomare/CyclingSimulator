"""Bake repeating wall irradiance. Metres, linear RGB, offline only."""
from pathlib import Path
import struct
import zlib
import numpy as np

# Five metre high storey facing the street, six recessed ceiling luminaires.
height, width = 256, 1024
v, u = np.indices((height, width), dtype=np.float32)
x, y = ((u+.5)/width-.5)*26, (1-(v+.5)/height)*5
light = np.zeros((height,width,3), dtype=np.float32)
for i in range(-5,6):
    dx = x - i*2.35
    for z, h, flux in [(.65,4.35,[.38,.26,.14]), (1.1,.24,[.026,.127,.23])]:
        sq = dx**2 + (y-h)**2 + z*z
        light += (z / (sq*np.sqrt(sq)))[...,None]*np.array(flux)
    # Approximate bounced light from the recessed shop window.
    if i%4:
        light += np.exp(-.7*dx**2-.74*(y-1.85)**2)[...,None]*[.21,.078,.024]
joint = np.abs((x+1.175)%2.35-1.175)
ao = (1-.76*np.exp(-10*np.abs(joint-.98)))*(1-.82*np.exp(-5*np.minimum(y,5-y)))
pixels = np.uint8(np.clip(light*ao[...,None],0,1)*255+.5)
assert np.isfinite(light).all() and pixels.max()>120
def chunk(tag, data):
    return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data))
output = Path(__file__).resolve().parents[3] / 'src/Game/neopolis/arcade.png'
raw = b''.join(b'\0'+row.tobytes() for row in pixels)
output.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',width,height,8,2,0,0,0))
                   +chunk(b'IDAT',zlib.compress(raw,9))+chunk(b'IEND',b''))
