"""Original glove. Coordinates in the authored cage are millimetres, reach positive."""
from pathlib import Path
from math import sin,cos


def knit(i,j,u,v):
    # Separate projections for the dorsal panel and articulated fingers.
    weave=3*cos((i+j)*2.1)+2*sin(j*2.7-i)
    if u>=.5:
        reach=400+(u-.5)*400
        h=865+(1-v)*100
        base=(25,37,52)
        if h<897: base=(16,25,36)
        for at,tilt,height,width in [(488,.28,906,4),(508,.25,908,5),(528,.22,909,5),(566,.43,913,4.6)]:
            d=reach-at+(h-height)*tilt
            edge=(abs(d)/width)**3+(abs(h-height)/9)**3
            if edge<1:
                base=(43,62,81) if edge<.76 else (58,78,94)
                if abs(h-height+.24*d)%3<.8: base=(30,44,58)
        return tuple(int(c+weave) for c in base)
    x=256*u+136
    r=400+200*(1-v)
    l=r-.18*(x-200)
    w=x-203-.055*(r-440)
    vent=max(0,1-((i+(j//5%2)*2)%5-2)**2*.38-(j%5-2)**2*.38)
    base=(36,56,76)
    edge=abs(w+.06*(r-472))
    if edge>16+.095*(r-445) or r>522: base=(25,37,52)
    if l<441: base=(20,28,40)
    if abs(l-438)<.5 or abs(l-441)<.4: base=(65,85,96)
    if 442<l<515 and abs(edge-15-.095*(r-445))<.42: base=(72,99,110)
    if 445<l<480 and abs(w)<7:
        for k in range(3):
            if 0<l-453-6*k+.54*w<3.1:
                base=(95,227,243) if k==0 else (134,155,168)
    return tuple(int(c+weave-vent*11) for c in base)


def fit_gloves(mesh,cloth,targets):
    vertices,faces=[],[]
    for line in Path(__file__).with_name('grips.obj').read_text().splitlines():
        kind,*values=line.split()
        if kind=='v': vertices.append(tuple(map(float,values)))
        if kind=='f':
            ids=[int(i)-1 for i in values]
            offset=len(vertices) if sum(vertices[k][1] for k in ids)<3*923 else 0
            faces.append([(k,k+offset) for k in ids])
    uv=[((x-136+.14*(y-950))/256,1-(r-400-.10*(y-950))/200) for x,y,r in vertices]
    uv.extend((.5+(r-400)/400,1-(y-865)/100) for x,y,r in vertices)
    tops=[tuple(map(float,line.split())) for line in Path(__file__).with_name('tops.xyz').read_text().splitlines()]
    bottle=[tuple(map(float,line.split())) for line in Path(__file__).with_name('bottle.xyz').read_text().splitlines()]
    if len(bottle)!=len(vertices): raise ValueError('Rebuild bottle.xyz with bottle_grip.py')
    if len(vertices)!=len(tops): raise ValueError('Rebuild both grips with prepare_tops.py')
    for side in (-1,1):
        pts=[(x*side*.001,y*.001,-r*.001) for x,y,r in vertices]
        winding=[f[::-1] for f in faces] if side>0 else faces
        mesh.indexed(pts,uv,winding,cloth)
        for k,shape in enumerate(targets):
            alt=pts
            if k==4:
                if side>0: alt=[(x*.001,y*.001,-r*.001) for x,y,r in bottle]
            elif (-1,1)[k%2]==side:
                start=3*(k//2)
                alt=[((p[start]+81)*side*.001,(p[start+1]+13)*.001,-(p[start+2]+60)*.001) for p in tops]
            shape.indexed(alt,uv,winding,cloth)
