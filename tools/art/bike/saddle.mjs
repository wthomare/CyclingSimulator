import {beam,ellipse,geometry,loft,spline} from './glb.mjs';

// Z, channel half-width, outer edge, crown height, edge drop, shell depth (mm).
// The relieved wings reunite at the nose and behind the central cutout.
const stations=spline([
    [61,0,4,933,1,6],[65,0,14,938,3,12],[76,0,19,942,4,15],
    [95,0,21,944,5,16],[109,0,22,945,5,16],[118,5,23,945,6,16],
    [145,7,28,945,7,17],[174,10,39,945,9,17],[204,13,57,947,11,18],
    [229,14,70,951,13,19],[248,11,72,954,14,19],[258,7,71,956,14,18],
    [265,0,68,958,13,17],[274,0,63,959,11,16],[282,0,54,958,8,15],
    [290,10,42,955,5,13],[294,21,33,952,3,9],[295,26,29,950,1,5]
],3);

// Across a wing, rounded edges surround a flatter load-bearing patch.
const section=[[0,-.55],[.018,-.32],[.07,-.15],[.19,-.045],[.4,0],[.62,-.022],
    [.8,-.09],[.94,-.21],[.992,-.40],[1,-.60],[.986,-.80],[.93,-.90],
    [.68,-.96],[.41,-1],[.14,-.94],[.025,-.82]];
function point(row,side,j){
    const [z,gap,width,top,drop,depth]=row;
    const [t,v]=section[j];
    const g=Math.max(0,gap);
    const u=g+(width-g)*t;
    const y=top+v*depth-drop*t*t*t + (1-t)**3*(1-Math.min(1,g/5))*depth*.25;
    return [side*u*.001,y*.001,z*.001];
}

export function saddle(frame){
    for(const s of [-1,1]){
        for(const [a,b,mat] of [[0,2,'graphite'],[2,8,'lattice'],[8,10,'rubber'],[10,16,'carbon']]){
            const pts=[],idx=[],uv=[],n=b-a+1;
            for(const row of stations){
                for(let j=a;j<=b;j++){
                    const k=pts.length;
                    const v=point(row,s,j%section.length);
                    pts.push(v);
                    uv.push([v[0]*22,v[2]*22]);
                    if(j>a && k>=n)idx.push(k-n-1,k-1,k,k-n-1,k,k-n);
                }
            }
            geometry(frame,mat,pts,s>0?idx:idx.reverse(),uv);
        }
        for(const row of [stations[0],stations.at(-1)]){
            const pts=section.map((_,j)=>point(row,s,j)),idx=[];
            for(let j=2;j<pts.length;j++)idx.push(0,j-1,j);
            geometry(frame,'graphite',pts,(s>0)===(row===stations[0])?idx:idx.reverse());
        }
        const curve=(mat,rows,w,h)=>loft(frame,mat,rows.map(([x,y,z])=>
            [s*x*.001,y*.001,z*.001,w*.001,h*.001]),[1,0,0],ellipse(12,.75));
        // Carbon rail centre spacing at the clamp is 44 mm.
        curve('carbon',[[11,930,89],[13,918,96],[21,899,131],[22,897,155],
            [22,897,195],[26,904,219],[39,928,248],[43,936,253]],3.5,4.5);
        curve('graphite',[[10,928,85],[12,926,92],[13,924,98]],6,6);
        curve('graphite',[[36,924,243],[41,930,251],[46,936,257]],7,7);
        // The narrow edge welt and rear running light follow the curved shell.
        for(const [mat,start,end,r] of [['anodized',7,42,.61],['red',41,49,1.3]]){
            loft(frame,mat,stations.slice(start,end).map((row,i)=>{
                const d=r*.001*(i===0||i===end-start-1?.4:1);
                return [...point(row,s,9),d,d];
            }),[0,1,0],ellipse(7),2);
        }
        curve('anodized',[[22,902,144],[22,903,166],[22,902,187]],6,3);
        curve('graphite',[[22,892,144],[22,891,166],[22,892,187]],6,4);
        const x=s*.03;
        beam(frame,'titanium',[x,.896,.167],[x+s*.001,.896,.167],.006,.0055,16);
        beam(frame,'recess',[x+s*.001,.896,.167],[x+s*.0015,.896,.167],.003,.003,6);
    }
    beam(frame,'graphite',[-.030,.896,.167],[.030,.896,.167],.011,.011,24);
    // Closed leading and trailing bridges under the channel.
    for(const [z,y,w,l] of [[.084,.935,.011,.021],[.273,.948,.016,.010]])
        loft(frame,'rubber',[[0,y,z-l,w*.5,.004],[0,y,z,w,.005],[0,y,z+l,w*.6,.004]],[1,0,0],ellipse(14));
}
