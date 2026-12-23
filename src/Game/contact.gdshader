shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
uniform float wheelbase;
void fragment() {
    float r=length((UV-0.5)*2.0);
    ALBEDO=vec3(0.013,0.011,0.025);
    vec2 tyre = vec2((UV.x-.5)*8.0, (abs(UV.y-.5)-.5*wheelbase/1.65)*10.0);
    float patch = 1.0-smoothstep(.03,1.0,length(tyre));
    float core=exp(-dot(tyre,tyre)*15.);
    float frame=exp(-22.*pow(abs(UV.x-.5),2.)-12.*pow(abs(UV.y-.5),2.));
    ALPHA=min(.97,.28*(1.-smoothstep(.05,1.,r))+.54*patch+.41*core+.28*frame);
}
