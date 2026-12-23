"""Author and bake the original cycling kit, fitted helmet and pedalling skin to glTF 2.
Python 3 standard library only. Axes are Godot metres, Y up, forward -Z.
Run from any folder with python tools/art/rider/build.py.
"""
from pathlib import Path
from math import sin, cos, pi, tau, sqrt, exp, atan2, asin, floor
import json
import struct
import zlib
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
from athlete import tailor
from gloves import fit_gloves,knit
from portrait import ASSETS, SkinSurface, fit, read_head
from aero import build_helmet

TARGET = Path(__file__).resolve().parents[3] / "src/Game/rider/peloton.glb"
data = bytearray()
doc = {key: [] for key in ("bufferViews", "accessors", "materials", "nodes", "meshes", "images", "textures")}
doc.update(asset={"version": "2.0", "generator": "Peloton atelier / cycling simulator"}, scenes=[{"nodes": []}], scene=0)
doc["samplers"] = [{"magFilter": 9729, "minFilter": 9987, "wrapS": 10497, "wrapT": 10497}]


def buf(blob):
    while len(data) % 4:
        data.append(0)
    offset = len(data)
    data.extend(blob)
    doc["bufferViews"].append({"buffer": 0, "byteOffset": offset, "byteLength": len(blob)})
    return len(doc["bufferViews"]) - 1


def accessor(rows, fmt, typ, limits=False):
    types = {"f": 5126, "H": 5123, "I": 5125, "B": 5121}
    pack = struct.Struct("<"+str(len(rows[0]))+fmt).pack
    entry = {"bufferView": buf(b"".join(pack(*r) for r in rows)), "componentType": types[fmt], "count": len(rows), "type": typ}
    if limits:
        entry.update(min=list(map(min, zip(*rows))), max=list(map(max, zip(*rows))))
    doc["accessors"].append(entry)
    return len(doc["accessors"]) - 1


def png(w, h, fn, alpha=False):
    def chunk(name, body):
        return struct.pack(">I", len(body))+name+body+struct.pack(">I", zlib.crc32(name+body))
    rows = bytearray()
    for y in range(h):
        rows.append(0)
        for x in range(w):
            rows.extend(fn(x, y, (x+.5)/w, (y+.5)/h))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">2I5B",w,h,8,6 if alpha else 2,0,0,0))
            +chunk(b"IDAT", zlib.compress(bytes(rows),8))+chunk(b"IEND", b""))


def tex(name, w, h, fn, alpha=False):
    doc["images"].append({"name": name, "mimeType": "image/png", "bufferView": buf(png(w,h,fn,alpha))})
    doc["textures"].append({"sampler": 0, "source": len(doc["images"])-1})
    return len(doc["textures"])-1


def rgb(code):
    return tuple(int(code[i:i+2],16) for i in (0,2,4))


def linear(byte):
    s = byte / 255
    return ((s+.055)/1.055)**2.4 if s>.04045 else s/12.92


def mat(name, code, rough=.57, metal=0, glow=None, image=None, normal=None):
    pbr = {"baseColorFactor": [*(linear(n) for n in rgb(code)),1], "roughnessFactor": rough, "metallicFactor": metal}
    material = {"name": name, "doubleSided": True, "pbrMetallicRoughness": pbr}
    if glow:
        material["emissiveFactor"] = glow
    if image is not None:
        pbr["baseColorTexture"] = {"index":image}
    if normal is not None:
        material["normalTexture"] = {"index":normal, "scale":.22}
    doc["materials"].append(material)
    return len(doc["materials"])-1


navy = mat("Midnight stretch textile","212f42",.82)
light = mat("Reflective glacier filament","c3ffea",.36,.18,(.12,.53,.44))
ivory = mat("Ceramic pearl helmet","e9e9dc",.29,.19)
ink = mat("Graphite EPS and vent cavities","121c28",.74)
rubber = mat("Matte elastomer","24303c",.83)
carbon = mat("Exposed carbon shoe sole","22303e",.36,.36)
shoe = mat("Microfibre shoe upper","d2dfdb",.50)
titanium = mat("Anodised titanium","708188",.29,.67)
optic_edge = mat("Lens bevel","97e1d6",.24,.39,(.035,.13,.11))


