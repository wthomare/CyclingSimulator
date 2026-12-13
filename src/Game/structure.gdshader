shader_type spatial;
render_mode unshaded, cull_back;
varying vec4 tint;
varying float phase;
void vertex() {
    tint=COLOR;
    vec3 world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    phase=dot(world,vec3(.113,.31,-.149))-TIME*1.35;
}
void fragment() {
    float depth=length(VERTEX);
    // Air perspective, including the end of the draw range.
    float fade=1.-smoothstep(330.,930.,depth);
    float pulse=smoothstep(.22,1.,cos(phase));
    vec3 light=tint.rgb*(.27+(1.95+1.6*pulse)*tint.a);
    light+=vec3(.016,.043,.081)*(1.-tint.a)*pulse;
    ALBEDO=mix(vec3(.008,.025,.048),light,fade);
}
