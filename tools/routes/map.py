"""Plot the shipped stations and elevation samples. No network, fonts or runtime GIS needed."""
from pathlib import Path
from math import sin, cos, pi
import struct
from html import escape

roads=[]
with open('src/Core/atlas-v2.bin','rb') as f:
    assert f.read(4)==b'CS05'
    for i in range(24):
        n,d,s,h=struct.unpack('<Iddd',f.read(28))
        a=[struct.unpack('<5f',f.read(20))[:3] for _ in range(n+1)]
        roads.append((a,d,s,h))
    assert not f.read()

out=[]
put=out.append
ink='#091424'
ice='#edf7fc'
muted='#a3b8cd'
pink='#ff7e84'
lime='#dcf873'
palette=['#57deff','#73ebae','#ffb46d','#bf9cff']
def km(value):
    return f'{value/1000:.2f}'.replace('.',',')
def path(points,c,w=1,opacity=1,fill='none',more=''):
    p=' '.join(f'{x:.1f},{y:.1f}' for x,y in points)
    put(f'<polyline points="{p}" fill="{fill}" stroke="{c}" stroke-width="{w}" opacity="{opacity}" {more}/>')
def line(x,y,x2,y2,c='#324559',width=1):
    path([(x,y),(x2,y2)],c,width)
def text(x,y,label,size=22,c=ice,weight=600,anchor='start',space=0,more=''):
    put(f'<text x="{x}" y="{y}" text-anchor="{anchor}" fill="{c}" font-weight="{weight}" font-size="{size}" letter-spacing="{space}" {more}>{escape(label)}</text>')
def dot(x,y,r,c):
    put(f'<circle cx="{x}" cy="{y}" r="{r}" fill="{c}"/>')
def xy(p):
    return 564+p[0]*.044,728+p[1]*.044
def track(i):
    a=roads[i][0]
    return [xy(u) for u in a[::(4 if i<12 else 13)]]+[xy(a[-1])]
def tag(x,y,txt,c):
    text(x,y,txt,24,c,700,'middle',0,'stroke="#0b1829" stroke-width="7" paint-order="stroke"')

put("""<svg xmlns="http://www.w3.org/2000/svg" width="1800" height="1280" viewBox="0 0 1800 1280" font-family="Segoe UI,Arial,sans-serif" stroke-linecap="round" stroke-linejoin="round" role="img" aria-labelledby="title description">
<title id="title">CyclingSimulator • Carte du monde</title>
<desc id="description">Le Tourmalet au nord, le Ventoux à droite, l’Alpe d’Huez au sud et le Galibier à gauche. Quatre vallées se rejoignent au centre.</desc>
<defs>
<radialGradient id="ocean"><stop stop-color="#1b3649"/><stop offset="1" stop-color="#081424"/></radialGradient>
<pattern id="grid" width="44" height="44" patternUnits="userSpaceOnUse" x="14" y="24"><path d="M44 0H0V44" fill="none" stroke="#90c6dd" opacity=".14"/><circle r="1.6" fill="#699cae" opacity=".34"/></pattern>
<clipPath id="frame"><rect x="28" y="28" width="1150" height="1224" rx="26"/></clipPath>
</defs>
<rect width="1800" height="1280" rx="28" fill="#08111f"/>
<g clip-path="url(#frame)"><rect width="1190" height="1280" fill="url(#ocean)"/>
<rect width="1190" height="1280" fill="url(#grid)"/>""")
# Decorative wave contours around each summit, independent of the surveyed road.
for i in range(8,12):
    x,y=xy(roads[i][0][-1])
    for n in range(1,21):
        ring=[]
        for j in range(101):
            a=2*pi*j/100
            r=(13+n*10)*(1+.13*sin(3*a+i)+.085*sin(6*a+n*.07)+.036*cos(10*a+i+n*.13))
            ring.append((x+r*1.35*cos(a),y+r*.83*sin(a)))
        path(ring,'#91adc3',1.25,.17*(1-n/23))
for i in range(4):
    v=track(14+3*i)
    path(v,'none',0,.055,palette[i])
