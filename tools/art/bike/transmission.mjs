// Mechanical parts in millimetres. Axles are parallel to +X, profiles in Y/Z.
import {add,beam,geometry,lathe,part,tau,spline} from './glb.mjs';

const mm=(x,y,z)=>[x*.001,y*.001,z*.001];
export const crankLengthMm=172.5;
const at=(c,x,r,a)=>add(c,mm(x,r*Math.cos(a),r*Math.sin(a)));
function turn(node,mat,c,profile,n=24){
    lathe(node,mat,c,profile.map(([x,r])=>[x*.001,r*.001]),n);
}
function boss(node,mat,c,r,w,n=24){
    const t=Math.min(w*.42,r*.19);
    turn(node,mat,c,[[w,.55*r],[w,r-t],[w-t,r],[-w+t,r],[-w,r-t],[-w,.55*r]],n);
}
function bolt(node,c,r,trim='titanium'){
    boss(node,trim,c,r,1.3,16);
    beam(node,'recess',add(c,mm(-1.35,0,0)),add(c,mm(1.35,0,0)),r*.00056,r*.00056,6);
    beam(node,'anodized',add(c,mm(1.36,0,0)),add(c,mm(1.41,0,0)),r*.00029,r*.00029,6);
}

// A planar face, short highlight chamfers and full thickness even at grazing angles.
function plate(node,mat,c,outline,half,bevel=.13){
    const n=outline.length, points=[], indices=[];
    let y=0,z=0,area=0;
    for(let i=0;i<n;i++){
        const [u,v]=outline[i], [a,b]=outline[(i+1)%n];
        y+=u/n;z+=v/n;area+=u*b-v*a;
    }
    const rows=area<0?[...outline].reverse():outline;
    for(const [x,k] of [[half,1-bevel],[half*.68,1],[-half*.68,1],[-half,1-bevel]]){
        for(const [u,v] of rows)points.push(add(c,mm(x,y+(u-y)*k,z+(v-z)*k)));
    }
    for(let i=0;i<3*n;i++){
        const j=i%n===n-1?i-n+1:i+1;
        indices.push(i,i+n,j,j,i+n,j+n);
    }
    // Duplicate the face loop so the normal of a broad face stays flat.
    for(const side of [0,3]){
        const mid=points.length;
        points.push(add(c,mm(side?-half:half,y,z)),...points.slice(n*side,n*(side+1)));
        for(let i=0;i<n;i++){
            const a=mid+1+i,b=mid+1+(i+1)%n;
            indices.push(mid,side?b:a,side?a:b);
        }
    }
    geometry(node,mat,points,indices);
}
function blade(node,mat,c,angle,outline,w){
    const cos=Math.cos(angle),sin=Math.sin(angle);
    plate(node,mat,c,outline.map(([r,s])=>[r*cos-s*sin,r*sin+s*cos]),w);
}

