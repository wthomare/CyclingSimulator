shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled;
uniform float motion;
uniform float power;
uniform float acceleration;
uniform float dive;
uniform float travel;
uniform bool particles;
uniform vec3 tracer=vec3(.01,.78,1.8);
varying float strength;
varying vec3 tint;
float random_value(float n){return fract(sin(n*48.27)*2175.27);}
void vertex(){
    float u=UV.y;
    float n=float(INSTANCE_ID)+1.;
    if (particles){
        bool air=n>27.;
        float t=fract(travel*(air ? .0625 : .55)+random_value(n));
        float side=mod(n,2.)<.5 ? -1. : 1.;
        float x=air ? .95+random_value(n+50.)*2.7 : (.028+.34*t)*random_value(n+122.);
        float y=air ? .18+1.85*random_value(n+32.) : .048+t*t*.48*random_value(n+73.);
        float z=air ? -13.+t*16.+u*(.24+.52*motion) : .52+t*1.95+u*.068;
        VERTEX=vec3(x*side,y+(UV.x-.5)*(air ? .018 : .025),z);
        strength=(air ? dive*.58 : acceleration*1.7)*sin(3.14159*t);
        tint=air ? vec3(.24,.74,1.) : vec3(1.,.51,.086);
    }else{
        float side=n<1.5 ? -1. : 1.;
        float l=motion*(1.9+1.15*power);
        VERTEX=vec3(side*(.03+.035*u),.112+(UV.x-.5)*(.13-.085*u),.64+u*l);
        strength=motion*(1.1+power*1.5)*(1.-u)*(1.-u);
        tint=tracer;
    }
}
void fragment(){
    float v=abs(UV.x-.5)*2.;
    ALBEDO=tint;
    ALPHA=strength*(exp(-4.*v)+.42*(1.-smoothstep(.05,.13,v)));
}
