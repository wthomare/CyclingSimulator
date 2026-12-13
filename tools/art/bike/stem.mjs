// Integrated aero cockpit. Dimensions in mm, reach toward -Z.
import {add,cross,ellipse,geometry,mul,spline,unit} from './glb.mjs';

const X=[1,0,0], up=unit([0,1,.275]);
const axis=(p,n,d)=>add(p,mul(n,d*.001));
const pivot=h=>axis([0,.842,-.352],up,h);
const clamp=t=>Math.max(0,Math.min(1,t));
const ease=t=>clamp(t)**2*(3-2*clamp(t));

// Bevelled spacer and cap profiles about the inclined steerer.
function turn(node,mat,origin,n,profile,count=24){
    const u=Math.abs(n[0])<.9?X:up,v=cross(n,u);
    const points=[],indices=[],circle=ellipse(count);
    for(const [i,[height,radius]] of profile.entries()){
        const centre=axis(origin,n,height);
        for(const [j,[a,b]] of circle.entries()){
            points.push(axis(axis(centre,u,radius*a),v,radius*b));
            if(i===0)continue;
            const k=(i-1)*count+j,l=(i-1)*count+(j+1)%count;
            indices.push(k,l,l+count,k,l+count,k+count);
        }
    }
    geometry(node,mat,points,indices);
}


