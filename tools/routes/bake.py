"""Run at the repo root. No network or third-party dependencies. See docs/VERSION_0_4.md."""
import bisect
import hashlib
import math
import struct
from pathlib import Path

R = 1500
pack = bytearray(b"CS04")
roads = []

def interpolate(p, ds, s):
    i = max(0, min(len(p)-2, bisect.bisect_right(ds, s)-1))
    u = (s-ds[i])/(ds[i+1]-ds[i])
    return tuple(a+(b-a)*u for a,b in zip(p[i],p[i+1]))

def distances(p):
    ds = [0]
    for a,b in zip(p,p[1:]):
        ds.append(ds[-1]+math.dist(a,b))
    return ds

def rotate(i,x,z):
    for _ in range(i):
        x,z=z,-x
    return x,z

def store(i,p,base=0,altitude=0):
    # Uniform stations along the road. Precompute the transverse unit vector for the two deck edges.
    ds = distances(p)
    n = math.ceil(ds[-1]/2)
    rows = [interpolate(p,ds,s*ds[-1]/n) for s in range(n+1)]
    pack.extend(struct.pack('<Iddd',n,ds[-1],base,altitude))
    slopes=[]
    for j,(x,y,z) in enumerate(rows):
        a,b = rows[max(0,j-1)],rows[min(n,j+1)]
        dx,dz=b[0]-a[0],b[2]-a[2]
        norm=math.hypot(dx,dz)
        slopes.append((b[1]-a[1])*100/norm)
        pack.extend(struct.pack('<5f',*rotate(i,x,z),y,*rotate(i,-dz/norm,dx/norm)))
    gain=sum(max(0,b[1]-a[1]) for a,b in zip(rows,rows[1:]))
    print(len(roads), 'metres, D+, slope range',*[round(v,2) for v in (ds[-1]-base,gain,min(slopes),max(slopes))])
    roads.append(rows)

# Two alternatives per quadrant, level junctions.
for inner in (False,True):
    for i in range(4):
        p=[]
        for j in range(1501):
            t=j/1500
            a=t*math.pi/2
            r=R-(540+100*math.sin(4*a+i))*math.sin(2*a) if inner else R+58*math.sin(2*a)**2*math.sin(8*a+i)
            u=max(0,min(1,(t-.016)/.968))
            h=[2,11,22,6][i]*math.sin(math.pi*u)**2
            if inner:
                h=[32,12,54,24][i]*math.sin(math.pi*u*[1,3,1,2][i])**2
            p.append((r*math.sin(a),h,r*math.cos(a)))
        store(i,p)

for i,name in enumerate(('alpe','ventoux','tourmalet','galibier')):
    geo=[tuple(map(float,line.split(','))) for line in Path('tools/routes/'+name+'.csv').read_text().splitlines()]
    lon,lat,alt=geo[0]
    raw=[((x-lon)*111500*math.cos(math.radians(lat)),(y-lat)*111110,z-alt) for x,y,z in geo]
    ds=distances([a[:2] for a in raw])
    n=math.ceil(ds[-1]/2)
    def sample(k):
        return interpolate(raw,ds,k*ds[-1]/n)
    def blur(p,index,sigma):
        span=math.ceil(sigma*1.5)
        weights=[math.exp(-.5*(2*k/sigma)**2) for k in range(-span,span+1)]
        return sum(w*v for w,v in zip(weights,p[index-span:index+span+1]))/sum(weights)
    # Reflect across endpoints to preserve surveyed heights and avoid spurious flat summits.
    def smooth(axis,sigma):
        v=[sample(k)[axis] for k in range(n+1)]
        v=[2*v[0]-a for a in v[120:0:-1]]+v+[2*v[-1]-a for a in v[-2:-122:-1]]
        return [blur(v,j+120,sigma) for j in range(n+1)]
    xx,zz,yy=smooth(0,5.2),smooth(1,5.2),smooth(2,45)
    angle=math.atan2(xx[-1],zz[-1])
    c,s=math.cos(angle),math.sin(angle)
    route=[(x*c-z*s,y,R+450+x*s+z*c) for x,y,z in zip(xx,yy,zz)]
    # A fictional access ramp connects the common virtual datum to the surveyed start.
    dx,dz=route[3][0],route[3][2]-R-450
    norm=math.hypot(dx,dz)
    access=[]
    for j in range(250):
        t=j/250
        k=3*t*t*(1-t)
        access.append((-k*95*dx/norm,0,R+3*t*(1-t)**2*160+k*(450-95*dz/norm)+450*t**3))
    # Preserve road length through hairpins after planimetric filtering.
    factor=ds[-1]/distances([(x,z) for x,y,z in route])[-1]
    route=[(x*factor,y,R+450+(z-R-450)*factor) for x,y,z in route]
    store(i,access+route,distances(access+[route[0]])[-1],alt)
Path('src/Core/atlas-v1.bin').write_bytes(pack)
print(hashlib.sha256(pack).hexdigest().upper())