def add(a,b): return tuple(x+y for x,y in zip(a,b))
def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def mul(a,k): return tuple(x*k for x in a)
def mix(a,b,t): return add(mul(a,1-t),mul(b,t))
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def unit(a): return mul(a, 1/max(1e-12,sqrt(dot(a,a))))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])


def interp(keys,t):
    # Monotone smooth profile interpolation; samples include each measured contour.
    pos=max(0,min(len(keys)-1,t*(len(keys)-1)))
    i=min(len(keys)-2,int(pos)); h=pos-i
    p0,p1,p2,p3=keys[max(0,i-1)],keys[i],keys[i+1],keys[min(len(keys)-1,i+2)]
    return tuple(.5*((2*b)+(-a+c)*h+(2*a-5*b+4*c-d)*h*h+(-a+3*b-3*c+d)*h*h*h) for a,b,c,d in zip(p0,p1,p2,p3))


class Mesh:
    def __init__(self):
        self.groups={}
    def indexed(self,points,uv,faces,material):
        vertices,indices=self.groups.setdefault(material,([],[]))
        normals=[(0,0,0)]*len(points)
        triangles=[]
        for corners in faces:
            for j in range(1,len(corners)-1):
                a,b,c=corners[0],corners[j],corners[j+1]
                triangles.append((a,b,c))
                v,w,z=[points[i] for i,t in (a,b,c)]
                n=cross(sub(w,v),sub(z,v))
                for i,t in (a,b,c):normals[i]=add(normals[i],n)
        keys={}
        for tri in triangles:
            for corner in tri:
                i,t=corner
                if corner not in keys:
                    keys[corner]=len(vertices)
                    vertices.append((points[i],unit(normals[i]),uv[t],None))
                indices.append(keys[corner])
    def surface(self,nx,ny,fn,material,skinner=None,flip=False,mask=None):
        # Continuous derivative normals are shared at material boundaries.
        rows=[]
        for j in range(ny+1):
            v=j/ny; row=[]
            for i in range(nx+1):
                u=i/nx; p=fn(u,v); h=.0001
                du=sub(fn(u+h,v),fn(u-h,v)); dv=sub(fn(u,min(1,v+h)),fn(u,max(0,v-h)))
                n=unit(cross(du,dv))
                if flip: n=mul(n,-1)
                row.append((p,n,(u,1-v),skinner(v,u) if skinner else None))
            rows.append(row)
        local={}
        for j in range(ny):
            for i in range(nx):
                u,v=(i+.5)/nx,(j+.5)/ny
                if mask and mask(u,v): continue
                m=material(u,v) if callable(material) else material
                store,indices=self.groups.setdefault(m,([],[]))
                def idx(ii,jj):
                    key=(m,ii,jj)
                    if key not in local:
                        local[key]=len(store);store.append(rows[jj][ii])
                    return local[key]
                ids=[idx(i,j),idx(i+1,j),idx(i+1,j+1),idx(i,j+1)]
                if flip: ids.reverse()
                indices.extend([ids[k] for k in (0,1,2,0,2,3)])
    def build(self,name,skin_index=None):
        prim=[]
        for material,(vertices,indices) in self.groups.items():
            pos,norm,uv,skin_data=zip(*vertices)
            attrs={"NORMAL":accessor(norm,"f","VEC3"),"TEXCOORD_0":accessor([p[:2] for p in uv],"f","VEC2")}
            if len(uv[0])==4:
                attrs["TEXCOORD_1"]=accessor([p[2:] for p in uv],"f","VEC2")
            if skin_index is not None:
                # The gauntlet follows the wrist. The metacarpals rotate into
                # the transverse grip, keeping the thumb behind the bar.
                def accessory(p):
                    x,y,z=p
                    if name=="Eyes":
                        return ((28 if x<0 else 29,0,0,0),(1,0,0,0))
                    if name=="Portrait":
                        # Blend only the nape into the cervical chain. The jaw
                        # and face must remain rigid relative to the eyewear.
                        def ramp(t):
                            t=max(0,min(1,t))
                            return t*t*(3-2*t)
                        # Overlap the three cervical links, retaining the jaw
                        # on the rigid cranium and the base inside the collar.
                        height=y-1.346+.19*(-z-.224)
                        jaw=ramp((-z-.279)/.030)
                        mid=ramp((height-.009)/.051)
                        upper=ramp((height-.040)/.045)
                        skull=max(jaw,ramp((height-.061)/.038))
                        return ((16,24,25,17),((1-mid)*(1-skull),(mid-upper)*(1-skull),
                                              upper*(1-skull),skull))
                    if name!="RoadArms": return ((17,0,0,0),(1,0,0,0))
                    cuff=9 if x<0 else 12
                    t=max(0,min(1,(-z-.427+max(0,.942-y)*1.25)/.04))
                    t=t*t*(3-2*t)
                    flex=max(0,min(1,(-z-.524-max(0,.923-y)*.55)/.021))
                    flex=flex*flex*(3-2*flex)
                    return ((cuff,cuff+1,14 if x<0 else 15,0),(1-t,t*(1-flex),t*flex,0))
                joints,weights=zip(*(w or accessory(p) for p,w in zip(pos,skin_data)))
                # Centre the skull above the longer cervical curve, including
                # all the optical parts, straps and helmet in the same frame.
                lift={17:1.,24:.36,25:.73,28:1.,29:1.}
                pos=[add(p,mul((0,.019,.016),sum(lift.get(j,0)*w for j,w in zip(js,ws))))
                     for p,js,ws in zip(pos,joints,weights)]
                attrs.update(JOINTS_0=accessor(joints,"B","VEC4"),WEIGHTS_0=accessor(weights,"f","VEC4"))
            attrs["POSITION"]=accessor(pos,"f","VEC3",True)
            primitive={"attributes":attrs, "indices":accessor([(x,) for x in indices],"I" if len(vertices)>65535 else "H","SCALAR"),"material":material}
            if name=="RoadArms":
                primitive["targets"]=[]
                for shape in grips:
                    replacement=shape.groups.get(material,(vertices,))[0]
                    primitive["targets"].append({
                        attr:accessor([sub(b[k],a[k]) for a,b in zip(vertices,replacement)],"f","VEC3",k==0)
                        for k,attr in enumerate(("POSITION","NORMAL"))})
            prim.append(primitive)
        doc["meshes"].append({"name":name,"primitives":prim})
        if name=="RoadArms":
            doc["meshes"][-1].update(weights=[0.]*5,extras={"targetNames":["LeftTop","RightTop","LeftOpen","RightOpen","RightBottle"]})
        node={"name":name,"mesh":len(doc["meshes"])-1}
        if skin_index is not None: node["skin"]=skin_index
        doc["nodes"].append(node); doc["scenes"][0]["nodes"].append(len(doc["nodes"])-1)


