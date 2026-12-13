import {mkdirSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {drive,rotor,crankLengthMm} from './transmission.mjs';
import {shiftControl,barEnd} from './controls.mjs';
import {stem} from './stem.mjs';
import {saddle} from './saddle.mjs';
import {tau,add,sub,mul,unit,dot,cross,mix,spline,part,geometry,ellipse,loft,beam,lathe,sheet,exportGLB} from './glb.mjs';

const output=new URL('../../../src/Game/bike/',import.meta.url);
mkdirSync(output,{recursive:true});
const srgb=hex=>[0,2,4].map(i=>{const c=parseInt(hex.slice(i,i+2),16)/255;return c<=.04045?c/12.92:((c+.055)/1.055)**2.4;});
function finish(hex,metallicFactor,roughnessFactor,extra={}) {
    return {pbrMetallicRoughness:{baseColorFactor:[...srgb(hex),1],metallicFactor,roughnessFactor,...extra}};
}
const mat={
    titanium:finish('c5d1da',.78,.26), anodized:finish('485869',.58,.29),
    obsidian:finish('343942',.62,.21),
    lattice:finish('656977',.03,.72,{baseColorTexture:{index:4}}),
    bronze:finish('e7b07a',.54,.29), recess:finish('121828',.25,.48),
    lacquer:finish('4cc7b1',.58,.24), graphite:finish('29313c',.48,.29),
    carbon:finish('657078',.52,.31,{baseColorTexture:{index:0}}), rubber:finish('24252b',.04,.87),
    sidewall:finish('454445',.1,.64), tape:finish('7898ab',.05,.63,{baseColorTexture:{index:1}}),
    alloy:finish('a5a9ae',.78,.27), darkmetal:finish('555962',.7,.32), pearl:finish('f5edd6',.4,.24),
    light:{...finish('97ffdd',.22,.31),emissiveFactor:[.14,.86,.54]},
    red:{...finish('ff4a39',.25,.25),emissiveFactor:[1,.075,.025]},
};
mat.carbon.normalTexture={index:2,scale:.32};
mat.tape.normalTexture={index:3,scale:.3};
mat.lattice.normalTexture={index:5,scale:.52};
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
function cell(x,y){
    const u=(x+256+(Math.floor(y/8)%2)*4)%8-4, v=(y+256)%8-4;
    return Math.max(0,Math.min(1,.72*(Math.max(Math.abs(u),.5*Math.abs(u)+.85*Math.abs(v))-1.8)));
}
// Four overlapping turns per tile. The diagonal seam follows the direction
// of the wrap and the shallow embossing uses the very same pitch.
function turn(x,y){return (x+y*.25+256)%32;}
function grip(x,y){
    const s=turn(x,y);
    return -dimples(x,y)*.49+(s<3 ? s/3-1 : (s-3)/46);
}
const textures={
    'Twill diagonal 2x2':(x,y)=>{const a=126+51*weave(x,y);return [a,a+3,a+7];},
    'Microperforated tape':(x,y)=>{
        const s=turn(x,y);
        const a=(s<3 ? 55+s*15 : s>30 ? 208 : 159)-63*dimples(x,y)+7*Math.cos(y*Math.PI/4);
        return [a,a,a];
    },
    'Carbon relief':(x,y)=>normal(weave,x,y,.55),'Tape relief':(x,y)=>normal(grip,x,y,1.05),
    'Saddle cells':(x,y)=>Array(3).fill(38+114*cell(x,y)),
    'Saddle relief':(x,y)=>normal(cell,x,y,1.18)
};
const frame=part('Chassis');
const cockpit=part('Cockpit');
// Preserve the contact rig in local space. The bike root offsets the
// assembly for the new axle height when it meets the road.
const bb=[0,.31,0],drop=.072;
const axle=length=>[0,bb[1]+drop,Math.sign(length)*Math.sqrt(length*length-drop*drop)];
const rear=axle(.445),front=axle(-.579);
const rimProfile=[[.010,.283],[.0125,.306],[.016,.319],[.014,.328],[-.014,.328],[-.016,.319],[-.0125,.306],[-.009,.279],[0,.267]];
const tyreProfile=[[.012,.320],[.0148,.326],[.013,.332],[.008,.338],[0,.34],[-.008,.338],[-.013,.332],[-.0148,.326],[-.012,.320],[0,.324]];
function ring(node,material,c,r1,r2,half,detail=56){
    lathe(node,material,c,[[half,r1],[half,r2],[-half,r2],[-half,r1]],detail);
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
        const flange=isRear && s>0?.025:s*.032;
        ring(node,'darkmetal',add(centre,[flange,0,0]),.010,.023,.003,32);
        ring(node,'alloy',add(centre,[flange+s*.0029,0,0]),.016,.018,.0006,28);
    }
    beam(node,'darkmetal',add(centre,[-.052,0,0]),add(centre,[.052,0,0]),.0105,.0105,16);
    const radial=(x,r,t)=>add(centre,[x,r*Math.cos(t),r*Math.sin(t)]);
    for(let i=0;i<spokes;i++){
        const s=i%2?1:-1, t=i*tau/spokes;
        const hub=radial(isRear && s>0?.024:s*.031,.021,t+(i%4<2?.53:-.53));
        const hoop=radial(s*.003,.272,t);
        loft(node,'darkmetal',[[...hub,.00145,.0011],[...hoop,.00135,.00205]],[1,0,0],ellipse(4),1);
        beam(node,'alloy',hoop,radial(s*.004,.280,t),.0025,.0021,6);
    }
    beam(node,'darkmetal',radial(0,.245,0),radial(0,.277,0),.003,.003,8);
    rotor(node,add(centre,[-(isRear?.051:.044),0,0]));
    return node;
}
wheel('FrontWheel',front,false);wheel('RearWheel',rear,true);

