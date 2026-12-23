"""Offline test of skinned glove and bottle against the actual cockpit (NumPy/SciPy)."""
import os
import numpy as np
from scipy.spatial import cKDTree

f=open(os.environ["CYCLING_SCAN"],"rb")
def integer(): return int.from_bytes(f.read(4),"little")
def read(n=1,dtype="<f4"): return np.fromfile(f,dtype=dtype,count=integer()*n).reshape(-1,n)
tri=read(3).reshape(-1,3,3)
tri=tri[tri[:,:,0].max(axis=1)>.02]
# Subdivide the control surfaces until no edge exceeds 3 mm.
parts=[]
while len(tri):
    small=(np.linalg.norm(tri-np.roll(tri,1,axis=1),axis=2).max(axis=1)<.003)
    parts.append(tri[small].reshape(-1,3))
    a,b,c=tri[~small].transpose(1,0,2)
    x,y,z=(a+b)/2,(b+c)/2,(c+a)/2
    tri=np.concatenate([np.stack(p,axis=1) for p in [(a,x,z),(b,y,x),(c,z,y),(x,y,z)]])
tree=cKDTree(np.unique(np.concatenate(parts),axis=0))
base=read(3)
ids=read(1,"<i4").reshape(-1,4)
wt=read().reshape(-1,4)
n,absolute=integer(),integer()
delta=np.stack([read(3) for _ in range(n)])
if absolute: delta-=base
use=base[:,0]>0
base,ids,wt,delta=base[use],ids[use],wt[use],delta[:,use]
nb=integer()
frames=np.fromfile(f,dtype="<f4").reshape(-1,n+12*(nb+1))
def gap(points):
    d,_=tree.query(points,distance_upper_bound=.012 if len(points)>100 else .09)
    return min(d.min(),.012 if len(points)>100 else .09)*1000
# Interior probes of the right brake hood. A hand wrapped around the
# surface may be close to it, but should not cross its solid core.
def hood(v):
    x,y,r=v.T*1000
    z=-r
    sample=(z>480)&(z<535)&(y>901)&(y<928)
    centre=np.interp(z,[477,494,514,527,537],[185,191,194,194,193])
    return np.count_nonzero(sample & (np.abs(x-centre)<9))
# Probe the tape centre line and the lever, in mm (controls.mjs).
def axis(points):
    p=np.asarray(points)
    return cKDTree(np.concatenate([np.linspace(a,b,24) for a,b in zip(p,p[1:])]))
bend=axis([[193,881,-498],[194,858,-503],[195,835,-498],[196,815,-484],
           [197,801,-462],[198,793,-438],[198,790,-423],[198,788,-407]])
blade=axis([[203,870,-548],[207,845,-539],[210,827,-533],[212,818,-532]])
grips=len(frames)==1120
tape=[]
penetrations=[]
dist=[]
for frame in frames:
    bones=frame[n:].reshape(-1,4,3)
    v=base+np.einsum("i,ijk->jk",frame[:n],delta)
    mat=np.einsum("ij,ijkl->ikl",wt,bones[ids])
    world=np.einsum("ij,ijk->ik",v,mat[:,:3])+mat[:,3]
    penetrations.append(hood(world))
    if grips:
        if 675<len(penetrations):
            tape.append(bend.query(world*1000)[0].min())
        if len(penetrations)%280==0:
            points=world*1000
            d,j=bend.query(points)
            lever=blade.query(points[base[:,2]<-.545])[0].min()
            pose=len(penetrations)//280
            print(("hood","top","hook","tail")[pose-1],"contact mm",round(gap(world),2),
                  "tape axis mm",round(d.min(),2),"index to blade axis mm",round(lever,2))
            assert gap(world)<1
            if pose>=3: assert d.min()>12
            if pose==3: assert 5<lever<10
            if pose==4: assert lever>30
        continue
    b=bones[-1]
    core=b[3]+np.linspace(-.09,.09,21)[:,None]*b[1]
    dist.append((gap(world),gap(core)-36,gap(b[3:]+b[1]*.123)-9))
if grips:
    print("min tape axis mm",min(tape),"max hood core count",max(penetrations))
    assert min(tape)>13 and not any(penetrations)
    raise SystemExit
dist=np.array(dist)
for lo,hi in [(0,13),(13,42),(42,92),(92,130),(130,218),(218,310),(310,336),(336,350)]:
    sample=dist[lo:hi]
    print(lo,hi,"glove/bar, bottle/bar, nozzle/bar mm",sample.min(axis=0).round(1),"frames",lo+sample.argmin(axis=0))
# The fingers start and end wrapped around the hoods. Evaluate free
# transport separately, including the descent behind the brake lever.
print("hood core",penetrations[:15],penetrations[-15:])
print("glove frames near controls",np.where(dist[:,0]<3)[0])
assert len(frames)==350
assert not any(penetrations)
assert dist[13:334,0].min()>6
assert dist[:,1:].min()>4