// Teeth crest halfway between chain rollers. The two flanks and the root
// have distinct radii. The spider is open so the wheel remains visible.
function gear(node,c,n,bore,mat,clock=0){
    const pitch=12.7*n/tau, r=pitch-3.4, w=.00088;
    const profile=[[w,bore*.001],[w,(r-.65)*.001],[w*.67,r*.001],
        [-w*.67,r*.001],[-w,(r-.65)*.001],[-w,bore*.001]];
    const crest=[5.65,5.25,.78,0,.78,5.25];
    lathe(node,mat,c,profile,n*6,clock,clock+tau,(radius,j,i)=>
        radius+(j===0||j===5 ? 0 : crest[i%6]*.001));
}
function pulley(name,c,n,phase){
    const node=part(name,c), outer=12.7*n/tau-7;
    gear(node,c,n,outer,'anodized',phase);
    turn(node,'bronze',c,[[1.5,outer-1.6],[1.5,outer+.65],[-1.5,outer+.65],[-1.5,outer-1.6]],n*3);
    boss(node,'titanium',c,7.8,2.4);
    for(let k=0;k<6;k++)
        blade(node,'anodized',c,k*tau/6,[[5.6,-2],[outer+.5,1.4],[outer,4.2],[6.5,2.4]],1.3);
}
function transmissionBody(frame,rear){
    // Use the axle as the datum for all original hanger and cage profiles.
    const mount=(x,y,z)=>add(rear,mm(x,y-340,z-510));
    // Offset hanger and an articulated parallelogram outside the chain line.
    const inset=(mat,x,outline,w,b)=>plate(frame,mat,mount(x,0,0),outline,w,b);
    inset('anodized',76,[[350,504],[350,515],[345,522],[322,545],[311,539],[310,526],[331,503]],5);
    boss(frame,'recess',mount(81,340,510),11,2.6);
    bolt(frame,mount(84,340,510),8.6);
    boss(frame,'graphite',mount(78,313,534),14,11);
    bolt(frame,mount(90,313,534),9,'anodized');
    // Recessed battery shell, split cover, pivot bearings, small alignment marks.
    inset('graphite',75,[[317,536],[323,553],[319,569],[308,575],[281,566],[275,552],[287,535]],12,.21);
    inset('recess',87,[[319,551],[316,568],[308,572],[286,565],[282,555],[294,543]],2);
    inset('anodized',89,[[314,555],[312,566],[307,568],[290,562],[289,556],[298,549]],1.8);
    for(let i=0;i<3;i++)
        inset('recess',91,[[306-i*4,555],[308-i*4,555],[306-i*4,564],[304-i*4,564]],.45);
    inset('carbon',77,[[304,522],[315,534],[288,550],[276,547],[262,524],[263,507],[281,500]],6);
    inset('recess',83,[[297,518],[304,534],[284,548],[268,530],[272,516]],2);
    for(let i=0;i<5;i++)
        inset('anodized',85,[[293-i*3,527+i*2],[294-i*3,529+i*2],[286-i*3,531+i*2],[285-i*3,529+i*2]],.7);
    inset('anodized',88,[[318,529],[312,541],[300,535],[278,510],[281,499],[290,500],[309,517]],4,.22);
    inset('titanium',92,[[307,522],[306,527],[283,508],[285,505]],.7);
    inset('anodized',85,[[293,548],[283,557],[271,549],[253,519],[263,510],[281,536]],4);
    inset('light',89,[[282,549],[280,550],[269,534],[271,534]],.5);
    for(const [y,z,x] of [[285,506,93],[286,549,90],[308,530,93],[265,527,89]]){
        bolt(frame,mount(x,y,z),4.4);
    }
    // Clutch and two cut-out carbon cage plates. Inner faces clear the pin heads.
    boss(frame,'graphite',mount(72,260,512),19,11,32);
    boss(frame,'anodized',mount(84,260,512),16.7,2.3,32);
    boss(frame,'recess',mount(86,260,512),12.8,1.7);
    bolt(frame,mount(88,260,512),7,'bronze');
    // Pivot the cage around its upper pulley. This angle closes the 116
    // pitches without changing the pulley spacing or stretching the links.
    const lower=473.42555345;
    const angle=.03554575154,co=Math.cos(angle),si=Math.sin(angle);
    const swivel=(y,z)=>[255+(y-255)*co-(z-510)*si,510+(y-255)*si+(z-510)*co];
    const cage=(mat,x,outline,w)=>inset(mat,x,outline.map(p=>swivel(...p)),w);
    const bottom=swivel(165,lower);
    for(const x of [44,58]){
        cage('carbon',x,[[264,500],[255,520],[239,515],[228,505],[225,491],[237,483],[250,485]],2.8);
        cage('anodized',x,[[243,485],[225,485],[198,469],[165,463],[157,469],[161,478],[197,477],[235,495]],2);
        cage('carbon',x,[[248,505],[238,514],[183,493],[161,482],[166,473],[189,484],[228,497]],2.1);
        cage('anodized',x,[[234,496],[232,503],[193,478],[191,472]],1.6);
        boss(frame,'anodized',mount(x,...bottom),10,2.6);
        boss(frame,'anodized',mount(x,255,510),10,2.6);
    }
    cage('titanium',60.2,[[229,504],[227,508],[192,494],[188,490]],.48);
    bolt(frame,mount(61.5,...bottom),7.6,'bronze');
    for(const [y,z] of [bottom,[255,510]])
        beam(frame,'recess',mount(39,y,z),mount(61,y,z),.004,.004,12);
    pulley('GuidePulley',mount(51,255,510),12,.09741208);
    pulley('TensionPulley',mount(51,...bottom),16,-.11630022);
}