// One continuous mould joins head tube, top tube, down tube and seat tube around the frame aperture.
// Matched control curves also define the pinstripe position; it cannot float off the paint.
const contours=[
    // outer Z/Y, inner Z/Y, side half-width
    [-.394,.845,-.339,.808,.021],[-.405,.818,-.352,.785,.021],[-.432,.740,-.374,.730,.023],
    [-.355,.667,-.291,.641,.022],[-.214,.510,-.171,.550,.024],[-.087,.357,-.071,.443,.026],
    [-.030,.286,-.029,.391,.031],[.012,.274,-.006,.375,.031],[.034,.324,.004,.396,.023],
    [.058,.452,.026,.467,.015],[.097,.608,.066,.619,.015],[.138,.735,.103,.740,.015],
    [.162,.808,.081,.782,.016],[.140,.817,-.050,.788,.016],[.026,.808,-.177,.796,.015],
    [-.142,.822,-.259,.806,.016],[-.300,.838,-.319,.811,.017]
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
    livery(10,28,.26,t=>.28+.51*Math.sin(Math.PI*t*.84),'graphite',s);
    livery(11,26,.17,t=>.181+.088*Math.sin(Math.PI*t),'light',s);
    livery(42,53,.28,t=>.30+.24*Math.sin(Math.PI*t),'pearl',s);
    livery(57,65,.40,.48,'light',s);
}
// The fork blades and dropped stays are lofted airfoils, rounded at the front with a sharp trailing edge.
const aero=[[1,0],[.91,.54],[.63,.88],[.26,1],[-.13,.97],[-.52,.78],[-.82,.48],[-.98,.16],[-1,-.16],
    [-.83,-.48],[-.56,-.68],[-.25,-.86],[0,-1],[.30,-.85],[.63,-.69],[.90,-.43]];
// Headset bearing and seal perpendicular to the steering axis.
const bearing=(y,w,d)=>[0,y,-.410+(y-.72)*.32,w,d];
loft(frame,'lacquer',[bearing(.756,.020,.023),bearing(.740,.023,.027),
    bearing(.725,.024,.028),bearing(.721,.024,.028)], [1,0,0],ellipse(32,.86));
loft(frame,'graphite',[bearing(.722,.024,.028),bearing(.718,.024,.028),
    bearing(.710,.021,.027),bearing(.704,.017,.024)], [1,0,0],ellipse(32,.86));
loft(frame,'darkmetal',[bearing(.721,.024,.028),bearing(.720,.0245,.0285),
    bearing(.719,.0245,.0285),bearing(.718,.024,.028)],[1,0,0],ellipse(32,.86));
