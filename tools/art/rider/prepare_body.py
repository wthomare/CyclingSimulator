"""Extract a fitted CC0 MakeHuman body cage for the race kit."""
import sys
from pathlib import Path
from collections import defaultdict

def extract(src):
    points=[]
    faces=defaultdict(list)
    for line in (src/"hm08.obj").read_text().splitlines():
        c=line.split()
        if not c: continue
        if c[0]=="v": points.append(tuple(map(float,c[1:])))
        elif c[0]=="g": group=c[1]
        elif c[0]=="f": faces[group].append([int(k.split("/")[0])-1 for k in c[1:]])
    for target,weight in [("caucasian-male-young",1),("universal-male-young-maxmuscle-averageweight",.84)]:
        for line in (src/(target+".target")).read_text().splitlines():
            if not line.strip() or line.startswith("#"): continue
            n,*delta=line.split()
            points[int(n)]=tuple(a+weight*float(b) for a,b in zip(points[int(n)],delta))
    return points,faces

if __name__=="__main__":
    p,faces=extract(Path(sys.argv[1]))
    # Retain only the body. Hands, shoes, neck and head have separate geometry.
    def keep(point):
        x,y,z=point
        wrist=(abs(x)-3.553)*1.329+(3.899-y)*1.265+(z-.192)*1.876
        return -7.49<y<6.87 and (abs(x)<3 or wrist<7.5)
    body=[f for f in faces["body"] if any(keep(p[i]) for i in f)]
    ids=sorted({i for f in body for i in f})
    index={p:i+1 for i,p in enumerate(ids)}
    with Path(__file__).with_name("athlete.obj").open("w",encoding="ascii",newline="\n") as out:
        out.write("# Adapted MakeHuman hm08 / CC0. See tools/licenses/MakeHuman-visage.txt\n")
        for i in ids: out.write("v %.5f %.5f %.5f\n"%p[i])
        for f in body: out.write("f "+" ".join(str(index[i]) for i in f)+"\n")
