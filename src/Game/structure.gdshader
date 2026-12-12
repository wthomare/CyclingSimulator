shader_type spatial;
render_mode unshaded, cull_back;
varying vec4 tint;
void vertex() { tint=COLOR; }
void fragment() {
    float depth=length(VERTEX);
    // Air perspective, including the end of the draw range.
    float fade=1.-smoothstep(330.,930.,depth);
    vec3 light=tint.rgb*(.18+2.55*tint.a);
    ALBEDO=mix(vec3(.008,.025,.048),light,fade);
}
