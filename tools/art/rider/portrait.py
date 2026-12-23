"""Fit the authored hm08 portrait and retain UV seams across subdivision."""
from collections import defaultdict
from math import floor,exp
from pathlib import Path

ASSETS=Path(__file__).parent/"portrait"


def mean(vectors):
    return tuple(sum(c)/len(vectors) for c in zip(*vectors))


def fit(point):
    x,y,z=point
    # Tuck the cervical vertebrae into the inclined cycling collar. Facial proportions
    # follow the same scale along all three axes and the head looks down the road.
    bend=max(0,min(1,(6.62-y)/.55))*max(0,min(1,(1.05-z)/.22))
    bend=bend*bend*(3-2*bend)
    head=(-x*.103, 1.480+(y-7.284)*.103+(z-1.25)*.008,-.253-z*.103+(y-7.284)*.008)
    d=y-5.92
    neck=(-x*.112,1.343+.097*d-.021*(z-.25),-.205-.098*d-.074*(z-.25))
    X,Y,Z=(a+(b-a)*bend for a,b in zip(head,neck))
    # Preserve the nape under flexion. Interpolating the two upright meshes
    # alone folds the posterior contour inwards just below the occiput.
    def smooth(t):
        t=max(0,min(1,t))
        return t*t*(3-2*t)
    nape=smooth((.39-z)/.37)*(1-smooth((y-7.12)/.41))*(1-smooth((abs(x)-.38)/.28))
    # A continuous sagittal profile from the collar into the occiput. The
    # cervical skin already gains 16 mm of posterior offset at the skull.
    h=max(0,min(1,(Y-1.355)/.111))
    back=-.161-.095*h+.026*h*h+.018*h*h*h
    back-=(.024-.006*h)*(X/.054)**2
    back+=.0023*exp(-((abs(X)-.017)/.012)**2)*4*h*(1-h)
    X*=1+.09*nape*(1-smooth(h/.51))
    Z+=nape*(back-Z)*smooth((Y-1.33)/.032)
    # Hollow the throat under the jaw and shape the paired cords that run
    # obliquely from below the ear towards the sternum.
    h=smooth((Y-1.342)/.096)
    throat=smooth((-Z-.229)/.047)*(1-smooth((-Z-.277)/.041))
    cord=exp(-((Z+.277-.041*h)/.014)**2)*smooth((abs(X)-.013)/.029)
    mask=4*h*(1-h)*(1-smooth((-Z-.282)/.027))
    jaw=exp(-((Z+.326)/.045)**2)*(1-smooth((Y-1.355)/.062))
    return X*(1+mask*(.096*cord-.116)),Y+.006*mask*throat+.022*jaw,Z+.011*mask*throat


def read_head():
    points, uv, faces=[],[],[]
    for line in (ASSETS/"head.obj").read_text().splitlines():
        s=line.split()
        if s[0]=="v":points.append(tuple(map(float,s[1:])))
        elif s[0]=="vt":uv.append((float(s[1]),1-float(s[2])))
        elif s[0]=="f":faces.append([tuple(int(i)-1 for i in v.split("/")) for v in s[1:]])
    # A resting upper lid cuts across the top of the iris. Preserve the local edge
    # loops, including the wet line, while changing the expression of the neutral base.
    lids=[]
    for x,y,z in points:
        eye=exp(-((abs(x)-.306)/.147)**4)*max(0,min(1,(z-1.04)/.20))
        descend=.019*exp(-((y-7.345)/.057)**2)
        lift=.005*exp(-((y-7.226)/.042)**2)
        lids.append((x,y+eye*(lift-descend),z))
    points,uv,faces=subdivide(lids,uv,faces)
    return subdivide(points,uv,faces)


def subdivide(points,uv,faces):
    """One Catmull-Clark step on the anatomical cage, with separate UV connectivity."""
    incident=defaultdict(list)
    adjacent=defaultdict(set)
    shared=defaultdict(list)
    centroids=[]; uvcentres=[]
    for n,f in enumerate(faces):
        centroids.append(mean([points[i] for i,t in f]))
        uvcentres.append(mean([uv[t] for i,t in f]))
        for (i,t),(j,w) in zip(f,f[1:]+f[:1]):
            incident[i].append(n)
            adjacent[i].add(j); adjacent[j].add(i)
            shared[tuple(sorted((i,j)))].append(n)
    new=[]
    for i,p in enumerate(points):
        neighbors=adjacent[i]
        boundary=[j for j in neighbors if len(shared[tuple(sorted((i,j)))])==1]
        if len(boundary)==2:
            new.append(tuple((6*x+y+z)/8 for x,y,z in zip(p,points[boundary[0]],points[boundary[1]])))
        else:
            n=len(incident[i])
            f=mean([centroids[j] for j in incident[i]])
            e=mean([mean([p,points[j]]) for j in neighbors])
            new.append(tuple((a+2*b+(n-3)*c)/n for a,b,c in zip(f,e,p)))
    edges={}
    for (i,j),owners in shared.items():
        edges[i,j]=len(new)
        new.append(mean([points[i],points[j]]+([centroids[f] for f in owners] if len(owners)==2 else [])))
    ctr=len(new);new+=centroids
    tex=list(uv)+uvcentres
    uv_edge={}
    quads=[]
    for idx,f in enumerate(faces):
        mids=[]
        for (i,t),(j,w) in zip(f,f[1:]+f[:1]):
            key=tuple(sorted((t,w)))
            if key not in uv_edge:
                uv_edge[key]=len(tex);tex.append(mean([uv[t],uv[w]]))
            mids.append((edges[tuple(sorted((i,j)))],uv_edge[key]))
        for j,corner in enumerate(f):
            quads.append([corner,mids[j],(ctr+idx,len(uv)+idx),mids[j-1]])
    return new,tex,quads


class SkinSurface:
    """A small XY index locates hairs directly on the brow ridge and eyelid surface."""
    def __init__(self,points,faces,min_depth=.95):
        self.bins=defaultdict(list)
        for f in faces:
            q=[points[i] for i,t in f]
            for a,b,c in ((q[0],q[1],q[2]),(q[0],q[2],q[3])):
                if max(a[2],b[2],c[2])<min_depth:continue
                for x in range(floor(min(a[0],b[0],c[0])*15),floor(max(a[0],b[0],c[0])*15)+1):
                    for y in range(floor(min(a[1],b[1],c[1])*15),floor(max(a[1],b[1],c[1])*15)+1):
                        self.bins[x,y].append((a,b,c))

    def front(self,x,y,fallback=None):
        front=-10
        for a,b,c in self.bins[floor(x*15),floor(y*15)]:
            den=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
            if abs(den)<1e-10:continue
            u=((b[1]-c[1])*(x-c[0])+(c[0]-b[0])*(y-c[1]))/den
            v=((c[1]-a[1])*(x-c[0])+(a[0]-c[0])*(y-c[1]))/den
            if min(u,v,1-u-v)>=-.00001:
                front=max(front,u*a[2]+v*b[2]+(1-u-v)*c[2])
        if front == -10:
            if fallback is not None:return fallback
            raise ValueError(f"No skin under feature at {x},{y}")
        return front
