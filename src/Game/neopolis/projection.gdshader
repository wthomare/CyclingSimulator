shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never;
varying float seed;

void vertex(){
    seed=dot(MODEL_MATRIX[3].xz,vec2(.17,.32));
}

float line(float d,float w){
    return 1.-smoothstep(w,w+max(fwidth(d),.005),abs(d));
}

void fragment(){
    vec2 p=UV*2.-1.;
    float t=TIME+seed;
    float rays=(1.-smoothstep(.0,.68,abs(p.x)))*smoothstep(-.64,.8,p.y)*step(p.y,.8);
    p.y+=.045*sin(t*1.72);
    float r=length(p);
    float a=atan(p.y,p.x+.00001);
    float rim=line(r-.69,.016)+line(r-.56,.007);
    float sweep=smoothstep(-.45,.88,cos(a-t*1.42));
    float orbit=line(r-.81,.014)*smoothstep(.15,.43,cos(3.*a+t));
    // Two fictional marques. A spinning six-spoke hub and a rising wave.
    float logo;
    if(COLOR.r>.5){
        float wave=p.y-.14*sin(p.x*8.-t*1.7);
        logo=(line(wave,.035)+line(wave-.16,.015)+line(wave+.16,.015))*(1.-smoothstep(.29,.46,abs(p.x)));
    }else{
        logo=line(r-.13,.023)+line(r-.44,.028);
        logo+=line(sin(3.*a-t*1.33)*r,.015)*smoothstep(.11,.15,r)*(1.-smoothstep(.41,.44,r));
    }
    float scan=.92+.08*cos(94.*p.y-4.*t);
    float dots=line(r-.75,.028)*smoothstep(.85,.96,cos(a*20.+t*1.35));
    float glow=exp(-13.*abs(r-.6));
    ALBEDO=COLOR.rgb*(.24*rays+.26*glow+scan*(rim*(.62+1.74*sweep)+orbit*1.7+logo*2.35+dots));
    ALPHA=1.-smoothstep(74.,114.,length(VERTEX));
}