def sweep(mesh,keys,material,sides=28,steps=2,sideways=False,skinfn=None,shape=None,draw=True):
    # Keys are centre x/y/z and the two *radii*. Second cross-axis follows the swept path.
    def fn(u,t):
        x,y,z,r,w=interp(keys,t)
        d=unit(sub(interp(keys,min(1,t+.0001))[:3],interp(keys,max(0,t-.0001))[:3]))
        reference=(0,0,1) if abs(d[0])>.985 else (1,0,0)
        xaxis=unit(sub(reference,mul(d,dot(reference,d))))
        back=unit(cross(xaxis,d))
        a=tau*(u-.5); sx,sz=sin(a),cos(a)
        if shape: sx,sz=shape(t,sx,sz)
        return add((x,y,z),add(mul(xaxis,r*sx),mul(back,w*sz)))
    if draw: mesh.surface(sides,(len(keys)-1)*steps,fn,material,skinner=skinfn)
    return fn


def tube(mesh,points,r,material,sides=7,skinfn=None):
    sweep(mesh,[(*p,r,r) for p in points],material,sides,1,skinfn=skinfn)


upper,lower,arms=Mesh(),Mesh(),Mesh()

def number_plate(x,y,u,v):
    # Screen-printed stencil, with two diagonally cut numerals and registration lines.
    x=u+.07*v-.035
    c=(202,218,203)
    if .125<v<.81:
        if .13<x<.48 and (x<.195 or x>.411 or v<.218 or v>.714):c=(25,48,62)
        if .55<x<.92 and (v<.218 or abs(x-(.91-.33*(v-.2)/.6))<.043):c=(25,48,62)
    if v>.90:c=(204,77,49)
    if x<.045 or x>.955:c=(101,133,138)
    return tuple(max(0,min(255,n+(1 if (x+y)%3<1 else -1))) for n in c)
