shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_add;
uniform float thrust=0.;
void fragment(){
    float x=abs(UV.x-.5)*8.;
    float side=thrust>0.?UV.y:1.-UV.y;
    float t=side*12.;
    float wave=.7+.3*sin(6.7*t-TIME*5.2+sin(11.*x-TIME));
    float foam=exp(-abs(x-.84-.24*t-.091*wave)*5.);
    float churn=exp(-x*.96-t*.32)*wave;
    ALBEDO=vec3(.28,.83,.95);
    ALPHA=(foam*.83+churn)*wave*abs(thrust)*(1.-smoothstep(2.,11.6,t))*smoothstep(0.,.75,t);
}
