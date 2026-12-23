shader_type spatial;
render_mode unshaded;
#include "res://neopolis/district.gdshaderinc"
uniform vec2 climate=vec2(0.,1.);
uniform sampler2D baked_light : filter_linear_mipmap,repeat_enable;
varying vec3 panel;
varying vec3 p;
void vertex(){panel=VERTEX;p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
void fragment(){
    if(CAMERA_POSITION_WORLD.y<waterline && p.y<waterline) discard;
    vec3 c=COLOR.rgb;
    if(c.g>.75 && c.g<.85 && c.r<.1){
        vec2 st=vec2(panel.z+.5,1.-fract((panel.y+.5)*2.));
        vec3 wall=texture(baked_light,st).rgb;
        float fin=abs(fract(st.x*154.)-.5);
        c=vec3(.008,.015,.029)+wall*(.22+.43*smoothstep(.045,.15,fin));
    }else if(c.r>.3 && c.r<.42){
        float u=fract(panel.z*4.);
        float shade=smoothstep(.01,.12,abs(panel.y+.15));
        float rooms=.42+.42*sin(floor(p.x*.43)*11.+floor(p.z*.4));
        c=mix(vec3(.03,.13,.21),vec3(.64,.25,.066),rooms)*(.29+.65*shade);
        c+=vec3(.67,.54,.32)*smoothstep(.42,.46,panel.y);
        c*=.47+.53*smoothstep(.025,.08,abs(u-.5));
        float v=fract(p.y*.6);
        c*=.47+.4*step(.065,u)+.6*step(.93,v);
        c*=.28+.72*smoothstep(.03,.06,v);
    }else if(c.r>.64 && c.g<.09 && c.r<.91){
        float shutter=step(.033,abs(panel.x-.16));
        c*=shutter*(.68+.54*sin(4.*panel.y));
    }else if(c.r>.92 || c.b>.82){
        c*=2.6;
    }else{
        // World scale brushed cladding and rain tracks on concrete.
        vec3 n=mat3(INV_VIEW_MATRIX)*NORMAL;
        float u=abs(n.x)>.65 ? p.z : p.x;
        vec2 st=vec2(u,abs(n.y)>.65 ? p.z : p.y);
        vec2 seams=abs(fract(st/vec2(2.84,1.32))-.5);
        float micro=1.-smoothstep(.025,.19,length(fwidth(st)));
        float panelEdge=1.-smoothstep(.003,.019,min(seams.x,seams.y));
        float damp=texture(baked_light,vec2(u*.029,p.y*.009)).g;
        float grit=fract(52.9829*fract(dot(floor(st*37.),vec2(.06711056,.00583715))));
        vec2 anchor=abs(fract(st/vec2(.71,.66))-.5);
        float bolt=1.-smoothstep(.013,.031,length(anchor));
        c*=1.+micro*(.26*(grit-.5)-.59*bolt);
        float glaze=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),4.);
        float streak=.5+.5*sin(u*49.+1.47*sin(u*12.)+p.y*.28);
        c*=.81+.16*micro*streak+.14*damp;
        c*=1.-.56*micro*panelEdge;
        c+=vec3(.01,.023,.042)*glaze*(.41+climate.y)*(.53+.47*streak);
        c+=vec3(.12,.15,.19)*climate.x*(.4+.6*max(0.,n.y));
        vec3 edges=.5-abs(panel);
        float joint=max(min(edges.x,edges.y),min(edges.z,max(edges.x,edges.y)));
        c*=.65+.28*abs(n.y)+.08*sin(p.x*3.+p.z*3.);
        c+=vec3(.019,.046,.078)*exp(-108.*max(.0,joint));
    }
    float haze=1.-exp(-.0028*length(VERTEX)-.06*max(0.,-p.y));
    vec3 tint=district_tint(p.x);
    ALBEDO=mix(c,vec3(.074,.18,.35),haze)*mix(vec3(1.),tint,.74);
}
