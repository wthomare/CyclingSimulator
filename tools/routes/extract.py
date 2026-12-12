# Offline only. IGN BD TOPO, Licence Ouverte 2.0. Keep just the named road between the two markers.
import json,collections,math,heapq
settings={
'alpe':('D211',6.03815772,45.06368179),
'ventoux':('D974',5.18095,44.12338),
'tourmalet':('D918',-0.0032584,42.87320878),
'galibier':('D902',6.4052415,45.03549129)}
boxes={"alpe":"6.027,45.05,6.094,45.102","ventoux":"5.170,44.101,5.345,44.181","tourmalet":"-0.011,42.85,0.154,42.925","galibier":"6.380,45.02,6.44,45.074"}
from pathlib import Path
import urllib.request
for name,(road,lon,lat) in settings.items():
 file=Path('artifacts/ign-'+name+'.json')
 if not file.exists():
  file.parent.mkdir(exist_ok=True)
  urllib.request.urlretrieve('https://data.geopf.fr/wfs/ows?SERVICE=WFS&VERSION=2.0.0&REQUEST=GetFeature&TYPENAMES=BDTOPO_V3:troncon_de_route&COUNT=5000&outputFormat=application/json&bbox='+boxes[name]+',EPSG:4326&propertyName=geometrie,cpx_numero,importance,nature,cleabs',file)
 f=json.load(open('artifacts/ign-'+name+'.json',encoding='utf8'))['features']
 def delta(a,b):
  return (a[0]-b[0])*111500*math.cos(math.radians(lat)),(a[1]-b[1])*111110
 def dist(a,b):return math.hypot(*delta(a,b))
 g=collections.defaultdict(list)
 z={}
 for x in f:
  if x['properties']['cpx_numero']!=road:continue
  pp=x['geometry']['coordinates']
  for a,b in zip(pp,pp[1:]):
   p,q=tuple(a[:2]),tuple(b[:2])
   z[p],z[q]=a[2],b[2]
   g[p].append(q)
   g[q].append(p)
 start=min(g,key=lambda p:dist(p,(lon,lat)))
 end=max(g,key=z.get)
 queue=[(0,start)]
 d={start:0}
 parent={}
 while queue:
  w,p=heapq.heappop(queue)
  if w>d[p]:continue
  for q in g[p]:
   u=w+dist(p,q)
   if u<d.get(q,math.inf):
    d[q]=u
    parent[q]=p
    heapq.heappush(queue,(u,q))
 path=[end]
 while path[-1]!=start:path.append(parent[path[-1]])
 path.reverse()
 with open('tools/routes/'+name+'.csv','w',encoding='utf8',newline='') as output:
  for p in path:
   output.write(f'{p[0]},{p[1]},{z[p]}\n')
 print(name,road,start,end,d[end],z[start],z[end])
