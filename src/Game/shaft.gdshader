shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, fog_disabled, cull_back;
varying vec3 eye;
varying vec3 point;
void vertex(){
    eye=inverse(MODELVIEW_MATRIX)[3].xyz;
    point=VERTEX;
}
void fragment(){
    // Integrate a tapered, slanted light volume from the front face to the exit.
    vec3 ray=normalize(point-eye);
    vec3 extent=(.5-sign(ray)*point)/max(abs(ray),vec3(.00001));
    float span=min(extent.x,min(extent.y,extent.z));
    float density=0.;
    for(int k=0;k<6;k++){
        vec3 p=point+ray*(float(k)+.5)*span/6.;
        float radius=.32-.39*p.y;
        vec2 uv=p.xz/radius;
        float core=max(0.,1.-dot(uv,uv));
        density+=core*core*(.7+p.y)*smoothstep(-.5,-.32,p.y);
    }
    ALBEDO=COLOR.rgb;
    ALPHA=density*span*.20*(1.-smoothstep(62.,122.,length(VERTEX)));
}
