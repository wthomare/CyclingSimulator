shader_type sky;

float profile(float a, float shift) {
    return 0.045*sin(a*4.0+shift)+0.031*sin(a*9.0+2.6*shift)+0.012*sin(a*21.0-shift)+0.008*cos(a*33.0+shift);
}
void sky() {
    vec3 dir=EYEDIR;
    float y=dir.y;
    float a=atan(dir.z,dir.x);
    vec3 upper=vec3(0.047,0.060,0.15);
    vec3 lower=vec3(0.70,0.31,0.31);
    vec3 col=mix(lower,upper,smoothstep(-0.02,0.46,y));
    vec3 sun=normalize(vec3(1.0,0.209,-0.62));
    float angle=length(dir-sun);
    col+=vec3(.36,.15,.07)*exp(-4.3*angle);
    float disc=1.0-smoothstep(.085,.087,angle);
    col=mix(col,mix(vec3(1.0,.38,.16),vec3(1.0,.87,.58),smoothstep(.085,.225,y)),disc);
    float halo=1.0-smoothstep(.00045,.0015,abs(angle-.103));
    col+=vec3(.22,.11,.08)*halo;
    float far_ridge=.055+profile(a,1.8);
    float mid_ridge=.006+profile(a,4.2);
    float near_ridge=-.060+profile(a,0.7);
    col=mix(col,mix(vec3(.58,.29,.34),vec3(.34,.18,.30),smoothstep(.0,.11,far_ridge-y)),1.0-smoothstep(far_ridge-.001,far_ridge+.001,y));
    col=mix(col,mix(vec3(.36,.20,.31),vec3(.19,.13,.24),smoothstep(.0,.085,mid_ridge-y)),1.0-smoothstep(mid_ridge-.001,mid_ridge+.001,y));
    float below=near_ridge-y;
    col=mix(col,mix(vec3(.123,.100,.182),vec3(.034,.046,.09),smoothstep(0.0,.42,below)),smoothstep(-.001,.001,below));
    float waves=abs(fract(below*51.0+sin(7.0*a+below*5.0)*below*3.0)-.5);
    float contours=(1.0-smoothstep(.012,.065,waves))*smoothstep(.009,.05,below)*(1.0-smoothstep(.22,.51,below));
    col+=vec3(.085,.045,.093)*contours;
    // sRGB palette, converted once for the linear sky output.
    COLOR=pow(clamp(col,vec3(0.0),vec3(1.0)),vec3(2.2));
    if (AT_CUBEMAP_PASS) {
        // Broad sky strips give curved carbon, lacquer and lenses readable reflections.
        float cool = smoothstep(.67,.89, dot(dir,normalize(vec3(.4,.7,-.5)))) * (1.0-smoothstep(.04,.31,abs(y-.55)));
        float warm = smoothstep(.73,.97, dot(dir,normalize(vec3(-.6,.25,.6))));
        COLOR += vec3(.90,1.36,1.75)*cool + vec3(1.05,.44,.28)*warm;
    }
}
