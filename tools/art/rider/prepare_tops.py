"""Second glove pose in mm. Keep the hood topology for continuous hand transfer."""
from pathlib import Path
import numpy as np
from scipy.ndimage import distance_transform_edt,gaussian_filter,map_coordinates
from scipy.spatial import ConvexHull
import prepare_gloves as source

here=Path(__file__).parent
rows,digits=source.hand(landmarks=True)

# The back stays broad across the knuckles. The thumb opposes the other
# four fingers from the trailing edge of the wing. Reach is positive.
top_rows=[
 (361,125,954,23,29,0),(367,124,951,24,29,0),(378,122,946,24,26,0),
 (393,120,940,25,22,0),(409,117,936,31,20,1),(425,114,934,35,19,1),
 (438,112,933,38,18,1),(450,111,932,39,16.5,1),(462,111,930,37,14,1),
 (470,110,928,32,11,0),(476,109,925,23,7,0),(478,109,925,.3,.3,0)]
top_digits=[]
for i,(x,r) in enumerate([(83,486),(103,484),(123,482),(142,479)]):
    # The little finger starts further back, with a shallower curl.
    tip=4 if i==3 else 0
    size=.89 if i==3 else 1.
    curve=[
        (x+5,934,r-40,9,10,1,0),(x+1,934,r-24,10.2,10,1,.24),
        (x,930,r-12,9.7,9.4,.8,.58),(x-.6,923,r-4,9.,8.3,.57,.82),
        (x-1,915,r-.5,8.5,8.1,.22,1),(x-1,906,r+1,8.7,8.3,0,1),
        (x,897+tip,r-.8,8.1,7.3,-.24,1),(x+1,890+tip,r-5,7.9,7.2,-.68,.74),
        (x+1,886+tip,r-13,7.6,6.6,-.93,.36),(x+2,885+tip,r-20,7.,6.,-1,.05),
        (x+2,885+tip,r-25+tip,5.1,4.6,-1,.05),(x+2,885+tip,r-27+tip,.3,.3,-1,0)]
    top_digits.append([(a+(i-1.5)*.8*k/11,b+(.8,0.,1.,3.)[i]*k/11,
                        c+(0.,-.5,-.5,-1.)[i]*k/11,w*size,h*size,0,y,z)
                       for k,(a,b,c,w,h,y,z) in enumerate(curve)])
top_digits.append([
    (106,937,396,14,13,-1,0,0),(96,929,399,14,12,-1,0,0),
    (89,918,402,12,11,-1,0,0),(85,907,405,11,10,-1,0,0),
    (83,898,408,10,9,-1,-.3,0),(83,892,413,9.4,8,-1,-.5,0),
    (85,887,421,9.1,8,-1,-.65,0),(89,884,430,8.4,7.4,-1,-.75,0),
    (94,885,436,7,6,-1,-.8,0),(98,885,439,.3,.3,-1,-.8,0)])

def sampled(profiles):
    points=[]
    faces=[]
    def emit(fn,n,m):
        start=len(points)
        for k in range(m+1):
            for j in range(n):
                b=start+n*k+j
                points.append(fn(j/n,k/m))
                if not k: continue
                c=start+n*k+(j+1)%n
                faces.extend([(b-n,c-n,b),(c-n,c,b)])
        for k in range(1,n-1):
            a=start+n*m
            faces.append((a,a+k,a+k+1))
            faces.append((start,start+k+1,start+k))
    source.hand(profiles=profiles,emit=emit)
    return np.array(points),np.array(faces)

P,F=sampled((rows,digits))
q,_=sampled((top_rows,top_digits))

# Uncurl the distal joints as each hand clears the bar. Rotate each link
# about the preceding one to preserve phalanx lengths through the arc.
def uncurl(keys,angles):
    a=np.radians(angles)
    loc=np.array(keys,dtype=float)
    for k in range(1,len(loc)):
        c,s=np.cos(a[k]),np.sin(a[k])
        rot=np.array([[c,-s],[s,c]])
        loc[k,1:3]=loc[k-1,1:3]+rot@(np.array(keys[k][1:3])-keys[k-1][1:3])
        loc[k,6:8]=rot@loc[k,6:8]
    return loc.tolist()
loose=[uncurl(keys,[0,0,-12,-23,-29,-38,-54,-64,-81,-90,-97,-100]) for keys in top_digits[:4]]
loose.append(uncurl(top_digits[-1],[0,0,9,16,24,44,66,80,89,95]))
release,_=sampled((top_rows,loose))

# Compress glove padding against the hoods with the distance field of
# the real levers. The aero wing is fitted against its wrapped section.
bar=source.cockpit()
field=gaussian_filter((distance_transform_edt(~bar)-distance_transform_edt(bar))*source.STEP,1.)
def distance(points):
    return map_coordinates(field,((points-source.ORIGIN)/source.STEP).T,order=1,mode='nearest')
