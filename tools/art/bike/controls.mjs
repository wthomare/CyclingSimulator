// Original road controls in mm. Keep the palm saddle on the rider's authored grip.
// Positive reach is forward (-Z). Both controls use the same local templates.
import {beam,ellipse,geometry,loft,spline} from './glb.mjs';

export const barEnd={reach:407,height:788};

export function shiftControl(node,s){
    const p=(x,y,r)=>[s*x*.001,y*.001,-r*.001];
    const sweep=(mat,rows,ref=[1,0,0],n=12,shape=.68,steps=2)=>
        loft(node,mat,rows.map(([x,y,r,w,d])=>[...p(x,y,r),w*.001,d*.001]),ref,ellipse(n,shape),steps);
    const pin=(mat,x,y,r,w,d,n=20)=>beam(node,mat,p(x-w,y,r),p(x+w,y,r),d*.001,d*.001,n);

    // Independent transverse sections avoid folding the hood where it turns upwards.
    // The top and bottom curves have different slopes, with a narrower crown.
    const shells=spline([
        [182,466,924,896,10],[185,477,934,897,13],
        [191,494,934,898,13.9],[194,514,932,897,13.6],
        [194,527,934,897,13],[193,537,941,903,12.8],
        [191,549,953,916,12],[189,557,957,924,11.7],
        [188,565,953,928,11],[188,574,944,930,9],[188,576,939,934,6]],3);
    const section=ellipse(24,.60);
    const skin=([x,r,top,bottom,w],u,v)=>p(x+u*w*(1-.09*v)-v*2,
        (top+bottom+(top-bottom)*v)/2,r);
    const pts=[],idx=[],uv=[],n=section.length;
    const tri=(a,b,c)=>s>0?idx.push(a,b,c):idx.push(a,c,b);
    for(const [i,row] of shells.entries()){
        for(const [j,[u,v]] of section.entries()){
            const k=pts.length, next=k-j+(j+1)%n;
            pts.push(skin(row,u,v));
            uv.push([(row[1]-457)/37,j/n*3]);
            if(i){tri(k-n,k,next-n);tri(next-n,k,next);}
        }
    }
    const last=pts.length-n;
    for(let i=1;i<n-1;i++){tri(0,i,i+1);tri(last,last+i+1,last+i);}
    geometry(node,'rubber',pts,idx,uv);

    // Chevron grip on the side of the palm rest. The crown stays smooth.
    for(let i=5;i<=12;i++){
        const rows=[[i,22],[i+1,23],[i+2,0],[i+3,1]].map(([k,j],m)=>{
            const d=m===0||m===3?.00017:.00046;
            return [...skin(shells[k],...section[j]),d,d];
        });
        loft(node,'graphite',rows,[0,0,1],ellipse(6),2);
    }
    // A diagonal shoulder below the hood encloses the hinge on both sides.
    sweep('obsidian',[[195,907,520,8,7],[196,908,535,12.2,12],
        [194,917,552,12,12],[191,931,566,10,9],[189,936,569,9,6]],[1,0,0],16,.43);
    sweep('graphite',[[194,899,528,9,4],[196,901,537,13.5,7.8],
        [196,905,546,12.2,7.5],[196,908,551,10,3.8]],[1,0,0],12,.48);
    pin('anodized',196,902,537,13.6,3.3);
    pin('recess',209.7,902,537,.25,2.2);
    // Blade root is inside the housing. The finger face has a straight pull
    // and a small rolled heel. Its long bevel catches the road lighting.
    const blade=[[195,920,554,9,9],[196,909,554,9.3,9.1],[197,898,554,8.7,8.5],
        [199,888,553,8,7.4],[203,870,548,7.5,6.1],[207,845,539,6.4,4.9],
        [210,827,533,6,3.7],[212,818,532,5.6,3.7],[213,812,533,5,3.6],[213,809,533,2.2,1.8]];
    sweep('obsidian',blade,[1,0,0],20,.50,3);
    sweep('graphite',[[195,902,554,9,8.8],[196,901,554,9.3,9.2],[197,899,554,9,9]]);
    sweep('anodized',[[205,893,556,.35,1],[206.6,884,554,.72,3.3],
        [210.2,869,548,.8,2.6],[213,847,540,.7,1.5],[215.6,828,534,.3,.38]]);
    for(let j=0;j<3;j++){
        const y=882-j*4,r=553-j*1.25,x=207.4+j*.79;
        sweep('titanium',[[x,y+1,r-2,.2,.26],[x+.42,y,r,.32,.6],[x+.56,y-1,r+2,.16,.3]],[1,0,0],6);
    }
    // Split rocker tucked against the inside of the blade, rather than a second hook.
    sweep('graphite',[[194,886,547,4,3],[194,876,540,6,6],
        [194,865,535,7,6],[196,852,533,7,5],[200,839,533,5,2.6]],[1,0,0],12,.45);
    sweep('rubber',[[192,876,535,4,1.2],[192,870,531,6,2.2],[192,863,528,6,2.2]],[1,0,0],10,.48);
    sweep('rubber',[[193,861,528,6,2],[195,854,528,6,1.9],[198,843,530,4,1.1]],[1,0,0],10,.48);
    // Recessed bar-end plug.
    const tail=r=>p(198,barEnd.height+r/8,barEnd.reach+r);
    for(const [mat,r,ra,rb,d] of [['graphite',4,13,13.4,5],['titanium',-1,13.4,13.3,1.2],['rubber',-2,13.3,11,2.6]])
        beam(node,mat,tail(r),tail(r-d),ra*.001,rb*.001,24);
}