for w,opacity in [(17,.055),(10,.13),(5.5,1)]:
    for i in range(24):
        c=palette[(i-12)//3] if i>=12 else pink if i>=8 else '#d3e2f1'
        path(track(i),c,w if w>6 else (3.4 if i<12 else 5.2),opacity)
for i in [*range(4),14,17,20,23]:
    x,y=xy(roads[i][0][0])
    dot(x,y,9,ink)
    dot(x,y,6,ice)
    dot(x,y,2.7,ink)
for i,x,y,label in [(20,350,455,'Cinq Cols'),(17,798,410,'Les Vallons'),(23,342,879,'Les Balcons'),(14,809,915,'Les Salines')]:
    c=palette[(i-12)//3]
    tag(x,y,label,c)
    text(x,y+30,km(roads[i][1])+' km',20,ice,600,'middle')
for i,name,x0,y0,align in [(10,'Tourmalet',656,82,'start'),(11,'Galibier',251,716,'end'),(8,'Alpe d’Huez',565,1100,'middle'),(9,'Mont Ventoux',1110,779,'end')]:
    a,d,s,h=roads[i]
    x,y=xy(a[-1])
    dot(x,y,19,ink)
    dot(x,y,15,pink)
    path([(x-9,y+6),(x,y-9),(x+9,y+6),(x-9,y+6)],ink,0,1,ink)
    text(x0,y0,name,29,ice,750,align,0,'stroke="#091424" stroke-width="8" paint-order="stroke"')
    text(x0,y0+29,f'{round(h+a[-1][2]):,} m'.replace(',',' '),21,pink,700,align)
text(68,85,'CARTE DU MONDE',23,lime,700,'start',4)
text(69,118,'CyclingSimulator    /    0.4.1',19,muted)
line(70,1194,290,1194,ice,3)
for i in range(6):
    line(70+i*44,1187,70+i*44,1200,ice,2)
text(70,1226,'0',18,muted)
text(290,1226,'5 km',18,muted,600,'end')
text(1140,1218,'Tracés virtuels  •  Profils des cols © IGN 2026',18,muted,500,'end')
put('</g><rect x="28" y="28" width="1150" height="1224" rx="26" fill="none" stroke="#294359" stroke-width="2"/>')
x=1230
text(x,90,'LE RÉSEAU',21,lime,700,'start',4)
text(x-4,188,km(sum(r[1] for r in roads)),91,ice,800,'start',-3)
text(1520,187,'km',44,muted,700)
text(x,231,'de routes uniques dans les deux sens',23,muted,500)
line(x,268,1744,268)
text(x,315,'QUATRE VALLÉES',21,ice,700,'start',3)
for j,(name,subtitle) in enumerate([('Les Salines','Plat intégral'),('Les Vallons','8 ondulations'),('Cinq Cols','5 montées courtes'),('Les Balcons','Relief mixte')]):
    y=371+114*j
    a,d,_,_=roads[14+j*3]
    c=palette[j]
    gain=round(sum(max(0,q[2]-p[2]) for p,q in zip(a,a[1:])))
    text(x,y,name,28,c,700)
    text(x,y+33,subtitle,20,muted,500)
    text(1744,y,km(d)+' km',24,ice,650,'end')
    text(1744,y+33,f'+{gain} m',20,muted,500,'end')
    tr=[(1462+133*n/150,y+29-a[round(n*(len(a)-1)/150)][2]*.49) for n in range(151)]
    path(tr+[(1595,y+32),(1462,y+32)],'none',0,.13,c)
    path(tr,c,3)
line(x,789,1744,789)
text(x,842,'GRANDS COLS',21,pink,700,'start',3)
text(1744,842,'Montée seule',19,muted,500,'end')
for j,name in enumerate(['Alpe d’Huez','Mont Ventoux','Tourmalet','Galibier']):
    y=899+55*j
    a,d,s,h=roads[8+j]
    text(x,y,name,24,ice,600)
    text(1580,y,km(d-s)+' km',22,ice,600,'end')
    gain=round(sum(max(0,q[2]-p[2]) for p,q in zip(a,a[1:])))
    text(1744,y,('+'+f'{gain:,} m').replace(',',' '),22,pink,600,'end')
line(x,1100,1744,1100)
dot(1241,1157,9,ice)
dot(1241,1157,4,ink)
text(1270,1164,'Carrefour',21,muted)
line(1454,1157,1494,1157,ice,4)
text(1516,1164,'Boucles centrales',21,muted)
text(x,1221,'15 parcours    /    12 duos de cols possibles',22,lime)
put('</svg>')
Path('docs/apercus/monde.svg').write_text('\n'.join(out)+'\n',encoding='utf8')
