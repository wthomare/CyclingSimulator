"""Paired hood grip, authored in mm with positive reach towards the front wheel."""
from math import cos, sin, tau, copysign, sqrt, exp
import json
import struct
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter, map_coordinates
from skimage.measure import marching_cubes


HERE=Path(__file__).parent
ORIGIN=np.array([143.,865.,404.])
STEP=.85
SHAPE=(125,155,216)

def voxelise(tris):
    """Scan triangle interiors along X with a winding count, in millimetres."""
    crossings=np.zeros(SHAPE,dtype=np.int16)
    for a,b,c in (np.array(tris)-ORIGIN)/STEP:
        u,v=b-a,c-a
        det=u[1]*v[2]-v[1]*u[2]
        if abs(det)<1e-8: continue
        y0,z0=np.maximum(0,np.ceil(np.minimum(np.minimum(a,b),c)[1:])).astype(int)
        y1,z1=np.minimum(SHAPE[1:],np.ceil(np.maximum(np.maximum(a,b),c)[1:])).astype(int)
        if y0>=y1 or z0>=z1: continue
        y,z=np.mgrid[y0:y1,z0:z1]
        h=((y-a[1])*v[2]-(z-a[2])*v[1])/det
        k=((z-a[2])*u[1]-(y-a[1])*u[2])/det
        inside=(h>=0)&(k>=0)&(h+k<1)
        x=np.ceil(a[0]+h[inside]*u[0]+k[inside]*v[0]).astype(int)
        valid=x<SHAPE[0]
        crossings[np.maximum(0,x[valid]),y[inside][valid],z[inside][valid]]+=1 if det>0 else -1
    winding=crossings.cumsum(axis=0,dtype=np.int16)
    return (winding!=0) & (winding[-1:]==0)

def cockpit(sections=False):
    data=(HERE.parents[2]/'src/Game/bike/aero_assembly.glb').read_bytes()
    size=struct.unpack_from('<I',data,12)[0]
    doc=json.loads(data[20:20+size])
    def array(i,fmt):
        acc=doc['accessors'][i]
        start=28+size+doc['bufferViews'][acc['bufferView']]['byteOffset']
        return np.frombuffer(data,dtype=fmt,offset=start,count=acc['count']*(3 if fmt=='<f4' else 1)).reshape(-1,3)
    node=next(m for m in doc['meshes'] if m['name']=='Cockpit')
    tris=[]
    for part in node['primitives']:
        points=array(part['attributes']['POSITION'],'<f4')*[1000,1000,-1000]
        faces=points[array(part['indices'],'<u2')]
        if sections and doc["materials"][part["material"]]["name"]=="tape":
            return faces[faces[:,:,0].min(axis=1)>0]
        tris.extend(faces[faces[:,:,0].max(axis=1)>130])
    if sections: raise ValueError('Missing tape geometry')
    return voxelise(tris)

def interp(keys,t):
    pos=max(0,min(len(keys)-1,t*(len(keys)-1)))
    i=min(len(keys)-2,int(pos)); h=pos-i
    rows=[keys[max(0,min(len(keys)-1,i+j))] for j in (-1,0,1,2)]
    return tuple(.5*(2*b+(-a+c)*h+(2*a-5*b+4*c-d)*h*h+(-a+3*b-3*c+d)*h*h*h) for a,b,c,d in zip(*rows))


def solid(fn,n,m):
    grid=np.array([[fn(i/n,j/m) for i in range(n)] for j in range(m+1)])
    a,b=grid[:-1],grid[1:]
    c,d=np.roll(b,-1,axis=1),np.roll(a,-1,axis=1)
    return voxelise(np.stack([a,b,c,a,c,d],axis=2).reshape(-1,3,3))


