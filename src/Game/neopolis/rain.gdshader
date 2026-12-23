shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_add, fog_disabled;
uniform float intensity;
uniform bool snow=false;
varying float strength;
void vertex(){
    float n=float(INSTANCE_ID)+1.;
    vec3 seed=fract(sin(n*vec3(.317,7.23,1.63))*4138.32);
    vec3 box=vec3(29.,14.,29.);
    vec3 drift=vec3(-1.35,-12.-seed.z*5.,.53);
    if(snow) drift=vec3(-.69,-1.47-.95*seed.z,.27);
    vec3 offset=(fract(seed+(TIME*drift-CAMERA_POSITION_WORLD)/box)-.5)*box;
    float dist=length(offset);
    vec3 right=INV_VIEW_MATRIX[0].xyz;
    vec3 drop=offset+right*VERTEX.x*(.009+.0016*dist)+drift*VERTEX.y*.014;
    if(snow) {
        float size=.028+.046*seed.y;
        drop=offset+right*(VERTEX.x*size+.23*sin(TIME*1.6+n))+INV_VIEW_MATRIX[1].xyz*VERTEX.y*size;
    }
    VERTEX=drop;
    strength=intensity*smoothstep(1.3,3.,dist)*(1.-smoothstep(8.,14.,dist))*(.09+.28*seed.y);
}
void fragment(){
    ALBEDO=vec3(.46,.79,1.);
    ALPHA=(snow ? 2.4 : 1.)*strength*(1.-abs(UV.x*2.-1.))*sin(UV.y*3.14159);
}
