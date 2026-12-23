shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, fog_disabled;
uniform float speed;
uniform float wetness;
varying float strength;
void vertex(){
    vec3 seed=fract(sin((float(INSTANCE_ID)+1.)*vec3(3.21,6.17,8.52))*3271.);
    float lift=min(2.4,speed*(.044+.144*seed.z));
    float lifetime=2.*lift/9.81;
    float age=fract(TIME/max(lifetime,.02)+seed.y);
    float t=age*lifetime;
    vec3 velocity=vec3((seed.x-.5)*.17*speed,lift,(.39+.38*seed.z)*speed);
    vec3 point=t*velocity-vec3(0.,4.905*t*t,0.);
    point.x+=sign(seed.x-.5)*.023;
    point.z+=.13;
    vec3 right=transpose(mat3(MODEL_MATRIX))*INV_VIEW_MATRIX[0].xyz;
    VERTEX=point+right*VERTEX.x*.012+(velocity-vec3(0.,9.81*t,0.))*VERTEX.y*.007;
    strength=wetness*smoothstep(1.,9.,speed)*(.18+.45*seed.x)*(1.-age);
}
void fragment(){
    ALBEDO=vec3(.21,.72,1.);
    ALPHA=strength*sin(3.14159*UV.y);
}
