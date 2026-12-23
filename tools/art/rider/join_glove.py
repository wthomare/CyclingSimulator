"""Fuse the six authoring solids before UV splitting, in mm. Requires manifold3d 4."""
import manifold3d as md
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from scipy.spatial import cKDTree


def neighbours(f,n):
    i,j=np.vstack([f[:,[0,1]],f[:,[1,2]],f[:,[2,0]]]).T
    adj=coo_matrix((np.ones(len(i)),(i,j)),shape=(n,n)).tocsr()
    return adj+adj.T


def fuse(points,faces,top,open_hand):
    adj=neighbours(faces,len(points))
    count,labels=connected_components(adj)
    assert count==6
    shells=[]
    for group in range(count):
        ids=np.where(labels==group)[0]
        part=faces[labels[faces[:,0]]==group]
        shell=md.Manifold(md.Mesh(points[ids].astype('f'),np.searchsorted(ids,part).astype('uint32')))
        assert shell.volume()>0 and shell.status()==md.Error.NoError
        shells.append(shell)
    union=md.Manifold.batch_boolean(shells,md.OpType.Add).simplify(.045)
    assert len(union.decompose())==1 and union.genus()==0
    mesh=union.to_mesh()
    p=mesh.vert_properties.copy().astype(float)
    f=mesh.tri_verts.astype(int)
    a=neighbours(f,len(p))
    assert np.all(a.data==2) and len(p)-a.nnz//2+len(f)==2
    avg=a.multiply(1/np.asarray(a.sum(axis=1))).tocsr()
    # Hold the outside of the pads and the cuff. Relax the new shared
    # webbing in each target, with no interior caps left under the skin.
    distance,source=cKDTree(points).query(p)
    seam=distance>.001
    zone=seam.copy()
    for _ in range(4): zone|=a@zone>0
    weight=np.where(seam,.55,np.where(zone,.24,0))[:,None]
    for _ in range(4): p+=weight*(avg@p-p)
    # Reproject the web onto the outer glove of the alternate grip.
    # A pure Laplacian solve collapses the roots where the palm rotates.
    from prepare_gloves import voxelise, ORIGIN, STEP
    from scipy.ndimage import gaussian_filter, distance_transform_edt, map_coordinates
    targets=[]
    for model in [top,open_hand]:
        q=model[source].copy()
        origin=model.min(0)-5
        solid=voxelise(model[faces]-origin+ORIGIN)
        field=gaussian_filter((distance_transform_edt(~solid)-distance_transform_edt(solid))*STEP,1.3)
        grad=np.gradient(field,STEP)
        for _ in range(45):
            q+=weight*(avg@q-q)
            coords=((q[zone]-origin)/STEP).T
            d=map_coordinates(field,coords,order=1,mode='nearest')
            normal=np.stack([map_coordinates(g,coords,order=1,mode='nearest') for g in grad],axis=1)
            q[zone]-=.67*np.clip(d,-2,2)[:,None]*normal
        from bottle_grip import relax
        # The hood hides much of the finger bases inside the palm. On
        # the tops the knuckles fan out. Keep the pads, not the hidden
        # overlap, as anchors and solve for the intervening skin.
        anchors=(q[:,1]<908)|(q[:,2]<401)
        # Roll the outer knuckle ridge onto the top of the hand. Its
        # spacing comes from the four metacarpal heads in the hood pose.
        x,y,z=p.T
        ridge=(x>218)&(y>916)&(y<954)&(z>468)&(z<529)
        q[ridge,0]=np.interp(z[ridge],[470,479,497,516,527],[150,142,123,103,84])
        q[ridge,1]=936+.62*(x[ridge]-221)+.19*(y[ridge]-930)
        q[ridge,2]=458-.94*(y[ridge]-933)
        q=relax(p,f,q,np.where(anchors,7,np.where(ridge,.64,.009)),65)
        dorsal=np.clip((q[:,1]-918)/13,0,1)*np.clip((q[:,2]-400)/26,0,1)
        for _ in range(12):
            q+=.46*dorsal[:,None]*(avg@q-q)
        targets.append(q)
    print("Unified glove",len(p),len(f),"seam",seam.sum())
    return p,f,*targets
