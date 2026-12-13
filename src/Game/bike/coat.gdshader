shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform vec3 lacquer : source_color=vec3(.01,.19,.37);
varying vec3 rest;
void vertex(){rest=VERTEX;}
void fragment(){
    vec2 weave=vec2(rest.z+rest.y+.7*rest.x,rest.z-rest.y+.7*rest.x)*265.;
    float alias=1.-smoothstep(.24,1.,length(fwidth(weave)));
    float yarn=step(2.,mod(floor(weave.x)-floor(weave.y),4.));
    float fibre=sin(6.28318*mix(weave.x,weave.y,yarn));
    float twill=(yarn-.5+.32*fibre)*alias;
    float rim=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
    vec3 pearl=mix(lacquer,vec3(.12,.44,.69),rim*.46);
    ALBEDO=pearl*(.66+.44*twill);
    METALLIC=.58;
    ROUGHNESS=.23+.09*twill;
    CLEARCOAT=.8;
    CLEARCOAT_ROUGHNESS=.17;
    EMISSION=pearl*(.038+.36*rim);
}
