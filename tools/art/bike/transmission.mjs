// Mechanical parts in millimetres. Axles are parallel to +X, profiles in Y/Z.
import {add,beam,geometry,lathe,part,tau} from './glb.mjs';

const mm=(x,y,z)=>[x*.001,y*.001,z*.001];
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
function pulley(name,y,z,n,phase){
    const c=mm(51,y,z), node=part(name,c), outer=12.7*n/tau-7;
    gear(node,c,n,outer,'anodized',phase);
    turn(node,'bronze',c,[[1.5,outer-1.6],[1.5,outer+.65],[-1.5,outer+.65],[-1.5,outer-1.6]],n*3);
    boss(node,'titanium',c,7.8,2.4);
    for(let k=0;k<6;k++)
        blade(node,'anodized',c,k*tau/6,[[5.6,-2],[outer+.5,1.4],[outer,4.2],[6.5,2.4]],1.3);
}
function transmissionBody(frame){
    // Offset hanger and an articulated parallelogram outside the chain line.
    const inset=(mat,x,outline,w,b)=>plate(frame,mat,mm(x,0,0),outline,w,b);
    inset('anodized',76,[[350,504],[350,515],[345,522],[322,545],[311,539],[310,526],[331,503]],5);
    boss(frame,'recess',mm(81,340,510),11,2.6);
    bolt(frame,mm(84,340,510),8.6);
    boss(frame,'graphite',mm(78,313,534),14,11);
    bolt(frame,mm(90,313,534),9,'anodized');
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
        bolt(frame,mm(x,y,z),4.4);
    }
    // Clutch and two cut-out carbon cage plates. Inner faces clear the pin heads.
    boss(frame,'graphite',mm(72,260,512),19,11,32);
    boss(frame,'anodized',mm(84,260,512),16.7,2.3,32);
    boss(frame,'recess',mm(86,260,512),12.8,1.7);
    bolt(frame,mm(88,260,512),7,'bronze');
    const lower=473.42555345;
    for(const x of [44,58]){
        inset('carbon',x,[[264,500],[255,520],[239,515],[228,505],[225,491],[237,483],[250,485]],2.8);
        inset('anodized',x,[[243,485],[225,485],[198,469],[165,463],[157,469],[161,478],[197,477],[235,495]],2);
        inset('carbon',x,[[248,505],[238,514],[183,493],[161,482],[166,473],[189,484],[228,497]],2.1);
        inset('anodized',x,[[234,496],[232,503],[193,478],[191,472]],1.6);
        boss(frame,'anodized',mm(x,165,lower),10,2.6);
        boss(frame,'anodized',mm(x,255,510),10,2.6);
    }
    inset('titanium',60.2,[[229,504],[227,508],[192,494],[188,490]],.48);
    bolt(frame,mm(61.5,165,lower),7.6,'bronze');
    for(const [y,z] of [[165,lower],[255,510]])
        beam(frame,'recess',mm(39,y,z),mm(61,y,z),.004,.004,12);
    pulley('GuidePulley',255,510,12,.11505914);
    pulley('TensionPulley',165,lower,16,-.19174058);
}

function cassette(c){
    const node=part('Cassette',c);
    turn(node,'anodized',c,[[68,11],[68,16],[47,18],[34,21],[31,21],[31,11]]);
    const teeth=[32,28,25,22,20,18,16,14,13,12,11];
    for(const [i,n] of teeth.entries()){
        const centre=add(c,mm(51+(i-4)*3.05,0,0));
        const bore=12.7*n/tau-(i<4?11:7);
        gear(node,centre,n,bore,i%3===0?'anodized':'titanium',i===4?-.1486117:i*.049);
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

export function drive(frame,crank,bb,rear){
    transmissionBody(frame);
    cassette(rear);
    chainLinks();
    const c=add(bb,mm(51,0,0));
    gear(crank,c,50,82,'anodized',-.0305356);
    gear(crank,add(bb,mm(44,0,0)),34,58,'titanium');
    turn(crank,'carbon',c,[[2.5,78],[2.5,85],[1.7,87],[-2,87],[-2,78]],80);
    turn(crank,'titanium',c,[[1.2,93],[1.2,95],[-1.2,95],[-1.2,93]],96);
    boss(crank,'anodized',c,27,6,40);
    for(let i=0;i<4;i++){
        const a=i*tau/4+.48;
        blade(crank,'carbon',c,a,[[13,-15],[48,-14],[86,-4],[82,21],[55,13],[15,13]],5);
        blade(crank,'anodized',add(c,mm(5,0,0)),a,[[24,-10],[53,-8],[82,1],[81,8],[54,2]],1);
        bolt(crank,at(c,6,72,a+.105),5.7);
    }
    boss(crank,'anodized',mm(65,310,0),18,2.9);
    bolt(crank,mm(69,310,0),11);
    plate(crank,'anodized',mm(85,310,0),[[115,-10],[164,-9],[178,-4],[177,7],[162,10],[125,9]],2.8);
    bolt(crank,mm(89,480,0),7);
    // Front shifter, guide plates on either side of the upper run and anchor bolts.
    plate(frame,'anodized',mm(34,0,0),[[460,15],[466,42],[441,57],[426,51],[430,19]],10);
    plate(frame,'graphite',mm(44,0,0),[[461,21],[450,19],[416,43],[422,53],[460,43]],6);
    for(const x of [40,57])
        plate(frame,'titanium',mm(x,0,0),[[421,-14],[428,10],[424,49],[398,85],[402,51],[414,18]],1.25);
    plate(frame,'anodized',mm(51,0,0),[[428,18],[445,26],[443,40],[420,44]],8);
    bolt(frame,mm(60,432,33),5);
    // Captive freehub and axle caps.
    for(const z of [-510,510]){
        const x=z<0?-64:-71;
        boss(frame,'anodized',mm(x,340,z),11,3);
        bolt(frame,mm(x-4,340,z),7);
    }
}