// Narrow bridge with a continuous radius into the straight blades.
function fork(){
    const half=spline([[0,.705,-.415,.014,.028,90],[.014,.704,-.415,.014,.028,74],
        [.024,.699,-.418,.013,.027,42],[.032,.684,-.424,.013,.026,17],
        [.038,.657,-.437,.012,.025,8],[.048,.603,-.463,.011,.022,6],
        [.054,.464,-.532,.009,.017,0],[.050,front[1],front[2],.010,.014,0]],5);
    const rows=[...half.slice(1).reverse().map(([x,y,z,w,d,a])=>[-x,y,z,w,d,180-a]),...half];
    const pts=[],uv=[],idx=[],n=24;
    for(const [i,[x,y,z,w,d,a]] of rows.entries()){
        const angle=a*tau/360;
        for(let j=0;j<n;j++){
            const t=j*tau/n, u=Math.cos(t)*w*(1-.12*Math.sin(t)), v=Math.sin(t)*d;
            pts.push([x+u*Math.cos(angle),y+u*Math.sin(angle)-.32*v,z+v]);
            uv.push([i/5,j/n*2]);
            const k=i*n+j,l=i*n+(j+1)%n;
            if(i)idx.push(k-n,l-n,k,k,l-n,l);
        }
    }
    const last=pts.length-n;
    for(let i=1;i<n-1;i++)idx.push(0,i+1,i,last,last+i,last+i+1);
    geometry(frame,'lacquer',pts,idx,uv);
}
fork();
for(const s of [-1,1]){
    const reflected=r=>r.map(([x,y,z,w,d])=>[x*s,y,z,w,d]);
    loft(frame,'graphite',reflected([[.033,.683,-.430,.013,.016],[.049,.603,-.471,.011,.014],
        [.055,.464,-.538,.009,.011],[.052,.404,-.566,.008,.008]]),[1,0,0],aero);
    loft(frame,'light',reflected([[.046,.672,-.431,.001,.001],[.059,.603,-.463,.0015,.0017],
        [.063,.518,-.504,.0016,.0017],[.063,.464,-.532,.0007,.0008]]),[1,0,0],ellipse(8));
    const dropout=s>0?.075:.062;
    const end=[dropout,rear[1],rear[2],.007,.011];
    // Dropped drive-side yoke clears the chain. Sweep inboard past the heel
    // and kick out again at the axle. Both stays share the hanger station.
    const drop=s>0?.019:.005;
    loft(frame,'lacquer',reflected([[.021,.319,.018,.014,.022],[.028,.324-drop,.067,.011,.017],
        [.031,.321-drop,.114,.009,.012],[.035,.329-drop*.6,.156,.008,.011],
        [.043,.348,.215,.008,.013],[.048,.365,.286,.008,.011],
        [dropout-.014,.372,.360,.007,.010],[dropout-.002,.373,.415,.008,.011],end]),[1,0,0],aero);
    const stay=[[.007,.644,.095,.010,.018],[.017,.630,.118,.011,.016],
        [.034,.610,.164,.009,.012],[.046,.581,.196,.007,.009],
        [.052,.528,.242,.006,.008],[.057,.487,.295,.006,.008],
        [dropout-.003,.437,.384,.007,.010],[dropout,.408,.424,.008,.012],end];
    loft(frame,'graphite',reflected(stay),[1,0,0],aero);
    loft(frame,'lacquer',reflected(stay.slice(0,4).map(([x,y,z,w,d],i)=>
        [x,y,z,w+.001,d+.002-i*.0005])),[1,0,0],aero);
    loft(frame,'light',reflected(stay.slice(2,8).map(([x,y,z,w],i)=>
        [x+w+(i<2?.001:0),y,z,.001,i===0||i===5?.0004:.0016])),[1,0,0],ellipse(8));
}
beam(frame,'darkmetal',[-.057,.31,0],[.057,.31,0],.033,.033,24);
// Truncated aero post and recessed seat wedge.
loft(frame,'carbon',[[0,.780,.134,.012,.017],[0,.857,.153,.011,.016],[0,.906,.166,.010,.015]],[1,0,0],aero);
loft(frame,'graphite',[[0,.805,.138,.015,.020],[0,.817,.142,.015,.020],[0,.821,.143,.013,.018]],[1,0,0],aero);
saddle(frame);

function buildCockpit(){
    stem(cockpit);
    for(const s of [-1,1]){
        const reflect=rows=>rows.map(([x,y,z,u,v])=>[x*s,y,z,u,v]);
        // Compact road bend. Hold the hood position and carry a nearly
        // parallel drop through a progressive radius into the straight tail.
        const bend=reflect([[.181,.91,-.475,.009,.009],[.189,.901,-.487,.011,.011],
            [.193,.881,-.498,.013,.013],[.194,.858,-.503,.013,.013],[.195,.835,-.498,.013,.013],
            [.196,.815,-.484,.013,.013],[.197,.801,-.462,.013,.013],[.198,.793,-.438,.013,.013],
            [.198,.790,-.423,.013,.013],[.198,barEnd.height*.001,-barEnd.reach*.001,.013,.013]]);
        loft(cockpit,'tape',bend,[1,0,0],ellipse(20),4);
        shiftControl(cockpit,s);
    }
}
buildCockpit();

