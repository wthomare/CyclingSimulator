import {mkdirSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {drive,rotor,crankLengthMm} from './transmission.mjs';
import {shiftControl} from './controls.mjs';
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
    sidewall:finish('454445',.1,.64), tape:finish('4b4d51',.08,.75,{baseColorTexture:{index:1}}),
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
const textures={
    'Twill diagonal 2x2':(x,y)=>{const a=126+51*weave(x,y);return [a,a+3,a+7];},
    'Microperforated tape':(x,y)=>{const a=164-62*dimples(x,y)+7*Math.cos(y*Math.PI/4);return [a,a,a];},
    'Carbon relief':(x,y)=>normal(weave,x,y,.55),'Tape relief':(x,y)=>normal(dimples,x,y,-.68),
    'Saddle cells':(x,y)=>Array(3).fill(38+114*cell(x,y)),
    'Saddle relief':(x,y)=>normal(cell,x,y,1.18)
};
const frame=part('Chassis');
const cockpit=part('Cockpit');
const rear=[0,.34,.51],front=[0,.34,-.51],bb=[0,.31,0];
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
    [-.381,.844,-.310,.794,.024],[-.396,.819,-.319,.767,.025],[-.400,.724,-.301,.710,.027],
    [-.353,.658,-.261,.656,.026],[-.221,.504,-.171,.550,.024],[-.087,.357,-.071,.443,.029],
    [-.030,.286,-.015,.399,.037],[.012,.274,.006,.405,.039],[.044,.310,.022,.459,.034],
    [.076,.452,.067,.570,.023],[.115,.608,.103,.701,.018],[.151,.735,.096,.754,.018],
    [.166,.805,.045,.770,.020],[.142,.819,-.065,.784,.019],[.026,.808,-.177,.796,.015],
    [-.142,.822,-.245,.804,.016],[-.282,.838,-.289,.803,.020]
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
    loft(frame,'lacquer',reflected([[.012,.72,-.365,.017,.031],[.035,.667,-.382,.015,.030],[.048,.592,-.412,.012,.026],
        [.054,.435,-.477,.010,.019],[.050,.341,-.510,.010,.014]]),[1,0,0],aero);
    loft(frame,'graphite',reflected([[.036,.667,-.390,.015,.015],[.049,.59,-.421,.012,.017],[.055,.48,-.463,.010,.014],
        [.053,.41,-.491,.009,.010]]),[1,0,0],aero);
    loft(frame,'light',reflected([[.054,.651,-.393,.001,.001],[.061,.600,-.414,.0018,.002],
        [.065,.515,-.449,.0018,.002],[.065,.495,-.457,.001,.001]]),[1,0,0],ellipse(8));
    const dropout=s>0?.075:.062;
    loft(frame,'lacquer',reflected([[.024,.325,.025,.017,.021],[.036,.318,.118,.012,.019],[.055,.318,.245,.011,.014],
        [dropout,.335,.428,.008,.012],[dropout,.34,.51,.007,.011]]),[1,0,0],aero);
    loft(frame,'graphite',reflected([[.011,.703,.117,.012,.017],[.033,.645,.180,.010,.013],
        [.052,.531,.293,.008,.010],[.064,.406,.435,.007,.009],[dropout,.34,.510,.007,.011]]),[1,0,0],aero);
    loft(frame,'light',reflected([[.044,.631,.195,.001,.001],[.060,.530,.295,.0017,.002],[.069,.421,.418,.001,.001]]),[1,0,0],ellipse(8));
}
beam(frame,'darkmetal',[0,.277,.01],[0,.34,.01],.041,.039,20);
beam(frame,'darkmetal',[-.057,.31,0],[.057,.31,0],.033,.033,24);
loft(frame,'carbon',[[0,.780,.137,.014,.024],[0,.857,.153,.013,.020],[0,.906,.166,.012,.017]],[1,0,0],aero);
saddle(frame);

function buildCockpit(){
    loft(cockpit,'carbon',[[0,.810,-.368,.027,.030],[0,.855,-.384,.026,.025],[0,.875,-.411,.025,.019],
        [0,.894,-.456,.034,.014]],[1,0,0],ellipse(16,.73));
    beam(cockpit,'darkmetal',[0,.85,-.380],[0,.871,-.387],.025,.023,16);
    beam(cockpit,'alloy',[0,.867,-.386],[0,.873,-.388],.006,.006,6);
    const wing=[[.064,.90,-.450,.030,.010],[.13,.904,-.443,.026,.011],
        [.165,.907,-.452,.019,.011],[.183,.909,-.474,.014,.012]];
    const left=wing.map(([x,...rest])=>[-x,...rest]).reverse();
    loft(cockpit,'carbon',[...left,[0,.895,-.451,.031,.011],...wing],[0,0,1],ellipse(20,.77));
    for(const s of [-1,1]){
        const reflect=rows=>rows.map(([x,y,z,u,v])=>[x*s,y,z,u,v]);
        // Compact road bend. Hold the hood position and carry a nearly
        // parallel drop through a progressive radius into the straight tail.
        const bend=reflect([[.155,.905,-.45,.011,.011],[.181,.91,-.474,.013,.013],[.190,.900,-.487,.013,.013],
            [.193,.881,-.498,.013,.013],[.194,.858,-.503,.013,.013],[.195,.835,-.498,.013,.013],
            [.196,.815,-.484,.013,.013],[.197,.802,-.462,.013,.013],[.198,.796,-.438,.013,.013],
            [.198,.792,-.410,.013,.013],[.198,.788,-.382,.013,.013]]);
        loft(cockpit,'tape',bend,[1,0,0],ellipse(20),4);
        shiftControl(cockpit,s);
        loft(cockpit,'light',reflect([[.022,.907,-.453,.0016,.0007],[.069,.910,-.448,.0016,.0011],
            [.128,.915,-.443,.0016,.0011],[.151,.916,-.450,.0006,.0006]]),[0,0,1],ellipse(8));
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
drive(frame,crank,bb,rear);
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
    beam(frame,'alloy',[x,.34,-.51],[x+s*.003,.34,-.51],.010,.008,8);
    if(s<0) beam(frame,'alloy',[x,.34,.51],[x-.006,.34,.51],.010,.008,8);
}
function caliper(c){
    loft(frame,'graphite',[[...add(c,[0,-.025,.010]),.009,.012],[...add(c,[0,0,0]),.014,.017],
        [...add(c,[0,.025,-.008]),.012,.012]],[1,0,0],ellipse(12,.65));
    beam(frame,'alloy',add(c,[-.014,0,.001]),add(c,[.014,0,.001]),.004,.004,6);
}
caliper([-.05,.408,-.478]);caliper([-.052,.371,.449]);
exportGLB(fileURLToPath(new URL('aero_assembly.glb',output)),mat,textures);
