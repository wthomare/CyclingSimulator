shader_type spatial;
uniform bool mountain=false;
uniform float burst=-1.;
uniform vec3 hue : source_color=vec3(.01,.63,1.);
uniform vec2 towards = vec2(0.);
varying vec2 deck;
uniform vec3 bike=vec3(0.,-5000,0.);
uniform vec3 forward_dir;
varying vec3 world;
void vertex() {
    deck=(mat3(MODEL_MATRIX)*VERTEX).xz;
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment() {
    float r=length(deck);
    float aa=clamp(fwidth(r),.025,.2);
    float bands=abs(fract(r/4.)-.5)*4.;
    float rings=1.-smoothstep(.02,.02+aa,bands);
    float ticks=abs(fract(atan(deck.y,deck.x)*15.27887)-.5);
    float rim=(1.-smoothstep(.06,.13,ticks))*smoothstep(14.,15.,r);
    float u=dot(deck,towards);
    float v=abs(dot(deck,vec2(-towards.y,towards.x)));
    float shaft=1.-smoothstep(.035,.035+aa,abs(v-2.85));
    float arrow=1.-smoothstep(.25,.25+aa,abs(fract((u+.72*v)/3.6)-.5)*3.6);
    float track=smoothstep(.6,2.5,u)*(1.-smoothstep(17.,19.,u));
    float cue=track*(shaft+arrow*(1.-smoothstep(1.45,1.58,v)));
    ALBEDO=vec3(.078,.08,.113)+vec3(.035,.078,.115)*(rings+rim);
    EMISSION=vec3(.21,.57,.62)*(rim*.46+rings*.10)+vec3(.66,.93,.12)*cue;
    ROUGHNESS=.47;
    if(mountain){
        float arc=abs(fract(atan(deck.y,deck.x)*3.81972)-.5);
        float spokes=(1.-smoothstep(.012,.035,arc))*smoothstep(2.6,4.7,r);
        float rail=exp(-19.*abs(r-4.68))+.43*exp(-13.*abs(r-3.98));
        float surge=burst<0. ? 0. : exp(-5.*abs(r-5.3*fract(burst)))*(1.-burst/3.);
        ALBEDO=vec3(.006,.011,.023);
        METALLIC=.72;
        ROUGHNESS=.25;
        EMISSION=hue*(.056+spokes*.56+rail+surge*2.35);
    }
    vec3 delta=world-bike;
    float z=dot(delta,forward_dir);
    if(z>0. && z<19.) {
        float cone=length(delta-z*forward_dir)/(.44+.19*z);
        float beam=smoothstep(.35,2.4,z)*(1.-smoothstep(8.,18.,z));
        EMISSION+=vec3(.13,.29,.39)*beam*(.12+.54*exp(-cone*cone*2.7))*(1.-smoothstep(.85,1.42,cone));
    }
}
