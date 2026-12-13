"""Build the valleys and their four outer loops from the stable 0.4.0 atlas, offline."""
from pathlib import Path
import math
import hashlib
import struct
import bisect

# Each sector connects two consecutive passes through a valley hub. Local coordinates in km.
# Cubic splines approach the hub from four different bearings.
loops = [
 [(2.4,2.4),(2.3,4.0),(1.4,5.3),(1.9,7.6),(3.8,9.3),(5.4,9.7),(6.1,8.4),
  (5.2,7.1),(5.9,6.1),(7.7,6.1),(9.7,5.3),(10,3.8),(9.1,2.0),(7.1,1.5),(5.5,2.3),(3.9,2.5),(2.4,2.4)],
 [(2.4,2.4),(3.6,2.05),(5.5,2.1),(7.6,1.55),(9.4,2.4),(10.1,4.1),(9.6,5.6),
  (10.8,7.2),(10.3,8.9),(8.2,8.7),(6.7,7.4),(5.3,7.6),(4.5,6.0),(5.0,4.3),(3.4,3.5),(2.4,2.4)],
 [(2.4,2.4),(3.8,2.45),(5.5,1.65),(6.6,2.1),(8.8,2.1),(10.4,4.4),(9.3,5.4),
  (7.5,4.9),(6.6,5.7),(8.1,7.3),(7.7,8.9),(5.9,9.7),(4.9,8.3),(3.4,8.2),(2.1,6.7),(2.8,4.8),(2.4,2.4)],
 [(2.4,2.4),(3.9,2.2),(5.0,1.55),(7.2,1.5),(8.6,3.1),(8.0,4.2),(6.0,4.9),
  (6.7,6.1),(8.8,6.6),(9.7,8.4),(8.6,9.4),(6.3,8.7),(4.1,9.3),(2.6,8.1),(1.8,6.3),(2.6,4.2),(2.4,2.4)]]
# Bumps are defined by the beginning and end as a fraction of length, and relief in metres.
profiles=[
 [],
 [(i/8,(i+1)/8,h) for i,h in enumerate([26,38,12,22,44,21,30,17])],
 [(.02,.14,67),(.20,.35,96),(.43,.58,72),(.68,.81,88),(.86,.99,49)],
 [(.15,.23,18),(.30,.46,110),(.53,.69,69),(.78,.93,55)]]
reliefs=[(0,0),(26,16),(62,44),(15,56)]
base=Path('src/Core/atlas-v1.bin').read_bytes()
assert hashlib.sha256(base).hexdigest()=='a147ade711fbed3e18902e005141830f0be679d023d688d52e455d722f811a9b'
pack=bytearray(base)
pack[:4]=b'CS05'

def spline(controls):
    p=[complex(x,z)*1000 for x,z in controls]
    p=[2*p[0]-p[1]]+p+[2*p[-1]-p[-2]]
    result=[]
    for a,b,c,d in zip(p,p[1:],p[2:],p[3:]):
        steps=math.ceil(abs(c-b)/3)
        for k in range(steps):
            t=k/steps
            result.append(b+.5*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a))))
    return result+[p[-2]]

def lengths(points):
    ds=[0]
    for a,b in zip(points,points[1:]):
        ds.append(ds[-1]+abs(b-a))
    return ds

def bake(i,line,hills):
    path=[v*(-1j)**i for v in spline(line)]
    ds=lengths(path)
    def altitude(s):
        u=(s-35)/(ds[-1]-70)
        if callable(hills): return hills(max(0,min(1,u)))
        return sum(h*math.sin(math.pi*(u-a)/(b-a))**2 for a,b,h in hills if a<u<b)
    z=[altitude(s) for s in ds]
    s=[0]
    for j in range(1,len(path)):
        s.append(s[-1]+math.hypot(ds[j]-ds[j-1],z[j]-z[j-1]))
    count=math.ceil(s[-1]/2)
    pack.extend(struct.pack('<Iddd',count,s[-1],0,0))
    def sample(m):
        j=min(len(s)-2,bisect.bisect_right(s,m)-1)
        u=(m-s[j])/(s[j+1]-s[j])
        return path[j]*(1-u)+path[j+1]*u,z[j]*(1-u)+z[j+1]*u
    rows=[sample(k*s[-1]/count) for k in range(count+1)]
    for k,(xy,h) in enumerate(rows):
        v=rows[min(count,k+1)][0]-rows[max(0,k-1)][0]
        side=v*1j/abs(v)
        pack.extend(struct.pack('<5f',xy.real,xy.imag,h,side.real,side.imag))
    grades=[(b[1]-a[1])*100/abs(b[0]-a[0]) for a,b in zip(rows,rows[1:])]
    print(i,round(s[-1],2),round(sum(max(0,b-a) for a,b in zip(z,z[1:]))),round(max(grades),2))

