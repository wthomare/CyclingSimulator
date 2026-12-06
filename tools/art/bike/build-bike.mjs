import {mkdirSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {tau,add,sub,mul,unit,dot,cross,mix,spline,part,geometry,ellipse,loft,beam,lathe,sheet,exportGLB} from './glb.mjs';

const output=new URL('../../../src/Game/bike/',import.meta.url);
mkdirSync(output,{recursive:true});
const srgb=hex=>[0,2,4].map(i=>{const c=parseInt(hex.slice(i,i+2),16)/255;return c<=.04045?c/12.92:((c+.055)/1.055)**2.4;});
function finish(hex,metallicFactor,roughnessFactor,extra={}) {
    return {pbrMetallicRoughness:{baseColorFactor:[...srgb(hex),1],metallicFactor,roughnessFactor,...extra}};
}
const mat={
    lacquer:finish('4cc7b1',.58,.24), graphite:finish('29313c',.48,.29),
    carbon:finish('657078',.52,.31,{baseColorTexture:{index:0}}), rubber:finish('24252b',.04,.87),
    sidewall:finish('454445',.1,.64), tape:finish('4b4d51',.08,.75,{baseColorTexture:{index:1}}),
    alloy:finish('a5a9ae',.78,.27), darkmetal:finish('555962',.7,.32), pearl:finish('f5edd6',.4,.24),
    light:{...finish('97ffdd',.22,.31),emissiveFactor:[.14,.86,.54]},
    red:{...finish('ff4a39',.25,.25),emissiveFactor:[1,.075,.025]},
};
mat.carbon.normalTexture={index:2,scale:.32};
mat.tape.normalTexture={index:3,scale:.3};
mat.light.extensions={KHR_materials_emissive_strength:{emissiveStrength:2.1}};
mat.red.extensions={KHR_materials_emissive_strength:{emissiveStrength:2.4}};
function weave(x,y){
    const u=(x+y+256)%128,v=(y-x+256)%128;
    const flip=(Math.floor(u/8)+Math.floor(v/8))%2;
    return (flip?.5+.5*Math.cos(v*Math.PI/4):.5+.5*Math.cos(u*Math.PI/4))*(flip?.67:1);
}
function dimples(x,y){
    const u=(x+(Math.floor(y/8)%2)*4)%8-4,v=y%8-4;
    return Math.max(0,1-Math.hypot(u,v)*.41);
}
function normal(height,x,y,strength){
    const dx=(height(x+1,y)-height(x-1,y))*strength,dy=(height(x,y+1)-height(x,y-1))*strength;
    return unit([-dx,-dy,1]).map(n=>(n*.5+.5)*255);
}
const textures={
    'Twill diagonal 2x2':(x,y)=>{const a=126+51*weave(x,y);return [a,a+3,a+7];},
    'Microperforated tape':(x,y)=>{const a=164-62*dimples(x,y)+7*Math.cos(y*Math.PI/4);return [a,a,a];},
    'Carbon relief':(x,y)=>normal(weave,x,y,.55),'Tape relief':(x,y)=>normal(dimples,x,y,-.68)
};
const frame=part('Chassis');
const cockpit=part('Cockpit');
const rear=[0,.34,.51],front=[0,.34,-.51],bb=[0,.31,0];
const rimProfile=[[.010,.283],[.0125,.306],[.016,.319],[.014,.328],[-.014,.328],[-.016,.319],[-.0125,.306],[-.009,.279],[0,.267]];
const tyreProfile=[[.012,.320],[.0148,.326],[.013,.332],[.008,.338],[0,.34],[-.008,.338],[-.013,.332],[-.0148,.326],[-.012,.320],[0,.324]];
function ring(node,material,c,r1,r2,half,detail=56){
    lathe(node,material,c,[[half,r1],[half,r2],[-half,r2],[-half,r1]],detail);
}
function toothed(node,material,c,r,teeth,half,inner){
    const profile=[[half,inner],[half,r],[-half,r],[-half,inner]];
    lathe(node,material,c,profile,teeth*4,0,tau,(r0,j,i)=>j===1||j===2?r0+([0,.0018,.0018,0][i%4]):r0);
}
function wheel(name,centre,isRear){
    const node=part(name,centre),spokes=isRear?24:20;
    lathe(node,'rubber',centre,tyreProfile,80);
    lathe(node,'carbon',centre,rimProfile,80);
    for(const s of [-1,1]){
        lathe(node,'sidewall',centre,[[s*.0147,.325],[s*.0149,.330],[s*.014,.332],[s*.0141,.325]],80);
        // The circular light guide sits on the shoulder: its bevel stays visible from the chase camera.
        // Two black breaks and a short index dash make wheel rotation legible even at low speed.
        for(let band=0;band<2;band++){
            const start=band*Math.PI+.08;
            const lens=[[s*.0159,.316],[s*.0164,.318],[s*.0161,.321],[s*.015,.322],[s*.015,.316]];
            lathe(node,'light',centre,lens,38,start,start+2.68);
            lathe(node,'light',centre,lens,3,start+2.76,start+2.87);
        }
        // Long, tapering enamel panels in the rim clearcoat. A gap at the valve indexes a revolution.
        for(let band=0;band<3;band++){
            const start=band*tau/3+.21;
            lathe(node,'pearl',centre,[[s*.0122,.300],[s*.0138,.309],[s*.0133,.309],[s*.0118,.300]],14,start,start+.38);
            for(let i=0;i<3;i++){
                const a=start+.42+i*.028;
                lathe(node,i===0?'light':'pearl',centre,[[s*.0124,.301],[s*.0139,.309],[s*.0135,.309],[s*.012,.301]],2,a,a+.012);
            }
        }
        ring(node,'darkmetal',add(centre,[s*.034,0,0]),.010,.023,.003,32);
    }
    beam(node,'darkmetal',add(centre,[-.052,0,0]),add(centre,[.052,0,0]),.0105,.0105,16);
    const radial=(x,r,t)=>add(centre,[x,r*Math.cos(t),r*Math.sin(t)]);
    for(let i=0;i<spokes;i++){
        const s=i%2?1:-1, t=i*tau/spokes;
        const hub=radial(s*.029,.021,t+(i%4<2?.53:-.53));
        const hoop=radial(s*.003,.272,t);
        loft(node,'darkmetal',[[...hub,.00145,.0011],[...hoop,.00135,.00205]],[1,0,0],ellipse(4),1);
        beam(node,'alloy',hoop,radial(s*.004,.280,t),.0025,.0021,6);
    }
    beam(node,'darkmetal',radial(0,.245,0),radial(0,.277,0),.003,.003,8);
    const rotor=add(centre,[-(isRear?.051:.044),0,0]);
    ring(node,'alloy',rotor,.064,.076,.00095,64);
    ring(node,'darkmetal',rotor,.012,.024,.0021,32);
    for(let i=0;i<7;i++){
        const t=i*tau/7;
        const pt=(r,a)=>add(rotor,[0,r*Math.cos(a),r*Math.sin(a)]);
        sheet(node,'alloy',[pt(.018,t),pt(.065,t+.40),pt(.066,t+.53),pt(.017,t+.23)],true);
        beam(node,'alloy',add(pt(.017,t),[-.0025,0,0]),add(pt(.017,t),[.0025,0,0]),.0028,.0028,6);
    }
    if(isRear) {
        for(let i=0;i<11;i++){
            const r=.055-i*.0031;
            toothed(node,i%3===0?'darkmetal':'alloy',add(centre,[.035+i*.0029,0,0]),r,Math.max(11,28-i*2),.0008,r*.76);
        }
    }
    return node;
}
wheel('FrontWheel',front,false);wheel('RearWheel',rear,true);

// One continuous mould joins head tube, top tube, down tube and seat tube around the frame aperture.
// Matched control curves also define the pinstripe position; it cannot float off the paint.
const contours=[
    // outer Z/Y, inner Z/Y, side half-width
    [-.381,.849,-.297,.790,.026],[-.403,.819,-.303,.767,.028],[-.408,.729,-.286,.723,.032],
    [-.367,.651,-.239,.654,.034],[-.235,.492,-.145,.555,.033],[-.095,.346,-.055,.474,.037],
    [-.032,.282,-.011,.454,.045],[.020,.268,.005,.458,.046],[.057,.30,.015,.488,.041],
    [.088,.452,.053,.570,.030],[.125,.608,.084,.701,.024],[.159,.735,.077,.746,.024],
    [.178,.81,.034,.754,.026],[.144,.83,-.069,.770,.025],[.026,.815,-.179,.783,.021],
    [-.142,.826,-.241,.791,.021],[-.282,.847,-.280,.794,.025]
];
const sections=spline(contours,4,true);
const crossSection=[[0,-.011],[.055,.70],[.16,.94],[.30,1.0],[.65,.96],[.85,.88],[.96,.68],[1,.0],
                    [.96,-.68],[.85,-.88],[.65,-.96],[.30,-1],[.16,-.94],[.055,-.70]];
function contourPoint(row,f,w){
    return [w*row[4],row[1]+(row[3]-row[1])*f,row[0]+(row[2]-row[0])*f];
}
function frameShell(){
    const pts=[],idx=[],uv=[];
    for(const [i,row] of sections.entries())for(const [j,[f,w]] of crossSection.entries()){
        pts.push(contourPoint(row,f,w));uv.push([i/sections.length*8,j/crossSection.length*2]);
        const n=crossSection.length, k=(i+1)%sections.length, l=(j+1)%n;
        idx.push(i*n+j,k*n+j,i*n+l,k*n+j,k*n+l,i*n+l);
    }
    const a=pts[3],b=pts[crossSection.length+3],c=pts[4];
    if(cross(sub(b,a),sub(c,a))[0]<0)for(let i=0;i<idx.length;i+=3)[idx[i+1],idx[i+2]]=[idx[i+2],idx[i+1]];
    geometry(frame,'lacquer',pts,idx,uv);
}
frameShell();
function livery(first,last,lo,hi,mat,side){
    const vertex=(row,f)=>{
        const k=crossSection.slice(0,8).findIndex(p=>p[0]>=f);
        const [f0,w0]=crossSection[k-1], [f1,w1]=crossSection[k];
        return contourPoint(row,f,(w0+(f-f0)/(f1-f0)*(w1-w0)+.017)*side);
    };
    for(let i=first;i<last;i++){
        const t=(i-first)/(last-first), tt=(i+1-first)/(last-first);
        const top=typeof hi==='function'?hi(t):hi, next=typeof hi==='function'?hi(tt):hi;
        const row=sections[i], nextRow=sections[i+1];
        // Follow the convex mould. A single flat polygon between the borders would cut into the clearcoat.
        for(let band=0;band<6;band++){
            const f=band/6, g=(band+1)/6;
            const panel=[vertex(row,lo+(top-lo)*f),vertex(nextRow,lo+(next-lo)*f),
                vertex(nextRow,lo+(next-lo)*g),vertex(row,lo+(top-lo)*g)];
            if(cross(sub(panel[1],panel[0]),sub(panel[2],panel[0]))[0]*side<0)panel.reverse();
            sheet(frame,mat,panel);
        }
    }
}
for(const s of [-1,1]){
    livery(7,28,.26,t=>.28+.51*Math.sin(Math.PI*t*.84),'graphite',s);
    livery(8,26,.17,t=>.181+.088*Math.sin(Math.PI*t),'light',s);
    livery(42,53,.28,t=>.30+.24*Math.sin(Math.PI*t),'pearl',s);
    livery(57,65,.40,.48,'light',s);
}
// The fork blades and dropped stays are lofted airfoils, rounded at the front with a sharp trailing edge.
const aero=[[1,0],[.91,.54],[.63,.88],[.26,1],[-.13,.97],[-.52,.78],[-.82,.48],[-.98,.16],[-1,-.16],
    [-.83,-.48],[-.56,-.68],[-.25,-.86],[0,-1],[.30,-.85],[.63,-.69],[.90,-.43]];
for(const s of [-1,1]){
    const reflected=r=>r.map(([x,y,z,w,d])=>[x*s,y,z,w,d]);
    loft(frame,'lacquer',reflected([[.017,.72,-.365,.020,.040],[.043,.667,-.382,.019,.042],[.054,.592,-.412,.015,.040],
        [.057,.435,-.477,.012,.030],[.050,.341,-.510,.010,.018]]),[1,0,0],aero);
    loft(frame,'graphite',reflected([[.045,.675,-.396,.019,.021],[.055,.59,-.426,.015,.028],[.058,.48,-.463,.012,.022],
        [.052,.41,-.487,.010,.016]]),[1,0,0],aero);
    loft(frame,'light',reflected([[.060,.651,-.400,.001,.002],[.071,.600,-.413,.002,.003],
        [.073,.515,-.449,.002,.003],[.069,.495,-.457,.001,.002]]),[1,0,0],ellipse(8));
    loft(frame,'lacquer',reflected([[.027,.325,.025,.023,.026],[.046,.318,.118,.020,.027],[.063,.318,.245,.016,.025],
        [.064,.335,.428,.013,.022],[.056,.34,.51,.010,.014]]),[1,0,0],aero);
    loft(frame,'graphite',reflected([[.018,.695,.126,.017,.024],[.037,.645,.180,.014,.020],
        [.052,.531,.293,.012,.017],[.060,.406,.435,.009,.014],[.056,.34,.510,.009,.012]]),[1,0,0],aero);
    loft(frame,'light',reflected([[.045,.631,.202,.003,.003],[.059,.530,.312,.003,.004],[.065,.421,.434,.0025,.003]]),[1,0,0],ellipse(8));
}
beam(frame,'darkmetal',[0,.277,.01],[0,.34,.01],.041,.039,20);
beam(frame,'darkmetal',[-.057,.31,0],[.057,.31,0],.033,.033,24);
loft(frame,'carbon',[[0,.780,.137,.018,.036],[0,.857,.153,.015,.031],[0,.906,.166,.013,.024]],[1,0,0],aero);
beam(frame,'darkmetal',[-.030,.896,.167],[.030,.896,.167],.013,.013,16);
for(const s of [-1,1]){
    const rail=[ [.035,.924,.250],[.036,.898,.220],[.030,.894,.145],[.018,.911,.073] ].map(([x,y,z])=>[s*x,y,z,.0037,.0037]);
    loft(frame,'alloy',rail,[1,0,0],ellipse(8));
    // Split saddle recess is open along the entire centre channel.
    loft(frame,'graphite',[[s*.031,.936,.299,.022,.005],[s*.035,.943,.276,.041,.009],
        [s*.034,.940,.224,.042,.013],[s*.025,.937,.161,.026,.014],[s*.012,.937,.082,.011,.009],
        [s*.010,.934,.052,.008,.006]],[1,0,0],ellipse(18,.76));
    loft(frame,'red',[[s*.010,.935,.300,.002,.002],[s*.031,.937,.304,.0025,.0035],
        [s*.054,.939,.292,.002,.002]],[0,1,0],ellipse(8));
}
loft(frame,'red',[[0,.914,.262,.015,.004],[0,.904,.256,.013,.003],[0,.894,.249,.009,.003]],[1,0,0],ellipse(12));

function buildCockpit(){
    loft(cockpit,'carbon',[[0,.810,-.368,.027,.030],[0,.855,-.384,.026,.025],[0,.875,-.411,.025,.019],
        [0,.894,-.456,.034,.014]],[1,0,0],ellipse(16,.73));
    beam(cockpit,'darkmetal',[0,.85,-.380],[0,.871,-.387],.025,.023,16);
    beam(cockpit,'alloy',[0,.867,-.386],[0,.873,-.388],.006,.006,6);
    for(const s of [-1,1]){
        const reflect=rows=>rows.map(([x,y,z,u,v])=>[x*s,y,z,u,v]);
        loft(cockpit,'carbon',reflect([[0,.895,-.451,.032,.011],[.064,.90,-.450,.033,.011],
            [.13,.904,-.443,.029,.012],[.165,.907,-.452,.022,.012],[.183,.909,-.474,.018,.014]]),
            [0,0,1],ellipse(20,.8));
        const bend=reflect([[.155,.905,-.45,.014,.014],[.181,.91,-.474,.015,.015],[.190,.904,-.501,.015,.015],
            [.197,.881,-.527,.014,.015],[.204,.844,-.530,.014,.015],[.211,.810,-.511,.015,.015],
            [.215,.797,-.472,.015,.016],[.215,.794,-.429,.014,.015],[.217,.795,-.400,.014,.015]]);
        loft(cockpit,'tape',bend,[1,0,0],ellipse(16));
        // A low contrast helical overlap follows each drop, giving the grip real tape seams at close range.
        const centres=spline(bend,8);
        const wrap=[];
        for(let i=0;i<centres.length;i++){
            const pos=centres[i].slice(0,3);
            const axis=unit(sub(centres[Math.min(i+1,centres.length-1)].slice(0,3),centres[Math.max(0,i-1)].slice(0,3)));
            const across=unit(sub([1,0,0],mul(axis,axis[0]))), up=cross(axis,across), angle=i*1.1;
            const point=add(pos,add(mul(across,.0149*Math.cos(angle)),mul(up,.0149*Math.sin(angle))));
            wrap.push([...point,.0007,.0007]);
        }
        loft(cockpit,'darkmetal',wrap,[1,0,0],ellipse(5),1);
        loft(cockpit,'tape',reflect([[.177,.914,-.461,.018,.016],[.187,.921,-.480,.021,.020],
            [.195,.938,-.507,.021,.023],[.196,.950,-.525,.017,.017],[.195,.945,-.540,.011,.014]]),[1,0,0],ellipse(18,.76));
        loft(cockpit,'alloy',reflect([[.198,.944,-.538,.008,.011],[.201,.919,-.556,.008,.010],
            [.202,.889,-.557,.006,.007],[.201,.868,-.553,.005,.006],[.201,.849,-.540,.004,.004]]),
            [1,0,0],ellipse(12,.75));
        loft(cockpit,'light',reflect([[.022,.911,-.453,.0026,.0015],[.069,.912,-.448,.0022,.0014],
            [.128,.916,-.443,.0022,.0014],[.151,.917,-.450,.0013,.001]]),[0,0,1],ellipse(8));
        // Moulded thumb rest and its shift paddle have separate rubber and anodised surfaces.
        loft(cockpit,'graphite',reflect([[.179,.923,-.475,.006,.003],[.181,.937,-.487,.007,.004],
            [.183,.946,-.498,.006,.004]]),[1,0,0],ellipse(12,.70));
        for(let mark=0;mark<3;mark++){
            const z=-.490-mark*.0045;
            loft(cockpit,mark===0?'pearl':'graphite',reflect([[.176,.939+mark*.002,z,.001,.001],
                [.184,.943+mark*.002,z-.002,.0015,.001],[.192,.945+mark*.002,z-.003,.001,.001]]),
                [0,0,1],ellipse(6));
        }
    }
}
buildCockpit();

// Direct-mount spider and paired arms rotate about the bottom bracket.
const crank=part('Crank',bb), ringC=[.051,.31,0];
toothed(crank,'darkmetal',ringC,.098,50,.002,.085);
toothed(crank,'alloy',[.045,.31,0],.070,34,.0018,.060);
ring(crank,'alloy',ringC,.015,.028,.004,28);
for(let i=0;i<5;i++){
    const a=i*tau/5;
    const polar=(r,t)=>add(ringC,[.001,r*Math.cos(t),r*Math.sin(t)]);
    sheet(crank,'darkmetal',[polar(.019,a),polar(.088,a+.22),polar(.089,a+.44),polar(.020,a+.43)],true);
    beam(crank,'alloy',add(polar(.079,a+.31),[-.004,0,0]),add(polar(.079,a+.31),[.004,0,0]),.004,.004,6);
}
for(const s of [-1,1]){
    loft(crank,'carbon',[[s*.054,.31,0,.009,.021],[s*.064,.31+s*.044,.003,.008,.016],
        [s*.078,.31+s*.130,.002,.006,.013],[s*.084,.31+s*.17,0,.007,.012]],[1,0,0],ellipse(14,.72));
    beam(crank,'alloy',[s*.079,.31+s*.17,0],[s*.107,.31+s*.17,0],.005,.005,10);
    const ped=part(s===1?'PedalRight':'PedalLeft',[s*.105,.31+s*.17,0]);
    const pc=ped.origin;
    loft(ped,'darkmetal',[[...add(pc,[0,0,.04]),.020,.006],[...add(pc,[0,0,.022]),.027,.008],
        [...add(pc,[0,.005,-.022]),.022,.007],[...add(pc,[0,.005,-.038]),.013,.006]],[1,0,0],ellipse(12,.6),2);
}
for(const s of [-1,1]){
    const x=(s<0?-.065:.067);
    beam(frame,'alloy',[x,.34,-.51],[x+s*.003,.34,-.51],.010,.008,8);
    beam(frame,'alloy',[x,.34,.51],[x+s*.003,.34,.51],.010,.008,8);
}
function caliper(c){
    loft(frame,'graphite',[[...add(c,[0,-.025,.010]),.009,.012],[...add(c,[0,0,0]),.014,.017],
        [...add(c,[0,.025,-.008]),.012,.012]],[1,0,0],ellipse(12,.65));
    beam(frame,'alloy',add(c,[-.014,0,.001]),add(c,[.014,0,.001]),.004,.004,6);
}
caliper([-.05,.408,-.478]);caliper([-.052,.371,.449]);
loft(frame,'darkmetal',[[.064,.34,.506,.010,.012],[.073,.316,.535,.013,.012],
    [.073,.286,.548,.013,.017],[.065,.254,.529,.009,.014]],[1,0,0],ellipse(12,.8));
const jockey1=[.064,.259,.528], jockey2=[.060,.214,.467];
loft(frame,'graphite',[[.068,.274,.536,.007,.012],[.067,.257,.524,.004,.011],[.065,.216,.467,.004,.012]],
    [1,0,0],ellipse(12,.80));
for(const c of [jockey1,jockey2]) toothed(frame,'darkmetal',c,.018,11,.0025,.007);
const chain=[];
function chainArc(c,r,startDeg,endDeg,steps){
    for(let i=0;i<=steps;i++){
        const t=(startDeg+(endDeg-startDeg)*i/steps)*Math.PI/180;
        chain.push(add(c,[0,r*Math.cos(t),r*Math.sin(t)]));
    }
}
chainArc([.054,.31,0],.098,168,360,29);
chainArc([.053,.34,.51],.040,0,122,16);
chainArc(jockey1,.018,-31,128,10);chainArc(jockey2,.019,42,169,12);
chain.push(chain[0]);
let length=0;
for(let i=0;i<chain.length-1;i++){
    const a=chain[i],b=chain[i+1], d=Math.hypot(...sub(b,a));
    // Continuous side plates with regularly spaced pins, sampled by arc length.
    for(const x of [-.0023,.0023]) beam(frame,'darkmetal',add(a,[x,0,0]),add(b,[x,0,0]),.0022,.0022,5);
    for(let l=Math.ceil((length+1e-8)/.0127)*.0127;l<=length+d;l+=.0127){
        const p=mix(a,b,(l-length)/d);
        beam(frame,'alloy',add(p,[-.003,0,0]),add(p,[.003,0,0]),.0021,.0021,6);
    }
    length+=d;
}
exportGLB(fileURLToPath(new URL('aero_assembly.glb',output)),mat,textures);
