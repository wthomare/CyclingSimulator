// Lateral light from the quay, lagoon, solstice and the return to open water.
uniform bool regional=false;
uniform vec3 palette : source_color=vec3(1.);
uniform float waterline = -3.2;
vec3 district_tint(float station){
    if(regional) return vec3(.62)+.68*palette;
    vec3 rgb=mix(vec3(1.32,.93,.87),vec3(.56,1.28,1.08),smoothstep(42.,302.,station));
    rgb=mix(rgb,vec3(1.84,.85,.67),smoothstep(370.,541.,station));
    return mix(rgb,vec3(1.),smoothstep(625.,855.,station));
}
