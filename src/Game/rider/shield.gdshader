shader_type spatial;
render_mode cull_disabled, depth_draw_never, specular_schlick_ggx;
uniform sampler2D coating : source_color,filter_linear_mipmap;
void fragment(){
    vec3 n=faceforward(NORMAL,-VIEW,NORMAL);
    vec3 reflected=mat3(INV_VIEW_MATRIX)*reflect(-VIEW,n);
    float edge=pow(1.-clamp(dot(n,VIEW),0.,1.),2.);
    float strip=exp(-92.*abs(reflected.y-.16));
    float az=atan(reflected.z,reflected.x);
    float bars=pow(.5+.5*sin(15.*az+2.*sin(7.*az)),12.);
    vec3 tint=texture(coating,UV).rgb;
    ALBEDO=tint*.62;
    NORMAL=n;
    ROUGHNESS=.14;
    METALLIC=.46;
    EMISSION=tint*(.27+.68*edge)+vec3(.11,.77,1.)*(strip*.86+bars*.076);
    ALPHA=.52+.29*edge;
}
