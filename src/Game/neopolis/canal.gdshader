shader_type spatial;
render_mode unshaded, fog_disabled;
#include "res://neopolis/district.gdshaderinc"
uniform sampler2D harbour : filter_linear,repeat_disable;
uniform float reflection=0.;
uniform vec2 climate=vec2(0.,1.);
varying vec3 world;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    vec3 ray=normalize(world-CAMERA_POSITION_WORLD);
    vec2 p=world.xz;
    p+=vec2(.4,.62)*sin(dot(p,vec2(.82,-.51))+TIME*.43)
        +vec2(-.21,.17)*sin(dot(p,vec2(1.34,1.71))-TIME*.65);
    float ripple=sin(dot(p,vec2(2.4,4.7))+TIME*1.6)
                +.67*sin(dot(p,vec2(-5.3,8.1))-TIME*2.1)
                +.34*cos(dot(p,vec2(7.,13.))+TIME*3.);
    vec2 r=ray.xz+vec2(.024,-.016)*ripple;
    float towers=sin(26.*r.x+17.*r.y)*cos(15.*r.y-9.*r.x);
    float trails=smoothstep(.55,.95,abs(towers))*(.5+.25*ripple);
    vec3 glow=mix(vec3(.015,.43,.65),vec3(.85,.34,.12),step(.0,towers));
    float horizon=pow(1.-abs(ray.y),3.);
    ALBEDO=vec3(.006,.036,.055)*(.72+climate.x+.13*ripple)
           +horizon*vec3(.03,.092,.16)+glow*trails*(.28+.58*horizon);
    ALBEDO*=district_tint(world.x);
    if(reflection>0.){
        float dist=length(VERTEX);
        float rough=(.48+.65*climate.y)*(1.-.75*smoothstep(12.,112.,dist));
        vec2 shift=vec2(.0028*sin(p.x*3.+TIME+ripple),.011*ripple)*rough;
        vec2 uv=vec2(SCREEN_UV.x,1.-SCREEN_UV.y)+shift;
        vec2 spread=vec2(.0006,.0028)*rough;
        vec3 scene=.58*texture(harbour,uv).rgb
            +.21*(texture(harbour,uv-spread).rgb+texture(harbour,uv+spread).rgb);
        float fresnel=.43+.42*horizon;
        vec3 surface=vec3(.003,.027,.039)*(.8+climate.x+.14*ripple);
        ALBEDO=mix(ALBEDO,surface+scene*vec3(.78,.93,.99)*fresnel,reflection);
    }
    float haze=smoothstep(25.,210.,length(VERTEX));
    ALBEDO=mix(ALBEDO,vec3(.053,.108,.174)*district_tint(world.x)*(.75+climate.x),haze*.81);
}
