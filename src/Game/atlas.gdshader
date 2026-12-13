shader_type spatial;
render_mode cull_disabled;
uniform vec3 wheel_glow=vec3(.005,.62,1.);
uniform bool structures=true;
uniform bool entry_tunnel=false;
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
uniform vec3 bike=vec3(0.,-5000.,0.);
uniform vec3 accent : source_color = vec3(.005,.62,1.);
uniform float energy = 0.;
uniform float gate_origin = 60.;
uniform float road_length;
uniform vec2 timing=vec2(-100.,-100.);
uniform float pace=-100.;
uniform bool climb;
uniform vec3 forward_dir;
varying vec3 world;
void vertex(){world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
float strip(float x,float w,float aa){return 1.-smoothstep(w-aa,w+aa,abs(x));}
void fragment(){
    float x=abs(UV.x),y=UV.y;
    float d=length(VERTEX);
    float near=1.-smoothstep(8.,42.,d);
    float fade=1.-smoothstep(26.,135.,d);
    float aa=clamp(fwidth(UV.x),.007,.3);
    float ay=clamp(fwidth(y),.009,.8);
    float grain=(hash(floor(FRAGCOORD.xy))-.5)*near;
    vec3 ice=accent;
    vec3 warm=vec3(1.,.19,.013);
    vec3 edge=mix(grade_color(UV2.x*direction),zone.rgb,zone.a);
    float junction=(!climb && UV2.y>road_length*.5) ? UV2.y-road_length : UV2.y;
    float approach=junction*exit_sign;
    float guide=step(18.,approach)*(1.-smoothstep(58.,88.,approach));
    float arrows=guide*(1.-smoothstep(.09,.15,abs(fract((approach+x*.70)/4.)-.5)))*(1.-smoothstep(1.25,1.4,x));
    float joint=strip(fract(y/3.+.5)*3.-1.5,.008,ay);
    float cross=strip(fract(x*.66667+.5)*1.5-.75,.008,aa);
    float lane=strip(x,.016,aa)+strip(x-.054,.005,aa)*smoothstep(.67,.75,fract(y/3.));
    float rail=strip(x-3.49,.082,aa)+strip(x-3.72,.016,aa);
    float rim=strip(x-3.13,.021,aa);
    float ticks=strip(fract(y*.66667+x*.53)-.5,.092,ay)*strip(x-3.29,.108,aa);
    float line=strip(x-2.95,.007,aa);
    vec2 coord=vec2(UV.x,y);
    float aggregate=hash(floor(coord*vec2(165.,80.)));
    float ripple=(aggregate-.5)*near*(1.-smoothstep(.007,.045,ay));
    vec3 base=vec3(.004,.008,.018)*(1.+grain*.32+ripple*.68);
    vec3 led=ice*(.95*lane+1.9*rim+ticks*.68+.27*line)*fade;
    led+=edge*(rail*1.16+.11*exp(-5.*abs(x-3.5)));
    led+=ice*(.002+.023*max(joint,cross)*near+.09*exp(-x*3.)+.085*exp(-abs(x-3.13)*3.3));
    led+=arrows*vec3(1.,1.5,.22);
    vec3 delta=world-bike;
    float z=dot(delta,forward_dir);
    float t=length(delta-z*forward_dir);
    float streak=(.72+grain*.42);
    // Soft cut-off headlamp with a centre hotspot and a wider spill on the road.
    // The projected footprint follows both riding directions, with no shadow pass.
    if (z>0. && z<19. && t<5.) {
        float cone=t/(.44+.19*z);
        float beam=smoothstep(.35,2.4,z)*(1.-smoothstep(8.,18.,z));
        float spot=exp(-cone*cone*2.7);
        led+=mix(vec3(.15,.24,.31),wheel_glow,.12)*beam*(.12+.54*spot)
            *(1.-smoothstep(.85,1.42,cone))*(.88+.20*grain+.14*ripple);
    }
    float marker=strip(x-3.23,.063,aa)*strip(mod(y+6.,12.)-6.,.25,ay);
    led+=edge*marker*fade*(.46+1.65*near);
    led+=wheel_glow*streak*(.56+.36*energy)*exp(-5.3*t-1.6*max(0.,abs(z)-.44));
    led+=warm*1.1*exp(-24.*t-1.8*abs(z+1.0));
    if(structures && d<36.){
        // Brushed road finish. Break the rail reflections on the same
        // longitudinal grooves in both directions and soften at distance.
        float brush=hash(floor(coord*vec2(96.,6.)));
        float gloss=(.21+.53*brush+.26*aggregate)*near;
        float margin=abs(x-3.18+.032*ripple);
        float pools=exp(-abs(mod(y+6.,12.)-6.)*.82);
        led+=edge*(.047+.17*pools)*exp(-1.85*margin)*gloss;
        float lens=abs(abs(z+.067)-.507);
        led+=wheel_glow*gloss*exp(-7.*lens-2.65*t)*(.93+energy);
        float reflected=abs(mod(UV2.y-gate_origin+125.,250.)-125.);
        led+=ice*.19*gloss*exp(-.38*reflected)*(.24+.76*x/3.8);
    }
    led+=ice*(.064*exp(-8.*abs(x-1.94))+.028*exp(-4.*abs(x-2.15)))*streak;
    float portal=abs(mod(UV2.y-gate_origin+125.,250.)-125.);
    led+=ice*.34*exp(-.85*portal)*smoothstep(0.,3.8,x)*fade;
    if(structures && d<135.){
        float at=UV2.y-(climb ? gate_origin-35. : 0.);
        // The helix bathes the verge as its strands pass through deck height.
        float s=mod(at-330.,2250.)/120.;
        if(s<1. && road_length-UV2.y+120.*s>155.){
            float angle=6.2831853*(2.*s-.11*sin(s*6.2831853));
            float foot=cos(angle*3.)*sign(UV.x);
            float spill=pow(max(0.,foot),3.)*smoothstep(.0,.095,min(s,1.-s));
            led+=ice*spill*fade*(.085+.49*exp(-abs(x-3.1)))*streak;
        }
        float tunnel=mod(at-828.+1125.,2250.)-1125.;
        bool entry=entry_tunnel && at<400.;
        if(entry) tunnel=at-168.;
        float arch=abs(mod(tunnel+2.5,5.)-2.5);
        float hit=smoothstep(-6.,1.,tunnel)*(1.-smoothstep(64.,72.,tunnel))*(entry ? 1. : step(800.,at)*step(150.,road_length-UV2.y+tunnel));
        // Project the luminous ribs onto the road from the eye, with a rough, broken edge.
        vec3 ray=normalize(world-CAMERA_POSITION_WORLD);
        vec3 surface_normal=normalize((INV_VIEW_MATRIX*vec4(NORMAL,0.)).xyz);
        vec3 reflected=reflect(ray,surface_normal);
        float height=max(.075,abs(dot(surface_normal,reflected)));
        float run=dot(reflected,forward_dir)*direction;
        float projection=tunnel+run*(4.9-.18*x*x)/height;
        float rib=abs(mod(projection+2.5+.22*ripple,5.)-2.5);
        float spread=clamp(fwidth(projection),.09,2.4);
        float mirror=exp(-rib/(.12+spread))*.18/(.18+spread);
        float sheen=.68+.27*sin(x*48.+.16*y)+.19*grain;
        led+=ice*hit*fade*sheen*(.048+mirror*.74);
        float wave=smoothstep(.22,1.,cos(dot(world,vec3(.113,.31,-.149))-TIME*1.35));
        led+=ice*hit*fade*(.085+.26*wave)*exp(-1.6*arch)*(.26+x*.4);
    }
    float glint=abs(x-2.48+.021*ripple);
    led+=ice*(.013+.09*exp(-5.*glint))*near*(.78+grain)*(.42+.58*pow(abs(sin(y*.43)),3.));
    float seam=strip(x-2.78,.008,aa)*step(.17,fract(y/6.));
    if(timing.x>0. && d<86.){
        float delta_start=UV2.y-timing.x;
        float delta_finish=UV2.y-timing.y;
        float gate=abs(delta_start)<abs(delta_finish) ? delta_start : delta_finish;
        vec3 hue=abs(delta_start)<abs(delta_finish) ? vec3(.12,.84,1.) : vec3(.72,1.,.095);
        float tiles=step(.5,fract((floor(UV.x*4.)+floor(gate*4.))*.5));
        float checker=mix(tiles,.5,smoothstep(.04,.25,ay));
        float stripe=strip(gate,.5,ay)*(.08+.68*checker)+strip(abs(gate)-.58,.032,ay);
        led+=hue*stripe*fade*(1.-smoothstep(3.,3.2,x));
        // Gold chevrons track the rider's own best split, in road metres.
        if(pace>0.){
            float offset=UV2.y-pace;
            float band=strip(offset+x*.31,.07,ay)+.52*strip(offset+x*.31+.41,.035,ay);
            led+=vec3(1.,.51,.036)*(band*1.72+.21*exp(-abs(offset)*2.5))*fade*(1.-smoothstep(2.5,3.,x));
        }
    }
    led+=ice*seam*.39*fade;
    if(climb && road_length-UV2.y<5.){
        float radius=length(vec2(x,road_length-UV2.y));
        led=mix(led,ice*.056,1.-smoothstep(0.,2.8,road_length-UV2.y));
        led+=ice*(exp(-19.*abs(radius-4.68))+.43*exp(-13.*abs(radius-3.98)));
    }
    ALBEDO=base;
    METALLIC=.70;
    EMISSION=led*(1.-.11*joint*near);
    ROUGHNESS=.26+.082*grain+.08*joint+.12*ripple;
    SPECULAR=.39;
}
