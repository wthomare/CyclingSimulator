shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_add;
varying float phase;
void vertex(){phase=MODEL_MATRIX[3].x;}
void fragment(){
    float x=UV.x;
    float y=1.-UV.y;
    float boil=.5+.24*sin(x*41.+TIME*2.+phase)+.17*sin(x*93.-TIME*3.6)+.09*sin(164.*x+TIME*4.);
    float edge=smoothstep(0.,.19,min(x,1.-x));
    float band=exp(-abs(y-.24)*9.)+exp(-abs(y-.31-.26*boil)*5.)*.46;
    ALBEDO=vec3(.32,.68,.94);
    ALPHA=edge*band*(.43+.4*boil)*smoothstep(.0,.2,y)*(1.-smoothstep(.61,1.,y))*(1.-smoothstep(105.,190.,length(VERTEX)));
}