function cassette(c){
    const node=part('Cassette',c);
    turn(node,'anodized',c,[[68,11],[68,16],[47,18],[34,21],[31,21],[31,11]]);
    const teeth=[32,28,25,22,20,18,16,14,13,12,11];
    for(const [i,n] of teeth.entries()){
        const centre=add(c,mm(51+(i-4)*3.05,0,0));
        const bore=12.7*n/tau-(i<4?11:7);
        gear(node,centre,n,bore,i%3===0?'anodized':'titanium',i===4?-.13802346:i*.049);
        if(i<6){
            for(let s=0;s<6;s++)
                blade(node,'anodized',centre,s*tau/6+i*.041,[[14,-4],[bore+2,1],[bore+1,7],[15,5]],1.08);
        } else boss(node,'anodized',centre,bore+1,1.2);
    }
    boss(node,'titanium',add(c,mm(70,0,0)),14,1.2);
}
export function rotor(node,c){
    // Radial slots between the two swept steel tracks.
    turn(node,'alloy',c,[[.9,72],[.9,76],[-.9,76],[-.9,72]],80);
    turn(node,'alloy',c,[[.9,63],[.9,67],[-.9,67],[-.9,63]],80);
    boss(node,'darkmetal',c,21,2.5);
    for(let i=0;i<30;i++)
        blade(node,'alloy',c,i*tau/30,[[66,-6],[73,-1],[73,7],[66,2]],.87);
    for(let i=0;i<6;i++){
        const angle=i*tau/6;
        blade(node,'darkmetal',c,angle,[[15,-6],[34,-3],[63,16],[60,24],[41,11],[18,8]],1.6);
        blade(node,'darkmetal',c,angle,[[30,0],[55,-32],[58,-28],[39,4]],1.3);
        beam(node,'alloy',at(c,-3,16,angle),at(c,3,16,angle),.0029,.0029,8);
        beam(node,'alloy',at(c,-2,62,angle+.31),at(c,2,62,angle+.31),.0032,.0032,8);
    }
}

function chainLinks(){
    for(const outer of [true,false]){
        const node=part(outer?'OuterLink':'InnerLink');
        for(const sign of [-1,1]){
            const outline=[[0,-10],[2.65,-9],[3.6,-6.35],[2.15,0],[3.6,6.35],[2.65,9],[0,10],
                [-2.65,9],[-3.6,6.35],[-2.15,0],[-3.6,-6.35],[-2.65,-9]];
            plate(node,outer?'bronze':'titanium',mm(sign*(outer?2.54:1.75),0,0),outline,.36,.065);
            const reach=outer?3.12:1.47;
            beam(node,'anodized',mm(-reach,0,sign*6.35),mm(reach,0,sign*6.35),outer?.0018:.00355,outer?.0018:.00355,8);
        }
    }
}

// One swept web per quadrant. Each closed section joins a rounded window
// to the perimeter of the quadrant on the dished face of the chainring.
function spider(node,c){
    const r0=24, r1=89;
    const window=spline([[37,-.09],[39,-.29],[49,-.41],[64,-.46],[71,-.40],[73,-.24],
        [73,.04],[73,.28],[70,.42],[62,.43],[49,.33],[41,.22],[37,.07]],3,true);
    for(let i=0;i<4;i++){
        const base=i*tau/4+.06;
        const pts=[],idx=[],uv=[];
        const n=window.length;
        const rows=[[1,0],[.45,0],[.14,0],[.06,-.25],[0,-1.7],[0,-5],[.09,-6],[1,-6]];
        for(const [t,h] of rows){
            for(let j=0;j<n;j++){
                const [r,a]=window[j];
                const u=(r-56)/32,v=a/(tau/8), l=Math.max(Math.abs(u),Math.abs(v));
                const radius=r+t*((r0+r1+(r1-r0)*u/l)/2-r);
                const angle=base+a+t*(v/l*tau/8-a)+.0036*(radius-55);
                const depth=3+(r1-radius)*.121+h;
                pts.push(at(c,depth,radius,angle));
                uv.push([radius/68,angle]);
                const k=pts.length-1, next=(j+1)%n+k-j;
                if(k>=n)idx.push(k-n,next-n,k,next-n,next,k);
            }
        }
        geometry(node,'graphite',pts,idx,uv);
        // Sweep across the filled region between two cut-outs.
        const a=base+tau/8;
        const inset=(mat,x,outline,w)=>blade(node,mat,add(c,mm(x,0,0)),a,outline,w);
        inset('carbon',7,[[25,-9],[43,-10],[72,1],[82,9],[70,14],[46,7],[28,4]],2.25);
        inset('titanium',9.15,[[40,-7],[54,-3],[74,6],[69,6],[50,-2]],.28);
        bolt(node,at(c,-5,55,a),4.8);
    }
    turn(node,'anodized',c,[[11,16],[11,25],[10,28],[7,31],[0,30],[-5,26],[-5,16]],48);
    turn(node,'carbon',c,[[5.4,78],[4,87],[2.5,91],[-2,91],[-2,78]],96);
    turn(node,'titanium',c,[[4.35,87],[3.9,88.25],[2,88.25],[2,87]],96);
    turn(node,'graphite',c,[[3,90],[1.2,96],[-1.3,96],[-1.5,90]],100);
    for(let i=0;i<4;i++){
        // Integral supports for the small ring on the inner face.
        blade(node,'anodized',add(c,mm(-5,0,0)),i*tau/4+.06+tau/8,
            [[21,-9],[51,-9],[64,-4],[64,6],[52,8],[21,6]],2.6);
    }
}

