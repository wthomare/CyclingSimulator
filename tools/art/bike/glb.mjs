import { deflateSync } from 'node:zlib';
import { writeFileSync } from 'node:fs';

export const tau=2*Math.PI;
export const add=(a,b)=>a.map((v,i)=>v+b[i]);
export const sub=(a,b)=>a.map((v,i)=>v-b[i]);
export const mul=(a,s)=>a.map(v=>v*s);
export const dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0);
export const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
export const unit=a=>mul(a,1/(Math.hypot(...a)||1));
export const mix=(a,b,t)=>add(mul(a,1-t),mul(b,t));

export function spline(points, subdivisions=4, loop=false) {
    const row=i=>points[loop?(i+points.length)%points.length:Math.max(0,Math.min(i,points.length-1))];
    const result=[];
    for (let i=0;i<points.length-(loop?0:1);i++) {
        const [p0,p1,p2,p3]=[row(i-1),row(i),row(i+1),row(i+2)];
        for(let j=0;j<subdivisions;j++) {
            const t=j/subdivisions;
            result.push(p1.map((v,k)=>.5*(2*v+(-p0[k]+p2[k])*t+
                (2*p0[k]-5*v+4*p2[k]-p3[k])*t*t+(-p0[k]+3*v-3*p2[k]+p3[k])*t*t*t)));
        }
    }
    if (!loop) result.push(points.at(-1));
    return result;
}

const groups=new Map();
export function part(name, origin=[0,0,0]) {
    const node={name,origin,surfaces:new Map()};
    groups.set(name,node);
    return node;
}
export function geometry(node,material,points,indices,uv) {
    let dst=node.surfaces.get(material);
    if (!dst) {dst={pos:[],normal:[],uv:[],indices:[]};node.surfaces.set(material,dst);}
    const offset=dst.pos.length/3, norms=points.map(()=>[0,0,0]);
    for(let i=0;i<indices.length;i+=3) {
        const [a,b,c]=indices.slice(i,i+3);
        const n=cross(sub(points[b],points[a]),sub(points[c],points[a]));
        norms[a]=add(norms[a],n);norms[b]=add(norms[b],n);norms[c]=add(norms[c],n);
    }
    for(let i=0;i<points.length;i++){
        const p=points[i],n=unit(norms[i]);
        dst.pos.push(...sub(p,node.origin));dst.normal.push(...n);
        dst.uv.push(...(uv?.[i]??[(p[2]+p[0]*.4)*12,(p[1]+p[0]*.6)*12]));
    }
    dst.indices.push(...indices.map(i=>i+offset));
}
const ringQuads=(a,b,c,d,flip)=>flip?[a,c,b,a,d,c]:[a,b,c,a,c,d];

// Loft hand-drawn sections along a spatial centreline. Width and depth are half-extents.
export function loft(node,mat,stations,ref=[1,0,0],section=ellipse(),subdiv=3) {
    const rows=spline(stations,subdiv), points=[],uv=[],indices=[];
    let u=ref, arc=0;
    for(let i=0;i<rows.length;i++){
        const xy=rows[i].slice(0,3);
        const tangent=unit(sub(rows[Math.min(i+1,rows.length-1)].slice(0,3),rows[Math.max(0,i-1)].slice(0,3)));
        u=unit(sub(u,mul(tangent,dot(tangent,u))));
        const v=unit(cross(tangent,u));
        if(i>0)arc+=Math.hypot(...sub(xy,rows[i-1].slice(0,3)));
        for(let j=0;j<section.length;j++){
            const [sx,sy]=section[j];
            points.push(add(xy,add(mul(u,sx*rows[i][3]),mul(v,sy*rows[i][4]))));
            uv.push(mat==='tape'?[arc/.068,Math.sign(xy[0])*j/section.length]:[arc*9,j/section.length*2]);
            if (i>0){
                const m=section.length, a=(i-1)*m+j, b=(i-1)*m+(j+1)%m;
                indices.push(...ringQuads(a,b,b+m,a+m,false));
            }
        }
    }
    const m=section.length, last=(rows.length-1)*m;
    for(let j=1;j<m-1;j++){indices.push(0,j+1,j,last,last+j,last+j+1);}
    geometry(node,mat,points,indices,uv);
}
export function ellipse(n=16,exponent=1){
    const signed=v=>Math.sign(v)*Math.pow(Math.abs(v),exponent);
    return Array.from({length:n},(_,i)=>[signed(Math.cos(i*tau/n)),signed(Math.sin(i*tau/n))]);
}
export function beam(node,mat,a,b,r1,r2=r1,count=10){
    const t=unit(sub(b,a));
    loft(node,mat,[[...a,r1,r1],[...b,r2,r2]],Math.abs(t[0])<.9?[1,0,0]:[0,1,0],ellipse(count),1);
}
// Revolve an authored tyre, rim, sprocket or hub profile about its X axis.
// Profiles run from the positive axle face outwards, then inwards on the opposite face.
export function lathe(node,mat,centre,profile,segments=72,start=0,end=tau,radiusMod=null){
    const closed=Math.abs(end-start-tau)<.00001;
    const rings=segments+(closed?0:1), points=[],indices=[],uv=[];
    for(let i=0;i<rings;i++){
        const t=start+(end-start)*i/segments;
        for(let j=0;j<profile.length;j++){
            const [x,r0]=profile[j],r=radiusMod?radiusMod(r0,j,i,t):r0;
            points.push(add(centre,[x,r*Math.cos(t),r*Math.sin(t)]));
            uv.push([i/segments*16,j/profile.length]);
            if(!closed && i==segments)continue;
            const m=profile.length, i2=(i+1)%rings, j2=(j+1)%m;
            indices.push(...ringQuads(i*m+j,i*m+j2,i2*m+j2,i2*m+j,false));
        }
    }
    geometry(node,mat,points,indices,uv);
}
export function sheet(node,mat,vertices,both=false){
    const indices=[];
    for(let i=1;i<vertices.length-1;i++)indices.push(0,i,i+1);
    geometry(node,mat,vertices,indices);
    if(both) geometry(node,mat,[...vertices].reverse(),indices);
}

