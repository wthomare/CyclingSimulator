shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
void fragment() {
    float r=length((UV-0.5)*2.0);
    ALBEDO=vec3(0.013,0.011,0.025);
    ALPHA=0.52*(1.0-smoothstep(0.12,1.0,r));
}
