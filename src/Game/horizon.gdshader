shader_type sky;
uniform vec3 tint : source_color = vec3(.005,.62,1.);
uniform vec3 corona : source_color = vec3(1.,.235,.028);
uniform float relief = 1.;
uniform float style = 0.;
float ridge(float a,float seed) {
    float p=a*2.+seed;
    return .031*sin(p*2.)+.032*cos(a*8.+seed)+.023*abs(sin(a*14.+seed))-.009*abs(sin(a*29.+seed*2.))-.005*abs(cos(a*55.));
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
    float R=.133;
    float dr=abs(d-R);
    col+=gold*.36*exp(-9.*d);
    col=mix(col,vec3(.003,.007,.021)+vec3(.045,.018,.028)*smoothstep(.02,.13,d),1.-smoothstep(R-.001,R+.001,d));
    col+=gold*(2.5*exp(-760.*dr)+.35*exp(-120.*dr)+.08*exp(-36.*dr));
    col+=gold*.55*(1.-smoothstep(.00045,.0015,abs(d-.145)));
    col+=gold*.14*(1.-smoothstep(.0001,.0013,abs(d-.174)));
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
        float arc=.145+.06*sin(3.*a)+.022*cos(a*7.);
        col+=cyan*.11*exp(-20.*abs(h-arc))*(.7+.3*sin(92.*a+h*2.));
        col+=gold*.18*exp(-370.*abs(h-arc-.01));
    }
    if(style==8.) col+=.73*max(0.,(n-.97)*33.)*(1.-smoothstep(.0,.32,length(fract(uv)-.5)))*smoothstep(.06,.18,h);
    if(AT_CUBEMAP_PASS){
        col+=cyan*2.2*exp(-14.*abs(h-.31))+gold*1.35*exp(-18.*abs(h-.55))*smoothstep(-.3,.8,v.x);
    }
    #if CURRENT_RENDERER == RENDERER_COMPATIBILITY
    COLOR=pow(max(col,vec3(0.)),vec3(.4545));
    #else
    COLOR=col;
    #endif
}
