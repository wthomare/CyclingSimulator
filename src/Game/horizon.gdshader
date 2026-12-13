shader_type sky;
uniform vec3 tint : source_color = vec3(.005,.62,1.);
uniform vec3 corona : source_color = vec3(1.,.235,.028);
uniform float relief = 1.;
uniform float style = 0.;
uniform bool curtains = true;
float ridge(float a,float seed) {
    float p=a*2.+seed;
    return .031*sin(p*2.)+.032*cos(a*8.+seed)+.023*abs(sin(a*14.+seed))-.009*abs(sin(a*29.+seed*2.))-.005*abs(cos(a*55.));
}
float rand1(float n) { return fract(sin(n*37.847)*13467.235); }
// Distant glass skyline. Integer periods keep its silhouette continuous across north.
vec3 skyline(vec3 bg,float a,float h,float layer) {
    float x=(a/6.2831853+.5)*(layer==0. ? 384. : 210.);
    float block=floor(x);
    float seed=rand1(mod(block,layer==0. ? 384. : 210.)+layer*7.);
    float district=.45+.55*pow(abs(cos(a*3.+style)),4.);
    float extent=style==0. || style==1. || style==4. ? 1. : .45;
    float base=-.104-layer*.044;
    float top=base+(.095+.16*seed*seed*seed)*extent*district+.032;
    float u=abs(fract(x)-.5);
    float edge=.26+seed*.2;
    float cap=top-.017*step(edge*.74,u)-.011*step(edge*.9,u);
    float roof=1.-smoothstep(-.0008,.0008,h-cap);
    float mask=roof*(1.-smoothstep(edge-.025,edge+.025,u))*smoothstep(base-.015,base+.04,h);
    vec3 pane=vec3(.002,.006,.02)+tint*(.018+.018*seed+.018*step(.61,fract(x)));
    vec2 grid=vec2(x*7.,(top-h)*245.);
    float lamps=fract(52.9829*fract(dot(floor(grid),vec2(.06711056,.00583715))));
    float windows=step(.73,lamps)*step(.38,fract(grid.y))*step(.29,fract(grid.x));
    vec3 light=mix(tint,corona,step(.81,seed));
    pane+=light*(windows*(.07+.45*lamps)+.29*exp(-48.*abs(u-edge+.05))*step(.46,seed));
    pane+=light*exp(-890.*abs(h-cap))*.9;
    vec3 result=mix(bg,pane,mask*(.74+.26*layer));
    float antenna=length(vec2((fract(x)-.5)*.027,h-top-.022));
    result+=step(.86,seed)*corona*(1.9*exp(-970.*antenna)+.14*exp(-120.*antenna));
    return result;
}
void sky(){
    vec3 v=EYEDIR;
    float h=v.y;
    float a=atan(v.z,v.x);
    vec3 cyan=tint*1.14;
    vec3 gold=corona;
    vec3 col=vec3(.0017,.004,.014)+(vec3(.001,.002,.013)+tint*.042)*exp(-9.*abs(h-.04));
    vec2 uv=vec2(atan(v.z,v.x),asin(v.y))*220.;
    vec2 u=floor(uv);
    float n=fract(52.9829*fract(dot(u,vec2(.06711056,.00583715))));
    col+=.55*max(0.,(n-.992)*125.)*(1.-smoothstep(.0,.32,length(fract(uv)-.5)))*smoothstep(.03,.24,h);
    vec3 sun=normalize(vec3(1.,.132,-1.04));
    if(style==1.) sun=normalize(vec3(-.75,.113,1.));
    if(style==3.) sun=normalize(vec3(.75,.134,-1.));
    if(style==4.) sun=normalize(vec3(-1.,.17,-.65));
    if(style==7.) sun=normalize(vec3(-1.,.18,.74));
    float d=distance(v,sun);
    // Two folded curtains of light. World-space directions keep the fine rays
    // stable through turns, without rebuilding the radiance map each frame.
    if(curtains && h>.01 && h<.69){
        float az=a+.18*h+style*2.;
        float mask=smoothstep(.01,.13,h)*(1.-smoothstep(.42,.69,h));
        for(int k=0;k<2;k++){
            float q=az+float(k)*1.32;
            float fold=q+.088*sin(5.*q)+.021*sin(14.*q);
            float base=.23+.089*sin(3.*fold)+.042*sin(8.*fold)+.092*float(k);
            float alt=h-base;
            float filaments=.65+.22*sin(fold*147.)+.13*cos(fold*327.);
            float curtain=exp(-abs(alt)*(alt>0. ? 13. : 91.));
            float light=curtain*filaments+.31*exp(-238.*abs(alt));
            col+=mix(cyan,gold,.17+.51*float(k))*light*mask*(.073+.064*sin(q*4.));
        }
    }
    float R=.133;
    float dr=abs(d-R);
    col+=gold*.36*exp(-9.*d);
    col=mix(col,vec3(.003,.007,.021)+vec3(.045,.018,.028)*smoothstep(.02,.13,d),1.-smoothstep(R-.001,R+.001,d));
    col+=gold*(2.5*exp(-760.*dr)+.35*exp(-120.*dr)+.08*exp(-36.*dr));
    col+=gold*.55*(1.-smoothstep(.00045,.0015,abs(d-.145)));
    col+=gold*.14*(1.-smoothstep(.0001,.0013,abs(d-.174)));
    // A tilted debris belt in the same celestial frame as the eclipse.
    // Occlude the far arc with the planet and illuminate the near arc separately.
    if(curtains && d<.36){
        vec3 east=normalize(cross(sun,vec3(0.,1.,0.)));
        vec3 up=cross(east,sun);
        vec2 p=vec2(dot(v,east),dot(v,up));
        float tilt=.26+.19*sin(style*2.);
        vec2 q=mat2(vec2(cos(tilt),sin(tilt)),vec2(-sin(tilt),cos(tilt)))*p;
        float orbit=length(vec2(q.x,q.y*4.2));
        float front=mix(smoothstep(R-.001,R+.001,d),1.,step(q.y,0.));
        float dust=smoothstep(.185,.222,orbit)*(1.-smoothstep(.244,.315,orbit));
        float fine=.46+.23*sin(orbit*307.)+.21*cos(orbit*133.);
        float outer=exp(-648.*abs(orbit-.286))+.57*exp(-519.*abs(orbit-.302));
        float band=exp(-344.*abs(orbit-.213))+.29*exp(-186.*abs(orbit-.246));
        vec3 colour=mix(gold,cyan,smoothstep(-.19,.25,q.x));
        col+=front*colour*(dust*fine*.34+outer*.67+band*.91);
        col+=colour*.07*exp(-122.*abs(orbit-.229))*front;
    }
    col+=(vec3(.016,.004,.005)+tint*.186)*exp(-33.*abs(h-.023));
    for(int i=0;i<3;i++){
        float f=float(i);
        float b=.027-f*.061+ridge(a,2.+f*4.)*(.97+f*.03)*relief-h;
        if(style==3. || style==7.) b+=.048*(abs(fract(a*6.047888+f*.38)-.5)*2.-.42);
        if(style==2.) b+=.022*sin(10.*a+f*3.);
        float falloff=exp(-max(0.,b)*21.);
        vec3 layer=vec3(.003,.008,.021)+(vec3(.003,.001,.006)+tint*.11)*falloff*(1.-f*.42);
        layer+=(vec3(.003,.001,.001)+tint*.05)*exp(-36.*abs(h+.028+f*.049));
        layer+=cyan*.21*exp(-510.*max(b,0.))*(1.-f*.22);
        float bands=abs(fract(b*43.)-.5);
        layer+=cyan*(1.-smoothstep(.01,.13,bands))*.028*falloff;
        col=mix(col,layer,smoothstep(-.001,.001,b));
    }
    if(h<.24 && h>-.19){
        col=skyline(col,a,h,0.);
        col=skyline(col,a,h,1.);
        col+=tint*.093*exp(-32.*abs(h+.109));
    }
    // A tilted orbital plane with a fine second rim, interrupted by navigation lights.
    float ring=dot(v,normalize(vec3(.27*sin(style+1.),1.,-.24*cos(style))))-.139;
    float arc=exp(-19.*abs(ring));
    float veil=.5+.5*cos(a*7.+style);
    col+=mix(tint,gold,.38)*arc*(.018+.045*veil);
    col+=gold*(.33*exp(-740.*abs(ring))+.16*exp(-1020.*abs(ring-.016)))*smoothstep(.055,.185,h);
    col+=tint*2.7*exp(-780.*abs(ring))*step(.978,fract(a*22.28169))*smoothstep(.05,.23,h);
    if(h<-.055){
        vec2 tile=v.xz/(-h)*3.;
        vec2 grid=abs(fract(tile+.5)-.5);
        if(style==1.){
            float ripples=abs(fract(1.8*length(tile)+.18*sin(a*22.))-.5);
            col+=cyan*.12*(1.-smoothstep(.0,.11,ripples))*smoothstep(.09,.29,-h);
        }
        float lines=1.-smoothstep(.0,.012+.008/(h*h),min(grid.x,grid.y));
        col+=cyan*lines*.043*smoothstep(.08,.38,-h);
    }
    if(style==8. || style==4.) {
        float aurora=.145+.06*sin(3.*a)+.022*cos(a*7.);
        col+=cyan*.11*exp(-20.*abs(h-aurora))*(.7+.3*sin(92.*a+h*2.));
        col+=gold*.18*exp(-370.*abs(h-aurora-.01));
    }
    if(style==8.) col+=.73*max(0.,(n-.97)*33.)*(1.-smoothstep(.0,.32,length(fract(uv)-.5)))*smoothstep(.06,.18,h);
    float beam=.23+.089*sin(a*3.+style)+.024*cos(a*9.-style);
    float rays=.46+.23*sin(a*124.+h*7.)+.18*sin(353.*a+h*2.)+.13*cos(a*611.);
    col+=tint*(.016+.052*rays)*exp(-13.*abs(h-beam))*smoothstep(.04,.2,h);
    if(AT_CUBEMAP_PASS){
        col+=cyan*2.2*exp(-14.*abs(h-.31))+gold*1.35*exp(-18.*abs(h-.55))*smoothstep(-.3,.8,v.x);
    }
    #if CURRENT_RENDERER == RENDERER_COMPATIBILITY
    COLOR=pow(max(col,vec3(0.)),vec3(.4545));
    #else
    COLOR=col;
    #endif
}
