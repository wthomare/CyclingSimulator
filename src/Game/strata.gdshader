shader_type spatial;
render_mode unshaded,cull_disabled;
varying vec3 world;
varying float altitude;
uniform vec2 climate;
uniform float waterline=-3.2;
uniform sampler2D grit : filter_linear_mipmap,repeat_enable;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    altitude=VERTEX.y;
}
void fragment(){
    if(CAMERA_POSITION_WORLD.y<waterline && world.y<waterline) discard;
    vec3 n=normalize(mat3(INV_VIEW_MATRIX)*NORMAL);
    vec3 face=normalize(cross(dFdx(world),dFdy(world)));
    n=normalize(n+.38*face*sign(dot(face,n)));
    float slope=abs(n.y);
    vec2 p=vec2(world.x*.67+world.z*.74,world.y);
    float warp=sin(p.x*.081)+sin(p.x*.24+p.y*.071)*.41;
    vec2 uv=vec2(world.x*.61+world.z*.8,world.y);
    float sand=texture(grit,uv*.029).r;
    float fine=texture(grit,uv*.17).r;
    vec2 cliff=vec2(dot(world.xz,vec2(.82,-.57)),world.y);
    float ridge=texture(grit,cliff*vec2(.068,.017)).r;
    float fissure=sin(cliff.x*1.6+p.y*.23+warp+3.*ridge);
    float layer=p.y*.56+p.x*.082+warp+.5*sand;
    float seam=abs(fract(layer)-.5);
    float fault=exp(-19.*seam)*(1.-smoothstep(.2,1.1,fwidth(layer)));
    float light=.18+.69*max(0.,dot(n,normalize(vec3(.4,.63,-.52))));
    float snow=step(.88,COLOR.a)*smoothstep(.5,.91,altitude+slope*.61+.94*(sand-.5)+.43*(fine-.5)+.07*warp-.16*abs(fissure));
    vec3 rock=COLOR.rgb*(.64+.57*sand+.17*cos(layer*.85))*(1.-.33*fault);
    rock*=.26+.74*ridge+.085*fissure+.69*fine;
    snow*=.48+.31*smoothstep(.04,.45,slope)+.21*fine;
    vec3 albedo=mix(rock,vec3(.4,.65,.82),snow);
    float ember=step(.55,COLOR.a)*step(COLOR.a,.77)*fault*pow(max(0.,sin(layer*.37)),7.);
    float rim=pow(1.-clamp(abs(dot(NORMAL,VIEW)),0.,1.),3.);
    vec3 c=albedo*(.48+.85*climate.x)*light+vec3(.04,.115,.22)*rim+vec3(1.,.12,.018)*ember;
    c+=snow*vec3(.069,.14,.27)*(.5+climate.y*.35);
    ALBEDO=mix(c,vec3(.055,.105,.17)*(.56+climate.x),smoothstep(122.,650.,length(VERTEX)));
}
