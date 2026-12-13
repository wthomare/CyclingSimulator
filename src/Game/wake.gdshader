shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled;
uniform float motion;
uniform float power;
uniform float acceleration;
uniform float dive;
uniform float travel;
uniform bool particles;
uniform vec3 hub;
uniform vec2 rail;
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
        float x=air ? .95+random_value(n+50.)*2.7 : (.006+.19*t)*random_value(n+122.);
        float y=air ? .18+1.85*random_value(n+32.) : hub.y-rail.x-.018+t*t*.28*random_value(n+73.);
        float z=air ? -13.+t*16.+u*(.24+.52*motion) : hub.z+t*1.65+u*.045;
        VERTEX=vec3(x*side,y+(UV.x-.5)*(air ? .018 : .025),z);
        strength=(air ? dive*.58 : acceleration*1.7)*sin(3.14159*t);
        tint=air ? vec3(.24,.74,1.) : vec3(1.,.51,.086);
    }else{
        float side=mod(n,2.)<.5 ? -1. : 1.;
        float layer=floor((n-1.)*.5);
        // Emit on the actual rim. Initial derivative is tangent to its circle.
        float a=.27+.34*layer;
        float run=motion*(1.9+1.35*power)*(1.-.32*layer)*u*u;
        float arc=.115*(1.-exp(-run/.115));
        float drift=run-arc;
        float w=sin(u*6.+layer*1.9+travel*1.256637)*drift;
        float width=(.016+.074*smoothstep(.0,.32,run))*(1.-u*u);
        VERTEX=hub+vec3(side*(rail.y+.043*drift+.009*w),
            -rail.x*cos(a)+tan(a)*arc+.02*w+(UV.x-.5)*width,
            rail.x*sin(a)+run);
        strength=motion*(1.5+power)*pow(1.-u*u,2.)*(1.-layer*.44);
        tint=tracer;
    }
}
void fragment(){
    float v=abs(UV.x-.5)*2.;
    ALBEDO=tint;
    ALPHA=strength*(exp(-4.*v)+.42*(1.-smoothstep(.05,.13,v)));
}
