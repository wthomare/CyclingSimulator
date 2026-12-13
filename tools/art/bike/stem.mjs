// Integrated aero cockpit. Dimensions in mm, reach toward -Z.
import {add,cross,ellipse,geometry,mul,spline,unit} from './glb.mjs';

const X=[1,0,0], up=unit([0,1,.275]);
const axis=(p,n,d)=>add(p,mul(n,d*.001));
const pivot=h=>axis([0,.842,-.370],up,h);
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
    stack('graphite',[[-14,20],[0,22],[3,22],[6,19],[7,18]]);
    stack('anodized',[[6.9,18],[7.5,19],[8,19],[8.4,18]]);
    stack('obsidian',[[8,17],[9,18],[19,18],[24,17],[36,16]]);
    stack('graphite',[[18,17],[19,19],[23,19],[31,17],[37,16]]);

    // One skin across the entire T. Rows describe half-span, trailing and
    // leading edges, wing centre height and depth. Round the inside of
    // the junction using true distance to the trailing edge in plan view.
    const half=spline([
        [0,335,462,892,8],[9,336,463,892,8],[16,339,464,892,8],
        [20,345,465,892,8],[20.6,354,466,892,8],[21,369,468,893,8],
        [22,381,470,894,8],[25,392,473,895,8],
        [32,400,476,896,8],[42,407,479,898,8],[53,413,481,899,8.5],
        [62,418,480,900,9],[92,417,475,902,10.2],[130,417,469,904,11],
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
        const blend=ease((r-366)/80);
        // Flat centre spine and a negative-rise scallop at the wing root.
        const crown=(1-blend)*(897-3*ease((r-350)/60))+blend*(h+depth);
        const thick=(1-blend)*(32-9*ease((r-355)/50))+blend*depth*2;
        const radius=6+3*blend;
        const edge=clamp(distance(w,r)/radius);
        const nose=clamp((lead-r)/(radius*1.95));
        const roll=Math.sqrt(edge*(2-edge)*nose*(2-nose));
        const high=crown-(1-blend)*3*ease((w-8)/12);
        const mid=high-thick*.5;
        return [r,mid,thick*.5*roll];
    }
    const points=[],indices=[],uv=[];
    const samples=32, stride=samples*2;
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
    // Flush service hatch on the centre spine. The cover conceals the steerer bolt.
    turn(node,'obsidian',[0,.897,-.355],[0,1,0],[[-2,12],[.2,12],[.5,11],[.6,.01]],40);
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
            const width=.15+.72*ease((x-21)/17)*ease((65-x)/12);
            for(const d of [-width,width]){
                const [r,mid,offset]=surface(row,.69+d/(row[2]-row[1]));
                const span=x+Math.max(0,k*1.12-x)*ease((r-390)/38);
                strip.push([sign*span*.001,(mid+offset+.24)*.001,-r*.001]);
            }
            const i=strip.length-4;
            if(i>=0)faces.push(...(sign>0?[i,i+2,i+1,i+1,i+2,i+3]:[i,i+1,i+2,i+1,i+3,i+2]));
        }
        geometry(node,'light',strip,faces);
    }
}