for i,loop in enumerate(loops):
    first=[(0,1.5),(.48,1.98),(1.12,2.05),(1.75,2.36),(2.4,2.4)]
    last=[(2.4,2.4),(2.15,1.79),(2.04,1.24),(2.0,.55),(1.5,0)]
    if i==1:
        first=[(0,1.5),(.36,1.82),(.85,1.91),(1.6,2.08),(2.4,2.4)]
        last=[(2.4,2.4),(2.48,1.53),(2.17,.77),(1.5,0)]
    if i==2:
        first=[(0,1.5),(.45,1.9),(.93,1.95),(1.52,2.32),(2.4,2.4)]
    bake(i,first,[(0,1,reliefs[i][0])])
    bake(i,last,[(0,1,reliefs[i][1])])
    bake(i,loop,profiles[i])
Path('src/Core/atlas-v2.bin').write_bytes(pack)
print(hashlib.sha256(pack).hexdigest().upper())

# Outer districts. Every previous station and exit number stays stable.
pack=bytearray(b'CS15')
hub=(2.4,2.4)
outer=[
 [hub,(2.96,3.55),(3.3,5.6),(5.1,8.2),(6.4,10.6),(7.7,12.4),(9.8,13.3),
  (12.7,13.1),(14.6,11.4),(14.4,9.3),(12.2,8.2),(11.3,6.1),(9.5,4.0),(6.1,3.4),(3.65,2.95),hub],
 [hub,(3.6,3.05),(4.9,5.4),(5.5,8.4),(4.1,11.1),(4.8,13.1),(7.2,13.6),
  (8.3,11.8),(10.1,11.1),(12.1,12.2),(13.7,10.7),(12.8,8.4),(11.1,7.8),(10.2,6),
  (8.1,4.6),(5.8,3.4),(3.6,2.48),hub],
 [hub,(3.43,3.64),(4.4,5.4),(4.9,7.8),(6.8,9.4),(7.8,12.6),(10.1,14.4),
  (12.5,14.1),(13.5,12.4),(12.8,10.7),(10.7,11.4),(9.9,10.1),(11.6,8.7),
  (10.4,7.3),(8.2,7.1),(7.1,5.6),(4.9,3.3),(3.4,2.89),hub],
 [hub,(3.12,3.38),(5.5,5.1),(7.3,8.5),(7.1,10.6),(8.1,12.1),(10.4,12.5),
  (11.4,10.9),(13.7,10.1),(14.3,8.2),(13.4,6.4),(11.5,5.5),(10.9,4.1),
  (9.1,3.1),(7.3,3.9),(5.7,3.6),(3.7,2.69),hub]]
for i,line in enumerate(outer):
    deck=[110,140,170,125][i]
    bumps=[[],[(.08+.07*j,.15+.07*j,h) for j,h in enumerate([32,23,41,38,16,55,29,46,19,44,31,25])],
           [(.12,.49,635),(.49,.81,428)],
           [(.12,.26,124),(.31,.52,307),(.61,.74,148),(.76,.89,95)]][i]
    def relief(u):
        rise=min(1.,u/.16,(1-u)/.16)
        height=deck*(.5-.5*math.cos(math.pi*rise))
        for start,end,gain in bumps:
            if start<u<end: height+=gain*math.sin(math.pi*(u-start)/(end-start))**2
        return height
    before=len(pack)
    bake(i,line,relief)
    assert struct.unpack_from('<I',pack,before)[0]<=20000
Path('src/Core/atlas-v3.bin').write_bytes(pack)
print(hashlib.sha256(pack).hexdigest().upper())
