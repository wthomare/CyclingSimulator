shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, fog_disabled;
#include "res://neopolis/district.gdshaderinc"
uniform vec2 climate=vec2(0.,1.);
varying float distance_to_eye;
varying float seed;
void vertex(){
    vec3 centre=MODEL_MATRIX[3].xyz;
    distance_to_eye=length(CAMERA_POSITION_WORLD-centre);
    seed=centre.x*.17;
    vec2 size=vec2(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz));
    vec3 p=centre+INV_VIEW_MATRIX[0].xyz*VERTEX.x*size.x+vec3(0.,1.,0.)*VERTEX.y*size.y;
    POSITION=PROJECTION_MATRIX*VIEW_MATRIX*vec4(p,1.);
}
void fragment(){
    vec2 p=UV*2.-1.;
    float t=seed+TIME*.23;
    float wave=.11*sin(8.*p.x+t)+.052*cos(17.*p.x-1.21*t)+.042*sin(35.*p.x+t*2.);
    p.y+=wave*(1.-p.y*p.y);
    float cover=pow(max(0.,1.-dot(p,p)),2.3);
    float veil=.84+.16*sin(14.*p.x-5.*p.y+t);
    float fade=smoothstep(3.,10.,distance_to_eye)*(1.-smoothstep(100.,223.,distance_to_eye));
    ALBEDO=COLOR.rgb*district_tint(MODEL_MATRIX[3].x)*(.54+.34*climate.x);
    ALPHA=cover*veil*fade*(.14+.21*climate.y);
}
