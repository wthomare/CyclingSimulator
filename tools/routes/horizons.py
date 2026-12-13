"""Render the complete atlas from the same metres and heights as the game."""
from pathlib import Path
import struct
from html import escape

roads=[]
for version,tag,count in [(2,b'CS05',24),(3,b'CS15',4)]:
    with open(f'src/Core/atlas-v{version}.bin','rb') as f:
        assert f.read(4)==tag
        for _ in range(count):
            n,length,base,datum=struct.unpack('<Iddd',f.read(28))
            points=[struct.unpack('<5f',f.read(20))[:3] for _ in range(n+1)]
            gain=sum(max(0,b[2]-a[2]) for a,b in zip(points,points[1:]))
            roads.append((points,length,gain))
        assert not f.read()

out=['''<svg xmlns="http://www.w3.org/2000/svg" width="1720" height="1140" viewBox="0 0 1720 1140" font-family="Segoe UI,Arial,sans-serif">
<title>Horizons · carte des vingt départs</title>
<desc>Les routes des quatre vallées, les quatre cols, le réseau central et les quatre boucles extérieures. Profils calculés sur les stations de la simulation.</desc>
<defs>
<radialGradient id="ocean"><stop stop-color="#133458"/><stop offset="1" stop-color="#080f20"/></radialGradient>
<pattern id="grid" width="66" height="66" patternUnits="userSpaceOnUse" x="9" y="34">
<path d="M66 0H0V66" stroke="#90c8e9" stroke-opacity=".13" fill="none"/></pattern>
</defs>
<rect width="100%" height="100%" fill="#091122"/>
<rect width="1104" height="1140" fill="url(#ocean)"/>
<rect width="1104" height="1140" fill="url(#grid)"/>
<g stroke-linejoin="round" stroke-linecap="round">''']
put=out.append
white,muted,hot,lime='#edf9ff','#a2bad4','#ff8293','#caff74'
colors=['#37ffdc','#ddff60','#80caff','#ff9e61']
def label(x,y,s,size=22,color=white,weight=600,anchor='start'):
    put(f'<text x="{x}" y="{y}" text-anchor="{anchor}" font-weight="{weight}" font-size="{size}" fill="{color}" stroke="#091122" stroke-width="6" paint-order="stroke">{escape(s)}</text>')
def line(points,color,width,opacity=1,fill='none'):
    p=' '.join(f'{x:.1f},{y:.1f}' for x,y in points)
    put(f'<polyline points="{p}" stroke="{color}" stroke-width="{width}" opacity="{opacity}" fill="{fill}"/>')
def circle(x,y,r,c,width,opacity=1):
    put(f'<circle cx="{x}" cy="{y}" r="{r}" fill="none" stroke="{c}" stroke-width="{width}" opacity="{opacity}"/>')
def xy(p):
    return 537+p[0]*.033,562+p[1]*.033
def km(d):
    return f'{d/1000:.2f}'.replace('.',',')
def samples(a,step):
    return a[:-1:step]+[a[-1]]
for i in range(1,9):
    circle(537,562,66*i,'#6fb9d8',1,.16)
for i,(a,d,g) in enumerate(roads):
    c=colors[i-24] if i>=24 else hot if 8<=i<12 else '#f1f8ff' if i<8 else '#839cbd'
    points=[xy(p) for p in samples(a,10)]
    w=4.2 if i>=24 else 2.4
    line(points,c,w*3.2,.079)
    line(points,'#071024',w+3)
    line(points,c,w)
for i in range(4):
    x,y=xy(roads[i+24][0][0])
    circle(x,y,6,colors[i],4)
    circle(*xy(roads[i][0][0]),4,white,3)
for i,(name,dx,dy) in enumerate([('Alpe d’Huez',0,36),('Ventoux',54,7),('Tourmalet',0,-20),('Galibier',-60,6)]):
    x,y=xy(roads[8+i][0][-1])
    circle(x,y,5,hot,4)
    label(round(x+dx),round(y+dy),name,19,hot,700,'middle')
names=['Le Lagon','Les Douze','Les Géants','Les Falaises']
for i,(x,y) in enumerate([(885,908),(875,160),(183,155),(327,875)]):
    label(x,y,names[i],25,colors[i],700,'middle')
    label(x,y+26,km(roads[24+i][1])+' km',18,white,500,'middle')
label(42,56,'C Y C L I N G   /   1 . 4 . 0',17,muted)
line([(42,1068),(207,1068)],white,3)
label(42,1100,'5 km',18)
label(1065,1100,'Tracés virtuels   ·   Profils des cols © IGN 2026',18,muted,400,'end')
label(1150,80,'H O R I Z O N S',26,lime)
label(1146,165,km(sum(r[1] for r in roads))+' km',72,white,750)
label(1150,206,'28 routes distinctes    /    20 départs',24,muted)
def profile(ids,y,name,c):
    x=1150
    line([(x,y-38),(1668,y-38)],'#29425b',1)
    d=sum(roads[i][1] for i in ids)
    g=sum(roads[i][2] for i in ids)
    label(x,y,name,27,c,700)
    label(1668,y,km(d)+' km',24,white,600,'end')
    label(1668,y+62,'+'+str(round(g))+' m',21,muted,600,'end')
    pts=[]
    offset=0
    peak=max(p[2] for i in ids for p in roads[i][0])
    for i in ids:
        a,length,_=roads[i]
        for j in range(0,len(a),max(1,int(d/850))):
            pts.append((x+385*(offset+j*length/(len(a)-1))/d,y+84-59*a[j][2]/peak))
        offset+=length
    pts.append((x+385,y+84))
    line(pts,c,1,.15,c)
    line(pts,c,2.7)
for i,name in enumerate(names):
    profile([i+24],286+i*155,name,colors[i])
profile([24,13,15,25,16,18,26,19,21,27,22,12],906,'La Grande Traversée',white)
for i,(color,name) in enumerate([(hot,'Cols'),('#839cbd','Vallées'),(white,'Centre')]):
    x=1150+i*172
    line([(x,1073),(x+34,1073)],color,4)
    label(x+48,1080,name,20,muted)
put('</g></svg>')
Path('docs/apercus/horizons-1.4.0.svg').write_text('\n'.join(out)+'\n',encoding='utf8')
