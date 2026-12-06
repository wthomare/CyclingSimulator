"""Author and bake the original cycling kit, fitted helmet and pedalling skin to glTF 2.
Python 3 standard library only. Axes are Godot metres, Y up, forward -Z.
Run from any folder with python tools/art/rider/build.py.
"""
from pathlib import Path
from math import sin, cos, pi, tau, sqrt, exp, atan2, asin, floor
import json
import struct
import zlib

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
    types = {"f": 5126, "H": 5123, "B": 5121}
    pack = struct.Struct("<"+str(len(rows[0]))+fmt).pack
    entry = {"bufferView": buf(b"".join(pack(*r) for r in rows)), "componentType": types[fmt], "count": len(rows), "type": typ}
    if limits:
        entry.update(min=list(map(min, zip(*rows))), max=list(map(max, zip(*rows))))
    doc["accessors"].append(entry)
    return len(doc["accessors"]) - 1


def png(w, h, fn):
    def chunk(name, body):
        return struct.pack(">I", len(body))+name+body+struct.pack(">I", zlib.crc32(name+body))
    rows = bytearray()
    for y in range(h):
        rows.append(0)
        for x in range(w):
            rows.extend(fn(x, y, (x+.5)/w, (y+.5)/h))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">2I5B",w,h,8,2,0,0,0))
            +chunk(b"IDAT", zlib.compress(bytes(rows),8))+chunk(b"IEND", b""))


def tex(name, w, h, fn):
    doc["images"].append({"name": name, "mimeType": "image/png", "bufferView": buf(png(w,h,fn))})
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


