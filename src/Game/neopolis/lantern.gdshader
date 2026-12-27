shader_type spatial;
render_mode unshaded;
varying float seed;
void vertex(){
    seed=dot(MODEL_MATRIX[3].xz,vec2(.73,.39));
    float wind=.041*sin(TIME*1.3+seed);
    VERTEX.x+=wind*(.5-VERTEX.y);
}
void fragment(){
    float rib=abs(fract(UV.y*14.)-.5);
    float paper=mix(.63,1.,smoothstep(.012,.091,rib));
    float edge=smoothstep(.04,.22,UV.y)*(1.-smoothstep(.78,.96,UV.y));
    float light=.92+.085*sin(2.*TIME+seed);
    ALBEDO=COLOR.rgb*paper*light*(.15+1.6*edge+pow(max(0.,dot(NORMAL,VIEW)),4.));
}