number_ink=tex("Woven dorsal identification 07",192,112,number_plate)
kit=mat("Race cut","ffffff",.78,image=number_ink)
tailor((upper,lower,arms),kit)
# Double the collar back against the nape so the inside of the torso stays
# covered as the cervical chain flexes forward over the upper back.
def band(u,v):
    a=tau*u
    r,y,z=interp([(.97,1.318,-.187),(1.,1.351,-.221),(.92,1.372,-.237),
                  (.88,1.382,-.245),(.83,1.383,-.246),(.72,1.379,-.245),
                  (.44,1.366,-.239),(.19,1.361,-.237)],v)
    return (.072*r*sin(a),y-.018*cos(a),z-.060*r*cos(a))
upper.surface(56,21,band,navy,skinner=lambda v,u:((7,16,0,0),(1-v*.65,v*.65,0,0)),flip=True)
knitted=mat("Glove / woven back","ffffff",.72,image=tex("Glove knit",1024,768,knit))
grips=[Mesh() for _ in range(5)]
fit_gloves(arms,knitted,grips)

# Indexed anatomical head with concentric eyelid, lip and ear topology.
head=Mesh()
eyes=Mesh()
eyewear=Mesh()
head_points,head_uv,head_faces=read_head()
skin_surface=SkinSurface(head_points,head_faces)
doc["images"].append({"name":"Bronze portrait atlas","mimeType":"image/jpeg","bufferView":buf((ASSETS/"bronze-head.jpg").read_bytes())})
doc["textures"].append({"sampler":0,"source":len(doc["images"])-1})
face_skin=mat("Portrait / Bronze skin","f1e7e5",.68,image=len(doc["textures"])-1)
head.indexed([fit(p) for p in head_points],head_uv,head_faces,face_skin)

def eye_colour(x,y,u,v):
    polar=pi*(1-v)
    angle=tau*u
    radial=sin(polar)/.49
    if polar<.520:
        rays=.5+.3*sin(47*angle+sin(7*angle)+radial*6)+.17*sin(79*angle-radial*11)
        flecks=max(0,sin(23*angle+8*radial))**6
        if radial<.43: colour=(23,24,24)
        elif radial>.94: colour=(59,66,54)
        else:colour=tuple(c+k*rays+h*flecks for c,k,h in ((66,46,16),(70,44,6),(44,23,2)))
        glint=exp(-((radial*cos(angle)+.26)/.095)**2-((radial*sin(angle)-.29)/.125)**2)
        return tuple(int(c+(235-c)*glint*.77) for c in colour)
    shade=max(0,sin(angle))*max(0,cos(polar))*.10
    return tuple(int(c*(1-shade)) for c in (214,204,192))
eye_map=tex("Hazel iris and sclera",512,512,eye_colour)
eye_mat=mat("Eye / wet cornea","ffffff",.22,.025,image=eye_map)
# Thin individual hair ribbons sit on the brow ridge and soften into the temples.
def brow_hairs(x,y,u,v):
    envelope=max(.001,sin(pi*u)**.38)*(1-.55*u)
    centre=.51+.025*sin(9*u)
    dist=abs(v-centre)/(envelope*.43)
    direction=x-9*v-16*v*u+sin(11*u+v)*1.6
    fibers=.5+.5*sin(direction*1.65+sin(direction*.55))
    edge=.22*sin(direction*.78)+.12*sin(direction*1.72)
    alpha=max(0,min(1,(.94-dist+edge)/.54))*(.63+.32*fibers)
    colour=(74+20*fibers,54+18*fibers,46+14*fibers)
    return (*[int(c) for c in colour],int(233*alpha))
brow_mat=mat("Brows / tapered ash-brown hairs","ffffff",.86,image=tex("Brow fibres",512,128,brow_hairs,True))
doc["materials"][brow_mat]["alphaMode"]="BLEND"
for s in (-1,1):
    def globe(u,v):
        a=tau*u;p=pi*v
        dx=.138*sin(p)*cos(a)
        dz=.153*cos(p)
        toe=s*.072
        x=s*.308+dx*cos(toe)+dz*sin(toe)
        y=7.284+.136*sin(p)*sin(a)+.003*cos(p)
        z=1.2455+dz*cos(toe)-dx*sin(toe)
        return fit((x,y,z))
    eyes.surface(52,42,globe,eye_mat,flip=True)
    def brow(u,v):
        x=s*(.11+.455*u)
        y=7.420+.053*sin(pi*u*.88)-.028*u+.005*s*sin(pi*u)+(v-.5)*.100
        return fit((x,y,skin_surface.front(x,y)+.0065))
    head.surface(32,8,brow,brow_mat,flip=s<0)