def jersey_paint(x,y,u,v):
    # Centre back at u=.5. Dye-sublimated yoke swept obliquely to the sleeve.
    d = abs(2*u-1)
    seam = .32 + .19*d + .045*sin(u*tau+.4)
    if d>.69:
        colour=(19,39,58)
    elif v<seam:
        colour=(216,76,45) if d<.57 else (151,53,45)
    elif v<seam+.012:
        colour=(238,230,206)
    else:
        colour=(29,54,76) if d<.48 else (27,45,65)
    # Large tapered chevron, centered across shoulder blades; no sponsor marks.
    if d<.40 and seam+.040 < v-.32*d < seam+.099:
        colour=(210,235,219)
    if d<.33 and seam+.110 < v-.32*d < seam+.130:
        colour=(89,213,206)
    if .45<d<.49 and .48<v<.89:
        colour=(217,81,49)
    if .295<u<.705 and .698<v<.955:
        # Three assembled pockets share the silhouette and cannot intersect the hem.
        fold=min(abs(u-cut) for cut in (.295,.432,.568,.705))
        colour=(42,64,82) if fold>.0035 else (21,40,55)
        if v<.712:colour=(91,120,134)
        if .466<u<.534 and v<.716:colour=(172,220,207)
        if fold>.006:
            shade=int(5*cos(24*(u-.5)))
            colour=tuple(n+shade for n in colour)
    # Fine jacquard and shadow in side-panel perforations.
    grain=(1 if (x+y)%3==0 else -1)
    shade=grain+(2 if (x-y//2)%7<2 else 0)
    return tuple(max(0,min(255,n+shade)) for n in colour)


def weave(x,y,u,v):
    return (int(128+19*sin(x*pi/2)*cos(y*pi/3)), int(128+17*sin(y*pi/2)*cos(x*pi/3)), 251)


cloth = tex("Dye sublimation | graphite / vermilion", 512,512,jersey_paint)
weft = tex("Technical knit | tangent weave", 192,192,weave)
jersey = mat("Aeroweave / printed panels","ffffff",.72,image=cloth,normal=weft)
navy = mat("Midnight stretch textile","212f42",.82)
bib = mat("Graphite bib satin","283442",.66)
grip = mat("Silicone cuff","172632",.58)
sleeve = mat("Vermilion shoulder panels","df5b40",.67)
light = mat("Reflective glacier filament","c3ffea",.36,.18,(.12,.53,.44))
ivory = mat("Ceramic pearl helmet","e9e9dc",.29,.19)
ink = mat("Graphite EPS and vent cavities","121c28",.74)
rubber = mat("Matte elastomer","24303c",.83)
skin = mat("Warm skin","ac7765",.65)
warm = mat("Ear and lip","936052",.66)
carbon = mat("Exposed carbon shoe sole","22303e",.36,.36)
shoe = mat("Microfibre shoe upper","d2dfdb",.50)
titanium = mat("Anodised titanium","708188",.29,.67)
optic = mat("Spectral wrap lens","579e9a",.19,.53)
optic_edge = mat("Lens bevel","97e1d6",.24,.39,(.035,.13,.11))
seal = mat("Indigo bonded seam","4c697c",.57)
sock = mat("Pale compression knit","a8c8c0",.80)
pocket = mat("Three-pocket woven panel","314a60",.75)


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
            attrs={"POSITION":accessor(pos,"f","VEC3",True),"NORMAL":accessor(norm,"f","VEC3"),"TEXCOORD_0":accessor(uv,"f","VEC2")}
            if skin_index is not None:
                joints,weights=zip(*skin_data)
                attrs.update(JOINTS_0=accessor(joints,"B","VEC4"),WEIGHTS_0=accessor(weights,"f","VEC4"))
            prim.append({"attributes":attrs, "indices":accessor([(x,) for x in indices],"H","SCALAR"),"material":material})
        doc["meshes"].append({"name":name,"primitives":prim})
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


def decal(mesh,fn,u0,u1,v0,v1,material,lift=.001):
    def patch(x,y):
        u=u0+(u1-u0)*x;v=v0+(v1-v0)*y;h=.0001
        normal=unit(cross(sub(fn(u+h,v),fn(u-h,v)),sub(fn(u,v+h),fn(u,v-h))))
        return add(fn(u,v),mul(normal,lift))
    mesh.surface(12,5,patch,material)


upper=Mesh()
# Continuous jersey shell over abdomen, rib cage, shoulder blades and trapezius.
torso_keys=[
 (0,1.006,.115,.134,.106),(0,1.038,.108,.146,.114),(0,1.085,.067,.137,.106),
 (0,1.137,.005,.14,.109),(0,1.196,-.066,.153,.12),(0,1.25,-.126,.165,.128),
 (0,1.292,-.177,.179,.119),(0,1.324,-.206,.184,.098),(0,1.345,-.222,.139,.080),
 (0,1.361,-.233,.08,.063),(0,1.385,-.244,.065,.060)]
def torso_shape(t,s,c):
    return (s*(1+.035*c),c*(1+.075*exp(-((t-.66)/.18)**2)*abs(s)))
torso=sweep(upper,torso_keys,lambda u,v:navy if v>.918 else grip if v<.049 else jersey,48,5,shape=torso_shape)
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
dorsal=mat("Race identification 07","ffffff",.77,image=number_ink)
decal(upper,torso,.419,.581,.335,.50,dorsal,.0024)
decal(upper,torso,.003,.012,.06,.953,seal,.0016)
# High collar and hem.
# The neck begins on the final jersey edge; both rings follow the collar plane.
def neck(u,v):
    a=tau*(u-.5);sx,cc=sin(a),cos(a)
    start=torso(u,1)
    rings=[start,(.059*sx,1.394+.017*cc,-.251+.053*cc),
           (.054*sx,1.409+.016*cc,-.265+.051*cc),(.062*sx,1.433+.022*cc,-.292+.059*cc)]
    return interp(rings,v)
upper.surface(48,12,neck,skin)
arms=Mesh()
def arm_paint(x,y,u,v):
    a=tau*u
    pronator=exp(-((v-.29)/.22)**2)*cos(a-.7)
    triceps=exp(-((v-.55)/.27)**2)*sin(2*a+.5)
    elbow=exp(-((v-.455)/.043)**2)*max(0,cos(a))
    grain=(1 if (x*29+y*17)%19<5 else 0)
    return tuple(int(max(0,min(255,c+9*pronator+5*triceps-7*elbow+grain))) for c in (174,122,105))
arm_skin=mat("Arms / warm dermis and tendons","ffffff",.72,image=tex("Arm dermis",192,192,arm_paint))
for s in (-1,1):
    armkeys=[(.141,1.323,-.195,.044,.052),(.165,1.315,-.194,.062,.077),
        (.184,1.283,-.178,.067,.070),(.193,1.245,-.169,.059,.064),(.197,1.203,-.166,.051,.056),
        (.204,1.148,-.169,.042,.044),(.209,1.109,-.183,.041,.039),
        (.209,1.080,-.215,.041,.048),(.208,1.052,-.261,.047,.049),
        (.207,1.010,-.332,.042,.041),(.205,.974,-.406,.029,.031),(.201,.953,-.451,.025,.025)]
    arm=sweep(arms,[(s*x,y,z,r,w) for x,y,z,r,w in armkeys],
        lambda u,v: sleeve if v<.317 else light if v<.329 else navy if v<.371 else arm_skin,32,5)
    sweep(arms,[(s*.201,.953,-.44,.023,.024),(s*.200,.946,-.455,.029,.028),
        (s*.202,.943,-.476,.035,.027),(s*.204,.939,-.503,.032,.024),
        (s*.204,.926,-.516,.03,.021),(s*.202,.914,-.517,.024,.016),(s*.201,.91,-.514,.011,.008)],rubber,22,2)
    tube(arms,[(s*.198,.965,-.46),(s*.201,.969,-.48),(s*.204,.963,-.498)],.0035,light)
    sweep(arms,[(s*.181,.946,-.463,.013,.012),(s*.173,.938,-.481,.014,.013),
        (s*.176,.92,-.49,.011,.01),(s*.180,.917,-.495,.005,.006)],navy,14,2)
    for knuckle in (-.017,-.005,.007,.018):
        x=s*(.203+knuckle)
        tube(arms,[(x,.953,-.497),(x+s*.001,.949,-.509),(x+s*.002,.930,-.521)],.0015,seal,6)
arms.build("RoadArms")

# Jaw, cheek, brow and bridge are displaced on one shell, with a planed chin.
facekeys=[(1.389,-.329,.024,.044),(1.398,-.337,.042,.063),(1.419,-.319,.058,.081),
    (1.448,-.308,.073,.089),(1.478,-.305,.080,.092),(1.506,-.305,.083,.092),
    (1.542,-.299,.085,.090),(1.566,-.292,.074,.080),(1.582,-.292,.042,.044)]
def face(u,v):
    y,z,w,d=interp(facekeys,v)
    a=tau*(u-.5); ss,cc=sin(a),cos(a)
    x=w*ss
    def bump(cx,cy,rx,ry):
        return exp(-((abs(x)-cx)/rx)**2-((y-cy)/ry)**2)
    nose=.042*bump(0,1.457,.014,.014)+.014*bump(.013,1.453,.007,.006)
    bridge=.022*bump(0,1.479,.012,.029)
    cheek=.013*bump(.045,1.458,.018,.02)-.005*bump(.050,1.433,.013,.016)
    mouth=.005*bump(.007,1.432,.018,.005)+.006*bump(0,1.423,.022,.005)
    chin=.009*bump(0,1.405,.022,.011)-.005*bump(0,1.415,.022,.004)
    return (x,y,z+d*cc-(nose+bridge+cheek+mouth+chin)*max(0,-cc)**2)

def complexion(x,y,u,v):
    py,_,w,_=interp(facekeys,1-v)
    a=tau*(u-.5);front=max(0,-cos(a));px=abs(w*sin(a))
    cheek=exp(-((px-.047)/.019)**2-((py-1.452)/.019)**2)*front
    stubble=max(0,min(1,(1.437+.014*abs(sin(a))-py)/.020))*min(1,front+.6)
    sideburn=exp(-((abs(a)-1.65)/.14)**4)*max(0,min(1,(py-1.451)/.02))
    shade=exp(-((px-.018)/.011)**2-((py-1.45)/.019)**2)*front
    grain=((x*187+y*73+(x*y)%199)%83)/83
    whiskers=stubble*(.40+.25*grain)
    c=mix((181+7*cheek,126-5*cheek,105-3*cheek),(103,83,76),whiskers)
    c=mix(c,(58,51,50),.76*sideburn)
    return tuple(int(max(0,min(255,n-9*shade+3*grain))) for n in c)
face_skin=mat("Portrait / cheeks, sideburn and beard shadow","ffffff",.73,image=tex("Portrait skin",384,320,complexion))
upper.surface(88,64,face,face_skin)

def facial_point(x,y,offset=0):
    lo,hi=0,1
    for _ in range(13):
        mid=(lo+hi)/2
        if interp(facekeys,mid)[0]<y:lo=mid
        else:hi=mid
    v=(lo+hi)/2
    w=interp(facekeys,v)[2]
    a=pi-asin(max(-.999,min(.999,x/w)))
    xx,yy,z=face((a/tau+.5)%1,v)
    return (xx,yy,z-offset)
upper_lip=mat("Upper lip / muted burnt umber","925a50",.63)
lower_lip=mat("Lower lip / reflected warmth","b87968",.58)
mouth_line=mat("Lip separation and nostrils","663e39",.81)
def lips(u,v,upper_half):
    x=(u-.5)*.056
    env=max(.001,1-(x/.028)**2)
    line=1.428+.002*(x/.028)**2
    bow=exp(-((abs(x)-.006)/.004)**2)
    y=line+env*((.004+.0028*bow)*v if upper_half else -.0055*v)
    return facial_point(x,y,.0008+env*sin(pi*v)*.0008)
upper.surface(26,3,lambda u,v:lips(u,v,True),upper_lip,flip=True)
upper.surface(26,3,lambda u,v:lips(u,v,False),lower_lip)
tube(upper,[lips(i/18,0,True) for i in range(19)],.00085,mouth_line)
for s in (-1,1):
    tube(upper,[facial_point(s*x,y,.0011) for x,y in [(.008,1.449),(.011,1.4505),(.015,1.451),(.017,1.45)]],.00115,mouth_line)
for s in (-1,1):
    ear=[(s*.073,1.433,-.283,.005,.008),(s*.08,1.443,-.282,.009,.014),
         (s*.083,1.463,-.282,.011,.016),(s*.080,1.477,-.281,.009,.014),(s*.075,1.482,-.28,.004,.007)]
    sweep(upper,ear,skin,16,2)
    tube(upper,[(s*.09,1.449,-.29),(s*.092,1.467,-.287),(s*.088,1.472,-.278)],.0024,warm)
    def concha(u,v):
        a=tau*u
        return (s*(.092+.0015*(1-v)),1.459+.011*v*cos(a),-.283+.006*v*sin(a))
    upper.surface(20,5,concha,warm,flip=s>0)
    tube(upper,[(s*.093,1.450,-.287),(s*.095,1.458,-.290),(s*.094,1.463,-.286)],.0019,skin)
    tube(upper,[(s*.079,1.508,-.31),(s*.078,1.468,-.309),(s*.065,1.415,-.297),(s*.036,1.398,-.305)],.0046,ink)
    tube(upper,[(s*.074,1.50,-.245),(s*.073,1.452,-.263),(s*.065,1.415,-.297)],.0045,ink)
tube(upper,[(-.037,1.398,-.305),(-.022,1.395,-.315),(0,1.394,-.323),
            (.022,1.395,-.315),(.037,1.398,-.305)],.0038,ink)

def lens_paint(x,y,u,v):
    optics=[(37,39,68),(70,83,145),(41,157,174),(188,158,103),(152,90,128)]
    i=min(3,int(v*4));fade=v*4-i
    color=mix(optics[i],optics[i+1],fade)
    refl=exp(-((u-.35+.2*v)/.025)**2)*15+exp(-((v-.52+.09*sin(u*tau))/.022)**2)*30
    return tuple(int(min(255,n+refl)) for n in color)
lens_map=tex("Spectral lens coating",128,64,lens_paint)
optic=mat("Curved panoramic shield","ffffff",.22,.31,image=lens_map)
def visor(u,v):
    a=(u-.5)*3.53
    notch=exp(-(a/.20)**2)
    temple=max(0,(abs(a)-.98)/.80)
    bottom=1.450-.004*sin(abs(a)*2)+.022*temple**1.5+.020*notch
    top=1.504-.010*abs(sin(a))
    f=.97+.03*sin(pi*v)
    return (sin(a)*.094*f,bottom+(top-bottom)*v,-.312-cos(a)*.113*f)
upper.surface(48,9,visor,optic,flip=True)
tube(upper,[visor(i/40,1) for i in range(41)],.0035,ink)
tube(upper,[visor(i/48,0) for i in range(49)],.00145,optic_edge)
for s in (-1,1):
    tube(upper,[(s*.087,1.492,-.288),(s*.083,1.49,-.261),(s*.08,1.482,-.246)],.004,ink)

# Aerodynamic shell lofted from nape to brow. Open longitudinal channels reveal EPS.
helmet_rows=[(-.134,.003,.022,1.495),(-.109,.061,.071,1.504),(-.074,.095,.089,1.510),
    (-.030,.108,.103,1.512),(.025,.110,.106,1.508),(.072,.103,.098,1.493),
    (.113,.083,.079,1.484),(.145,.055,.049,1.481),(.166,.015,.020,1.486),(.17,.002,.006,1.489)]
def helmet(x,t,foam=False):
    dz,w,h,base=interp(helmet_rows,t);angle=x*pi/2
    return (w*sin(angle)*(.98 if foam else 1),base+h*cos(angle)-(.008 if foam else 0),-.303+dz)
upper.surface(42,32,lambda u,v:helmet(2*u-1,v,True),ink,flip=True)
centres=[-.72,-.36,0,.36,.72]
def channel(i,t):
    start,end=(.20,.77) if i in (0,4) else (.128,.84)
    k=(t-start)/(end-start)
    width=(sin(pi*k)**.62 if 0<k<1 else 0)*(.082 if i==2 else .066)
    return centres[i]-.07*sin(pi*t)*centres[i],width
for i in range(6):
    def shell(u,v,i=i):
        lo=-1 if i==0 else sum(channel(i-1,v))
        if i==5: hi=1
        else:
            c,w=channel(i,v);hi=c-w
        return helmet(lo+(hi-lo)*u,v)
    upper.surface(9,43,shell,ivory,flip=True)
for i in range(5):
    for sign in (-1,1):
        def wall(u,v,i=i,sign=sign):
            c,w=channel(i,v)
            return mix(helmet(c+sign*w,v),helmet(c+sign*w,v,True),u)
        upper.surface(1,43,wall,titanium,flip=sign<0)
for s in (-1,1):
    def flash(u,v,s=s):
        t=.44+.44*v
        p=helmet(s*(.852+.025*u+.045*v),t)
        return add(p,(s*.0009,.0006,0))
    upper.surface(2,20,flash,light,flip=s>0)
# Rear lens/light set into helmet tail; visible to the following camera.
def rear_lamp(u,v):
    x=(u-.5)*.068
    return (x,1.497+.009*v,-.143-.019*(x/.034)**2)
upper.surface(12,2,rear_lamp,mat("Tail reflector amber","fe7543",.29,.15,(.64,.13,.025)))
upper.build("RoadUpper")

def rotate_x(p,a):
    x,y,z=p
    return (x,y*cos(a)-z*sin(a),y*sin(a)+z*cos(a))


def pedal_pose(side,angle):
    hip=(side*.105,1.005,.148)
    pedal=(side*.105,.31+side*.17*cos(angle),-side*.17*sin(angle))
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


lower=Mesh()
rig=len(doc["nodes"])
doc["nodes"].append({"name":"Rig","children":[]})
doc["scenes"][0]["nodes"].append(rig)
joints=[]
inv_bind=[]
bone_angles={}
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

    keys=[]
    # Section widths follow the gluteal fold, vastus lateralis, patella,
    # gastrocnemius heads, achilles and lateral malleolus.
    for t,r,w,offset in [(0,.072,.077,0),(.11,.087,.10,.003),(.25,.088,.102,.008),
            (.40,.082,.092,.012),(.54,.075,.082,.012),(.68,.065,.069,.009),
            (.79,.056,.060,.005),(.9,.052,.054,.001),(1,.052,.053,0)]:
        x,y,z=mix(hip,knee,t);keys.append((x+s*offset,y,z,r,w))
    for t,r,w,offset in [(.10,.047,.048,.002),(.21,.054,.061,.006),(.32,.058,.068,.008),
            (.46,.052,.059,.006),(.61,.041,.046,.004),(.75,.031,.034,.002),
            (.89,.028,.03,0),(1,.030,.029,0)]:
        x,y,z=mix(knee,ankle,t);keys.append((x+s*offset,y,z,r,w))
    def smooth(k):
        k=max(0,min(1,k));return k*k*(3-2*k)
    def leg_weights(v,u,base=base):
        k=v*(len(keys)-1)
        seat=1-smooth((k-.35)/3.65)
        shin=smooth((k-6.65)/2.70)
        foot=smooth((k-15)/2)*.46
        return ((base,base+1,base+2,6),(1-shin-seat,shin-foot,foot,seat))
    def leg_fabric(u,v,s=s):
        k=v*(len(keys)-1)
        if k<5.4:
            outward=s*sin(tau*(u-.5))
            if .87<outward<.94 and 1<k<4.8:return seal
            if outward>.94 and 1<k<4.8:return navy
            return bib
        if k<5.9:return grip
        if k<6.12:return sleeve
        if k<12.5:return skin
        if k<12.8:return navy
        if k<13.2:return light
        return sock
    leg=sweep(lower,keys,leg_fabric,draw=False)
    def bib_surface(u,v):
        k=v*(len(keys)-1)
        if k>=3: return leg(u,v)
        a=tau*(u-.5);sx,front=sin(a),cos(a)
        # Two half-waists meet along the sagittal plane above the crotch.
        # The curved gusset opens into the two separate leg loops under the seat.
        waist_angle=atan2(sx,-front)
        x,y,z=torso(.5+waist_angle/tau,0)
        waist=(s*max(0,s*x),y,z)
        glute=(s*(.053+.106*s*sx),.979-.010*front+.016*abs(sx),.137-.095*front)
        seat_thigh=leg(u,1.65/(len(keys)-1))
        seat_thigh=add(seat_thigh,(0,.010,.030*(1-front)/2))
        return interp([waist,glute,seat_thigh,leg(u,3/(len(keys)-1))],k/3)
    lower.surface(38,(len(keys)-1)*4,bib_surface,leg_fabric,leg_weights)
    def rigid(v,u,base=base):
        return ((base+2,0,0,0),(1,0,0,0))
    def shoe_world(p):
        return add(pedal,rotate_x(p,tilt))
    solekeys=[(-.108,.008,.023),(-.099,.028,.034),(-.076,.042,.044),(-.043,.05,.05),
              (-.009,.051,.056),(.030,.049,.069),(.068,.044,.086),(.097,.039,.096),
              (.123,.035,.092),(.149,.034,.078),(.162,.027,.063),(.166,.010,.048)]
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
    for t in (.45,.58):
        points=[]
        for i in range(13):
            k=i/12
            points.append(add(footwear((k-.5)*.49,t+.032*(k-.5)),(0,.0016,0)))
        tube(lower,points,.0025,rubber,7,rigid)
        dial=add(footwear(s*.17,t),(s*.002,.002,0))
        rings=[(*add(dial,(s*x,0,0)),r,r) for x,r in [(0,.006),(.002,.011),(.005,.011),(.007,.007),(.0071,.0004)]]
        sweep(lower,rings,ink,18,1,skinfn=rigid)
    def heel_flash(u,v):
        return add(footwear((.17+.115*u)*s,.80+.11*v),(s*.0009,0,.001))
    lower.surface(6,5,heel_flash,light,rigid,flip=s>0)

pelvis_joint=len(doc["nodes"])
doc["nodes"].append({"name":"Pelvis"})
doc["nodes"][rig]["children"].append(pelvis_joint)
joints.append(pelvis_joint)
inv_bind.append((1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1))
doc["skins"]=[{"name":"Legs","joints":joints,"skeleton":rig,"inverseBindMatrices":accessor(inv_bind,"f","MAT4")}]
lower.build("RoadLower",0)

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
doc["animations"]=[anim]
while len(data)%4:data.append(0)
doc["buffers"]=[{"byteLength":len(data)}]
js=json.dumps(doc,separators=(",",":"),ensure_ascii=True).encode()
js+=b" "*(-len(js)%4)
payload=struct.pack("<I4s",len(js),b"JSON")+js+struct.pack("<I4s",len(data),b"BIN\0")+data
TARGET.parent.mkdir(parents=True,exist_ok=True)
TARGET.write_bytes(struct.pack("<4sII",b"glTF",2,12+len(payload))+payload)
print("Baked",TARGET.name, "triangles", sum(len(g[1])//3 for mesh in (upper,arms,lower) for g in mesh.groups.values()),
      "surfaces",sum(len(mesh.groups) for mesh in (upper,arms,lower)),"bytes",TARGET.stat().st_size)
