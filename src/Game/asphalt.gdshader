shader_type spatial;
render_mode cull_disabled;
varying vec3 local;
void vertex() {local=VERTEX;}
float hash(vec2 p) { return fract(52.9829189*fract(dot(p,vec2(.06711056,.00583715)))); }
void fragment() {
    float offset=length(local.xz)-110.0;
    float along=atan(local.x,local.z)*110.;
    float view_dist=length(VERTEX);
    float grain=(hash(floor(local.xz*58.0))-.5)*(1.0-smoothstep(4.,28.,view_dist));
    float aggregate=(hash(floor(local.xz*8.0))-.5)*(1.0-smoothstep(7.,70.,view_dist));
    float rubber=exp(-pow((abs(offset)-1.0)*1.5,2.0));
    float seams=smoothstep(.016,.038,abs(fract(along*.08333+.5)-.5));
    float shoulder=smoothstep(2.94,3.18,abs(offset));
    float hatch=step(.51,fract((along+abs(offset)*1.35)*1.2));
    vec3 surface=mix(vec3(.073,.066,.094),vec3(.105,.092,.121),shoulder);
    surface*=.90+.10*seams-.17*rubber+.17*grain+.05*aggregate;
    float ticks=(1.-smoothstep(.006,.021,abs(abs(offset)-3.39)))*(1.-smoothstep(15.,70.,view_dist));
    surface+=vec3(.19,.18,.20)*(ticks+shoulder*.09*hatch);
    ALBEDO=surface;
    ROUGHNESS=clamp(.68+.19*aggregate-.16*rubber,.32,.88);
    EMISSION=vec3(.019,.051,.084)*(.55+aggregate+grain*.25)*(.4+rubber+shoulder);
    SPECULAR=.20;
}
