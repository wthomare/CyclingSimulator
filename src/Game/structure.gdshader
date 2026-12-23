shader_type spatial;
render_mode unshaded, cull_back;
uniform float reach=850.;
varying vec4 tint;
varying float phase;
varying vec3 panel;
varying vec3 scale_m;
void vertex() {
    tint=COLOR;
    panel=VERTEX;
    scale_m=vec3(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz),length(MODEL_MATRIX[2].xyz));
    vec3 world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    phase=dot(world,vec3(.113,.31,-.149))-TIME*1.35;
}
void fragment() {
    float depth=length(VERTEX);
    // Air perspective, including the end of the draw range.
    float fade=1.-smoothstep(reach*.36,reach,depth);
    float pulse=smoothstep(.22,1.,cos(phase));
    vec3 light=tint.rgb*(.27+(1.95+1.6*pulse)*tint.a);
    light+=vec3(.016,.043,.081)*(1.-tint.a)*pulse;
    if(tint.a<.1){
        vec2 st=vec2(abs(panel.y)>.49 ? panel.x*scale_m.x : panel.y*scale_m.y,panel.z*scale_m.z);
        vec2 plate=abs(fract(st/vec2(.68,1.22))-.5);
        float micro=1.-smoothstep(.02,.24,length(fwidth(st)));
        float edge=min(plate.x,plate.y);
        float joint=smoothstep(.008,.04,edge);
        float rivet=1.-smoothstep(.009,.031,length(plate-.066));
        float comb=.5+.5*cos(st.y*74.);
        float grazing=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
        light+=vec3(.035,.076,.117)*(.44+.55*comb*micro+.86*grazing);
        light*=mix(1.,.34+.66*joint-.29*rivet,micro);
        if(scale_m.x>2. && scale_m.y<.3){
            float port=abs(abs(panel.x)-.36);
            float bar=smoothstep(.012,.024,port);
            float rail=(1.-smoothstep(.005,.014,port))*(1.-smoothstep(.23,.38,abs(panel.z)));
            light=light*(.48+.52*bar)+rail*vec3(.39,.76,1.)*(.44+.51*pulse);
        }
    }
    ALBEDO=mix(vec3(.008,.025,.048),light,fade);
}
