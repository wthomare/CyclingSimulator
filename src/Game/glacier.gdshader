shader_type spatial;
render_mode cull_disabled;
uniform float day=0.;
varying vec3 world;
varying float height;
void vertex(){
    height=VERTEX.y+.5;
    if(COLOR.a<.4){
        VERTEX.y+=height*height*(VERTEX.x*.54+VERTEX.z*.32);
        VERTEX.y-=.85*(1.-smoothstep(.0,.48,height));
        VERTEX.x+=.12*height*height;
    }
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    vec3 dye=COLOR.rgb;
    if(COLOR.a<.4){
        vec3 facet=normalize(cross(dFdx(VERTEX),dFdy(VERTEX)));
        if(dot(facet,VIEW)<0.) facet=-facet;
        NORMAL=facet;
        float edge=pow(1.-abs(dot(facet,VIEW)),3.);
        float crack=abs(fract(world.y*.29+world.x*.107+world.z*.17+.06*sin(world.x*3.+world.z))-.5);
        float strata=.5+.5*sin(world.y*8.+world.z*.85);
        float veil=exp(-crack*80.)*(.25+.75*strata);
        float band=smoothstep(.68,.995,height);
        float fissure=abs(sin(world.x*.95+world.z*.94-world.y*.19+.22*sin(world.y*.8)));
        veil+=.53*exp(-fissure*19.);
        ALBEDO=mix(dye*.24,vec3(.75,.95,1.),band*.76)*(1.-.52*veil);
        EMISSION=dye*(.041+.42*edge+.54*veil+.17*band)+vec3(.05,.13,.23)*band;
        EMISSION+=vec3(.12,.48,.68)*exp(-abs(height-.92)*170.);
        ROUGHNESS=.23+.19*strata;
        METALLIC=.34;
    }else{
        ALBEDO=dye*.62;
        EMISSION=COLOR.a<.85 ? dye*(2.5-day) : dye*.13;
        ROUGHNESS=.31;
        METALLIC=.68;
    }
}
