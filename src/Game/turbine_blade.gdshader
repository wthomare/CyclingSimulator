shader_type spatial;
render_mode unshaded;
varying float radius;
void vertex(){
    radius=VERTEX.y+.5;
    VERTEX.y=radius;
    VERTEX.z=VERTEX.z*(1.-radius*.85)+radius*radius*.55;
    float phase=TIME*.52+MODEL_MATRIX[3].x*.02;
    vec2 a=VERTEX.yz*vec2(13.,1.34);
    VERTEX.yz=vec2(a.x*cos(phase)-a.y*sin(phase),a.x*sin(phase)+a.y*cos(phase))/vec2(13.,1.34);
}
void fragment(){
    ALBEDO=mix(vec3(.19,.32,.39),COLOR.rgb*1.6,smoothstep(.86,.89,radius));
}
