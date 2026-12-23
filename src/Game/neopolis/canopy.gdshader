shader_type spatial;
render_mode unshaded, cull_disabled;
varying vec3 p;
void vertex(){
    p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    float wind=sin(TIME*1.35+p.z*1.6)+.47*sin(TIME*3.1+p.x*4.);
    VERTEX.x+=UV.x*wind*.019*min(VERTEX.y,2.);
}
void fragment(){
    vec3 n=mat3(INV_VIEW_MATRIX)*NORMAL;
    float back=pow(1.-abs(dot(NORMAL,VIEW)),3.);
    float key=abs(dot(n,normalize(vec3(.48,.67,-.23))));
    vec3 colour=vec3(.014,.008,.009)+vec3(.064,.037,.021)*key*key;
    if(UV.x>.5){
        float light=UV.y*UV.y*(.15+.79*key);
        float lantern=pow(.5+.5*cos(p.z*1.8+p.x*1.1),4.);
        colour=COLOR.rgb*(.042+light*.83+lantern*.29)*vec3(1.,.72,.57);
        colour+=vec3(.045,.15,.23)*back*light;
        colour+=vec3(.21,.081,.017)*lantern*light;
    }
    ALBEDO=mix(colour,vec3(.047,.105,.18),1.-exp(-.0027*length(VERTEX)));
}