def hand(landmarks=False,profiles=None,emit=None):
    def unit(v):
        scale=1/max(.000001,sqrt(sum(x*x for x in v)))
        return tuple(x*scale for x in v)

    def cross(a,b):
        return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])

    def power(f,exponent):
        return copysign(abs(f)**exponent,f)

    # Reach, centre and radii at cuff, heel of hand, metacarpals and index web.
    # The palm is inclined towards the outside of the bar, with a flatter bed
    # on the inside. Thumb and finger bases nest under this continuous surface.
    palm_rows=[
        (419,205,966,19.5,26.8,0),(425,204,964,20.3,27.6,0),
        (440,203,959,20.6,27.1,1),(454,203,954,23.2,25.9,3),
        (469,205,946,26.6,23,9),(486,205,941,28,22,12),
        (501,205,939,26.6,21,12),(516,205,937,22.3,18.4,10),
        (527,205,936,15.2,13.4,7),(533,207,936,7,6,3),(535,207,936,.3,.3,0)]
    # Each row is a joint or pad: X, height, reach, half breadth,
    # half thickness and an outward normal to guide the dorsal fabric.
    # The index rests in front of the blade, the other fingers behind it.
    fingers=[
        [(207,947,509,10,9,.4,1,0),(211,942,524,9,9,.7,1,0),
         (212,933,536,8,7,1,.6,0),(211,926,551,8.2,7.4,1,.6,.2),
         (210,923,558,8.5,7.8,1,.4,.4),(207,916,564,7.5,6.4,.5,.5,1),
         (204,906,567,7,6.4,.3,.2,1),(200,898,569,7.2,6.5,.1,0,1),
         (196,894,568,6.6,5.8,0,0,1),(191,890,564,5.7,5,0,0,1),
         (189,889,562,.3,.3,0,0,1)],
        [(215,943,505,11,10,1,1,0),(219,934,516,10,10,1,.7,0),
         (217,923,522,9,8.2,1,.1,0),(215,909,528,8.1,7.2,1,0,0),
         (214,900,531,8.5,8,1,-.4,0),(210,893,531,7.8,6.9,1,-1,0),
         (199,890,531,7.4,6.3,0,-1,0),(189,892,530,7,6.1,0,-1,0),
         (184,896,529,6,5.5,-.4,-1,0),(181,899,528,.3,.3,-1,-1,0)],
        [(218,944,486,10,9.5,1,1,0),(224,934,497,10,9.9,1,.6,0),
         (219,922,503,9,8,1,0,0),(214,907,508,8,7.3,1,0,0),
         (211,901,511,8.3,7.6,1,-.3,0),(206,895,513,7.8,6.7,1,-.7,0),
         (199,893,514,7.2,6.1,.5,-1,0),(193,893,514,6.8,5.9,0,-1,0),
         (186,896,514,5.7,4.9,0,-1,0),(183,900,514,.3,.3,0,-1,0)],
        [(217,945,471,8.6,9,1,.8,0),(223,932,479,9,9,1,.5,0),
         (215,922,484,8,7.2,1,0,0),(210,907,488,7,6.8,1,-.2,0),
         (208,899,490,7.1,6.7,1,-.3,0),(205,894,486,6.7,6.1,.7,-1,0),
         (199,890,480,6.5,5.7,.3,-1,0),(191,890,476,6,5.5,0,-1,0),
         (185,893,474,.3,.3,0,-1,0)],
        [(194,951,458,13,12,-1,.6,0),(184,946,470,14.5,12.6,-1,.7,0),
         (178,938,483,13.2,11.3,-1,.4,0),(172,928,492,11,10,-1,0,0),
         (170,916,501,9.7,9,-1,0,0),(172,908,507,9,8.3,-1,-.4,0),
         (174,903,514,8.4,7.3,-1,-.7,0),(176,901,519,6.8,6.5,-1,-.7,0),
         (178,900,521,.3,.3,-1,-.7,0)]]

    if landmarks: return palm_rows,fingers
    if profiles is not None: palm_rows,fingers=profiles
    def palm(u,v):
        reach,x,y,w,h,tilt=interp(palm_rows,v)
        a=tau*u
        across=power(cos(a),.84)
        high=power(sin(a),.84)
        # Relief at the base of the metacarpals.
        seam=1-.045*exp(-((v-.207)/.018)**2)
        return x+w*across*seam,y+high*h*seam-tilt*across,reach

    if emit: emit(palm,32,40)
    else: volume=solid(palm,40,50)
    for keys in fingers:
        end=len(keys)-1
        def digit(u,v):
            # Rotate each section with its phalanx. The flattened palmar
            # pad and the narrower seam over a joint differ from a tube.
            x,y,r,breadth,depth,nx,ny,nr=interp(keys,v)
            a=interp(keys,v-.0001)
            b=interp(keys,v+.0001)
            tangent=unit(tuple(b[k]-a[k] for k in range(3)))
            across=unit(cross(tangent,(nx,ny,nr)))
            outside=cross(across,tangent)
            angle=tau*u
            pad=power(cos(angle),.68)
            width=power(sin(angle),.76)
            fold=sum(exp(-((v*end-k)/.15)**2) for k in (3.46,5.75))
            h=depth*pad*(1-.18*fold)
            w=breadth*width*(1-.085*fold)
            return tuple(p+h*n+w*t for p,n,t in zip((x,y,r),outside,across))
        if emit: emit(digit,16,30)
        else: volume |= solid(digit,20,end*4)
    if not emit: return volume

if __name__=='__main__':
    import fast_simplification
    # Blend the webs more than the fingertips, then mould the palm against
    # the actual imported cockpit. Bake only one side, mirror after fitting.
    volume=hand().astype('f')
    blend=np.clip((ORIGIN[1]+np.arange(SHAPE[1])*STEP-913)/20,0,1)[None,:,None]
    field=(1-blend)*gaussian_filter(volume,1.05)+blend*gaussian_filter(volume,2.1)
    bar=gaussian_filter(cockpit().astype('f'),1.25)
    field=gaussian_filter(np.minimum(field,1.00-bar),.75)
    points,faces,_,_=marching_cubes(field,.46,allow_degenerate=False,gradient_direction='ascent')
    points,faces=fast_simplification.simplify(points*STEP+ORIGIN,faces,target_count=6800)
    a,b,c=points[faces].transpose(1,0,2)
    if np.sum(a*np.cross(b,c))<0:
        faces=faces[:,::-1]
    samples=np.vstack((points,(a+b+c)/3))
    x,y,r=samples.T
    contact=map_coordinates(bar,((samples-ORIGIN)/STEP).T,order=1)
    # 0.5 is the smoothed cockpit boundary. Allow sub-voxel rounding
    # during decimation but reject detached pads or deeply buried faces.
    for zone,mask in [('palm',(y>929)&(r>475)),('thumb',(x<183)&(r>488)&(y<924)),
                      ('index',(r>559)&(y<915)),('grip',(r<535)&(y<900)&(x>184))]:
        if np.count_nonzero(contact[mask]>.3)<20:
            raise ValueError(f'No reliable contact at {zone}')
    if contact.max()>.8:
        raise ValueError('Glove intersects cockpit at %s'%samples[contact.argmax()])
    print(len(points),len(faces),points.min(axis=0),points.max(axis=0))
    with (HERE/'glove.obj').open('w',encoding='ascii') as out:
        for p in points: out.write('v %.3f %.3f %.3f\n'%tuple(p))
        for f in faces: out.write('f %d %d %d\n'%tuple(f+1))