# Taper a short cut from the crown to the nape, in the *fitted* frame.
# Expanding the neutral skull first loses the relief when fit() shapes the neck.
def smooth(t):
    t=max(0,min(1,t))
    return t*t*(3-2*t)


def hair_edge(p):
    x,y,z=p
    u=smooth((z+.23)/.68)
    lower=6.66+.86*u+.026*sin(7*x)**2+.010*sin(23*x+1)
    return min(y-lower,.75-z,.79-abs(x))


def fibres(x,y,u,v):
    # Keep the direction consistent between the fine fibres and the locks.
    # Feather their tips at different lengths rather than clipping a dark line.
    t=u+.011*sin(17*u+v*3)+.003*sin(38*u-2*v)+.002*v*sin(85*u)
    strand=.5+.5*sin(2319*t+2*sin(628*t+v*8)+1.4*sin(118*u+v*17))
    tuft=.5+.5*sin(261*t+1.6*sin(80*t)+v*5)
    grain=(sin(x*14.19+y*51.57)*17431.1)%1.
    end=.09+.11*(1-tuft)+.094*(1-strand)+.057*grain
    density=smooth((v-end+.105)/.30)*.73+.27*smooth((v-.01)/.38)
    light=(.50+.41*strand+.29*tuft+.31*grain)*(.82+.18*smooth(v/.55))
    return (int(63*light),int(45*light),int(36*light),round(255*density))


hair=mat("Short hair / espresso","ffffff",.72,image=tex("Nape / tapered fibres",1024,128,fibres,True))
doc["materials"][hair]["alphaMode"]="BLEND"
doc["samplers"].append(dict(doc["samplers"][0],wrapT=33071))
doc["textures"][-1]["sampler"]=len(doc["samplers"])-1
hair_faces=[]
hair_points=list(head_points)
cuts={}
for f in head_faces:
    if min(head_points[i][1] for i,t in f)>7.91: continue
    polygon=[]
    for (i,_),(j,_) in zip(f,f[1:]+f[:1]):
        a,b=head_points[i],head_points[j]
        m,n=hair_edge(a),hair_edge(b)
        if m>=0: polygon.append((i,i))
        if (m>=0)!=(n>=0):
            edge=(min(i,j),max(i,j))
            if edge not in cuts:
                cuts[edge]=len(hair_points)
                hair_points.append(mix(a,b,m/(m-n)))
            polygon.append((cuts[edge],cuts[edge]))
    if len(polygon)>=3: hair_faces.append(polygon)


def short_cut(point):
    x,y,z=point
    angle=atan2(x,.36-z)
    rise=max(0,hair_edge(point))
    height=smooth(rise/.39)
    thickness=.00065+height*(.0063+.00065*sin(31*angle+y*4)+.00049*sin(67*angle))
    # Start slightly above the skin. Fade the volume under the helmet band.
    thickness*=1-.46*smooth((y-7.03)/.26)
    outward=unit((-sin(angle),.22-.39*height,cos(angle)))
    return add(fit(point),mul(outward,thickness)),(.5+angle/tau,min(.972,.023+rise/.59))


hair_pos,hair_uv=zip(*(short_cut(p) for p in hair_points))
head.indexed(hair_pos,hair_uv,hair_faces,hair)
jaw=SkinSurface([(y,z,x) for x,y,z in head_points],head_faces,min_depth=.22)
under_jaw=SkinSurface([(x,z,-y) for x,y,z in head_points],head_faces,min_depth=-6.85)
webbing=mat("Helmet / woven chin strap","30343b",.85)
for s in (-1,1):
    for path in ([(7.98,.78),(7.65,.78),(7.44,.78),(7.17,.77),(6.94,.72),(6.70,.69),
                  (6.59,.77),(6.49,.89),(6.43,1.015),(6.405,1.084)],
                 [(7.95,-.025),(7.58,-.025),(7.34,.041),(7.09,.14),(6.94,.23),(6.80,.43),(6.70,.69)]):
        def sidetape(u,v):
            y,z=interp(path,v)
            z+=(u-.5)*.064
            x=jaw.front(y,z,.47)+.009
            return fit((s*x,y,z))
        upper.surface(3,30,sidetape,webbing,flip=s<0)