edges=np.vstack([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]])
i,j=np.unique(np.vstack((edges,edges[:,::-1])),axis=0).T
def smooth(points):
    return np.stack([np.bincount(i,v) for v in points[j].T],axis=1)/np.bincount(i)[:,None]
for step in range(15):
    d=distance(P)
    if 1<step<12:
        P+=.46*np.clip((4-d)/4,0,1)[:,None]*(smooth(P)-P)
        d=distance(P)
    normal=np.stack([distance(P+v)-distance(P-v) for v in np.eye(3)],axis=1)
    P+=np.maximum(0,.27-d)[:,None]*normal/np.maximum(np.linalg.norm(normal,axis=1)[:,None],.01)

# Intersect the actual wrapped wing with planes normal to the bar span.
# The convex section envelopes its shallow tape relief and tiny seams.
tape=source.cockpit(sections=True)
seg=np.stack([tape,np.roll(tape,1,axis=1)],axis=2).reshape(-1,2,3)
def hull_at(x):
    a,b=seg[(seg[:,0,0]<x)!=(seg[:,1,0]<x)].transpose(1,0,2)
    points=a+(b-a)*((x-a[:,0])/(b[:,0]-a[:,0]))[:,None]
    return ConvexHull(points[:,1:]).equations
hulls={x:hull_at(x+.001) for x in range(80,161)}
def clearance(points):
    result=np.empty(len(points))
    xs=np.clip(np.rint(points[:,0]),80,160)
    for x,planes in hulls.items():
        ids=xs==x
        result[ids]=np.max(points[ids,1:]@planes[:,:2].T+planes[:,2],axis=1)
    return result
for step in range(3):
    d=clearance(q)
    gradient=np.stack([clearance(q+v)-clearance(q-v) for v in np.eye(3)],axis=1)
    q+=np.maximum(0,.12-d)[:,None]*gradient*.5
print('bounds',q.min(axis=0),q.max(axis=0))
# A projected edge can cut through a corner between two clear vertices.
# Bisect both adjacent faces and keep matching indices in the two grips.
for _ in range(6):
    pairs=np.unique(np.sort(np.vstack([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]]),axis=1),axis=0)
    mid=P[pairs].mean(axis=1)
    bad=distance(mid)<-.42
    if not bad.any(): break
    splits={tuple(e):k+len(P) for k,e in enumerate(pairs[bad])}
    centre=mid[bad]
    for step in range(4):
        direction=np.stack([distance(centre+v)-distance(centre-v) for v in np.eye(3)],axis=1)
        centre+=np.maximum(0,.2-distance(centre))[:,None]*direction/np.maximum(np.linalg.norm(direction,axis=1)[:,None],.01)
    P=np.vstack([P,centre])
    q=np.vstack([q,q[pairs[bad]].mean(axis=1)])
    release=np.vstack([release,release[pairs[bad]].mean(axis=1)])
    def split(face):
        for k in range(3):
            a,b,c=face[k],face[(k+1)%3],face[(k+2)%3]
            new=splits.get(tuple(sorted((a,b))))
            if new is not None: return split((a,new,c))+split((new,b,c))
        return [face]
    F=np.array([part for face in F for part in split(face)])
for name,p,fn in [('hood',P,distance),('top',q,clearance)]:
    for _ in range(8):
        samples=p[F].mean(axis=1)
        bad=fn(samples)<-.39
        if not bad.any(): break
        ids=np.unique(F[bad])
        points=p[ids]
        direction=np.stack([fn(points+v)-fn(points-v) for v in np.eye(3)],axis=1)
        p[ids]+=.28*direction/np.maximum(np.linalg.norm(direction,axis=1)[:,None],.01)
    samples=np.vstack([p,p[F].mean(axis=1)])
    d=fn(samples)
    print(name,'clearance',d.min(),'contact count',np.count_nonzero(d<1))
    if d.min()<-.8: raise ValueError(f'{name} intersects cockpit')
    if name=='top':
        x,y,r=samples.T
        for area,mask in [('palm',(y>912)&(r>420)&(r<465)),('thumb',(y<898)&(r<439)&(x<102)),
                          ('fingers',(r>463)&(y<916))]:
            print(area,np.count_nonzero((d<1)&mask))
            if np.count_nonzero((d<1)&mask)<15: raise ValueError(f'Missing contact at {area}')
from join_glove import fuse
P,F,q,release=fuse(P,F,q,release)
# Recheck the fitted surface after fusing the webs.
for _ in range(6):
    d=clearance(q)
    gradient=np.stack([clearance(q+v)-clearance(q-v) for v in np.eye(3)],axis=1)
    q+=np.maximum(0,.14-d)[:,None]*gradient*.5
print("Fitted tops, minimum clearance mm",clearance(q).min())
assert clearance(q).min()>-.2
with (here/'grips.obj').open('w',encoding='ascii') as out:
    for point in P: out.write('v %.3f %.3f %.3f\n'%tuple(point))
    for f in F: out.write('f %d %d %d\n'%tuple(f+1))
np.savetxt(here/'tops.xyz',np.hstack([q,release]),fmt='%.3f')