function arm(node,bb,s){
    // Axial offset, radial station, sweep, half thickness, half width.
    const stations=spline([[58,-22,0,2,3],[59,-19,0,6,13],[61,-12,0,9,21],
        [62,4,0,10,25],[64,30,0,10,24],[67,51,0,9.5,20],
        [70,85,0,9,18.3],[73,131,0,8.5,16.9],[74,crankLengthMm-9,0,8.3,16],
        [74,crankLengthMm+1,0,8.3,15.9],[74,crankLengthMm+9,0,8,13.3],
        [74,crankLengthMm+14,0,7.4,8.3],[74,crankLengthMm+16,0,6,2]],3);
    // Broad forged face, two folded shoulders and a rounded pedal eye.
    const section=[[.90,-.67],[1,-.29],[1,.29],[.93,.62],[.77,.8],[.45,.94],
        [.18,1],[-.71,.96],[-1,.78],[-1,-.78],[-.71,-.96],[.18,-1],[.5,-.94],[.8,-.81]];
    const point=([x,r,z,w,d],[u,v])=>add(bb,mm(s*(x+w*u),s*r,z+d*v));
    for(let j=0;j<section.length;j++){
        const pts=[],idx=[],uv=[];
        for(const row of stations){
            const k=pts.length;
            pts.push(point(row,section[j]),point(row,section[(j+1)%section.length]));
            uv.push([row[1]/68,0],[row[1]/68,.53]);
            if(k)idx.push(k-2,k,k-1,k-1,k,k+1);
        }
        geometry(node,j===4||j===11?'anodized':'obsidian',pts,idx,uv);
    }
    for(const row of [stations[0],stations.at(-1)]){
        const pts=section.map(p=>point(row,p)),idx=[];
        for(let i=2;i<pts.length;i++)idx.push(0,i-1,i);
        geometry(node,'graphite',row===stations[0]?pts:pts.reverse(),idx);
    }
    // The fixing is accessible on the non-drive side.
    if(s<0){
        const axis=add(bb,mm(-71,0,0));
        boss(node,'graphite',axis,17,2.4,40);
        beam(node,'recess',add(axis,mm(-4,0,0)),axis,.0108,.0108,40);
        bolt(node,add(axis,mm(-3,0,0)),6,'anodized');
    }
    const cap=add(bb,mm(s*78,s*crankLengthMm,0));
    boss(node,'anodized',cap,9,5.2);
    beam(node,'titanium',cap,add(cap,mm(s*29,0,0)),.006,.005,16);
    for(let j=0;j<3;j++){
        const pts=[],idx=[];
        for(const [r,v] of [[62,-4],[68,-4],[74,4],[68,4]]){
            const y=r+9*j;
            const k=stations.findIndex(row=>row[1]>=y);
            const [a,b]=[stations[k-1],stations[k]];
            const x=a[0]+a[3]+(b[0]+b[3]-a[0]-a[3])*(y-a[1])/(b[1]-a[1]);
            pts.push(add(bb,mm(s*(x+.18),s*y,v)));
        }
        idx.push(0,1,2,0,2,3);
        geometry(node,'titanium',pts,idx);
    }
}

export function drive(frame,crank,bb,rear,front){
    transmissionBody(frame,rear);
    cassette(rear);
    chainLinks();
    const c=add(bb,mm(51,0,0));
    gear(crank,c,50,82,'anodized',-.10682609);
    gear(crank,add(bb,mm(44,0,0)),34,58,'anodized');
    spider(crank,c);
    for(const s of [-1,1])arm(crank,bb,s);
    // Front shifter, guide plates on either side of the upper run and anchor bolts.
    plate(frame,'graphite',mm(21,0,0),[[466,35],[460,52],[434,42],[427,24],[438,21]],8);
    plate(frame,'anodized',mm(34,0,0),[[460,15],[466,42],[441,57],[426,51],[430,19]],10);
    plate(frame,'graphite',mm(44,0,0),[[461,21],[450,19],[416,43],[422,53],[460,43]],6);
    for(const x of [40,57])
        plate(frame,'titanium',mm(x,0,0),[[421,-14],[428,10],[424,49],[398,85],[402,51],[414,18]],1.25);
    plate(frame,'anodized',mm(51,0,0),[[428,18],[445,26],[443,40],[420,44]],8);
    bolt(frame,mm(60,432,33),5);
    // Captive freehub and axle caps.
    for(const axle of [front,rear]){
        const x=axle===front?-64:-71;
        boss(frame,'anodized',add(axle,mm(x,0,0)),11,3);
        bolt(frame,add(axle,mm(x-4,0,0)),7);
    }
}
