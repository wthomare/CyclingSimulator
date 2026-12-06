"""Repack only the head from MakeHuman hm08 and the CC0 Bronze skin.

python prepare_portrait.py artifacts/portrait-sources/hm08.obj artifacts/portrait-sources/young_lightskinned_male_diffuse_Bronze.png
Offline authoring dependency for extracting the atlas: Pillow.
"""
import sys
from math import exp
from random import Random
from pathlib import Path
from collections import defaultdict
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter


def parse_obj(path):
    vertices, uv, faces = [], [], []
    group = ""
    for line in Path(path).read_text().splitlines():
        cols = line.split()
        if not cols:
            continue
        if cols[0] == "v":
            vertices.append(tuple(map(float, cols[1:])))
        elif cols[0] == "vt":
            uv.append(tuple(map(float, cols[1:])))
        elif cols[0] == "g":
            group = cols[1]
        elif cols[0] == "f" and group == "body":
            face = [tuple(int(i)-1 for i in item.split("/")[:2]) for item in cols[1:]]
            if sum(vertices[i][1] for i,t in face)/len(face) > 5.92:
                faces.append(face)
    return vertices, uv, faces


def island(u,v):
    if u<.08: return "socket_r"
    if u<.16: return "socket_l"
    if u<.52: return "neck"
    return "mouth" if v<.144 else "face"


def groom(patch,polys,coords,points,left,top):
    """Faint follicle tint and short individual whiskers in lower-face UV space."""
    mask=Image.new("L",patch.size)
    paint=ImageDraw.Draw(mask)
    for f in polys:
        weights=[]
        for i,t in f:
            x,y,z=points[i];x=abs(x)
            jaw=max(0,min(1,(6.57+.27*x-y)/.19))*max(0,min(1,(z-.36)/.3))
            lips=exp(-((y-6.57)/.118)**4-(x/.27)**4)
            temple=exp(-((z-.70)/.13)**4)*max(0,min(1,(x-.51)/.17))*max(0,min(1,(7.53-y)/.12))
            cheek=max(0,min(1,(y-6.66)/.28))
            weights.append(max(jaw*(1-lips),temple*cheek*.85))
        paint.polygon([(coords[t][0]-left,coords[t][1]-top) for i,t in f],fill=round(255*sum(weights)/len(weights)))
    mask=mask.filter(ImageFilter.GaussianBlur(4))
    a=mask.load();pix=patch.load()
    rng=Random(87)
    for y in range(patch.height):
        for x in range(patch.width):
            weight=a[x,y]/255
            if weight<.01:continue
            r,g,b=pix[x,y]
            weight*=max(0,min(1,(.78-g/max(1,r))/.15)) if g/r<.48 else 1
            k=weight*(.032+(.16*rng.random() if rng.random()<.20 else 0))
            pix[x,y]=(int(r*(1-k)),int(g*(1-.89*k)),int(b*(1-.69*k)))


def prepare(source, skin):
    positions, uv, faces=parse_obj(source)
    picture=ImageEnhance.Color(Image.open(skin).convert("RGB")).enhance(.76)
    if picture.size!=(2048,2048):
        raise ValueError("The source atlas must use the 2048 px Bronze mapping")
    # Rectangles reserve a filtering border. UV corners retain their relative positions.
    atlas=Image.new("RGB",(1024,1408),(165,109,77))
    destinations={"face":(0,0,False),"neck":(740,0,True),"mouth":(740,490,True),
                  "socket_l":(740,860,False),"socket_r":(740,1060,False)}
    by_island=defaultdict(list)
    for f in faces:
        names={island(*uv[t]) for i,t in f}
        assert len(names)==1
        by_island[names.pop()].append(f)
    texcoords={}
    for name,polys in by_island.items():
        ids={t for f in polys for i,t in f}
        coords={t:(2048*uv[t][0],2048*(1-uv[t][1])) for t in ids}
        left=int(min(x for x,y in coords.values()))-6
        top=int(min(y for x,y in coords.values()))-6
        right=int(max(x for x,y in coords.values()))+7
        bottom=int(max(y for x,y in coords.values()))+7
        patch=picture.crop((left,top,right,bottom))
        if name=="face":groom(patch,polys,coords,positions,left,top)
        mask=Image.new("L",patch.size)
        paint=ImageDraw.Draw(mask)
        for f in polys:
            paint.polygon([(coords[t][0]-left,coords[t][1]-top) for i,t in f],fill=255)
        mask=mask.filter(ImageFilter.MaxFilter(11))
        tx,ty,rotate=destinations[name]
        if rotate:
            patch=patch.transpose(Image.Transpose.ROTATE_270)
            mask=mask.transpose(Image.Transpose.ROTATE_270)
        assert tx+patch.width<=atlas.width and ty+patch.height<=atlas.height
        atlas.paste(patch,(tx,ty),mask)
        for t,(x,y) in coords.items():
            px,py=x-left,y-top
            if rotate: px,py=bottom-top-py,px
            texcoords[t]=((tx+px)/atlas.width,1-(ty+py)/atlas.height)
    output=Path(__file__).parent/"portrait"
    output.mkdir(exist_ok=True)
    atlas.resize((768,1056),Image.Resampling.LANCZOS).save(output/"bronze-head.jpg",quality=94,subsampling=0,optimize=True)
    point_ids=sorted({i for f in faces for i,t in f})
    uv_ids=sorted(texcoords)
    remap_pos={p:i+1 for i,p in enumerate(point_ids)}
    remap_uv={p:i+1 for i,p in enumerate(uv_ids)}
    with (output/"head.obj").open("w",encoding="ascii",newline="\n") as out:
        out.write("# Head and neck excerpt from MakeHuman hm08 (CC0), UV atlas repacked.\n")
        for i in point_ids: out.write("v %.4f %.4f %.4f\n"%positions[i])
        for i in uv_ids: out.write("vt %.8f %.8f\n"%texcoords[i])
        for f in faces: out.write("f "+" ".join(f"{remap_pos[p]}/{remap_uv[t]}" for p,t in f)+"\n")


if __name__=="__main__":
    prepare(*sys.argv[1:])
