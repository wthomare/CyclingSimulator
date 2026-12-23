shader_type spatial;
render_mode unshaded;
void fragment(){
    float fade=1.-smoothstep(98.,142.,length(VERTEX));
    vec3 c=COLOR.rgb;
    float bright=smoothstep(.08,.38,max(c.r,max(c.g,c.b)));
    ALBEDO=mix(vec3(.008,.015,.029),c*(.65+.35*abs(NORMAL.y)+bright*1.72),fade);
}
