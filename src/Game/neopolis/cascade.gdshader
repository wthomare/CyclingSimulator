shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
varying float flight;
varying float seed;
varying float span;
varying float fall_height;
void vertex(){
    // Uniform launch time samples. Vertical distance follows gravity.
    float t=UV.y;
    flight=t;
    seed=MODEL_MATRIX[3].x*.31;
    float w=UV.x*33.+seed;
    VERTEX.x=(UV.x-.5)*(1.+.09*t*t);
    VERTEX.y=-t*t;
    VERTEX.z=t*(1.+.052*sin(w)+.028*cos(w*3.2))+t*.035*sin(TIME*3.-t*9.+w);
    span=length(MODEL_MATRIX[0].xyz);
    fall_height=length(MODEL_MATRIX[1].xyz);
}
float hash(vec2 p){return fract(sin(dot(p,vec2(12.72,31.25)))*4136.35);}
float noise(vec2 p){
    vec2 i=floor(p),a=fract(p);
    a=a*a*(3.-2.*a);
    return mix(mix(hash(i),hash(i+vec2(1,0)),a.x),mix(hash(i+vec2(0,1)),hash(i+1.),a.x),a.y);
}
void fragment(){
    float t=flight;
    float flow=t-TIME*inversesqrt(2.*fall_height/9.81);
    float u=UV.x*span+seed;
    u+=.084*sin(u*3.7+t*6.)+.032*sin(28.*flow+u*.88);
    float sheet=noise(vec2(u*3.1,flow*3.));
    float thread=noise(vec2(u*33.+sheet*1.6,flow*13.));
    float bubbles=noise(vec2(u*71.,flow*76.));
    float body=smoothstep(.02,.8,sheet*.57+thread*.75);
    float white=pow(body,3.)*(.44+.56*bubbles);
    float crash=smoothstep(.81,1.,t)*bubbles;
    vec3 clear=mix(vec3(.006,.078,.152),vec3(.043,.29,.45),body);
    float curtain=smoothstep(.15,.73,noise(vec2(u*.88,flow*.64))+.28*sheet);
    clear*=.37+.45*curtain;
    white*=.65*curtain;
    vec3 c=clear+vec3(.54,.91,1.)*(white+.76*crash+.23*exp(-14.*t));
    float edge=smoothstep(0.,.057,min(UV.x,1.-UV.x)-.02*(1.-body));
    ALBEDO=mix(c,vec3(.072,.164,.31),1.-exp(-.003*length(VERTEX)));
    ALPHA=edge*(.23+.65*body)*(.64+.36*curtain)*(1.-smoothstep(165.,252.,length(VERTEX)));
}
