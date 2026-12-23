"""Offline local/global as-rigid-as-possible fit of the glove on the bottle."""
import numpy as np
from scipy.sparse import coo_matrix,diags
from scipy.sparse.linalg import splu
from scipy.spatial.transform import Rotation


def relax(rest,faces,goal,stiffness,passes=45):
    # Local rotations per one-ring. Global sparse solve keeps adjacent
    # triangles sharing the very same position, including at the webs.
    edges=np.vstack([faces[:,[0,1]],faces[:,[1,2]],faces[:,[2,0]]])
    i,j=np.unique(np.vstack([edges,edges[:,::-1]]),axis=0).T
    e=rest[i]-rest[j]
    w=1/np.maximum(np.linalg.norm(e,axis=1),.6)
    size=len(rest)
    gather=coo_matrix((w,(i,np.arange(len(i)))),shape=(size,len(i))).tocsr()
    lap=diags(np.bincount(i,w))-coo_matrix((w,(i,j)),shape=(size,size))
    solve=splu((lap+diags(stiffness)).tocsc()).solve
    pos=goal.copy()
    for _ in range(passes):
        outer=(pos[i]-pos[j])[:,:,None]*e[:,None,:]
        u,_,v=np.linalg.svd((gather@outer.reshape(-1,9)).reshape(-1,3,3))
        u[:,:,2]*=np.sign(np.linalg.det(u@v))[:,None]
        rot=u@v
        offset=np.einsum('ijk,ik->ij',.5*(rot[i]+rot[j]),e)
        pos=solve(gather@offset+goal*stiffness[:,None])
    return pos


def bottle(points,faces,top):
    pivot=np.array([194.,915.,-505.])
    grip=np.array([34.,37.,6.])
    basis=Rotation.from_euler('YX',[1.04,.015]).as_matrix()
    rest=(points*[1,1,-1]-pivot)@basis.T+grip
    x,y,z=(top*[1,1,-1]+[81,13,-60]-pivot).T
    angle=np.arctan2(z,y)*.77-.60
    radius=36+np.clip((np.hypot(y,z)-19)*.66,0,20)
    goal=np.stack([radius*np.cos(angle),33-.91*x,radius*np.sin(angle)],axis=1)
    lateral,height,reach=points.T
    cuff=reach<437
    pad=(height<910)|(reach>544)
    strength=np.where(cuff,60,np.where(pad,1.3,.014))
    # Keep a volumetric section through the wrist. The proximal rings
    # retain their breadth even where the hand turns to meet the bottle.
    t=np.clip((reach-432)/79,0,1)
    s=t*t*(3-2*t)
    ref=np.stack([204+t,962-24*t,reach],axis=1)
    centre=np.stack([101-57*t,84-46*t,34-57*t],axis=1)
    frame=Rotation.from_euler('YZ',np.stack([1.04-.33*s,-1.36*s],axis=1))
    offset=(points-ref)*[1,1,-1]
    offset[:,1]+=10*t*np.clip((lateral-203)/26,-1,1)
    section=centre+frame.apply(offset)
    band=(reach<507)&(height>918)
    mix=np.clip((507-reach)/29,0,1)*np.clip((height-918)/14,0,1)
    goal=goal*(1-mix[:,None])+section*mix[:,None]
    strength[band]=.15+1.4*mix[band]
    goal[cuff]=rest[cuff]
    pos=relax(rest,faces,goal,strength)
    for _ in range(3):
        length=np.maximum(.01,np.linalg.norm(pos[:,[0,2]],axis=1))
        contact=length<36
        pos[:,[0,2]]*=np.maximum(1,36/length)[:,None]
        anchors=np.where(contact,8,np.where(cuff,60,np.where(pad,1,.08+.5*mix)))
        pos=relax(rest,faces,pos,anchors,12)
    pos[cuff]=rest[cuff]
    return ((pos-grip)@basis+pivot)*[1,1,-1]


if __name__=='__main__':
    from pathlib import Path
    root=Path(__file__).parent
    records=(root/'grips.obj').read_text().splitlines()
    points=np.array([l.split()[1:] for l in records if l.startswith('v ')],float)
    faces=np.array([l.split()[1:] for l in records if l.startswith('f ')],int)-1
    top=np.loadtxt(root/'tops.xyz')[:,:3]
    np.savetxt(root/'bottle.xyz',bottle(points,faces,top),fmt='%.3f')
