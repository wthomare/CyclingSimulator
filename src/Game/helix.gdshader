shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never, fog_disabled;

uniform float reach=340.;
void fragment() {
    float u=UV.x;
    float v=UV.y;
    float taper=smoothstep(.0,.083,min(u,1.-u));
    float fade=1.-smoothstep(reach*.39,reach*.85,length(VERTEX));
    float core=abs(v-.42);
    float aa=clamp(fwidth(v),.008,.28);
    float line=1.-smoothstep(.012,.012+aa,core);
    float second=abs(v-.68);
    float tracer=1.-smoothstep(.003,.003+aa,second);
    float pulse=pow(.5+.5*cos(u*18.84956-TIME*1.65),6.);
    float dash=smoothstep(.24,.33,fract(24.*u-TIME*.44));
    float glow=exp(-core*12.)*.47+exp(-second*29.)*.14;
    vec3 hue=COLOR.rgb;
    ALBEDO=hue*(glow+tracer*dash*.95+line*1.55)*(1.+pulse*1.65)+vec3(.36,.44,.49)*line;
    ALPHA=taper*fade*smoothstep(0.,.12,min(v,1.-v));
}