def chintape(u,v):
    z=1.084+(u-.5)*.064
    xmax=jaw.front(6.405,z,.438)+.009
    x=(2*v-1)*xmax
    y=-under_jaw.front(x,z,-6.41)-.007
    endpoint=-under_jaw.front(xmax,z,-6.41)-.007
    y+=(6.405-endpoint)*abs(2*v-1)**6
    return fit((x,y,z))
upper.surface(3,36,chintape,webbing)

def lens_paint(x,y,u,v):
    optics=[(37,39,68),(70,83,145),(41,157,174),(188,158,103),(152,90,128)]
    i=min(3,int(v*4));fade=v*4-i
    color=mix(optics[i],optics[i+1],fade)
    refl=exp(-((u-.35+.2*v)/.025)**2)*15+exp(-((v-.52+.09*sin(u*tau))/.022)**2)*30
    return tuple(int(min(255,n+refl)) for n in color)
lens_map=tex("Spectral lens coating",512,256,lens_paint)
optic=mat("Curved panoramic shield","ffffff",.22,.31,image=lens_map)
doc["materials"][optic].update(alphaMode="BLEND")
doc["materials"][optic]["pbrMetallicRoughness"]["baseColorFactor"][3]=.095
def visor(u,v):
    a=(u-.5)*3.53
    notch=exp(-(a/.20)**2)
    temple=max(0,(abs(a)-.98)/.80)
    bottom=1.459-.004*sin(abs(a)*2)+.022*temple**1.5+.017*notch
    top=1.508-.010*abs(sin(a))
    f=.97+.03*sin(pi*v)
    return (sin(a)*.094*f,bottom+(top-bottom)*v,-.312-cos(a)*.113*f)
eyewear.surface(48,9,visor,optic,flip=True)
tube(eyewear,[visor(i/48,0) for i in range(49)],.00052,optic_edge)
for s in (-1,1):
    tip=0 if s<0 else 1
    tube(eyewear,[visor(tip-s*i/64,1) for i in range(15)],.0017,ink)
    tube(eyewear,[visor(tip,1),(s*.087,1.492,-.278),(s*.084,1.489,-.271),(s*.083,1.482,-.260)],.0026,ink)


# Offset straps, shell and optical parts all move in the skull frame.
build_helmet(upper,interp,mat,ivory,ink,light,carbon,rubber)


def rotate_x(p,a):
    x,y,z=p
    return (x,y*cos(a)-z*sin(a),y*sin(a)+z*cos(a))


def pedal_pose(side,angle):
    hip=(side*.105,1.005,.148)
    crank_length=.1725
    pedal=(side*.105,.31+side*crank_length*cos(angle),-side*crank_length*sin(angle))
    foot_pitch=side*.095*sin(angle)-.045
    ankle=add(pedal,rotate_x((0,.077,.105),foot_pitch))
    dy,dz=sub(ankle,hip)[1:]
    span=sqrt(dy*dy+dz*dz)
    thigh,shin=.417,.417
    assert span < thigh+shin
    along=(thigh*thigh-shin*shin+span*span)/(2*span)
    height=sqrt(thigh*thigh-along*along)
    knee=(hip[0],hip[1]+(along*dy-height*dz)/span,hip[2]+(along*dz+height*dy)/span)
    return hip,knee,ankle,foot_pitch,pedal


def rest_pose(side):
    hip=(side*.105,1.005,.148)
    knee=add(hip,mul((0,-.8,-.6),.417))
    ankle=add(knee,mul((0,-.95,sqrt(1-.95**2)),.417))
    tilt=-.045
    pedal=sub(ankle,rotate_x((0,.077,.105),tilt))
    return hip,knee,ankle,tilt,pedal