// Hydration bottle nests against the inside of the down tube. Distances
// along the cage and perpendicular to its mounting face are in millimetres.
function bottle(){
    const position=(t,n=0,x=0)=>[x*.001,.491+(.78*t-.626*n)*.001,-.066-(.626*t+.78*n)*.001];
    function shell(material,profile){
        loft(frame,material,profile.map(([t,r])=>[...position(t),r*.001,r*.001]),[1,0,0],ellipse(24),1);
    }
    shell('graphite',[[0,28],[3,34],[7,36],[101,36],[110,35],[114,31],[118,29],
        [126,29],[133,35],[139,36],[145,36],[156,31],[161,27]]);
    shell('pearl',[[89,36.4],[101,36.4],[108,35.9]]);
    shell('light',[[85,36.45],[87,36.45]]);
    shell('lacquer',[[132,34.9],[139,36.3],[145,36.4],[149,34.9]]);
    shell('rubber',[[160,27.5],[162,29],[174,29],[177,26],[181,14],[182,9]]);
    shell('light',[[163,29.3],[165,29.3]]);
    shell('sidewall',[[181,10],[187,9],[192,11],[195,9]]);
    shell('rubber',[[195,8],[196,7]]);
    for(let i=0;i<24;i++){
        const angle=i*tau/24;
        const grip=t=>position(t,29*Math.cos(angle),29*Math.sin(angle));
        beam(frame,'rubber',grip(167),grip(174),.001,.001,5);
    }
    loft(frame,'carbon',[[...position(-4,0),.014,.004],[...position(-3,34),.018,.006],
        [...position(14,42),.016,.008],[...position(128,43),.013,.009]],[1,0,0],ellipse(10),2);
    for(const side of [-1,1]){
        const cage=[[10,39,7],[32,24,31],[57,0,39],[92,-25,30],[114,-34,11],[121,-31,5]];
        loft(frame,'carbon',cage.map(([t,n,x])=>[...position(t,n,side*x),.004,.006]),[1,0,0],ellipse(9),3);
        const rib=[[42,12,39],[59,0,43],[85,-18,38]];
        loft(frame,'light',rib.map(([t,n,x])=>[...position(t,n,side*x),.001,.0015]),[1,0,0],ellipse(6),2);
    }
}
bottle();

// Direct-mount spider and paired arms rotate about the bottom bracket.
const crank=part('Crank',bb);
drive(frame,crank,bb,rear,front);
for(const s of [-1,1]){
    const ped=part(s===1?'PedalRight':'PedalLeft',add(bb,[s*.105,s*crankLengthMm*.001,0]));
    const pc=ped.origin;
    // Open clipless body, stainless pressure plate, rear retention jaw.
    for(const edge of [-1,1])
        loft(ped,'carbon',[[...add(pc,[edge*.012,0,.035]),.007,.004],
            [...add(pc,[edge*.022,0,.014]),.006,.007],[...add(pc,[edge*.018,0,-.018]),.005,.006],
            [...add(pc,[edge*.009,.002,-.033]),.005,.005]],[1,0,0],ellipse(8,.72),2);
    for(const [y,z,w,h,m] of [[0,0,.026,.006,'darkmetal'],[.003,.029,.019,.005,'darkmetal'],
            [.005,-.032,.013,.004,'alloy'],[.004,.012,.021,.0025,'alloy']])
        beam(ped,m,add(pc,[-w,y,z]),add(pc,[w,y,z]),h,h,10);
    beam(ped,'alloy',add(pc,[-.021,.001,.031]),add(pc,[.021,.001,.031]),.002,.002,8);
}
for(const s of [-1,1]){
    const x=(s<0?-.065:.067);
    beam(frame,'alloy',add(front,[x,0,0]),add(front,[x+s*.003,0,0]),.010,.008,8);
    if(s<0) beam(frame,'alloy',add(rear,[x,0,0]),add(rear,[x-.006,0,0]),.010,.008,8);
}
function caliper(c){
    loft(frame,'graphite',[[...add(c,[0,-.025,.010]),.009,.012],[...add(c,[0,0,0]),.014,.017],
        [...add(c,[0,.025,-.008]),.012,.012]],[1,0,0],ellipse(12,.65));
    beam(frame,'alloy',add(c,[-.014,0,.001]),add(c,[.014,0,.001]),.004,.004,6);
}
caliper(add(front,[-.05,.062,.043]));caliper(add(rear,[-.052,.046,-.057]));
exportGLB(fileURLToPath(new URL('aero_assembly.glb',output)),mat,textures);
