shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled;
uniform float reach=720.;
varying vec3 light;
varying vec3 local;
void vertex(){
    local=VERTEX;
    light=COLOR.rgb;
}
void fragment(){
    float u=local.x+.5;
    float h=.5-local.y;
    float strand=floor(u*54.);
    float seed=fract(sin(strand*53.127)*379.32);
    float t=fract(h*1.35-TIME*(.21+.34*seed)+seed*13.);
    float fade=(1.-smoothstep(.2+.42*seed,1.,h))*(1.-smoothstep(reach*.31,reach*.95,length(VERTEX)));
    float fibre=1.-smoothstep(.0,.32,abs(fract(u*54.)-.5));
    float flow=.12+.34*seed+.94*pow(t,5.);
    ALBEDO=light*(.32+.68*fibre)*flow*1.7;
    ALPHA=fade*smoothstep(5.,17.,length(VERTEX))*smoothstep(.02,.19,u)*(1.-smoothstep(.81,.98,u))*(.12+.86*seed);
}