rig=len(doc["nodes"])
doc["nodes"].append({"name":"Rig","children":[]})
doc["scenes"][0]["nodes"].append(rig)
joints=[]
inv_bind=[]
for s in (-1,1):
    hip,knee,ankle,tilt,pedal=rest_pose(s)
    base=len(joints)
    for k,(label,pt,parent) in enumerate(zip(("Thigh","Shin","Foot"),(hip,knee,ankle),((0,0,0),hip,knee))):
        idx=len(doc["nodes"]); joints.append(idx)
        par=rig if k==0 else idx-1
        doc["nodes"][par].setdefault("children",[]).append(idx)
        doc["nodes"].append({"name":("L_" if s<0 else "R_")+label,"translation":sub(pt,parent)})
        x,y,z=pt
        inv_bind.append((1,0,0,0,0,1,0,0,0,0,1,0,-x,-y,-z,1))

    def rigid(v,u,base=base):
        return ((base+2,0,0,0),(1,0,0,0))
    def shoe_world(p):
        return add(pedal,rotate_x(p,tilt))
    solekeys=[(-.108,.008,.023),(-.099,.028,.034),(-.076,.042,.044),(-.043,.05,.05),
              (-.009,.051,.056),(.030,.049,.069),(.068,.044,.086),(.097,.039,.096),
              (.123,.035,.092),(.149,.034,.083),(.162,.027,.063),(.166,.010,.048)]
    def footwear(u,t):
        z,w,h=interp(solekeys,t); a=tau*u
        # Flat medial sole and an arched last over the instep.
        y=.008+max(0,(.38+.62*cos(a))*h)
        return shoe_world((w*sin(a),y,z))
    def upper_material(u,v):
        c=cos(tau*u)
        if c<-.28:return carbon
        if c<-.15:return titanium
        if .79<v<.92 and c<.61:return navy
        if v<.23 and c<.21:return rubber
        return shoe
    lower.surface(32,33,footwear,upper_material,rigid,flip=True)
    def panel(u,t):
        a=tau*u
        return add(footwear(s*u,t),rotate_x((s*.0017*sin(a),.0016*cos(a),0),tilt))
    # A bonded heel counter, toe perforations, tension cables and milled dial caps.
    for u in [.12,.16,.20]:
        for i in range(7):
            t=.232+i*.023+u*.16
            lower.surface(6,1,lambda a,b:panel(u+.0045*b*cos(tau*a),t+.0045*b*sin(tau*a)),navy,rigid)
    for t in (.438,.566):
        for sign in (-1,1):
            tube(lower,[panel(-.15+.32*i/14,t+sign*.044*(1-i/14)) for i in range(15)],.0011,ink,6,rigid)
        tube(lower,[panel(-.15,t+i*.022) for i in range(-2,3)],.0024,carbon,6,rigid)
        dial=add(footwear(s*.17,t),(s*.002,.002,0))
        rings=[(*add(dial,(s*x,0,0)),r,r) for x,r in [(0,.006),(.002,.011),(.005,.011),(.007,.007),(.0071,.0004)]]
        sweep(lower,rings,ink,18,1,skinfn=rigid)
        sweep(lower,[(*add(dial,(s*x,0,0)),r,r) for x,r in [(.0054,.0106),(.0066,.0096),(.0077,.0079),(.0077,.006)]],
              titanium,20,1,skinfn=rigid)
        tube(lower,[add(dial,(s*.008,.002,0)),add(dial,(s*.008,.006,0))],.00075,light,6,rigid)
    tube(lower,[panel(.195+.038*sin(i*.27),.61+i*.015) for i in range(18)],.0015,navy,6,rigid)
    tube(lower,[panel(.244,.68+i*.014) for i in range(16)],.0013,titanium,6,rigid)
    # The cleat shares the foot joint and leaves the contact point unchanged.
    sweep(lower,[(*shoe_world((0,.006,z)),w,.0038) for z,w in [(-.03,.013),(-.012,.022),(.028,.021)]],
          rubber,12,1,skinfn=rigid)
    def heel_flash(u,v):
        return add(footwear((.17+.115*u)*s,.80+.11*v),(s*.0009,0,.001))
    lower.surface(6,5,heel_flash,light,rigid,flip=s>0)