export function stem(node){
    // Headset and flush cover with the fastener hidden beneath the insert.
    const stack=(mat,profile)=>turn(node,mat,pivot(0),up,profile,32);
    stack('graphite',[[-12,23],[-1,25],[3,25],[4,24],[8,21],[9,20],[9,15]]);
    stack('anodized',[[8.9,19.5],[9.4,20.2],[10,20.2],[10.3,18]]);
    for(const h of [10,14])
        stack('obsidian',[[h,18],[h+.4,19.8],[h+3.6,19.8],[h+4,18]]);
    stack('graphite',[[18,17],[18,19],[19.4,20],[27,20],[35,18]]);
    stack('recess',[[48,15.5],[54.8,15.5],[55,15],[55,1]]);
    stack('anodized',[[54.8,14.9],[55.2,14.8],[55.4,14],[55.4,13]]);
    stack('obsidian',[[55,14.1],[55.6,13.8],[55.95,12.9],[56,5],[56,.01]]);

    // One skin across the entire T. Rows describe half-span, trailing and
    // leading edges, wing centre height and depth. Round the inside of
    // the junction using true distance to the trailing edge in plan view.
    const half=spline([
        [0,317,481,897,10],[7,318,481,897,10],[13,321,481,897,10],
        [17,326,481,897.2,10],[19.2,333,481,897.4,10],[20,346,481,897.5,10],
        [20.4,368,481,897.6,10],[21.5,384,481,897.7,10],
        [25,397,481,898,10],[32,407,481,898.5,10],[43,414,481,899,10],
        [62,418,480,900,10],[92,417,475,902,10.2],[130,417,469,904,11],
        [154,424,469,906,11],[170,437,476,907,11.7],[183,459,488,909,12]],4);
    const rows=[...half.slice(1).reverse().map(([x,...row])=>[-x,...row]),...half];
    function distance(x,r){
        let best=Infinity;
        for(let i=1;i<half.length;i++){
            const [a,b]=half[i-1],[u,v]=half[i],dx=u-a,dz=v-b;
            const t=clamp(((x-a)*dx+(r-b)*dz)/(dx*dx+dz*dz));
            best=Math.min(best,(x-a-t*dx)**2+(r-b-t*dz)**2);
        }
        return Math.sqrt(best);
    }
    function surface([x,back,lead,h,depth],t){
        const r=back+t*(lead-back), w=Math.abs(x);
        const blend=ease((r-358)/92);
        const crown=(1-blend)*(894+.275*(r-338))+blend*(h+depth);
        const thick=(1-blend)*(31-.065*(r-340))+blend*depth*2;
        const radius=4.5+3*blend;
        const edge=clamp(distance(w,r)/radius);
        const nose=clamp((lead-r)/(radius*1.95));
        const roll=Math.sqrt(edge*(2-edge)*nose*(2-nose));
        const high=crown-.9*(1-ease((r-342)/76))*ease((w-10)/11);
        const mid=high-thick*.5;
        return [r,mid,thick*.5*roll];
    }
    const points=[],indices=[],uv=[];
    const samples=21, stride=samples*2;
    for(const [i,row] of rows.entries()){
        const x=row[0];
        // Spread the near-vertical root rows over the centre of the
        // wing. Otherwise the normals of sliver triangles streak the weave.
        const delta=Math.sign(x)*Math.max(0,Math.abs(i-half.length+1)*1.12-Math.abs(x));
        for(let j=0;j<stride;j++){
            const t=.5-.5*Math.cos(Math.PI*j/samples);
            const [r,mid,offset]=surface(row,t);
            const y=mid+(j<=samples?offset:-offset);
            const span=x+delta*ease((r-390)/38);
            const reach=r+.24*(mid+offset-y)*(1-ease((r-350)/45));
            points.push([span*.001,y*.001,-reach*.001]);
            uv.push([(span+.38*(y-900)*Math.sign(x)*ease(Math.abs(x)/15))*.012,(reach-.35*y)*.012]);
            if(!i)continue;
            const a=(i-1)*stride+j,b=(i-1)*stride+(j+1)%stride;
            indices.push(a,a+stride,b,b,a+stride,b+stride);
        }
    }
    // Close both ends beneath the hoods. Keep the end-face normals
    // independent of the polished wing and the volume usable for glove fitting.
    for(const start of [0,points.length-stride]){
        const base=points.length;
        points.push(...points.slice(start,start+stride));
        uv.push(...uv.slice(start,start+stride));
        for(let i=1;i<stride-1;i++)
            indices.push(...(start===0?[base,base+i,base+i+1]:[base,base+i+1,base+i]));
    }
    geometry(node,'carbon',points,indices,uv);
    // Mould the tape over the wing itself, including its rounded leading edge.
    // The overlap ends under each hood, leaving the central aero bridge bare.
    const covered=half.filter(([x])=>x>=70);
    for(const side of [-1,1]){
        function wrap(mat,sections){
            const pts=[],faces=[],coords=[];
            for(const [i,[row,thickness]] of sections.entries()){
                const [x,back,lead]=row;
                for(let j=0;j<=stride;j++){
                    const t=.5-.5*Math.cos(Math.PI*j/samples);
                    const [r,mid,h]=surface(row,t);
                    const depth=h*(j<=samples?1:-1);
                    const y=mid+depth*(1+thickness/row[4]);
                    const reach=r+(2*t-1)*thickness+.24*(h-depth);
                    pts.push([side*x*.001,y*.001,-reach*.001]);
                    coords.push([(x-70)/68,2*j/stride]);
                    if(i && j){
                        const b=pts.length-1,a=b-stride-1;
                        faces.push(...(side>0?[a-1,b-1,a,a,b-1,b]:[a-1,a,b-1,a,b,b-1]));
                    }
                }
            }
            geometry(node,mat,pts,faces,coords);
        }
        const base=covered[0],at=d=>[base[0]+d,...base.slice(1)];
        wrap('tape',covered.map(row=>[row,1.85-1.6*ease((row[0]-172)/11)]));
        wrap('obsidian',[[at(-6),-.2],[at(-5.4),2],[at(-4.8),2.25],[at(2),2.25],[at(3),1.6]]);
        wrap('titanium',[[at(-3),2.32],[at(-2),2.32]]);
    }
    // Inlaid light guides follow the crown instead of floating above it.
    for(const sign of [-1,1]){
        const strip=[],faces=[];
        for(const [k,row] of half.entries()){
            const x=row[0];
            if(x<21 || x>65)continue;
            const width=.3+1.5*ease((x-21)/17)*ease((65-x)/12);
            for(const d of [-width,width]){
                const [r,mid,offset]=surface(row,.52+d/(row[2]-row[1]));
                const span=x+Math.max(0,k*1.12-x)*ease((r-390)/38);
                strip.push([sign*span*.001,(mid+offset+.24)*.001,-r*.001]);
            }
            const i=strip.length-4;
            if(i>=0)faces.push(...(sign>0?[i,i+2,i+1,i+1,i+2,i+3]:[i,i+1,i+2,i+1,i+3,i+2]));
        }
        geometry(node,'light',strip,faces);
    }
}
