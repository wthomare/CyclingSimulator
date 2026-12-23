// The same physical tile size is used for portrait, arms and legs. All
// projections stay in the bind pose, independent of joint and camera motion.
uniform sampler2D dermis : repeat_enable, filter_linear_mipmap_anisotropic;
vec3 skin_sample(vec3 bind_point){
    vec3 p=bind_point/.128;
    // Blend in bind space to keep freckles round on the sides of limbs.
    vec3 axis=abs(cross(dFdx(p),dFdy(p)));
    axis/=max(1.e-12,max(axis.x,max(axis.y,axis.z)));
    vec3 w=axis*axis+.0001;
    w/=dot(w,vec3(1.));
    vec3 side=texture(dermis,p.zy+vec2(.17,.71)).rgb;
    vec3 top=texture(dermis,p.xz+vec2(.61,.43)).rgb;
    vec3 front=texture(dermis,p.xy).rgb;
    return side*w.x+top*w.y+front*w.z;
}
vec3 complexion(vec3 tone,vec3 layer,float flush){
    float blood=layer.g-.5;
    float pigment=layer.r-.54;
    float spots=max(0.,-pigment-.12);
    tone*=1.+pigment*.44-spots*.66;
    tone*=vec3(1.,.98,.96)+vec3(.22,-.13,-.17)*blood;
    return tone*mix(vec3(1.),vec3(1.055,.79,.78),flush);
}
// Perturb the surface using view-space derivatives. Tangents on the rig's
// anatomical coordinates are not UV tangents. Fade the slope at grazing edges.
vec3 relief_normal(vec3 v,vec3 n,float height){
    vec3 dx=dFdx(v),dy=dFdy(v);
    vec3 sx=cross(dy,n),sy=cross(n,dx);
    float det=dot(dx,sx);
    vec3 slope=(sx*dFdx(height)+sy*dFdy(height))*sign(det)/max(abs(det),1.e-10);
    return normalize(n-slope/(1.+4.*length(slope)));
}