pelvis_joint=len(doc["nodes"])
doc["nodes"].append({"name":"Pelvis"})
doc["nodes"][rig]["children"].append(pelvis_joint)
joints.append(pelvis_joint)
inv_bind.append((1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1))
spine=len(doc["nodes"])
doc["nodes"].append({"name":"Shoulders","translation":[0,1,0]})
doc["nodes"][rig]["children"].append(spine)
joints.append(spine)
inv_bind.append((1,0,0,0,0,1,0,0,0,0,1,0,0,-1,0,1))
for side in ("L","R"):
    for joint in ("Elbow","Cuff","Palm"):
        anchor=len(doc["nodes"])
        doc["nodes"].append({"name":side+"_"+joint})
        doc["nodes"][rig]["children"].append(anchor)
        joints.append(anchor)
        inv_bind.append((1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1))
for side in ("L","R"):
    anchor=len(doc["nodes"])
    doc["nodes"].append({"name":side+"_Index"})
    doc["nodes"][rig]["children"].append(anchor)
    joints.append(anchor)
    inv_bind.append((1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1))
for name in ("Neck","Head","L_UpperArm","R_UpperArm","L_Clavicle","R_Clavicle",
             "Lumbar","Thoracic","CervicalMid","CervicalUpper","L_Scapula","R_Scapula",
             "L_Eye","R_Eye","L_Deltoid","R_Deltoid","L_Glute","R_Glute"):
    anchor=len(doc["nodes"])
    doc["nodes"].append({"name":name})
    doc["nodes"][rig]["children"].append(anchor)
    joints.append(anchor)
    inv_bind.append((1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1))
doc["skins"]=[{"name":"Rider","joints":joints,"skeleton":rig,"inverseBindMatrices":accessor(inv_bind,"f","MAT4")}]
for mesh,name in [(lower,"RoadLower"),(arms,"RoadArms"),(upper,"RoadUpper"),
                  (head,"Portrait"),(eyes,"Eyes"),(eyewear,"Eyewear")]:
    mesh.build(name,0)

def sagittal(a,b):
    return atan2(b[2]-a[2],b[1]-a[1])


samples=48
time=accessor([(i/samples,) for i in range(samples+1)],"f","SCALAR",True)
anim={"name":"Pedalling","samplers":[],"channels":[]}
for si,s in enumerate((-1,1)):
    rh,rk,ra,rt,_=rest_pose(s)
    rotations=[[],[],[]]
    for i in range(samples+1):
        hip,knee,ankle,tilt,_=pedal_pose(s,tau*i/samples)
        thigh=sagittal(hip,knee)-sagittal(rh,rk)
        shin=sagittal(knee,ankle)-sagittal(rk,ra)
        for channel,angle in zip(rotations,(thigh,shin-thigh,tilt-rt-shin)):
            angle=atan2(sin(angle),cos(angle))
            q=(sin(angle/2),0,0,cos(angle/2))
            if channel and dot(q,channel[-1])<0:q=mul(q,-1)
            channel.append(q)
    for k,channel in enumerate(rotations):
        out=accessor(channel,"f","VEC4")
        anim["channels"].append({"sampler":len(anim["samplers"]),"target":{"node":joints[si*3+k],"path":"rotation"}})
        anim["samplers"].append({"input":time,"output":out,"interpolation":"LINEAR"})
roll=[.011*sin(tau*i/samples) for i in range(samples+1)]
out=accessor([(0,0,sin(a),cos(a)) for a in roll],"f","VEC4")
anim["channels"].append({"sampler":len(anim["samplers"]),"target":{"node":spine,"path":"rotation"}})
anim["samplers"].append({"input":time,"output":out,"interpolation":"LINEAR"})
doc["animations"]=[anim]
while len(data)%4:data.append(0)
doc["buffers"]=[{"byteLength":len(data)}]
js=json.dumps(doc,separators=(",",":"),ensure_ascii=True).encode()
js+=b" "*(-len(js)%4)
payload=struct.pack("<I4s",len(js),b"JSON")+js+struct.pack("<I4s",len(data),b"BIN\0")+data
TARGET.parent.mkdir(parents=True,exist_ok=True)
TARGET.write_bytes(struct.pack("<4sII",b"glTF",2,12+len(payload))+payload)
render_meshes=(upper,arms,lower,head,eyes,eyewear)
print("Baked",TARGET.name, "triangles", sum(len(g[1])//3 for mesh in render_meshes for g in mesh.groups.values()),
      "surfaces",sum(len(mesh.groups) for mesh in render_meshes),"bytes",TARGET.stat().st_size)
