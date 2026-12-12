shader_type spatial;
render_mode cull_disabled;
uniform float direction = 1.;
uniform vec4 zone : source_color = vec4(0.);
uniform float exit_sign = 0.;
float hash(vec2 p) { return fract(52.9829189*fract(dot(p,vec2(.06711056,.00583715)))); }
vec3 grade_color(float g) {
    vec3 col=mix(vec3(.03,.13,.62),vec3(.17,.61,1.),smoothstep(-3.2,-2.8,g));
    col=mix(col,vec3(.53,.60,.63),smoothstep(-1.2,-.8,g));
    col=mix(col,vec3(.095,.92,.35),smoothstep(.8,1.2,g));
    col=mix(col,vec3(.98,.80,.04),smoothstep(2.8,3.2,g));
    col=mix(col,vec3(1.,.32,.025),smoothstep(4.8,5.2,g));
    col=mix(col,vec3(1.,.05,.10),smoothstep(7.8,8.2,g));
    return mix(col,vec3(.63,.09,1.),smoothstep(11.8,12.2,g));
}
void fragment() {
    float x=abs(UV.x), y=UV.y;
    float d=length(VERTEX);
    float grain=(hash(floor(UV*58.))-.5)*(1.-smoothstep(4.,28.,d));
    float seams=smoothstep(.016,.038,abs(fract(y/12.+.5)-.5));
    float fade=1.-smoothstep(30.,180.,d);
    float w=clamp(fwidth(UV.x),.01,.26);
    vec3 surface=vec3(.087,.084,.12)*(.89+.11*seams+.17*grain-.16*exp(-abs(x-1.)*2.7));
    float lane=(1.-smoothstep(.065-w,.065+w,x))*step(.55,fract(y/6.));
    float line=1.-smoothstep(.037-w,.037+w,abs(x-3.1));
    float border=smoothstep(3.49-w,3.49+w,x);
    float ticks=step(.51,fract((y+x*1.35)*1.2))*smoothstep(3.15,3.28,x);
    vec3 edge=mix(grade_color(UV2.x*direction),zone.rgb,zone.a);
    float approach=UV2.y*exit_sign;
    float guide=step(18.,approach)*(1.-smoothstep(58.,88.,approach));
    float arrows=guide*(1.-smoothstep(.09,.15,abs(fract((approach+x*.70)/4.)-.5)))*(1.-smoothstep(1.25,1.4,x));
    edge=mix(edge,vec3(.7,1.,.09),guide);
    surface+=vec3(.54,.65,.76)*(line+lane*(1.-guide)+ticks*.12)*fade;
    ALBEDO=mix(surface,edge,border);
    EMISSION=edge*border*.58+arrows*vec3(.60,.82,.16);
    ROUGHNESS=.86;
    SPECULAR=.20;
}