function png(size,pixel) {
    const buffer=Buffer.alloc((size*3+1)*size);
    for(let y=0;y<size;y++)for(let x=0;x<size;x++){
        const color=pixel(x,y);const offset=y*(size*3+1)+1+x*3;
        for(let c=0;c<3;c++)buffer[offset+c]=Math.max(0,Math.min(255,Math.round(color[c])));
    }
    function chunk(tag,data){
        const name=Buffer.from(tag),out=Buffer.alloc(data.length+12);
        out.writeUInt32BE(data.length);name.copy(out,4);data.copy(out,8);
        let crc=0xffffffff;
        for(const v of Buffer.concat([name,data])){
            crc^=v;for(let i=0;i<8;i++)crc=(crc>>>1)^((crc&1)?0xedb88320:0);
        }
        out.writeUInt32BE((crc^0xffffffff)>>>0,data.length+8);return out;
    }
    const header=Buffer.alloc(13);header.writeUInt32BE(size,0);header.writeUInt32BE(size,4);header[8]=8;header[9]=2;
    return Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',header),chunk('IDAT',deflateSync(buffer)),chunk('IEND',Buffer.alloc(0))]);
}
export function exportGLB(path,materials,textures) {
    const gltf={asset:{version:'2.0',generator:'CyclingSimulator original bike tooling'},extensionsUsed:['KHR_materials_emissive_strength'],scene:0,scenes:[{nodes:[]}],
        nodes:[],meshes:[],materials:[],images:[],textures:[],samplers:[{magFilter:9729,minFilter:9987,wrapS:10497,wrapT:10497}],
        buffers:[{byteLength:0}],bufferViews:[],accessors:[]};
    const binary=[];let total=0;
    function write(buffer,extra={}){
        const index=gltf.bufferViews.length;
        gltf.bufferViews.push({buffer:0,byteOffset:total,byteLength:buffer.length,...extra});
        binary.push(buffer);total+=buffer.length;
        const pad=(4-total%4)%4;if(pad){binary.push(Buffer.alloc(pad));total+=pad;}
        return index;
    }
    for(const [name,fn] of Object.entries(textures)){
        const view=write(png(128,fn));
        gltf.images.push({name,bufferView:view,mimeType:'image/png'});
        gltf.textures.push({name,sampler:0,source:gltf.images.length-1});
    }
    const names=Object.keys(materials);
    gltf.materials=Object.entries(materials).map(([name,value])=>({name,...value}));
    function data(values,width,type,target,bounds=false){
        const integers=type===5123;
        const array=integers?new Uint16Array(values):new Float32Array(values);
        const view=write(Buffer.from(array.buffer),{target});
        const entry={bufferView:view,componentType:type,count:values.length/width,type:['','SCALAR','VEC2','VEC3'][width]};
        if(bounds){
            entry.min=Array(width).fill(Infinity);entry.max=Array(width).fill(-Infinity);
            for(let i=0;i<array.length;i++){const c=i%width;entry.min[c]=Math.min(entry.min[c],array[i]);entry.max[c]=Math.max(entry.max[c],array[i]);}
        }
        gltf.accessors.push(entry);return gltf.accessors.length-1;
    }
    for(const node of groups.values()){
        const primitives=[];
        for(const [mat,s] of node.surfaces){
            if (s.pos.length/3>65535 || !names.includes(mat))throw new Error('Invalid primitive '+node.name+'/'+mat);
            primitives.push({material:names.indexOf(mat),attributes:{POSITION:data(s.pos,3,5126,34962,true),
                NORMAL:data(s.normal,3,5126,34962),TEXCOORD_0:data(s.uv,2,5126,34962)},indices:data(s.indices,1,5123,34963)});
        }
        gltf.scenes[0].nodes.push(gltf.nodes.length);
        gltf.nodes.push({name:node.name,mesh:gltf.meshes.length,translation:node.origin});
        gltf.meshes.push({name:node.name,primitives});
    }
    gltf.buffers[0].byteLength=total;
    const json=Buffer.from(JSON.stringify(gltf)),jsonLength=(json.length+3)&~3;
    const header=Buffer.alloc(20);header.write('glTF');header.writeUInt32LE(2,4);header.writeUInt32LE(28+jsonLength+total,8);
    header.writeUInt32LE(jsonLength,12);header.write('JSON',16);
    const binHeader=Buffer.alloc(8);binHeader.writeUInt32LE(total);binHeader.write('BIN\0',4);
    writeFileSync(path,Buffer.concat([header,json,Buffer.alloc(jsonLength-json.length,32),binHeader,...binary]));
    console.log(gltf.meshes.length+' objects, '+gltf.meshes.reduce((s,m)=>s+m.primitives.length,0)+' material surfaces, '+
        gltf.meshes.flatMap(m=>m.primitives).reduce((s,p)=>s+gltf.accessors[p.indices].count/3,0)+' triangles');
}
